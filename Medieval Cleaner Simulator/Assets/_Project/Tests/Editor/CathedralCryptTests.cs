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

// 의뢰 11번 성당 지하 납골당을 걸어 다니며 모든 오염과 돌조각에 손이 닿고, 넓은 현장이 지도와 로딩에 무리를 주지 않는지 확인한다.
public sealed class CathedralCryptTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/CathedralCrypt_Test.unity";
    private const int DirtCount = 347;
    private const int ChipCount = 10;
    private const int SarcophagusCount = 8;
    private const int DustPerLid = 3;
    private const int StairWaxCount = 8;
    private const int ArchCobwebCount = 20;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.25f;
    private const float HalfWidth = 26f;
    private const float HalfDepth = 20f;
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

    // 아홉 구역 어디에서나 할 일이 있어야 한다
    [TestCase("Stair", 20)]
    [TestCase("Hall", 60)]
    [TestCase("Chapel", 30)]
    [TestCase("Ossuary", 30)]
    [TestCase("Martyrs", 40)]
    [TestCase("Family", 28)]
    [TestCase("Monks", 35)]
    [TestCase("Keeper", 35)]
    [TestCase("Mason", 35)]
    public void EveryZoneHasWork(string _zone, int _least)
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(ChipCount, QuestCleanupDriver.Litter().Length);
        Assert.GreaterOrEqual(dirt.Count(_item => _item.name.StartsWith(_zone + " ")), _least);
    }

    // 계단 위 성당 문 앞에서 시작하므로 계단이나 아치가 막혀도 실패한다
    [Test]
    public void EverythingCanBeReachedOnFootFromTheCathedralDoor()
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
            Assert.IsTrue(Mathf.Abs(spot.x) < HalfWidth && Mathf.Abs(spot.z) < HalfDepth, "바깥벽을 지나갈 수 있다: " + spot);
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

    // 의뢰서에 적힌 석관 뚜껑, 계단 촛농, 아치 밑 거미줄이 모두 있어야 한다
    [Test]
    public void LetterTargetsAreAllPresent()
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(SarcophagusCount * DustPerLid, dirt.Count(_item => _item.name.Contains(" lid dust ")));
        Assert.AreEqual(StairWaxCount, dirt.Count(_item => _item.name.StartsWith("Stair candle wax")));
        Assert.AreEqual(ArchCobwebCount, dirt.Count(_item => _item.name.Contains(" arch cobweb ")));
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
        UnityEngine.Debug.Log("CATHEDRALCRYPT ENTRY " + seconds.ToString("0.00") + "s, patterns " + patterns.Count);
        Assert.Less(seconds, EntrySeconds);
        yield return null;
        MapDebrisView map = Object.FindAnyObjectByType<MapDebrisView>();
        MethodInfo populate = typeof(MapDebrisView).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);
        using (var helper = new VertexHelper())
        {
            watch.Restart();
            populate.Invoke(map, new object[] { helper });
            UnityEngine.Debug.Log("CATHEDRALCRYPT MAP " + watch.Elapsed.TotalMilliseconds.ToString("0.00") + "ms");
            Assert.AreEqual(DirtCount * 4 + ChipCount * 8, helper.currentVertCount);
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
        yield return QuestCleanupDriver.CleanAll("Hall stone powder 1", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Martyrs seeping water 1", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Ossuary damp moss 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Chapel candle wax 1", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Keeper lamp oil 1", "Cloth", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Mason dusty footprints 1", "Broom", 0.9f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StoneChips_FitInOneBundle()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        object bag = QuestCleanupDriver.Read(QuestCleanupDriver.Hands(), "bag");
        foreach (HandItem chip in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.AimAt(chip.GetComponent<Collider>(), 0.9f);
            QuestCleanupDriver.Use(true, true);
            Assert.IsTrue((bool)Property(bag, "Busy"), "조준한 돌조각을 집지 못했다: " + chip.name);
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while ((bool)Property(bag, "Busy") && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.Call(bag, "Tick");
                yield return null;
            }
            Assert.IsFalse(chip.gameObject.activeSelf, chip.name);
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
        StringAssert.Contains((DirtCount + ChipCount) + " / " + (DirtCount + ChipCount), count.text);
        foreach (HandItem chip in QuestCleanupDriver.Litter())
        {
            QuestCleanupDriver.Call(chip, "Collect");
        }
        foreach (DirtSurface dirt in surfaces)
        {
            Assert.IsTrue((bool)QuestCleanupDriver.Call(dirt, "Clean", Property(dirt, "RequiredTool"), 1f), dirt.name);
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
