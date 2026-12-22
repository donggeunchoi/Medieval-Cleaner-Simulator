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

    [TestCase("Bakery", "빵집")]
    [TestCase("BakeryInterior", "빵집")]
    [TestCase("BellTower", "종탑")]
    [TestCase("BellTowerInterior", "종탑")]
    [TestCase("Cleaning", "청소 시험")]
    [TestCase("CottageInterior", "오두막")]
    [TestCase("Economy", "작업 장부")]
    [TestCase("Farmhouse", "농가")]
    [TestCase("PlayerHome", "플레이어 숙소")]
    [TestCase("Player", "플레이어")]
    [TestCase("Shop", "상점 열기")]
    [TestCase("SouthStable", "남문 마구간")]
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
        var progress = hud.GetComponentInChildren<SurfaceProgressView>();
        Assert.AreEqual(_name != "Shop" && _name != "Economy", progress != null);
        if (progress != null)
        {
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
        clean.Invoke(surfaces[0], new object[] { mop, 0.5f });
        Assert.AreEqual("16%", label.text);
        foreach (FloorDirt surface in surfaces.Skip(1))
        {
            clean.Invoke(surface, new object[] { mop, 1f });
        }
        Assert.AreEqual("100%", label.text);
        Assert.AreEqual("오염 제거 완료", hud.transform.parent.Find("Remaining/Count").GetComponent<Text>().text);
        yield return new ExitPlayMode();
    }
}
