using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// ClockGallery_Test 씬에서 의뢰 56번의 목표 다섯 가지를 수행한다.
public sealed class ClockGalleryTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/ClockGallery_Test.unity";
    private const float WallDistance = 1.2f;
    private const float TableDistance = 1.1f;
    private const float FloorDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(1, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("BeamCobweb").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("GearDust").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("AxleGrease").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("IronFilings").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator PulleyThread_KeepsProgress_ThenClears()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("PulleyThread", WallDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CobwebDustGreaseAndFilings_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("BeamCobweb", "Broom", WallDistance);
        yield return QuestCleanupDriver.CleanAll("GearDust", "Brush", TableDistance);
        yield return QuestCleanupDriver.CleanAll("AxleGrease", "Cloth", TableDistance);
        yield return QuestCleanupDriver.CleanAll("IronFilings", "Broom", FloorDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator ThreeDistinctVinesRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckVines();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckVines()
    {
        var pruning = Object.FindAnyObjectByType<ClockIvy>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(0, .65f, distance);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = GameObject.Find("Ivy 0").transform;
            yield return Press(first, 4f);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(GameObject.Find("Ivy 1").transform);
            Assert.IsFalse(pruning.IsComplete);
            yield return Press(GameObject.Find("Ivy 2").transform);
            Assert.IsTrue(pruning.IsComplete);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = focus;
            settings.editorInputBehaviorInPlayMode = mode;
        }
    }
}
