using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 22번 성벽 망루의 세 층을 걸어서 오르내리고, 모든 오염에 손이 닿아 맞는 도구로 닦이는지 확인한다.
public sealed class WatchtowerTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "WatchtowerInterior_Test.unity";
    private const string OutsideScene = Folder + "Watchtower_Test.unity";
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const int DirtCount = 57;
    private const int LampCount = 3;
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

    // 청소 시간이 짧아지지 않도록 세 층 모두에 충분한 일감이 있어야 한다
    [Test]
    public void EveryFloorHasWork()
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(LampCount, dirt.OfType<WindowDirt>().Count());
        for (int floor = 0; floor < 3; floor++)
        {
            float low = floor * FloorHeight - 0.1f;
            int count = dirt.Count(_item => _item.transform.position.y >= low && _item.transform.position.y < low + FloorHeight);
            Assert.GreaterOrEqual(count, 15, (floor + 1) + "층");
        }
    }

    // 걸어서 갈 수 있는 자리에서만 조준해 본다. 시작은 1층 문 앞 한 곳뿐이라 계단이 막혀도 실패한다
    [Test]
    public void EveryDirt_CanBeReachedOnFootFromTheGate()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        Assert.IsTrue(spots.Any(_spot => Mathf.Abs(_spot.y - FloorHeight) < 0.05f), "2층에 오르지 못한다");
        Assert.IsTrue(spots.Any(_spot => Mathf.Abs(_spot.y - FloorHeight * 2f) < 0.05f), "3층에 오르지 못한다");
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
            Assert.Less(spots.Count, 40000, "망루 밖으로 나갈 수 있다");
        }
        Assert.IsTrue(spots.All(_spot => Mathf.Abs(_spot.x) < 7.6f && Mathf.Abs(_spot.z) < 6.6f), "벽을 지나갈 수 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, DirtSurface _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    // 실제 이동 컨트롤러로 계단 두 곳을 오르고 다시 내려온다. 지도도 층에 맞춰 바뀐다
    [UnityTest]
    public IEnumerator Player_ClimbsToTheDeckAndBack_AndTheMapFollows()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Transform map = Object.FindAnyObjectByType<FieldHudView>().transform.Find("MapFrame");
        yield return CheckFloor(map, 1);
        Walk(body, new Vector3(6.55f, 0f, -5.4f), new Vector3(6.55f, 0f, 3f));
        Assert.AreEqual(FloorHeight, body.transform.position.y, 0.12f);
        yield return CheckFloor(map, 2);
        Walk(body, new Vector3(-6.55f, FloorHeight, 5.4f), new Vector3(-6.55f, 0f, -3f));
        Assert.AreEqual(FloorHeight * 2f, body.transform.position.y, 0.12f);
        yield return CheckFloor(map, 3);
        Walk(body, body.transform.position, new Vector3(-6.55f, 0f, 5.4f));
        Assert.AreEqual(FloorHeight, body.transform.position.y, 0.12f);
        yield return CheckFloor(map, 2);
        Walk(body, new Vector3(6.55f, FloorHeight, 3f), new Vector3(6.55f, 0f, -5.4f));
        Assert.AreEqual(0f, body.transform.position.y, 0.12f);
        yield return CheckFloor(map, 1);
        yield return new ExitPlayMode();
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
        for (int i = 1; i <= 3; i++)
        {
            Assert.AreEqual(i == _floor, _map.Find("WatchtowerInterior_Test-Plan" + i).gameObject.activeSelf, _floor + "층에서 " + i + "층 도면");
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
        yield return QuestCleanupDriver.CleanAll("1F mud in the middle", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F straw in the armory", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F cobweb in the armory", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("1F rust", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("2F wine east", "Mop", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("2F grease", "Cloth", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("2F wax by the log", "Brush", 0.7f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("3F leaves by the east", "Broom", 0.9f, FloorHeight * 2f);
        yield return QuestCleanupDriver.CleanAll("3F droppings by the barrels", "Brush", 0.9f, FloorHeight * 2f);
        yield return QuestCleanupDriver.CleanAll("3F puddle before", "Mop", 0.9f, FloorHeight * 2f);
        yield return new ExitPlayMode();
    }

    // 떨어지다 머리가 위층 바닥에 닿아도 방향키를 누르는 동안 공중에 머물지 않고 떨어져야 한다
    [UnityTest]
    public IEnumerator FallUnderTheUpperFloor_Lands([Values(60, 200)] int _frameRate)
    {
        const float fallTime = 4f;
        // 떨어지기 시작할 때 잠깐 느린 것보다 오래 멈추면 떠 있는 것이다
        const float hoverSpeed = 0.3f;
        const float hoverLimit = 0.2f;
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var body = player.GetComponent<CharacterController>();
        MethodInfo move = typeof(FirstPersonPlayer).GetMethod("Move", BindingFlags.Instance | BindingFlags.NonPublic);
        player.enabled = false;
        Time.captureDeltaTime = 1f / _frameRate;
        yield return null;
        yield return null;
        foreach (Vector3 start in new[] { new Vector3(6.5f, 1.25f, -3f), new Vector3(6.5f, 4.25f, 1.5f) })
        {
            body.enabled = false;
            player.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, 180f, 0f));
            body.enabled = true;
            for (int i = 0; i < 20; i++)
            {
                move.Invoke(player, new object[] { Vector2.zero, false, false });
            }
            Assert.IsTrue(body.isGrounded, "계단에 선 채로 시작한다");
            // 머리가 위층 바닥에 거의 닿는 높이까지 올린다
            const float headGap = 0.02f;
            Vector3 head = new Vector3(body.bounds.center.x, body.bounds.max.y - body.radius, body.bounds.center.z);
            Assert.IsTrue(Physics.SphereCast(head, body.radius, Vector3.up, out RaycastHit ceiling, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            body.enabled = false;
            player.transform.position += Vector3.up * Mathf.Max(0f, ceiling.distance - headGap);
            body.enabled = true;
            float hover = 0f;
            for (int i = 0; i < fallTime * _frameRate; i++)
            {
                float before = player.transform.position.y;
                move.Invoke(player, new object[] { Vector2.up, false, false });
                bool still = !body.isGrounded && Mathf.Abs(player.transform.position.y - before) * _frameRate < hoverSpeed;
                hover = still ? hover + 1f / _frameRate : 0f;
                Assert.Less(hover, hoverLimit, start + "에서 떨어지다 공중에 멈춰 있다");
            }
            Assert.IsTrue(body.isGrounded, start + "에서 떨어진 뒤 공중에 떠 있다");
            Assert.Less(player.transform.position.y, 0.1f, "계단 아래 1층 바닥에 내려선다");
        }
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    // 검댕은 유리를 앞에서 봤을 때 등잔 테두리 안에 있어야 한다
    [Test]
    public void SootyGlass_FacesTheStairs()
    {
        EditorSceneManager.OpenScene(TestScene);
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>())
        {
            Vector3 inside = new Vector3(-Mathf.Sign(pane.transform.position.x), 0f, 0f);
            Assert.Greater(Mathf.Abs(Vector3.Dot(pane.transform.forward, inside)), 0.99f, pane.name);
        }
    }

    // 3층에서 바깥이 보이므로 마을과 겹치거나 서로 보이면 안 된다
    [Test]
    public void FieldIsOutOfSightOfOtherPlaces()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        QuestField[] fields = WorkCycleTests.LoadFields(roots.SelectMany(_root => _root.GetComponentsInChildren<WorkCycle>(true)).Single()).ToArray();
        QuestField tower = fields.Single(_field => _field.LetterId == "22");
        FirstPersonPlayer player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
        float sight = player.GetComponentInChildren<Camera>(true).farClipPlane;
        Assert.Greater(Vector3.Distance(tower.transform.position, player.transform.position), sight);
        Assert.IsTrue(fields.Where(_field => _field != tower).All(_field => Vector3.Distance(_field.transform.position, tower.transform.position) > 400f));
        Assert.IsNotNull(new SerializedObject(tower.GetComponent<FieldAtmosphere>()).FindProperty("villageSun").objectReferenceValue);
    }
}
