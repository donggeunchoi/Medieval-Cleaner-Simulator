using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 32번 나루터 뱃사공 오두막의 두 층을 걸어서 오르내리고, 모든 오염에 손이 닿아 맞는 도구로 닦이는지 확인한다.
public sealed class FerrymanCottageTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";
    private const string TestScene = Folder + "FerrymanCottageInterior_Test.unity";
    private const string OutsideScene = Folder + "FerrymanCottage_Test.unity";
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string FieldPrefab = "Assets/_Project/Prefabs/Quest/FerrymanCottageField.prefab";
    private const int DirtCount = 80;
    private const int PaneCount = 15;
    private const float FloorHeight = 4.4f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.2f;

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

    // 청소 시간이 짧아지지 않도록 두 층 모두에 충분한 일감이 있어야 한다
    [Test]
    public void EveryFloorHasWork()
    {
        EditorSceneManager.OpenScene(TestScene);
        DirtSurface[] dirt = Object.FindObjectsByType<DirtSurface>();
        Assert.AreEqual(DirtCount, dirt.Length);
        Assert.AreEqual(PaneCount, dirt.OfType<WindowDirt>().Count());
        for (int floor = 0; floor < 2; floor++)
        {
            float low = floor * FloorHeight - 0.1f;
            int count = dirt.Count(_item => _item.transform.position.y >= low && _item.transform.position.y < low + FloorHeight);
            Assert.GreaterOrEqual(count, 25, (floor + 1) + "층");
        }
    }

    // 걸어서 갈 수 있는 자리에서만 조준해 본다. 시작은 1층 문 앞 한 곳뿐이라 계단이나 방문이 막혀도 실패한다
    [Test]
    public void EveryDirt_CanBeReachedOnFootFromTheDoor()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        Assert.IsTrue(spots.Any(_spot => Mathf.Abs(_spot.y - FloorHeight) < 0.05f), "2층에 오르지 못한다");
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
            // 시작점을 기준으로 세어야 칸 경계에 걸친 좌표가 옆 칸과 같은 칸으로 반올림되지 않는다
            var cell = new Vector3Int(Mathf.RoundToInt((spot.x - _start.x) / GridStep), Mathf.RoundToInt(spot.y / 0.1f), Mathf.RoundToInt((spot.z - _start.z) / GridStep));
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
            Assert.Less(spots.Count, 40000, "오두막 밖으로 나갈 수 있다");
        }
        Assert.IsTrue(spots.All(_spot => Mathf.Abs(_spot.x) < 14f && Mathf.Abs(_spot.z) < 10f), "벽을 지나갈 수 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, DirtSurface _dirt)
    {
        return (_point - _eye).sqrMagnitude < Reach * Reach && Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    // 실제 이동 컨트롤러로 계단을 오르고 다시 내려온다. 지도도 층에 맞춰 바뀐다
    [UnityTest]
    public IEnumerator Player_ClimbsUpstairsAndBack_AndTheMapFollows()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        // 찬장 옆 쓰레기까지 걸어간 뒤 다시 나와 두 훈제 걸이 사이를 통과한다.
        Walk(body, new Vector3(-9.6f, 0f, 3.32f), new Vector3(-13.2f, 0f, 3.62f));
        Walk(body, body.transform.position, new Vector3(-9.6f, 0f, 3.32f));
        Walk(body, new Vector3(-9.6f, 0f, 5.5f), new Vector3(-13.2f, 0f, 5.5f));
        Transform map = Object.FindAnyObjectByType<FieldHudView>().transform.Find("MapFrame");
        yield return CheckFloor(map, 1);
        Walk(body, new Vector3(-13.05f, 0f, -9.3f), new Vector3(-13.05f, 0f, -1.4f));
        Assert.AreEqual(FloorHeight, body.transform.position.y, 0.12f);
        yield return CheckFloor(map, 2);
        Walk(body, body.transform.position, new Vector3(-13.05f, 0f, -9.3f));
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
        for (int i = 1; i <= 2; i++)
        {
            Assert.AreEqual(i == _floor, _map.Find("FerrymanCottageInterior_Test-Plan" + i).gameObject.activeSelf, _floor + "층에서 " + i + "층 도면");
        }
    }

    // 표시된 도구가 아니면 닦이지 않는다. 종류마다 하나씩 실제 조준과 손동작으로 확인한다
    [UnityTest]
    public IEnumerator EachKindOfDirt_NeedsItsOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 카메라만 옮기는 동안 꺼진 컨트롤러에 이동 입력을 보내지 않는다.
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll("Kitchen mud past the rug", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Kitchen ash by the rocking chair", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Kitchen wax by the desk", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Store scales by the middle barrels", "Brush", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Store meltwater by the window", "Mop", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Boat shavings south A", "Broom", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Boat tar by the oars", "Cloth", 0.9f);
        yield return QuestCleanupDriver.CleanAll("Landing dust in the middle", "Broom", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("Lantern soot by the west window", "Cloth", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("Lantern reed fluff east lanterns", "Broom", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("Loft damp moss", "Brush", 0.9f, FloorHeight);
        yield return QuestCleanupDriver.CleanAll("Bedroom spilled milk", "Mop", 0.9f, FloorHeight);
        yield return new ExitPlayMode();
    }

    [Test]
    public void FirstWipeSeparatesOnlyTheTouchedPixels()
    {
        EditorSceneManager.OpenScene(TestScene);
        var pixels = typeof(DirtSurface).GetField("pixels", BindingFlags.Instance | BindingFlags.NonPublic);
        var pair = Object.FindObjectsByType<DirtSurface>().GroupBy(_surface => pixels.GetValue(_surface)).First(_group => _group.Count() > 1).Take(2).ToArray();
        var initial = (Color32[])pixels.GetValue(pair[1]);
        var before = (Color32[])initial.Clone();
        var wipe = typeof(DirtSurface).GetMethod("Wipe", BindingFlags.Instance | BindingFlags.NonPublic);
        wipe.Invoke(pair[0], new object[] { Vector2.zero, Vector2.zero, 100f });
        Assert.AreNotSame(initial, pixels.GetValue(pair[0]));
        Assert.AreSame(initial, pixels.GetValue(pair[1]));
        CollectionAssert.AreEqual(before, initial);
    }

    [Test]
    public void DirtSharesLinearNormalsButKeepsIndependentWipeMasks()
    {
        EditorSceneManager.OpenScene(TestScene);
        var block = new MaterialPropertyBlock();
        var maps = new HashSet<Texture>();
        var masks = new HashSet<Texture>();
        foreach (DirtSurface surface in Object.FindObjectsByType<DirtSurface>())
        {
            var renderer = surface.GetComponent<MeshRenderer>();
            Assert.IsTrue(renderer.sharedMaterial.HasProperty("_DirtNormal"), surface.name);
            renderer.GetPropertyBlock(block);
            var normal = (Texture2D)block.GetTexture("_DirtNormal");
            Texture mask = block.GetTexture("_MainTex");
            Assert.IsNotNull(normal, surface.name);
            Assert.IsFalse(normal.isDataSRGB);
            Assert.Greater(normal.mipmapCount, 1);
            Assert.AreEqual(mask.width, normal.width);
            Assert.AreEqual(mask.height, normal.height);
            Assert.IsTrue(masks.Add(mask), surface.name);
            maps.Add(normal);
        }
        Assert.AreEqual(DirtCount, masks.Count);
        Assert.Less(maps.Count, masks.Count);
    }

    // 그을음은 강을 보는 북쪽 창의 안쪽 면에만 있고, 창마다 갈대 솜이 함께 쌓여 있어야 한다
    [Test]
    public void SootyPanes_FaceTheRoom_AndEverySillHasReedFluff()
    {
        EditorSceneManager.OpenScene(TestScene);
        WindowDirt[] panes = Object.FindObjectsByType<WindowDirt>();
        FloorDirt[] fluff = Object.FindObjectsByType<FloorDirt>().Where(_dirt => _dirt.name.Contains("window reed fluff")).ToArray();
        Assert.AreEqual(PaneCount, fluff.Length);
        Assert.AreEqual(PaneCount, panes.Length);
        foreach (WindowDirt pane in panes)
        {
            Assert.Greater(Vector3.Dot(pane.transform.forward, Vector3.forward), 0.99f, pane.name);
            Assert.IsTrue(fluff.Any(_dirt => Vector3.Distance(_dirt.transform.position, pane.transform.position) < 1.4f), pane.name);
        }
    }

    [Test]
    public void WipedRiverGlassIsNeutralAndClearWhileUnwipedSootRemains()
    {
        GameObject field = PrefabUtility.LoadPrefabContents(FieldPrefab);
        try
        {
            WindowDirt[] panes = field.GetComponentsInChildren<WindowDirt>(true);
            Assert.AreEqual(PaneCount, panes.Length);
            var block = new MaterialPropertyBlock();
            var wipe = typeof(DirtSurface).GetMethod("Wipe", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(wipe);
            foreach (WindowDirt pane in panes)
            {
                var renderer = pane.GetComponent<MeshRenderer>();
                renderer.GetPropertyBlock(block);
                var mask = (Texture2D)block.GetTexture("_MainTex");
                wipe.Invoke(pane, new object[] { Vector2.zero, Vector2.zero, 0.15f });
                var cleaned = (Color32)mask.GetPixel(mask.width / 2, mask.height / 2);
                Assert.LessOrEqual(cleaned.a, 3, pane.name);
                Assert.AreEqual(cleaned.r, cleaned.g, pane.name);
                Assert.AreEqual(cleaned.g, cleaned.b, pane.name);
                Assert.IsTrue(mask.GetPixels32().Any(_pixel => _pixel.a > 30), pane.name);
                Assert.IsTrue(renderer.enabled, pane.name);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(field);
        }
    }

    [Test]
    public void ShuttersShareTheWindowPanoramaOnBothFloors()
    {
        GameObject field = AssetDatabase.LoadAssetAtPath<GameObject>(FieldPrefab);
        Transform window = field.transform.Find("River window parallax");
        Material panorama = window.GetComponent<MeshRenderer>().sharedMaterial;
        string[] walls = { "Hall walls", "Store walls", "Boat walls", "Landing walls", "Lantern walls", "Loft walls" };
        MeshRenderer[] renderers = field.GetComponentsInChildren<MeshRenderer>(true);
        foreach (string name in walls)
        {
            MeshRenderer wall = renderers.Single(_renderer => _renderer.name == name);
            Material shutter = wall.sharedMaterials.Single(_material => _material.parent == panorama);
            Vector3 offset = shutter.GetVector("_LocalOffset");
            Assert.That(Vector3.Distance(offset, window.InverseTransformPoint(wall.transform.position)), Is.LessThan(0.002f), name);
            foreach (string layer in new[] { "_Bank", "_Village", "_Hills" })
            {
                Assert.IsNotNull(panorama.GetTexture(layer), layer);
                Assert.AreEqual(panorama.GetTexture(layer), shutter.GetTexture(layer), name);
            }
        }
    }

    // 배와 침대 같은 큰 가구가 서로 파고들거나 문 앞을 막지 않는다
    [Test]
    public void FurnitureDoesNotOverlap()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Transform furniture = Object.FindObjectsByType<Transform>().Single(_part => _part.name == "Furniture");
        BoxCollider[] boxes = furniture.GetComponentsInChildren<BoxCollider>();
        for (int i = 0; i < boxes.Length; i++)
        {
            for (int j = i + 1; j < boxes.Length; j++)
            {
                bool hit = Physics.ComputePenetration(boxes[i], boxes[i].transform.position, boxes[i].transform.rotation, boxes[j], boxes[j].transform.position, boxes[j].transform.rotation, out _, out float depth);
                Assert.IsFalse(hit && depth > 0.02f, boxes[i].name + " / " + boxes[j].name);
            }
        }
    }

    // 창밖으로 강과 건너편 마을이 보이므로 마을과 겹치거나 서로 보이면 안 된다
    [Test]
    public void FieldIsOutOfSightOfOtherPlaces()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        QuestField[] fields = WorkCycleTests.LoadFields(roots.SelectMany(_root => _root.GetComponentsInChildren<WorkCycle>(true)).Single()).ToArray();
        QuestField cottage = fields.Single(_field => _field.LetterId == "32");
        FirstPersonPlayer player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
        float sight = player.GetComponentInChildren<Camera>(true).farClipPlane;
        Assert.Greater(Vector3.Distance(cottage.transform.position, player.transform.position), sight);
        Assert.IsTrue(fields.Where(_field => _field != cottage).All(_field => Vector3.Distance(_field.transform.position, cottage.transform.position) > 400f));
        Assert.IsNotNull(new SerializedObject(cottage.GetComponent<FieldAtmosphere>()).FindProperty("villageSun").objectReferenceValue);
    }
}
