using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 09번 항구 여관의 네 층을 걸어서 오르내리고, 모든 오염에 손이 닿아 맞는 도구로 닦이는지 확인한다.
public sealed class HarborInnTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "HarborInnInterior_Test.unity";
    private const string OutsideScene = Folder + "HarborInn_Test.unity";
    private const int DirtCount = 80;
    private const int PaneCount = 15;
    private const int FloorCount = 4;
    private const float FloorHeight = 4.4f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.15f;

    [Test]
    public void ScenesHaveEveryMesh_AndStayOutOfBuild()
    {
        foreach (string scene in new[] { TestScene, OutsideScene })
        {
            EditorSceneManager.OpenScene(scene);
            foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
            {
                Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
                Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
            }
            Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == scene));
        }
    }

    // 청소 시간이 짧아지지 않도록 네 층 모두에 충분한 일감이 있어야 한다
    [Test]
    public void EveryFloorHasWork()
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(PaneCount, dirt.OfType<WindowDirt>().Count());
        for (int floor = 0; floor < FloorCount; floor++)
        {
            float low = floor * FloorHeight - 0.1f;
            int count = dirt.Count(_item => _item.transform.position.y >= low && _item.transform.position.y < low + FloorHeight);
            Assert.GreaterOrEqual(count, 15, (floor + 1) + "층");
        }
    }

    // 걸어서 갈 수 있는 자리에서만 조준해 본다. 시작은 1층 문 앞 한 곳뿐이라 계단이 막혀도 실패한다
    [Test]
    public void EveryDirt_CanBeReachedOnFootFromTheDoor()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        for (int floor = 1; floor < FloorCount; floor++)
        {
            float height = floor * FloorHeight;
            Assert.IsTrue(spots.Any(_spot => Mathf.Abs(_spot.y - height) < 0.05f), (floor + 1) + "층에 오르지 못한다");
        }
        var missed = new List<string>();
        foreach (DirtSurface dirt in Object.FindObjectsByType<DirtSurface>())
        {
            Vector3 point = dirt.GetComponent<Collider>().bounds.center;
            if (!spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, dirt)))
            {
                missed.Add(dirt.name);
            }
        }
        Assert.IsEmpty(missed, string.Join(", ", missed));
    }

    private static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector3Int>();
        var queue = new Queue<Vector3>();
        queue.Enqueue(_start);
        while (queue.Count > 0)
        {
            Vector3 from = queue.Dequeue();
            if (!Physics.Raycast(from + Vector3.up * (StepHeight + 0.02f), Vector3.down, out RaycastHit ground, StepHeight * 2f + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Vector3 spot = ground.point;
            var cell = new Vector3Int(Mathf.RoundToInt(spot.x / GridStep), Mathf.RoundToInt(spot.y / 0.1f), Mathf.RoundToInt(spot.z / GridStep));
            if (!seen.Add(cell))
            {
                continue;
            }
            Vector3 low = spot + Vector3.up * (BodyRadius + StepHeight + 0.05f);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            spots.Add(spot);
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                queue.Enqueue(spot + side * GridStep);
            }
            Assert.Less(spots.Count, 90000, "여관 밖으로 나갈 수 있다");
        }
        Assert.IsTrue(spots.All(_spot => Mathf.Abs(_spot.x) < 10.05f && Mathf.Abs(_spot.z) < 8.05f), "벽을 지나갈 수 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, DirtSurface _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    // 실제 이동 컨트롤러로 계단을 오르고 다시 내려온다. 지도도 층에 맞춰 바뀐다
    [UnityTest]
    public IEnumerator Player_ClimbsToTheAtticAndBack_AndTheMapFollows()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Transform map = Object.FindAnyObjectByType<FieldHudView>().transform.Find("MapFrame");
        yield return CheckFloor(map, 1);
        // 계단은 동쪽, 서쪽, 동쪽 벽을 번갈아 오른다
        var starts = new[] { new Vector3(9.05f, 0f, -5.4f), new Vector3(-9.05f, FloorHeight, 5.4f), new Vector3(9.05f, FloorHeight * 2f, -5.4f) };
        var ends = new[] { new Vector3(9.05f, 0f, 3f), new Vector3(-9.05f, 0f, -3f), new Vector3(9.05f, 0f, 3f) };
        for (int i = 0; i < starts.Length; i++)
        {
            Walk(body, starts[i], ends[i]);
            Assert.AreEqual(FloorHeight * (i + 1), body.transform.position.y, 0.12f);
            yield return CheckFloor(map, i + 2);
        }
        for (int i = starts.Length - 1; i >= 0; i--)
        {
            Walk(body, ends[i] + Vector3.up * FloorHeight * (i + 1), starts[i]);
            Assert.AreEqual(FloorHeight * i, body.transform.position.y, 0.12f);
            yield return CheckFloor(map, i + 1);
        }
        yield return new ExitPlayMode();
    }

    // 층마다 뚫린 계단 구멍은 난간에 막혀 떨어지지 않아야 한다
    [Test]
    public void OpeningsAreFenced()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        for (int floor = 1; floor < FloorCount; floor++)
        {
            float height = floor * FloorHeight;
            float side = floor == 2 ? -1f : 1f;
            Assert.IsFalse(spots.Any(_spot => Mathf.Abs(_spot.y - height) < 0.1f && _spot.x * side > 8.1f && _spot.z * side > -2.2f && _spot.z * side < 1.8f), (floor + 1) + "층 계단 구멍 위에 설 수 있다");
        }
    }

    private static void Walk(CharacterController _body, Vector3 _from, Vector3 _to)
    {
        const float stride = 0.05f;
        _body.enabled = false;
        _body.transform.position = _from + Vector3.up * 0.04f;
        Physics.SyncTransforms();
        _body.enabled = true;
        for (int i = 0; i < 400; i++)
        {
            Vector3 way = _to - _body.transform.position;
            way.y = 0f;
            if (way.magnitude < stride)
            {
                return;
            }
            _body.Move(way.normalized * stride + Vector3.down * 0.08f);
        }
        Assert.Fail("길이 막혔다: " + _body.transform.position);
    }

    private static IEnumerator CheckFloor(Transform _map, int _floor)
    {
        yield return null;
        yield return null;
        for (int i = 1; i <= FloorCount; i++)
        {
            Assert.AreEqual(i == _floor, _map.Find("HarborInnInterior_Test-Plan" + i).gameObject.activeSelf, _floor + "층에서 " + i + "층 도면");
        }
    }

    // 표시된 도구가 아니면 닦이지 않는다. 종류마다 하나씩 실제 조준과 손동작으로 확인한다
    [UnityTest]
    public IEnumerator EachKindOfDirt_NeedsItsOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("1F old straw by the hearth", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F stain on table A", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F soup in the kitchen", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F ash before the hearth", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F soot before the hearth", "Cloth", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F cobweb north west", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("2F straw in room 2", "Broom", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("2F wax in room 5", "Brush", 0.7f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("2F water in room 4", "Mop", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("3F mould in the laundry", "Brush", 0.9f, FloorHeight * 2f);
        yield return QuestCleanupDriver.CleanAll("3F bath water B", "Mop", 0.9f, FloorHeight * 2f);
        yield return QuestCleanupDriver.CleanAll("3F rust in the laundry", "Brush", 0.9f, FloorHeight * 2f);
        yield return QuestCleanupDriver.CleanAll("4F leaves under the sea windows", "Broom", 0.9f, FloorHeight * 3f);
        yield return QuestCleanupDriver.CleanAll("4F dust in the attic south", "Broom", 0.9f, FloorHeight * 3f);
        yield return QuestCleanupDriver.CleanAll("4F dried mud in the dormitory", "Brush", 0.9f, FloorHeight * 3f);
        yield return new ExitPlayMode();
    }

    // 얼룩은 방 안쪽에서 보이고 닦이는 방향이어야 한다
    [Test]
    public void DirtyPanes_FaceTheRoom()
    {
        EditorSceneManager.OpenScene(TestScene);
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>())
        {
            Vector3 outward = pane.transform.position;
            outward = Mathf.Abs(outward.x) > 10f ? new Vector3(Mathf.Sign(outward.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(outward.z));
            Assert.Greater(Vector3.Dot(pane.transform.forward, outward), 0.99f, pane.name);
        }
    }
}
