using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 의뢰 18번 항구 생선 가판대의 오염을 맞는 도구로 닦고, 부두와 다리에서 걸어서 모두 닿는지, 마을로는 들어갈 수 없는지 확인한다.
public sealed class HerringQuayTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HerringQuay_Test.unity";
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const int DirtCount = 29;
    private const int StallCount = 4;
    private const float AimDistance = 0.9f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.2f;
    private const float StepHeight = 0.3f;
    private const float JumpHeight = 1.2f;
    private const float FloorEdge = 4.4f;
    private const float VillageEdge = 20.5f;

    [Test]
    public void SceneHasEveryZoneAndMesh_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        FloorDirt[] dirts = QuestCleanupDriver.Dirt("");
        Assert.AreEqual(DirtCount, dirts.Length);
        Assert.AreEqual(DirtCount, Object.FindObjectsByType<DirtSurface>().Length);
        // 브랜치를 합칠 때 종류 번호가 밀려 다른 오염으로 바뀌지 않았는지 확인한다
        foreach (FloorDirt dirt in dirts)
        {
            Assert.AreEqual(ExpectedTool(dirt), RequiredTool(dirt), dirt.name);
        }
        Transform zones = GameObject.Find("Cleaning zones").transform;
        Assert.AreEqual(5, zones.childCount);
        foreach (Transform zone in zones)
        {
            Assert.GreaterOrEqual(zone.GetComponentsInChildren<FloorDirt>().Length, 4, zone.name);
        }
        Assert.AreEqual(StallCount, Object.FindObjectsByType<Transform>().Count(_part => _part.name == "Counter"));
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
        }
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    private static string RequiredTool(FloorDirt _dirt)
    {
        return typeof(FloorDirt).GetProperty("RequiredTool", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_dirt).ToString();
    }

    private static string ExpectedTool(FloorDirt _dirt)
    {
        if (_dirt.name.StartsWith("SaltCrust"))
        {
            return "Cloth";
        }
        bool wet = _dirt.name.StartsWith("FloorWater") || _dirt.name.StartsWith("StepMud") || _dirt.name.StartsWith("MuddyWater");
        return wet ? "Mop" : "Brush";
    }

    // 긴 장소 이름이 HUD에서 잘리지 않는다
    [Test]
    public void PlaceNameFitsItsFrame()
    {
        EditorSceneManager.OpenScene(TestScene);
        Text place = Object.FindObjectsByType<Text>().Single(_text => _text.text == "항구 생선 가판대");
        Canvas.ForceUpdateCanvases();
        place.cachedTextGenerator.Populate(place.text, place.GetGenerationSettings(place.rectTransform.rect.size));
        Assert.AreEqual(place.text.Length, place.cachedTextGenerator.characterCountVisible);
        Assert.AreEqual(1, place.cachedTextGenerator.lineCount);
    }

    // 울타리 안에서 걸어서 갈 수 있는 자리에서만 조준해 본다
    [Test]
    public void EveryDirt_CanBeAimedAtOnFoot()
    {
        EditorSceneManager.OpenScene(TestScene);
        List<Vector3> spots = WalkableSpots();
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt(""))
        {
            Vector3 point = dirt.GetComponent<BoxCollider>().bounds.center;
            Assert.IsTrue(spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, dirt)), dirt.name + " " + point);
        }
    }

    // 도면 메시는 아래쪽이 +y라 좌표를 그대로 넣으면 다리가 남쪽에 그려진다
    [Test]
    public void MapDrawsTheBridgeToTheNorthEast()
    {
        var plan = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Features/UI/ForgeTests/Meshes/HerringQuay_Test-Plan.asset");
        EditorSceneManager.OpenScene(TestScene);
        var hud = new SerializedObject(Object.FindAnyObjectByType<FieldHudView>());
        Vector2 center = hud.FindProperty("origin").vector2Value;
        float scale = hud.FindProperty("pixelsPerUnit").floatValue;
        Vector2 village = (new Vector2(9.5f, 18f) - center) * scale;
        Vector2 entry = (new Vector2(0f, -11f) - center) * scale;
        Assert.Greater(LayersAt(plan, village), LayersAt(plan, new Vector2(-village.x, village.y)), "다리가 북동쪽에 있어야 한다");
        Assert.Greater(LayersAt(plan, entry), LayersAt(plan, new Vector2(entry.x, -entry.y)), "부두가 남쪽에 있어야 한다");
    }

    private static int LayersAt(Mesh _plan, Vector2 _point)
    {
        Vector3[] corners = _plan.vertices;
        return Enumerable.Range(0, corners.Length / 4).Count(_i => _point.x > corners[_i * 4].x && _point.x < corners[_i * 4 + 2].x && -_point.y > corners[_i * 4].y && -_point.y < corners[_i * 4 + 2].y);
    }

    // 다리는 마을까지 이어져 보이지만 걸어서는 문 앞 투명한 벽까지만 간다
    [Test]
    public void BridgeReachesTheVillage_ButTheBarrierStopsThePlayer()
    {
        EditorSceneManager.OpenScene(TestScene);
        Collider barrier = GameObject.Find("Village barrier").GetComponent<Collider>();
        Assert.IsFalse(barrier.isTrigger);
        Assert.IsNull(barrier.GetComponent<Renderer>());
        Bounds bridge = GameObject.Find("Bridge").GetComponentsInChildren<MeshRenderer>().Select(_part => _part.bounds).Aggregate((_all, _part) =>
        {
            _all.Encapsulate(_part);
            return _all;
        });
        Assert.LessOrEqual(bridge.min.z, FloorEdge);
        Assert.GreaterOrEqual(bridge.max.z, VillageEdge - 0.05f);
        Assert.Less(barrier.bounds.max.z, VillageEdge);
        float farthest = WalkableSpots().Max(_spot => _spot.z);
        Assert.Greater(farthest, barrier.bounds.min.z - 1f, "다리 위를 걸을 수 있어야 한다");
        Assert.Less(farthest, barrier.bounds.min.z);
        // 가장 높은 디딤돌에서 뛰어도 벽 위로 넘지 못한다
        float highest = Object.FindObjectsByType<BoxCollider>().Where(_box => !_box.isTrigger && _box.bounds.max.y < 2f).Max(_box => _box.bounds.max.y);
        foreach (Collider wall in GameObject.Find("Invisible walls").GetComponentsInChildren<Collider>())
        {
            Assert.IsNull(wall.GetComponent<Renderer>(), wall.name);
            Assert.Greater(wall.bounds.max.y, highest + JumpHeight + 1f, wall.name);
        }
    }

    // 실제 플레이어 몸통을 부두에서 마을 쪽으로 계속 밀어 본다
    [UnityTest]
    public IEnumerator PlayerWalksOverTheBridge_AndStopsAtTheBarrier()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        body.enabled = false;
        body.transform.position = new Vector3(9.5f, 0.05f, 2f);
        Physics.SyncTransforms();
        body.enabled = true;
        float top = 0f;
        for (int i = 0; i < 600; i++)
        {
            body.Move(new Vector3(0f, -0.05f, 0.05f));
            top = Mathf.Max(top, body.transform.position.y);
        }
        float barrier = GameObject.Find("Village barrier").GetComponent<Collider>().bounds.min.z;
        Assert.Greater(body.transform.position.z, barrier - 1f);
        Assert.Less(body.transform.position.z, barrier);
        Assert.Greater(top, 0.9f, "휘어진 상판을 밟고 올라간다");
        Assert.Greater(body.transform.position.y, 0.8f);
        yield return new ExitPlayMode();
    }

    private static List<Vector3> WalkableSpots()
    {
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        Vector3 start = Object.FindAnyObjectByType<QuestField>().Entry.position;
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        var queue = new Queue<(Vector2Int cell, float height)>();
        queue.Enqueue((Vector2Int.zero, start.y));
        while (queue.Count > 0)
        {
            (Vector2Int cell, float height) = queue.Dequeue();
            Vector3 above = new Vector3(start.x + cell.x * GridStep, height + StepHeight, start.z + cell.y * GridStep);
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit floor, StepHeight * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Vector3 spot = floor.point;
            Vector3 low = spot + Vector3.up * (BodyRadius + 0.1f);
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
                    queue.Enqueue((cell + side, spot.y));
                }
            }
            Assert.Less(spots.Count, 20000, "울타리 밖으로 나갈 수 있다");
        }
        Assert.IsNotEmpty(spots, "시작 자리가 막혀 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, FloorDirt _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    [UnityTest]
    public IEnumerator EveryDirt_NeedsItsOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        // 이름이 같은 오염은 한 번에 닦으므로 높이가 다른 다리 위 오염은 하나씩 이름을 바꿔 닦는다
        FloorDirt[] dirts = QuestCleanupDriver.Dirt("");
        for (int i = 0; i < dirts.Length; i++)
        {
            string tool = ExpectedTool(dirts[i]);
            float height = dirts[i].transform.position.z > FloorEdge ? dirts[i].transform.position.y : 0f;
            dirts[i].name = $"Target {i:00} {dirts[i].name}";
            yield return QuestCleanupDriver.CleanAll(dirts[i].name, tool, AimDistance, height);
        }
        Assert.IsEmpty(QuestCleanupDriver.Dirt(""));
        yield return new ExitPlayMode();
    }

    // 야외 현장이라 마을과 겹치거나 서로 보이면 안 된다
    [Test]
    public void FieldIsOutOfSightOfTheVillage()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        QuestField quay = roots.SelectMany(_root => _root.GetComponentsInChildren<QuestField>(true)).Single(_field => _field.LetterId == "18");
        FirstPersonPlayer player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
        float sight = player.GetComponentInChildren<Camera>(true).farClipPlane;
        Assert.Greater(Vector3.Distance(quay.transform.position, player.transform.position), sight);
        Assert.IsNotNull(new SerializedObject(quay.GetComponent<FieldAtmosphere>()).FindProperty("villageSun").objectReferenceValue);
    }
}
