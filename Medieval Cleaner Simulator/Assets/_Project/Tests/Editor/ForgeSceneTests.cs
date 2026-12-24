using System.Collections;
using System.Reflection;
using UnityEngine.TestTools;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public sealed class ForgeSceneTests
{
    private const string Folder = "Assets/_Project/Scenes/TestScenes/";

    [TestCase("Assets/_Project/Scenes/Main.unity")]
    [TestCase("Assets/_Project/Scenes/TestScenes/WorkCycle_Test.unity")]
    [TestCase("Assets/_Project/Scenes/TestScenes/Village_Test.unity")]
    [TestCase("Assets/_Project/Scenes/TestScenes/ToolShopInterior_Test.unity")]
    public void VillageInteractionHasConnectedPollutionGroups(string _path)
    {
        EditorSceneManager.OpenScene(_path);
        var view = new SerializedObject(Object.FindAnyObjectByType<VillageInteractionView>(FindObjectsInactive.Include));
        foreach (string key in new[] { "pollution", "remaining" })
        {
            Assert.IsNotNull(view.FindProperty(key).objectReferenceValue, _path + " / " + key);
        }
    }

    [Test]
    public void MainShopUsesTheSameEyesForTalkAndPurchases()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Main.unity");
        var shop = GameObject.Find("Tool shop");
        var npc = shop.GetComponentInChildren<NpcTalk>(true);
        Assert.IsNotNull(npc.GetComponent<Collider>());
        var village = new SerializedObject(Object.FindAnyObjectByType<VillageInteractionView>(FindObjectsInactive.Include));
        var talk = new SerializedObject(village.FindProperty("npcTalk").objectReferenceValue);
        Assert.AreSame(village.FindProperty("eyes").objectReferenceValue, talk.FindProperty("eyes").objectReferenceValue);
        foreach (var key in new[] { "hands", "wheel", "movement", "prompt", "subtitle" })
        {
            Assert.IsNotNull(talk.FindProperty(key).objectReferenceValue, key);
        }
    }

    [TestCase("Ballroom")]
    [TestCase("BorderBridge")]
    [TestCase("Cloister")]
    [TestCase("ClothMarket")]
    [TestCase("Crypt")]
    [TestCase("DyeYard")]
    [TestCase("Glassworks")]
    [TestCase("HerbWorkshop")]
    [TestCase("MapRoom")]
    [TestCase("MoonWell")]
    [TestCase("PotteryYard")]
    [TestCase("RoyalMews")]
    [TestCase("StarPlate")]
    [TestCase("ThroneRoom")]
    [TestCase("WoodenWhale")]
    public void FourStarHudTracksEveryTarget(string _name)
    {
        EditorSceneManager.OpenScene(Folder + _name + "_Test.unity");
        var progress = Object.FindObjectsByType<SurfaceProgressView>().Single();
        var view = new SerializedObject(progress);
        Assert.AreEqual("청결도", progress.transform.Find("Category").GetComponent<Text>().text);
        foreach (var key in new[] { "percentage", "remaining", "fill" })
        {
            Assert.IsNotNull(view.FindProperty(key).objectReferenceValue, key);
        }
        var preview = new SerializedObject(Object.FindObjectsByType<FieldPreview>().Single());
        foreach (var key in new[] { "letters", "loading", "movement", "hands", "place", "area" })
        {
            Assert.IsNotNull(preview.FindProperty(key).objectReferenceValue, key);
        }
        var loading = new SerializedObject(preview.FindProperty("loading").objectReferenceValue);
        var locations = loading.FindProperty("locations");
        var letterId = preview.FindProperty("letterId").stringValue;
        var entry = Enumerable.Range(0, locations.arraySize).Select(_i => locations.GetArrayElementAtIndex(_i))
            .Single(_entry => _entry.FindPropertyRelative("letterId").stringValue == letterId);
        Assert.AreEqual(_name + "A", entry.FindPropertyRelative("first").objectReferenceValue.name);
        Assert.AreEqual(_name + "B", entry.FindPropertyRelative("second").objectReferenceValue.name);
        var field = Object.FindObjectsByType<FieldHudView>().Single();
        Assert.AreEqual(_name + "Plan", field.transform.Find("MapFrame/Floor plan").GetComponent<RawImage>().texture.name);
        Assert.IsNotNull(Object.FindAnyObjectByType<UserManager>());
        Assert.IsNotNull(Object.FindAnyObjectByType<UIManager>());
        CheckTargets(view, "surfaces", Object.FindObjectsByType<DirtSurface>());
        CheckTargets(view, "litter", QuestCleanupDriver.Litter());
        CheckTargets(view, "pullTargets", Object.FindObjectsByType<PullAway>());
    }

    private static void CheckTargets(SerializedObject _view, string _key, Object[] _expected)
    {
        var items = _view.FindProperty(_key);
        CollectionAssert.AreEquivalent(_expected, Enumerable.Range(0, items.arraySize).Select(_i => items.GetArrayElementAtIndex(_i).objectReferenceValue), _key);
    }

    [TestCase("Bakery", "빵집")]
    [TestCase("BakeryInterior", "빵집")]
    [TestCase("BellTower", "종탑")]
    [TestCase("BellTowerInterior", "종탑")]
    [TestCase("Cleaning", "청소 시험")]
    [TestCase("CottageInterior", "오두막")]
    [TestCase("Economy", "작업 장부")]
    [TestCase("Farmhouse", "농가")]
    [TestCase("GateScriptorium", "성문 필경소")]
    [TestCase("GateScriptoriumInterior", "성문 필경소")]
    [TestCase("PlayerHome", "플레이어 숙소")]
    [TestCase("Player", "플레이어")]
    [TestCase("Shop", "상점 열기")]
    [TestCase("WaterMill", "물레방앗간")]
    [TestCase("WaterMillInterior", "물레방앗간")]
    [TestCase("Carpentry", "마을 목공소")]
    [TestCase("CarpentryInterior", "마을 목공소")]
    [TestCase("EmbroideryWorkshop", "골목 끝 자수방")]
    [TestCase("EmbroideryWorkshopInterior", "골목 끝 자수방")]
    [TestCase("HerringQuay", "항구 생선 가판대")]
    [TestCase("KnightYard", "기사 훈련장")]
    [TestCase("RoyalPlaza", "왕궁 대광장")]
    [TestCase("Watchtower", "성벽 망루")]
    [TestCase("WatchtowerInterior", "성벽 망루")]
    [TestCase("FerrymanCottage", "나루터 뱃사공 오두막")]
    [TestCase("FerrymanCottageInterior", "나루터 뱃사공 오두막")]
    [TestCase("SouthStable", "남문 마구간")]
    [TestCase("ToolShop", "마을 도구 상점")]
    [TestCase("ToolShopInterior", "마을 도구 상점")]
    [TestCase("CathedralCrypt", "지하 납골당")]
    [TestCase("Village", "버들나루")]
    public void SceneHasForgeLayout(string _name, string _label)
    {
        string path = Folder + _name + "_Test.unity";
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.enabled && _scene.path == path));
        var roots = EditorSceneManager.OpenScene(path).GetRootGameObjects();
        var hud = roots.Single(_go => _go.name == (_name == "Shop" ? "TestControls" : "Forge HUD"));
        Assert.IsTrue(hud.GetComponent<Canvas>().isActiveAndEnabled);
        var scaler = hud.GetComponent<CanvasScaler>();
        Assert.AreEqual(new Vector2(1920, 1080), scaler.referenceResolution);
        Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, scaler.screenMatchMode);
        var labels = hud.GetComponentsInChildren<Text>();
        Assert.IsTrue(labels.Any(_text => _text.text == _label));
        Assert.IsTrue(labels.All(_text => _text.font != null));
        var art = hud.GetComponentsInChildren<ForgeVector>();
        Assert.IsNotEmpty(art);
        foreach (ForgeVector graphic in art)
        {
            var mesh = new SerializedObject(graphic).FindProperty("geometry").objectReferenceValue as Mesh;
            Assert.IsNotNull(mesh, graphic.name);
            Assert.Greater(mesh.vertexCount, 0);
            Assert.IsTrue(AssetDatabase.IsMainAsset(mesh));
            Assert.IsFalse(graphic.raycastTarget);
        }

        var surfaces = roots.SelectMany(_root => _root.GetComponentsInChildren<DirtSurface>()).ToArray();
        bool exterior = _name == "GateScriptorium" || _name == "WaterMill" || _name == "Carpentry" || _name == "Watchtower" || _name == "EmbroideryWorkshop" || _name == "FerrymanCottage" || _name == "ToolShop";
        if (exterior)
        {
            Assert.IsFalse(hud.transform.Find("Cleaning progress").gameObject.activeSelf);
            Assert.IsFalse(hud.transform.Find("Remaining").gameObject.activeSelf);
        }
        var progress = hud.GetComponentInChildren<SurfaceProgressView>(exterior);
        Assert.AreEqual(_name != "Shop" && _name != "Economy", progress != null);
        if (progress != null)
        {
            Assert.AreEqual("청결도", progress.transform.Find("Category").GetComponent<Text>().text);
            var bindings = new SerializedObject(progress).FindProperty("surfaces");
            var bound = Enumerable.Range(0, bindings.arraySize).Select(_index => bindings.GetArrayElementAtIndex(_index).objectReferenceValue);
            CollectionAssert.AreEquivalent(surfaces, bound);
        }

        if (_name != "Shop" && _name != "Economy")
        {
            var field = new SerializedObject(hud.GetComponent<FieldHudView>());
            Assert.IsNotNull(field.FindProperty("user").objectReferenceValue);
            Assert.IsNotNull(hud.transform.Find("Purse/Gold").GetComponent<Text>());
            Assert.IsNotNull(hud.transform.Find("Purse/Silver").GetComponent<Text>());
            Assert.IsNotNull(hud.transform.Find("MapFrame/North"));
            Assert.AreEqual(field.FindProperty("targets").arraySize, field.FindProperty("pins").arraySize);
            Assert.AreEqual(surfaces.Length, field.FindProperty("surfaces").arraySize);
            if (roots.Any(_root => _root.GetComponentInChildren<FirstPersonPlayer>()))
            {
                Assert.IsNotNull(hud.transform.Find("MapFrame/Pin-Player"));
            }
        }

        bool hasTools = roots.Any(_root => _root.GetComponentInChildren<ToolWheel>());
        Assert.AreEqual(hasTools, hud.transform.Find("Tool hint") != null);
    }

    [TestCase("GateScriptorium", "16")]
    [TestCase("WaterMill", "19")]
    [TestCase("Carpentry", "21")]
    [TestCase("Watchtower", "22")]
    [TestCase("EmbroideryWorkshop", "64")]
    [TestCase("FerrymanCottage", "32")]
    [TestCase("RiverCooperage", "65")]
    [TestCase("BlacksmithForge", "04")]
    public void PreviewUsesAssignedLetterAndCamera(string _name, string _id)
    {
        foreach (bool interior in new[] { false, true })
        {
            var scene = EditorSceneManager.OpenScene(Folder + _name + (interior ? "Interior_Test.unity" : "_Test.unity"));
            var hud = scene.GetRootGameObjects().Single(_root => _root.name == "Forge HUD");
            var preview = new SerializedObject(hud.GetComponent<FieldPreview>());
            Assert.AreEqual(_id, preview.FindProperty("letterId").stringValue);
            Assert.IsNotNull(preview.FindProperty("letters").objectReferenceValue);
            Assert.AreSame(hud.GetComponentInChildren<QuestLoadingView>(true), preview.FindProperty("loading").objectReferenceValue);
            Assert.IsNotNull(preview.FindProperty("loading").objectReferenceValue);
            Assert.AreEqual(!interior, preview.FindProperty("exteriorCamera").objectReferenceValue != null);
            Assert.AreEqual(interior, preview.FindProperty("hands").objectReferenceValue != null);
            Assert.AreEqual(interior, preview.FindProperty("movement").objectReferenceValue != null);
            Assert.IsNotNull(hud.GetComponentInChildren<UIManager>());
            if (interior)
            {
                var field = new SerializedObject(hud.GetComponent<FieldHudView>());
                Assert.IsNotNull(field.FindProperty("debris").objectReferenceValue);
                Assert.AreSame(hud.GetComponentInChildren<SurfaceProgressView>(), field.FindProperty("preview").objectReferenceValue);
                Assert.IsTrue(hud.transform.Find("Remaining").gameObject.activeSelf);
            }
        }
    }

    [UnityTest]
    public IEnumerator VillageTracksContractWithoutDirtSurfaces()
    {
        EditorSceneManager.OpenScene(Folder + "Village_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        var store = StoreManager.Instance;
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        var percent = view.transform.Find("Cleaning progress/Percentage").GetComponent<Text>();
        var display = new SerializedObject(view);
        Assert.AreEqual(16, display.FindProperty("products").arraySize);
        Assert.AreEqual(16, display.FindProperty("itemIds").arraySize);
        Assert.AreEqual("0%", percent.text);
        var accepted = store.Accept("ST-01", new[] { "BR-01" });
        Assert.IsTrue(accepted.Ok);
        Assert.AreEqual("0%", percent.text);
        Assert.IsTrue(store.ReportProgress(accepted.RunId, "soil", 10));
        Assert.AreEqual("50%", percent.text);
        Assert.IsTrue(store.ReportProgress(accepted.RunId, "straw", 1));
        Assert.AreEqual("100%", percent.text);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FieldTracksWalletAndPosition()
    {
        EditorSceneManager.OpenScene(Folder + "Player_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        var view = Object.FindAnyObjectByType<FieldHudView>();
        var user = UserManager.Instance;
        typeof(UserManager).GetProperty("Gold").SetValue(user, 125);
        typeof(UserManager).GetProperty("Silver").SetValue(user, 37);
        typeof(UserManager).GetMethod("NotifyChanged", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(user, null);
        Assert.AreEqual("125 금화", view.transform.Find("Purse/Gold").GetComponent<Text>().text);
        Assert.AreEqual("37 은화", view.transform.Find("Purse/Silver").GetComponent<Text>().text);
        var pin = (RectTransform)view.transform.Find("MapFrame/Pin-Player");
        var start = pin.anchoredPosition;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.position += Vector3.right;
        player.GetComponent<CharacterController>().enabled = true;
        yield return null;
        yield return null;
        Assert.Greater(pin.anchoredPosition.x, start.x);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StableMeterTracksPartialAndCompleteCleaning()
    {
        EditorSceneManager.OpenScene(Folder + "SouthStable_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        var hud = Object.FindAnyObjectByType<SurfaceProgressView>();
        var label = hud.transform.Find("Percentage").GetComponent<Text>();
        var surfaces = Object.FindObjectsByType<FloorDirt>();
        Assert.AreEqual(6, surfaces.Length);
        var clean = typeof(FloorDirt).GetMethod("Clean", BindingFlags.Instance | BindingFlags.NonPublic);
        object mop = System.Enum.Parse(clean.GetParameters()[0].ParameterType, "Mop");
        clean.Invoke(surfaces[0], new object[] { mop, 0.5f });
        Assert.AreEqual("8%", label.text);
        var fill = (RectTransform)new SerializedObject(hud).FindProperty("fill").objectReferenceValue;
        Assert.AreEqual(0.08f, fill.anchorMax.x, 0.001f);
        clean.Invoke(surfaces[0], new object[] { mop, 0.5f });
        Assert.AreEqual("16%", label.text);
        foreach (FloorDirt surface in surfaces.Skip(1))
        {
            clean.Invoke(surface, new object[] { mop, 1f });
        }
        Assert.AreEqual("100%", label.text);
        Assert.AreEqual(1f, fill.anchorMax.x);
        Assert.AreEqual("오염 제거 완료", hud.transform.parent.Find("Remaining/Count").GetComponent<Text>().text);
        yield return new ExitPlayMode();
    }

    [Test]
    public void PlayerPreservesDirtAndWallClearanceAlongsideHud()
    {
        var scene = EditorSceneManager.OpenScene(Folder + "Player_Test.unity");
        var roots = scene.GetRootGameObjects();
        var floors = roots.SelectMany(_root => _root.GetComponentsInChildren<FloorDirt>(true)).ToArray();
        var windows = roots.SelectMany(_root => _root.GetComponentsInChildren<WindowDirt>(true)).ToArray();
        Assert.AreEqual(75, floors.Length);
        Assert.AreEqual(3, windows.Length);
        var expected = new[] { new { Name = "Cobweb", Count = 3 }, new { Name = "ReedFluff", Count = 2 }, new { Name = "WoodShavings", Count = 2 }, new { Name = "FloorWater", Count = 2 }, new { Name = "PaintChips", Count = 2 }, new { Name = "RustWater", Count = 2 }, new { Name = "BrassTarnish", Count = 2 } };
        foreach (var item in expected)
        {
            Assert.AreEqual(item.Count, floors.Count(_floor =>
            {
                var residue = new SerializedObject(_floor).FindProperty("residue");
                return residue.enumNames[residue.enumValueIndex] == item.Name;
            }), item.Name);
        }
        var clearance = roots.SelectMany(_root => _root.GetComponentsInChildren<HeldItemClearance>(true)).Single();
        Assert.IsNotNull(clearance.GetComponent<Camera>());
        Assert.IsNotNull(new SerializedObject(clearance).FindProperty("arms").objectReferenceValue);
        foreach (var child in roots.SelectMany(_root => _root.GetComponentsInChildren<Transform>(true)))
        {
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
        }
    }

    [UnityTest]
    public IEnumerator PlayerHudIncludesNewDirtAndReachesComplete()
    {
        EditorSceneManager.OpenScene(Folder + "Player_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        var progress = Object.FindAnyObjectByType<SurfaceProgressView>();
        var percentage = progress.transform.Find("Percentage").GetComponent<Text>();
        var remaining = progress.transform.parent.Find("Remaining/Count").GetComponent<Text>();
        var floors = Object.FindObjectsByType<FloorDirt>();
        var windows = Object.FindObjectsByType<WindowDirt>();
        Assert.AreEqual(75, floors.Length);
        Assert.AreEqual(3, windows.Length);
        Assert.AreEqual("0%", percentage.text);
        StringAssert.Contains("78 / 78", remaining.text);
        var clean = typeof(FloorDirt).GetMethod("Clean", BindingFlags.Instance | BindingFlags.NonPublic);
        var required = typeof(FloorDirt).GetProperty("RequiredTool", BindingFlags.Instance | BindingFlags.NonPublic);
        var progressValue = typeof(FloorDirt).GetProperty("Progress", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(clean, "FloorDirt.Clean reflection");
        Assert.IsNotNull(required, "FloorDirt.RequiredTool reflection");
        Assert.IsNotNull(progressValue, "FloorDirt.Progress reflection");
        Assert.IsTrue(floors.All(_floor => _floor != null), "All floor components are alive");
        var cobweb = floors.First(_floor => _floor.name.StartsWith("Cobweb"));
        Assert.IsNotNull(cobweb, "Cobweb object");
        var wrongTool = System.Enum.Parse(clean.GetParameters()[0].ParameterType, "Mop");
        clean.Invoke(cobweb, new object[] { wrongTool, 1f });
        Assert.AreEqual(0f, progressValue.GetValue(cobweb));
        clean.Invoke(cobweb, new object[] { required.GetValue(cobweb), 1f });
        Assert.AreEqual("1%", percentage.text);
        StringAssert.Contains("77 / 78", remaining.text);
        // EnterPlayMode의 도메인 재로드를 넘는 로컬 변수를 람다로 캡처하지 않는다.
        foreach (var floor in floors)
        {
            if (floor == cobweb)
            {
                continue;
            }
            clean.Invoke(floor, new object[] { required.GetValue(floor), 1f });
            Assert.IsFalse(floor.gameObject.activeSelf, floor.name);
        }
        Assert.AreEqual("96%", percentage.text);
        var wipe = typeof(DirtSurface).GetMethod("Wipe", BindingFlags.Instance | BindingFlags.NonPublic);
        foreach (var window in windows)
        {
            wipe.Invoke(window, new object[] { Vector2.zero, Vector2.zero, 100f });
        }
        Assert.AreEqual("100%", percentage.text);
        Assert.AreEqual("오염 제거 완료", remaining.text);
        yield return new ExitPlayMode();
    }
}
