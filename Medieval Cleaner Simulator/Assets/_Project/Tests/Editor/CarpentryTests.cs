using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 21번 마을 목공소의 요람 톱밥, 바닥 먼지, 창문을 맞는 도구로 치우고, 입구에서 걸어서 모두 닿는지 확인한다.
public sealed class CarpentryTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "CarpentryInterior_Test.unity";
    private const string OutsideScene = Folder + "Carpentry_Test.unity";
    private const int SawdustCount = 8;
    private const int CornerCount = 4;
    private const int DustCount = 4;
    private const int WindowCount = 2;
    private const float AimDistance = 0.75f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.1f;

    [Test]
    public void ScenesHaveSawdustAndBuilding_AndStayOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(SawdustCount, QuestCleanupDriver.Dirt("Sawdust - ").Length);
        Assert.AreEqual(DustCount, QuestCleanupDriver.Dirt("Dust - ").Length);
        Assert.AreEqual(WindowCount, Object.FindObjectsByType<WindowDirt>().Length);
        Assert.AreEqual(SawdustCount + DustCount + WindowCount, Object.FindObjectsByType<DirtSurface>().Length);
        // 브랜치를 합칠 때 종류 번호가 밀려 다른 오염으로 바뀌지 않았는지 확인한다
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt("Sawdust - "))
        {
            SerializedProperty residue = new SerializedObject(dirt).FindProperty("residue");
            Assert.AreEqual("Sawdust", residue.enumNames[residue.enumValueIndex], dirt.name);
        }
        CheckMeshes();
        EditorSceneManager.OpenScene(OutsideScene);
        Assert.IsNotNull(GameObject.Find("Carpentry"));
        CheckMeshes();
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene || _scene.path == OutsideScene));
    }

    private static void CheckMeshes()
    {
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
        }
    }

    // 가구 사이를 걸어서 갈 수 있는 자리에서만 조준해 본다
    [Test]
    public void EverySurface_CanBeAimedAtOnFoot()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Collider body = Object.FindAnyObjectByType<CharacterController>();
        body.enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        foreach (DirtSurface dirt in Object.FindObjectsByType<DirtSurface>())
        {
            Vector3 point = dirt.GetComponent<BoxCollider>().bounds.center;
            bool reached = spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, dirt));
            Assert.IsTrue(reached, dirt.name);
        }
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
            spots.Add(spot);
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                if (seen.Add(cell + side))
                {
                    queue.Enqueue(cell + side);
                }
            }
            Assert.Less(spots.Count, 10000, "벽 밖으로 나갈 수 있다");
        }
        Assert.IsNotEmpty(spots, "입구가 막혀 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, DirtSurface _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    [UnityTest]
    public IEnumerator Sawdust_NeedsTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        // 남쪽 톱밥은 남쪽 옆판에 가려지므로 거리를 음수로 주어 요람 건너편에서 턴다
        yield return QuestCleanupDriver.CleanAll("Sawdust - south", "Brush", -AimDistance);
        yield return QuestCleanupDriver.CleanAll("Sawdust - ", "Brush", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt("Sawdust - "));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FloorDustNeedsTheBroom_AndWindowsOpenForWiping()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("Dust - ", "Broom", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt("Dust - "));
        PlayerHands hands = QuestCleanupDriver.Hands();
        object cleaning = typeof(PlayerHands).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(hands);
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>())
        {
            QuestCleanupDriver.AimAt(pane.GetComponent<BoxCollider>(), 1.4f);
            Assert.IsTrue((bool)QuestCleanupDriver.Call(cleaning, "TryBegin"), pane.name);
            QuestCleanupDriver.Call(cleaning, "Restore");
            QuestCleanupDriver.Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
            Assert.IsFalse((bool)QuestCleanupDriver.Call(cleaning, "TryBegin"), "닦은 창문은 다시 열리지 않는다");
        }
        yield return new ExitPlayMode();
    }

    // 의뢰인이 부탁한 네 모서리에 하나씩 있고, 요람 밖으로 나온 톱밥은 없다
    [Test]
    public void Sawdust_LiesInsideTheCradle()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Bounds cradle = GameObject.Find("Cradle").GetComponentInChildren<MeshRenderer>().bounds;
        var corners = new HashSet<Vector2>();
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt("Sawdust - "))
        {
            Bounds dust = dirt.GetComponent<MeshRenderer>().bounds;
            Assert.IsTrue(cradle.Contains(dust.min) && cradle.Contains(dust.max), dirt.name);
            if (dirt.name.Contains("corner"))
            {
                Vector3 side = dust.center - cradle.center;
                corners.Add(new Vector2(Mathf.Sign(side.x), Mathf.Sign(side.z)));
            }
        }
        Assert.AreEqual(CornerCount, corners.Count);
    }
}
