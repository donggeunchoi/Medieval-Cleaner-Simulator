using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 의뢰 40번 수도원 양봉장을 남문에서 걸어서 돌며 모든 오염과 벌집 조각에 손이 닿고, 맞는 도구로 닦이는지 확인한다.
public sealed class MonasteryApiaryTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/MonasteryApiary_Test.unity";
    private const int DirtCount = 215;
    private const int GlassCount = 12;
    private const int CombCount = 8;
    private const float HalfWidth = 32f;
    private const float HalfDepth = 26.2f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.2f;

    [Test]
    public void SceneHasEveryMesh_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
        }
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 의뢰서의 할 일 세 가지와 넓은 마당의 일감이 모두 현장에 등록돼 있어야 한다
    [Test]
    public void FieldRegistersTheWorkOfLetter40()
    {
        EditorSceneManager.OpenScene(TestScene);
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        Assert.AreEqual("40", field.LetterId);
        Assert.AreEqual(DirtCount, Surfaces(field).Length);
        Assert.AreEqual(GlassCount, Surfaces(field).OfType<WindowDirt>().Count());
        Assert.AreEqual(CombCount, Litter(field).Length);
        CollectionAssert.AreEquivalent(Object.FindObjectsByType<DirtSurface>(), Surfaces(field));
        CollectionAssert.AreEquivalent(QuestCleanupDriver.Litter(), Litter(field));
        Assert.IsNotEmpty(QuestCleanupDriver.Dirt("Workbench wax"));
        Assert.IsNotEmpty(QuestCleanupDriver.Dirt("Hall honey"));
    }

    private static DirtSurface[] Surfaces(QuestField _field)
    {
        return (DirtSurface[])QuestCleanupDriver.Read(_field, "surfaces");
    }

    private static HandItem[] Litter(QuestField _field)
    {
        return (HandItem[])QuestCleanupDriver.Read(_field, "litter");
    }

    [Test]
    public void PlaceNameFitsItsFrame()
    {
        EditorSceneManager.OpenScene(TestScene);
        Text place = Object.FindObjectsByType<Text>().Single(_text => _text.text == "수도원 양봉장 작업실");
        Canvas.ForceUpdateCanvases();
        place.cachedTextGenerator.Populate(place.text, place.GetGenerationSettings(place.rectTransform.rect.size));
        Assert.AreEqual(place.text.Length, place.cachedTextGenerator.characterCountVisible);
        Assert.AreEqual(1, place.cachedTextGenerator.lineCount);
    }

    // 시작은 남문 앞 한 곳뿐이라 길이나 작업실 문이 막혀도 실패한다
    [Test]
    public void EverythingCanBeReachedOnFootFromTheGate()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        List<Vector3> spots = WalkableSpots(field.Entry.position);
        IEnumerable<Collider> work = Surfaces(field).Select(_dirt => _dirt.GetComponent<Collider>()).Concat(Litter(field).Select(_item => _item.GetComponent<Collider>()));
        string[] missed = work.Where(_target => !spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, _target))).Select(_target => _target.name).ToArray();
        Assert.IsEmpty(missed, string.Join(", ", missed));
    }

    private static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        var queue = new Queue<Vector2Int>(seen);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            Vector3 spot = _start + new Vector3(cell.x * GridStep, 0f, cell.y * GridStep);
            Vector3 low = spot + Vector3.up * (BodyRadius + 0.05f);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Assert.IsTrue(Mathf.Abs(spot.x) < HalfWidth && Mathf.Abs(spot.z) < HalfDepth, "담장 밖으로 나갈 수 있다: " + spot);
            spots.Add(spot);
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                if (seen.Add(cell + side))
                {
                    queue.Enqueue(cell + side);
                }
            }
        }
        Assert.IsNotEmpty(spots, "시작 자리가 막혀 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Collider _target)
    {
        Vector3 way = _target.bounds.center - _eye;
        return way.sqrMagnitude < Reach * Reach * 1.2f && Physics.Raycast(_eye, way, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == _target;
    }

    // 그을음은 작업실 안쪽에서 닦아야 한다
    [Test]
    public void SootyGlass_FacesTheWorkshop()
    {
        EditorSceneManager.OpenScene(TestScene);
        Vector3 hall = GameObject.Find("Hall floor").transform.position;
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>())
        {
            Assert.Greater(Vector3.Dot(-pane.transform.forward, Vector3.forward * Mathf.Sign(hall.z - pane.transform.position.z)), 0.99f, pane.name);
        }
    }

    // 실제 이동 컨트롤러로 남문에서 우물 옆을 지나 작업실에 들어가고 동쪽 문으로 나온다
    [UnityTest]
    public IEnumerator Player_WalksFromTheGateThroughTheWorkshop()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        foreach (Vector2 stop in new[] { new Vector2(0f, -10f), new Vector2(2.6f, -4f), new Vector2(0f, 4f), new Vector2(0f, 13f), new Vector2(5f, 15.6f), new Vector2(7f, 17f), new Vector2(10f, 17f) })
        {
            Walk(body, new Vector3(stop.x, 0f, stop.y));
        }
        Assert.AreEqual(0f, body.transform.position.y, 0.12f);
        yield return new ExitPlayMode();
    }

    private static void Walk(CharacterController _body, Vector3 _to)
    {
        const float stride = 0.05f;
        for (int i = 0; i < 600; i++)
        {
            Vector3 way = _to - _body.transform.position;
            way.y = 0f;
            if (way.magnitude < stride)
            {
                return;
            }
            _body.Move(way.normalized * stride + Vector3.down * 0.08f);
        }
        Assert.Fail("길이 막혔다: " + _body.transform.position + " → " + _to);
    }

    // 표시된 도구가 아니면 닦이지 않는다. 종류마다 실제 조준과 손동작으로 확인한다
    [UnityTest]
    public IEnumerator EachKindOfDirt_NeedsItsOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("Workbench wax", "Brush", 0.7f);
        yield return QuestCleanupDriver.CleanAll("Plaza honey 1", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Plaza mud 1", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Plaza moss 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Plaza leaves 1", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Plaza droppings 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Hall grease 1", "Cloth", 0.9f);
        yield return new ExitPlayMode();
    }

    // 거름망과 바닥의 벌집 조각은 맨손으로 집어 보자기에 담는다
    [UnityTest]
    public IEnumerator HoneycombPieces_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CollectAll(0.7f);
        Assert.IsEmpty(QuestCleanupDriver.Litter());
        yield return new ExitPlayMode();
    }
}
