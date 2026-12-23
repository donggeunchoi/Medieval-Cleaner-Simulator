using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 19번 물레방앗간의 밀가루를 빗자루로 쓸고, 입구에서 걸어서 모두 닿는지 확인한다.
public sealed class WaterMillTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "WaterMillInterior_Test.unity";
    private const string OutsideScene = Folder + "WaterMill_Test.unity";
    private const int FlourCount = 11;
    private const int StepsPerLine = 4;
    private const float AimDistance = 1.2f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.1f;

    [Test]
    public void ScenesHaveFlourAndBuilding_AndStayOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(FlourCount, QuestCleanupDriver.Dirt("Flour - ").Length);
        Assert.AreEqual(FlourCount, Object.FindObjectsByType<DirtSurface>().Length);
        // 오염 종류의 번호가 밀리면 빗자루로 쓸리는 다른 오염으로 바뀌어도 알 수 없다
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt("Flour - "))
        {
            SerializedProperty residue = new SerializedObject(dirt).FindProperty("residue");
            Assert.AreEqual("Flour", residue.enumNames[residue.enumValueIndex], dirt.name);
        }
        CheckMeshes();
        EditorSceneManager.OpenScene(OutsideScene);
        Assert.IsNotNull(GameObject.Find("WaterMill"));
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
    public void EveryFlourPatch_CanBeAimedAtOnFoot()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Collider body = Object.FindAnyObjectByType<CharacterController>();
        body.enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt("Flour - "))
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
    public IEnumerator Flour_NeedsTheBroom()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 문 앞 발자국을 가린다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        // 문간은 남쪽 벽에 붙어 있어 거리를 음수로 주어 방 안쪽에서 바라본다
        yield return QuestCleanupDriver.CleanAll("Flour - at the doorway", "Broom", -AimDistance);
        yield return QuestCleanupDriver.CleanAll("Flour - ", "Broom", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt("Flour - "));
        yield return new ExitPlayMode();
    }

    // 갔다가 돌아온 두 줄은 서로 반대쪽을 본다
    [Test]
    public void Footprints_RunBothWaysBetweenStonesAndDoor()
    {
        EditorSceneManager.OpenScene(TestScene);
        Vector3 first = GameObject.Find("Flour - out 1").transform.forward;
        for (int i = 1; i <= StepsPerLine; i++)
        {
            Transform going = GameObject.Find("Flour - out " + i).transform;
            Transform back = GameObject.Find("Flour - back " + i).transform;
            Assert.Greater(Vector3.Dot(going.forward, first), 0.9f);
            Assert.Less(Vector3.Dot(back.forward, first), -0.9f);
        }
    }
}
