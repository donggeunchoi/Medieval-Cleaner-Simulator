using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 16번 성문 필경소의 잉크를 작은 천으로 닦고, 입구에서 걸어서 모두 닿는지 확인한다.
public sealed class GateScriptoriumTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "GateScriptoriumInterior_Test.unity";
    private const string OutsideScene = Folder + "GateScriptorium_Test.unity";
    private const int InkCount = 10;
    private const float AimDistance = 1.2f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.1f;

    [Test]
    public void ScenesHaveInkAndBuilding_AndStayOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(InkCount, QuestCleanupDriver.Dirt("Ink - ").Length);
        Assert.AreEqual(InkCount, Object.FindObjectsByType<DirtSurface>().Length);
        CheckMeshes();
        EditorSceneManager.OpenScene(OutsideScene);
        Assert.IsNotNull(GameObject.Find("ScribeGatehouse"));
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
    public void EveryInkSpill_CanBeAimedAtOnFoot()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Collider body = Object.FindAnyObjectByType<CharacterController>();
        body.enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt("Ink - "))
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

    private static bool CanAim(Vector3 _eye, Vector3 _point, FloorDirt _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    [UnityTest]
    public IEnumerator Ink_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CleanFromWalkableSpots();
        yield return new ExitPlayMode();
    }

    // 플레이 모드 전환 후에 조준 콜백과 해당 씬의 참조를 함께 만든다.
    private static IEnumerator CleanFromWalkableSpots()
    {
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
        while (!player.enabled && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsTrue(player.enabled, "현장 준비 후 조작 복원");
        var body = player.GetComponent<CharacterController>();
        List<Vector3> spots;
        body.enabled = false;
        try
        {
            Physics.SyncTransforms();
            spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        }
        finally
        {
            body.enabled = true;
        }
        Transform view = QuestCleanupDriver.Hands().transform;
        // 통과 책상 때문에 고정 방향에서 접근하면 충돌 보정으로 조준이 벗어난다.
        void AimFromFloor(FloorDirt _dirt)
        {
            Vector3 point = _dirt.GetComponent<BoxCollider>().bounds.center;
            Vector3 preferred = point - Vector3.forward * AimDistance;
            var reachable = spots.Where(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, _dirt));
            Vector3 spot = reachable.OrderBy(_spot => (_spot - preferred).sqrMagnitude).First();
            player.transform.position = spot;
            view.LookAt(point);
            Physics.SyncTransforms();
            Assert.IsTrue(CanAim(view.position, point, _dirt), _dirt.name);
        }
        yield return QuestCleanupDriver.CleanAll("Ink - ", "Cloth", AimDistance, _aim: AimFromFloor);
    }
}
