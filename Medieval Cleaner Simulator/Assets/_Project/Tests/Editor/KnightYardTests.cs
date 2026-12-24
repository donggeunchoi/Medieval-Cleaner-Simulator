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

// 의뢰 07번 기사 훈련장을 걸어 다니며 모든 오염과 목검에 손이 닿고, 넓은 현장이 지도와 로딩에 무리를 주지 않는지 확인한다.
public sealed class KnightYardTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/KnightYard_Test.unity";
    private const int DirtCount = 299;
    private const int SwordCount = 10;
    private const int PaneCount = 8;
    private const int ShieldCount = 5;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.25f;
    private const float HalfWidth = 36f;
    private const float HalfDepth = 28f;
    private const float EntrySeconds = 5f;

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

    // 넓은 마당 어디에서나 할 일이 있어야 한다
    [TestCase("Arena", 40)]
    [TestCase("Archery", 25)]
    [TestCase("Dummy", 20)]
    [TestCase("Tilt", 25)]
    [TestCase("Surgeon", 15)]
    [TestCase("Well", 12)]
    [TestCase("Gate", 15)]
    [TestCase("Stand", 12)]
    [TestCase("Armory", 40)]
    [TestCase("Barracks", 40)]
    public void EveryZoneHasWork(string _zone, int _least)
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(PaneCount, dirt.OfType<WindowDirt>().Count());
        Assert.AreEqual(SwordCount, QuestCleanupDriver.Litter().Length);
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
        foreach (Component target in Object.FindObjectsByType<DirtSurface>().Cast<Component>().Concat(QuestCleanupDriver.Litter()))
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
            Assert.IsTrue(Mathf.Abs(spot.x) < HalfWidth && Mathf.Abs(spot.z) < HalfDepth, "성벽을 지나갈 수 있다: " + spot);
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

    // 의뢰서의 방패 닦기에 쓰는 문장 방패마다 앞면에 얼룩이 있어야 한다
    [Test]
    public void EveryHeraldicShieldIsStained()
    {
        EditorSceneManager.OpenScene(TestScene);
        Transform[] shields = Object.FindObjectsByType<Transform>().Where(_item => _item.name.StartsWith("Heraldic shield")).ToArray();
        FloorDirt[] stains = Object.FindObjectsByType<FloorDirt>().Where(_dirt => _dirt.name.Contains(" shield ")).ToArray();
        Assert.AreEqual(ShieldCount, shields.Length);
        foreach (Transform shield in shields)
        {
            Assert.AreEqual(2, stains.Count(_stain => Vector3.Distance(_stain.transform.position, shield.position) < 0.6f), shield.name);
        }
    }

    // 입장할 때 같은 그림을 다시 계산하면 오래 멈추고, 지도는 정점 한도를 넘으면 사라진다
    [UnityTest]
    public IEnumerator WideFieldStaysLight()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        var patterns = (IDictionary)typeof(DirtSurface).GetField("patterns", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Assert.Less(patterns.Count, DirtCount / 3);
        patterns.Clear();
        var watch = Stopwatch.StartNew();
        Object.Destroy(Object.Instantiate(Object.FindAnyObjectByType<QuestField>().gameObject));
        double seconds = watch.Elapsed.TotalSeconds;
        UnityEngine.Debug.Log("KNIGHTYARD ENTRY " + seconds.ToString("0.00") + "s, patterns " + patterns.Count);
        Assert.Less(seconds, EntrySeconds);
        yield return null;
        MapDebrisView map = Object.FindAnyObjectByType<MapDebrisView>();
        MethodInfo populate = typeof(MapDebrisView).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);
        using (var helper = new VertexHelper())
        {
            watch.Restart();
            populate.Invoke(map, new object[] { helper });
            UnityEngine.Debug.Log("KNIGHTYARD MAP " + watch.Elapsed.TotalMilliseconds.ToString("0.00") + "ms");
            Assert.AreEqual(DirtCount * 4 + SwordCount * 8, helper.currentVertCount);
        }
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
        yield return QuestCleanupDriver.CleanAll("Arena blood pool 1", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Arena dried blood 2", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Dummy straw 3", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Tilt hoofprints 1", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Tilt horse droppings 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Armory oil drips 1", "Cloth", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Barracks hearth ash 1", "Broom", 0.9f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BrokenSwords_FitInOneBundle()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        object bag = QuestCleanupDriver.Read(QuestCleanupDriver.Hands(), "bag");
        foreach (HandItem sword in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.AimAt(sword.GetComponent<BoxCollider>(), 0.9f);
            QuestCleanupDriver.Use(true, true);
            Assert.IsTrue((bool)Property(bag, "Busy"), "조준한 목검을 집지 못했다: " + sword.name);
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while ((bool)Property(bag, "Busy") && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.Call(bag, "Tick");
                yield return null;
            }
            Assert.IsFalse(sword.gameObject.activeSelf, sword.name);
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
        StringAssert.Contains((DirtCount + SwordCount) + " / " + (DirtCount + SwordCount), count.text);
        foreach (HandItem sword in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.Call(sword, "Collect");
        }
        foreach (DirtSurface dirt in surfaces)
        {
            if (dirt is FloorDirt floor)
            {
                Assert.IsTrue((bool)QuestCleanupDriver.Call(floor, "Clean", Property(floor, "RequiredTool"), 1f), dirt.name);
            }
            else
            {
                QuestCleanupDriver.Call(dirt, "Wipe", Vector2.left * 0.5f, Vector2.right * 0.5f, 2f);
            }
        }
        Assert.AreEqual(0, Property(field, "Remaining"));
        Assert.AreEqual(1f, (float)Property(field, "Progress"), 0.0001f);
        Assert.AreEqual("오염 제거 완료", count.text);
        yield return new ExitPlayMode();
    }

    private static object Property(object _target, string _name)
    {
        return _target.GetType().GetProperty(_name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_target);
    }
}
