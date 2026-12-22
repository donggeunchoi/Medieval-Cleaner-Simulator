using System.Collections;
using System.Linq;
using System.Reflection;
using Core.Managers;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    [UnityTest]
    public IEnumerator LobbySettingsAndStartPreserveEconomy()
    {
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
        Field<Button>(ui, "startButton").onClick.Invoke();
        float deadline = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != "Main" && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.AreEqual("Main", SceneManager.GetActiveScene().name);
        Assert.AreSame(store, StoreManager.Instance);
        Assert.AreSame(user, UserManager.Instance);
        Assert.AreEqual(100, user.Gold);
        Assert.AreEqual(1, store.Day);
        yield return new ExitPlayMode();
    }
}
