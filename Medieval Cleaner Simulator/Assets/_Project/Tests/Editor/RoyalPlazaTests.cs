using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 의뢰 12번 왕궁 대광장을 걸어 다니며 모든 오염과 못, 천막, 꽃줄에 손이 닿고, 의뢰서의 다섯 가지 일을 끝까지 할 수 있는지 확인한다.
public sealed class RoyalPlazaTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/RoyalPlaza_Test.unity";
    private const int DirtCount = 241;
    private const int NailCount = 10;
    private const int AwningCount = 6;
    private const int DrainCount = 5;
    private const int MapVertexLimit = 65000;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.25f;
    private const float HalfWidth = 42f;
    private const float SouthWall = -34f;
    private const float PalaceWall = 38f;
    private const float EntrySeconds = 5f;
    private const float TerraceHeight = 1.2f;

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

    // 넓은 광장 어디에서나 할 일이 있어야 한다
    [TestCase("Arch", 20)]
    [TestCase("Carpenter", 14)]
    [TestCase("Paint", 18)]
    [TestCase("Gate", 14)]
    [TestCase("Fountain", 18)]
    [TestCase("Market", 20)]
    [TestCase("Flower", 12)]
    [TestCase("Stand", 16)]
    [TestCase("Steps", 18)]
    [TestCase("Terrace", 15)]
    [TestCase("Arcade", 25)]
    public void EveryZoneHasWork(string _zone, int _least)
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(NailCount, QuestCleanupDriver.Litter().Length);
        Assert.GreaterOrEqual(dirt.Count(_item => _item.name.StartsWith(_zone + " ")), _least);
    }

    // 성문 앞 한 곳에서 시작하므로 길이나 문이 막혀도 실패한다
    [Test]
    public void EverythingCanBeReachedOnFootFromTheGate()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        List<Vector3> spots = WalkableSpots(field.Entry.position);
        var missed = new List<string>();
        foreach (Component target in Object.FindObjectsByType<DirtSurface>().Cast<Component>().Concat(QuestCleanupDriver.Litter()).Concat(Object.FindObjectsByType<PullAway>()))
        {
            Vector3 point = target.GetComponent<Collider>().bounds.center;
            if (!spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, target)))
            {
                missed.Add(target.name);
            }
        }
        Assert.IsEmpty(missed, string.Join(", ", missed));
    }

    private static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector2Int>();
        var queue = new Queue<Vector3>();
        queue.Enqueue(_start);
        while (queue.Count > 0)
        {
            Vector3 from = queue.Dequeue();
            var cell = new Vector2Int(Mathf.RoundToInt(from.x / GridStep), Mathf.RoundToInt(from.z / GridStep));
            if (!seen.Add(cell) || !Physics.Raycast(from + Vector3.up * (StepHeight + 0.02f), Vector3.down, out RaycastHit ground, StepHeight * 2f + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Vector3 spot = ground.point;
            Vector3 low = spot + Vector3.up * (BodyRadius + StepHeight + 0.05f);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Assert.IsTrue(Mathf.Abs(spot.x) < HalfWidth && spot.z > SouthWall && spot.z < PalaceWall, "광장 밖으로 나갈 수 있다: " + spot);
            spots.Add(spot);
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                queue.Enqueue(spot + side * GridStep);
            }
        }
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, Component _target)
    {
        return (_point - _eye).sqrMagnitude < Reach * Reach && Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _target.gameObject;
    }

    // 꽃줄을 빼면 그 배수구의 고인 물만 내려가야 한다
    [Test]
    public void EveryGarlandBlocksItsOwnDrain()
    {
        EditorSceneManager.OpenScene(TestScene);
        PullAway[] pulls = Object.FindObjectsByType<PullAway>();
        PullAway[] garlands = pulls.Where(_pull => _pull.name.StartsWith("Blocked drain")).ToArray();
        Assert.AreEqual(AwningCount, pulls.Count(_pull => _pull.name.StartsWith("Wet awning")));
        Assert.AreEqual(DrainCount, garlands.Length);
        Transform[] waters = garlands.Select(_garland => (Transform)QuestCleanupDriver.Read(_garland, "blockedWater")).ToArray();
        // Transform은 자식 목록이라 컬렉션으로 비교하면 모두 같다고 나온다
        Assert.AreEqual(DrainCount, waters.Distinct().Count());
        for (int i = 0; i < garlands.Length; i++)
        {
            Assert.Less(Vector3.Distance(garlands[i].transform.position, waters[i].position), 0.1f, garlands[i].name);
        }
    }

    // 지도는 정점 한도를 넘으면 통째로 사라지고, 입장이 길어지면 화면이 멈춘다
    [UnityTest]
    public IEnumerator WideFieldStaysLight()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 처음 입장할 때처럼 오염 그림을 새로 계산하게 한다
        var patterns = (IDictionary)typeof(DirtSurface).GetField("patterns", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        patterns.Clear();
        var watch = Stopwatch.StartNew();
        Object.Destroy(Object.Instantiate(Object.FindAnyObjectByType<QuestField>().gameObject));
        double seconds = watch.Elapsed.TotalSeconds;
        yield return null;
        MapDebrisView map = Object.FindAnyObjectByType<MapDebrisView>();
        MethodInfo populate = typeof(MapDebrisView).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);
        using (var helper = new VertexHelper())
        {
            watch.Restart();
            populate.Invoke(map, new object[] { helper });
            UnityEngine.Debug.Log("ROYALPLAZA ENTRY " + seconds.ToString("0.00") + "s, MAP " + watch.Elapsed.TotalMilliseconds.ToString("0.00") + "ms, " + helper.currentVertCount + ", patterns " + patterns.Count);
            Assert.Greater(helper.currentVertCount, DirtCount);
            Assert.Less(helper.currentVertCount, MapVertexLimit);
        }
        Assert.Less(seconds, EntrySeconds);
        yield return new ExitPlayMode();
    }

    // 표시된 도구가 아니면 닦이지 않는다. 구역마다 다른 오염을 실제 조준과 손동작으로 확인한다
    [UnityTest]
    public IEnumerator EachKindOfDirt_NeedsItsOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("Arch splinters 1", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Paint red paint 2", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Gate horse droppings 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Market sausage grease 1", "Cloth", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Terrace candle wax 1", "Brush", 0.9f, TerraceHeight);
        yield return QuestCleanupDriver.CleanAll("Terrace guard mud 1", "Mop", 0.9f, TerraceHeight);
        yield return QuestCleanupDriver.PullClear("Wet awning 1", 0.9f);
        yield return QuestCleanupDriver.PullClear("Blocked drain 1", 0.9f);
        var water = (Transform)QuestCleanupDriver.Read(GameObject.Find("Blocked drain 1").GetComponent<PullAway>(), "blockedWater");
        float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
        while (water.gameObject.activeSelf && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsFalse(water.gameObject.activeSelf, "고인 물이 내려가지 않았다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LooseNails_FitInOneBundle()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        object bag = QuestCleanupDriver.Read(QuestCleanupDriver.Hands(), "bag");
        foreach (HandItem nail in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.AimAt(nail.GetComponent<BoxCollider>(), 0.9f);
            QuestCleanupDriver.Use(true, true);
            Assert.IsTrue((bool)Property(bag, "Busy"), "조준한 못을 집지 못했다: " + nail.name);
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while ((bool)Property(bag, "Busy") && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.Call(bag, "Tick");
                yield return null;
            }
            Assert.IsFalse(nail.gameObject.activeSelf, nail.name);
        }
        Assert.IsEmpty(QuestCleanupDriver.Litter());
        // 열 개가 모이면 보자기가 저절로 묶인다
        Assert.AreEqual(1, Object.FindObjectsByType<HandItem>().Count(_item => _item.Kind == HandItem.EKind.Bundle));
        yield return new ExitPlayMode();
    }

    // 마지막 하나까지 치우면 진행률이 가득 찬다
    [UnityTest]
    public IEnumerator CleaningEverything_FillsTheProgress()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        DirtSurface[] surfaces = field.GetComponentsInChildren<DirtSurface>();
        Text count = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent.Find("Remaining/Count").GetComponent<Text>();
        int total = DirtCount + NailCount + AwningCount + DrainCount;
        StringAssert.Contains(total + " / " + total, count.text);
        foreach (HandItem nail in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.Call(nail, "Collect");
        }
        foreach (DirtSurface dirt in surfaces)
        {
            Assert.IsTrue((bool)QuestCleanupDriver.Call(dirt, "Clean", Property(dirt, "RequiredTool"), 1f), dirt.name);
        }
        StringAssert.Contains((AwningCount + DrainCount) + " / " + total, count.text);
        foreach (PullAway pull in field.GetComponentsInChildren<PullAway>())
        {
            QuestCleanupDriver.Call(pull, "Pull", 100f);
            Assert.IsTrue(pull.IsCleared, pull.name);
        }
        Assert.AreEqual("오염 제거 완료", count.text);
        yield return new ExitPlayMode();
    }

    private static object Property(object _target, string _name)
    {
        return _target.GetType().GetProperty(_name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_target);
    }
}
