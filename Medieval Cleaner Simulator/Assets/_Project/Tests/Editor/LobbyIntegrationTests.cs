using System.Collections;
using System.Linq;
using System.Reflection;
using Core.Managers;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Lobby의 UI와 경제 매니저가 함께 배치되고 Main 전환 후에도 진행이 유지되는지 검사한다.
public sealed class LobbyIntegrationTests
{
    private const string LobbyScene = "Assets/_Project/Scenes/Lobby.unity";
    private const string PreferenceBackup = "LobbyIntegrationTests.Backup.";

    [SetUp]
    public void SetUp()
    {
        foreach (string key in new[] { "Lobby.Master", "Lobby.Music", "Lobby.Effects", "Lobby.Language" })
        {
            SessionState.SetBool(PreferenceBackup + key + ".Exists", PlayerPrefs.HasKey(key));
            SessionState.SetInt(PreferenceBackup + key, PlayerPrefs.GetInt(key));
        }
    }

    [TearDown]
    public void TearDown()
    {
        UserProgressTests.ReleaseTestDirectory();
        foreach (string key in new[] { "Lobby.Master", "Lobby.Music", "Lobby.Effects", "Lobby.Language" })
        {
            if (SessionState.GetBool(PreferenceBackup + key + ".Exists", false))
            {
                PlayerPrefs.SetInt(key, SessionState.GetInt(PreferenceBackup + key, 0));
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }
        PlayerPrefs.Save();
    }

    private static T Field<T>(LobbyUIManagers _ui, string _name)
    {
        return (T)typeof(LobbyUIManagers).GetField(_name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_ui);
    }

    [Test]
    public void LobbyContainsBothFeaturesAndValidReferences()
    {
        Scene scene = EditorSceneManager.OpenScene(LobbyScene);
        Assert.AreEqual(1, Object.FindObjectsByType<UserManager>(FindObjectsInactive.Include).Length);
        Assert.AreEqual(1, Object.FindObjectsByType<StoreManager>(FindObjectsInactive.Include).Length);
        LobbyUIManagers ui = Object.FindObjectsByType<LobbyUIManagers>(FindObjectsInactive.Include).Single();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject), child.name);
            }
        }
        SerializedProperty property = new SerializedObject(ui).GetIterator();
        while (property.Next(true))
        {
            if (property.propertyType == SerializedPropertyType.ObjectReference && !property.propertyPath.StartsWith("m_"))
            {
                Assert.IsNotNull(property.objectReferenceValue, property.propertyPath);
            }
        }
        Assert.AreEqual(5, Field<Font[]>(ui, "fonts").Length);
        Assert.AreEqual(11, Field<Text[]>(ui, "labels").Length);
        Assert.IsNotNull(Field<Button>(ui, "startButton"));
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.enabled && _scene.path.EndsWith("_Test.unity")));
    }

    [Test]
    public void LobbyPrefabContainsOriginalArtworkAndLocalAssets()
    {
        Scene scene = EditorSceneManager.OpenScene(LobbyScene);
        LobbyUIManagers ui = scene.GetRootGameObjects().Single(_root => _root.name == "Lobby UI").GetComponent<LobbyUIManagers>();
        Assert.IsTrue(ui.isActiveAndEnabled);
        Assert.IsTrue(ui.GetComponent<Canvas>().isActiveAndEnabled);
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay, ui.GetComponent<Canvas>().renderMode);
        Assert.AreEqual("Medieval Cleaner Simulator", ui.transform.Find("Menu/Title").GetComponent<Text>().text);
        Assert.AreEqual(1f, Field<CanvasGroup>(ui, "menu").alpha);
        Assert.IsFalse(Field<GameObject>(ui, "settingsPopup").activeSelf);

        const string root = "Assets/_Project/Features/UI/";
        const string prefab = "Assets/_Project/Prefabs/UI/Lobby/LobbyUI.prefab";
        Assert.AreEqual(prefab, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(ui.gameObject));
        string[] dependencies = AssetDatabase.GetDependencies(prefab);
        const string artwork = root + "Lobby/StableCleaning.png";
        CollectionAssert.Contains(dependencies, artwork);
        var background = ui.transform.Find("Stable background").GetComponent<RawImage>();
        Assert.AreEqual(0, background.transform.GetSiblingIndex());
        Assert.IsFalse(background.raycastTarget);
        Assert.IsNotNull(background.texture);
        Assert.AreEqual(artwork, AssetDatabase.GetAssetPath(background.texture));
        var fitter = background.GetComponent<AspectRatioFitter>();
        Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, fitter.aspectMode);
        Assert.AreEqual((float)background.texture.width / background.texture.height, fitter.aspectRatio, 0.001f);
        Assert.AreEqual(5, dependencies.Count(_path => _path.EndsWith(".ttf")));
        Assert.AreEqual(2, dependencies.Count(_path => _path.EndsWith(".wav")));
        Assert.AreEqual(10, dependencies.Count(_path => _path.EndsWith(".txt")));
        Assert.IsFalse(dependencies.Any(_path => _path.EndsWith(".forgelayers")));

        // The prefab renders native meshes even on a first import. Compare them to the SVG layers.
        string[] layers = { "Screens_lobby", "Parts_Corner", "Parts_CrestTrim", "Parts_Dialog" };
        var originals = layers.SelectMany(_name => AssetDatabase.LoadAllAssetsAtPath(root + "ForgePreview/Vectors/" + _name + ".forgelayers")).OfType<Mesh>().ToDictionary(_mesh => _mesh.name);
        Assert.AreEqual(9, originals.Count);
        ForgeVector[] vectors = ui.GetComponentsInChildren<ForgeVector>(true);
        Assert.AreEqual(35, vectors.Length);
        foreach (ForgeVector graphic in vectors)
        {
            Mesh mesh = new SerializedObject(graphic).FindProperty("geometry").objectReferenceValue as Mesh;
            Assert.IsNotNull(mesh, graphic.name);
            Assert.IsTrue(AssetDatabase.IsMainAsset(mesh), graphic.name);
            Mesh original = originals[graphic.name];
            CollectionAssert.AreEqual(original.vertices, mesh.vertices, graphic.name);
            CollectionAssert.AreEqual(original.triangles, mesh.triangles, graphic.name);
            CollectionAssert.AreEqual(original.colors32, mesh.colors32, graphic.name);
        }
        foreach (Text text in ui.GetComponentsInChildren<Text>(true))
        {
            Assert.IsNotNull(text.font, text.name);
        }
    }

    [UnityTest]
    public IEnumerator EditorResetRestoresProgressAndLobbySettings()
    {
        UserProgressTests.UseTestDirectory();
        EditorSceneManager.OpenScene(LobbyScene);
        yield return new EnterPlayMode();
        yield return null;
        LobbyUIManagers ui = Object.FindAnyObjectByType<LobbyUIManagers>();
        UserManager.Instance.AddEXP(125.5d);
        Field<Slider>(ui, "master").value = 23;
        Field<Slider>(ui, "music").value = 24;
        Field<Slider>(ui, "effects").value = 25;
        Field<Button>(ui, "nextLanguage").onClick.Invoke();
        Assert.IsNull(ui.ResetGameDataForEditor());
        Assert.AreEqual(1, UserManager.Instance.Level);
        Assert.AreEqual(0d, UserManager.Instance.GetEXP());
        Assert.AreEqual(0, UserManager.Instance.Silver);
        Assert.AreEqual(80, PlayerPrefs.GetInt("Lobby.Master"));
        Assert.AreEqual(55, PlayerPrefs.GetInt("Lobby.Music"));
        Assert.AreEqual(75, PlayerPrefs.GetInt("Lobby.Effects"));
        Assert.AreEqual(0, PlayerPrefs.GetInt("Lobby.Language"));
        Assert.IsFalse(Field<GameObject>(ui, "saveDialog").activeSelf);
        yield return new ExitPlayMode();
        yield return new EnterPlayMode();
        yield return null;
        Assert.AreEqual(1, UserManager.Instance.Level);
        Assert.AreEqual(0d, UserManager.Instance.GetEXP());
        Assert.AreEqual(80, PlayerPrefs.GetInt("Lobby.Master"));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FirstGameCreatesSaveAndOverwriteRequiresConfirmation()
    {
        UserProgressTests.UseTestDirectory();
        EditorSceneManager.OpenScene(LobbyScene);
        yield return new EnterPlayMode();
        yield return null;
        LobbyUIManagers ui = Object.FindAnyObjectByType<LobbyUIManagers>();
        Assert.IsTrue(Field<GameObject>(ui, "saveDialog").activeSelf);
        Field<Button>(ui, "createButton").onClick.Invoke();
        Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(UserProgressTests.UseTestDirectory(), "user-progress.xml")));
        yield return WaitForMain();
        UserManager.Instance.AddEXP(12.5d);
        yield return new ExitPlayMode();
        yield return new EnterPlayMode();
        yield return null;
        ui = Object.FindAnyObjectByType<LobbyUIManagers>();
        Assert.IsFalse(Field<GameObject>(ui, "saveDialog").activeSelf);
        Field<Button>(ui, "newGameButton").onClick.Invoke();
        Assert.IsTrue(Field<GameObject>(ui, "saveDialog").activeSelf);
        Assert.AreEqual(12.5d, UserManager.Instance.GetEXP());
        Field<Button>(ui, "createButton").onClick.Invoke();
        yield return WaitForMain();
        Assert.AreEqual(0d, UserManager.Instance.GetEXP());
        yield return new ExitPlayMode();
    }

    private static IEnumerator PressEscape(Keyboard _keyboard)
    {
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator EscapeClosesOnlyTheTopLobbyPanel()
    {
        UserProgressTests.UseTestDirectory();
        EditorSceneManager.OpenScene(LobbyScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var ui = Object.FindAnyObjectByType<LobbyUIManagers>();
        var input = InputSystem.settings;
        var behavior = input.editorInputBehaviorInPlayMode;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Assert.IsTrue(Field<GameObject>(ui, "saveDialog").activeSelf);
            yield return PressEscape(keyboard);
            Assert.IsFalse(Field<GameObject>(ui, "saveDialog").activeSelf);
            for (int i = 0; i < 2; i++)
            {
                Field<Button>(ui, "settingsButton").onClick.Invoke();
                Field<Button>(ui, "creditsButton").onClick.Invoke();
                Assert.IsTrue(Field<GameObject>(ui, "creditsPanel").activeInHierarchy);
                yield return PressEscape(keyboard);
                Assert.IsFalse(Field<GameObject>(ui, "creditsPanel").activeSelf);
                Assert.IsTrue(Field<GameObject>(ui, "settingsPopup").activeSelf);
                yield return PressEscape(keyboard);
                Assert.IsFalse(Field<GameObject>(ui, "settingsPopup").activeSelf);
                Assert.IsTrue(Field<CanvasGroup>(ui, "menu").interactable);
            }
            Assert.AreEqual("Lobby", SceneManager.GetActiveScene().name);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode = behavior;
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LobbySettingsAndStartPreserveEconomy()
    {
        UserProgressTests.UseTestDirectory();
        EditorSceneManager.OpenScene(LobbyScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        LobbyUIManagers ui = Object.FindAnyObjectByType<LobbyUIManagers>();
        StoreManager store = StoreManager.Instance;
        UserManager user = UserManager.Instance;
        Assert.IsNotNull(ui);
        Assert.IsNotNull(store);
        Assert.IsNotNull(user);
        Assert.AreEqual(1, Object.FindObjectsByType<StoreManager>().Length);

        GameObject dialog = Field<GameObject>(ui, "saveDialog");
        Assert.IsTrue(dialog.activeSelf);
        Assert.IsNotEmpty(Field<Text>(ui, "saveMessage").text);
        Field<Button>(ui, "dismissButton").onClick.Invoke();
        Assert.IsFalse(dialog.activeSelf);
        Field<Button>(ui, "startButton").onClick.Invoke();
        Assert.IsTrue(dialog.activeSelf);
        Field<Button>(ui, "dismissButton").onClick.Invoke();
        Assert.AreEqual("Lobby", SceneManager.GetActiveScene().name);
        Canvas.ForceUpdateCanvases();
        var background = ui.transform.Find("Stable background").GetComponent<RawImage>();
        Rect canvas = ui.GetComponent<RectTransform>().rect;
        Rect image = background.rectTransform.rect;
        Assert.IsTrue(background.isActiveAndEnabled);
        Assert.IsFalse(background.canvasRenderer.cull);
        Assert.Greater(background.canvasRenderer.GetMesh().vertexCount, 0);
        Assert.GreaterOrEqual(image.width + 1f, canvas.width);
        Assert.GreaterOrEqual(image.height + 1f, canvas.height);
        Assert.AreEqual((float)background.texture.width / background.texture.height, image.width / image.height, 0.002f);
        Transform menu = Field<CanvasGroup>(ui, "menu").transform;
        foreach (Graphic graphic in menu.GetComponentsInChildren<Graphic>())
        {
            Assert.IsFalse(graphic.canvasRenderer.cull, graphic.name);
            Mesh rendered = graphic.canvasRenderer.GetMesh();
            Assert.IsNotNull(rendered, graphic.name);
            Assert.Greater(rendered.vertexCount, 0, graphic.name);
        }

        Field<Button>(ui, "settingsButton").onClick.Invoke();
        Assert.IsTrue(Field<GameObject>(ui, "settingsPopup").activeSelf);
        Assert.IsFalse(Field<CanvasGroup>(ui, "menu").interactable);
        Field<Button>(ui, "creditsButton").onClick.Invoke();
        Assert.IsTrue(Field<GameObject>(ui, "creditsPanel").activeSelf);
        Assert.IsNotEmpty(Field<Text>(ui, "creditBody").text);
        string firstCredit = Field<Text>(ui, "creditName").text;
        Field<Button>(ui, "nextCredit").onClick.Invoke();
        Assert.AreNotEqual(firstCredit, Field<Text>(ui, "creditName").text);
        Field<Button>(ui, "backButton").onClick.Invoke();
        Field<Button>(ui, "closeButton").onClick.Invoke();
        Assert.IsFalse(Field<GameObject>(ui, "settingsPopup").activeSelf);
        Assert.IsTrue(Field<CanvasGroup>(ui, "menu").interactable);

        ActionResult accepted = store.Accept("ST-01", new[] { "BR-01" });
        Assert.IsTrue(accepted.Ok);
        store.ReportProgress(accepted.RunId, "soil", 10);
        store.ReportProgress(accepted.RunId, "straw", 1);
        Assert.IsTrue(store.Settle(accepted.RunId, out SettleResult result).Ok);
        store.CloseResult();
        Assert.AreEqual(100, user.Gold);
        Field<Button>(ui, "newGameButton").onClick.Invoke();
        Assert.IsTrue(dialog.activeSelf);
        Field<Button>(ui, "dismissButton").onClick.Invoke();
        Assert.AreEqual(100, user.Gold);
        Field<Button>(ui, "startButton").onClick.Invoke();
        yield return WaitForMain();
        Assert.AreSame(store, StoreManager.Instance);
        Assert.AreSame(user, UserManager.Instance);
        Assert.AreEqual(100, user.Gold);
        Assert.AreEqual(1, store.Day);
        yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForMain()
    {
        float deadline = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != "Main" && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.AreEqual("Main", SceneManager.GetActiveScene().name);
    }
}
