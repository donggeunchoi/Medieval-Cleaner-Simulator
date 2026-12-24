using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 64번 골목 끝 자수방의 세 방 오염을 맞는 도구로 치우고, 입구에서 걸어서 모두 닿는지 확인한다.
public sealed class EmbroideryWorkshopTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "EmbroideryWorkshopInterior_Test.unity";
    private const string OutsideScene = Folder + "EmbroideryWorkshop_Test.unity";
    private const int PaneCount = 3;
    private const int MirrorCount = 2;
    private const int SurfaceCount = 76;
    private const float AimDistance = 0.75f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.1f;

    [Test]
    public void ScenesHaveThreeRoomsOfDirt_AndStayOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] all = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(SurfaceCount, all.Length);
        Assert.AreEqual(PaneCount + MirrorCount, Object.FindObjectsByType<WindowDirt>().Length);
        Assert.AreEqual(SurfaceCount, new SerializedObject(Object.FindAnyObjectByType<QuestField>()).FindProperty("surfaces").arraySize);
        // 방마다 치울 것이 충분하고 이름과 실제 위치가 맞는다
        foreach (var room in new[] { ("Hall ", new Rect(-15f, -11f, 15f, 22f)), ("Store ", new Rect(0f, 0f, 15f, 11f)), ("Sewing ", new Rect(0f, -11f, 15f, 11f)) })
        {
            DirtSurface[] inside = all.Where(_dirt => _dirt.name.StartsWith(room.Item1)).ToArray();
            Assert.GreaterOrEqual(inside.Length, 20, room.Item1);
            foreach (DirtSurface dirt in inside.Where(_dirt => !_dirt.name.Contains("pane")))
            {
                Assert.IsTrue(room.Item2.Contains(new Vector2(dirt.transform.position.x, dirt.transform.position.z)), dirt.name);
            }
        }
        // 브랜치를 합칠 때 종류 번호가 밀려 다른 오염으로 바뀌지 않았는지 확인한다
        CheckResidue(" threads ", "ThreadScraps");
        CheckResidue(" indigo ", "DyeSpill");
        CheckResidue(" madder ", "DyeSpill");
        CheckMeshes();
        EditorSceneManager.OpenScene(OutsideScene);
        Assert.IsNotNull(GameObject.Find("EmbroideryWorkshop"));
        CheckMeshes();
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene || _scene.path == OutsideScene));
    }

    private static void CheckResidue(string _name, string _kind)
    {
        FloorDirt[] found = Object.FindObjectsByType<FloorDirt>().Where(_dirt => _dirt.name.Contains(_name)).ToArray();
        Assert.IsNotEmpty(found, _name);
        foreach (FloorDirt dirt in found)
        {
            SerializedProperty residue = new SerializedObject(dirt).FindProperty("residue");
            Assert.AreEqual(_kind, residue.enumNames[residue.enumValueIndex], dirt.name);
        }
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
            Assert.Less(spots.Count, 66000, "벽 밖으로 나갈 수 있다");
        }
        Assert.IsNotEmpty(spots, "입구가 막혀 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, DirtSurface _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    // 색실은 빗자루로, 염료는 대걸레로만 지워진다
    [UnityTest]
    public IEnumerator ThreadsNeedTheBroom_AndDyeNeedsTheMop()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("Sewing threads ", "Broom", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt("Sewing threads "));
        yield return QuestCleanupDriver.CleanAll("Store madder ", "Mop", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt("Store madder "));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PanesAndMirrors_OpenForWiping()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        PlayerHands hands = QuestCleanupDriver.Hands();
        object cleaning = typeof(PlayerHands).GetProperty("Window", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(hands);
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>())
        {
            // 유리마다 바라보는 쪽이 달라 유리의 앞에 서서 본다
            Vector3 front = pane.transform.position - pane.transform.forward * 1.4f;
            hands.transform.position = new Vector3(front.x, EyeHeight, front.z);
            hands.transform.LookAt(pane.GetComponent<BoxCollider>().bounds.center);
            Physics.SyncTransforms();
            Assert.IsTrue((bool)QuestCleanupDriver.Call(cleaning, "TryBegin"), pane.name);
            QuestCleanupDriver.Call(cleaning, "Restore");
            QuestCleanupDriver.Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
            Assert.IsFalse((bool)QuestCleanupDriver.Call(cleaning, "TryBegin"), "닦은 유리는 다시 열리지 않는다");
        }
        yield return new ExitPlayMode();
    }

    // 의뢰인이 볕을 받는 창은 서쪽의 작은 창 하나뿐이다
    [Test]
    public void SunComesThroughTheWestWindow()
    {
        EditorSceneManager.OpenScene(TestScene);
        Light sun = Object.FindObjectsByType<Light>().Single(_light => _light.type == LightType.Directional);
        Assert.Greater(sun.transform.forward.x, 0.5f, "해는 서쪽에서 비춘다");
        foreach (WindowDirt pane in Object.FindObjectsByType<WindowDirt>().Where(_pane => _pane.name.Contains("pane")))
        {
            Assert.Less(pane.transform.position.x, -14.9f, pane.name);
        }
    }
}
