using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// ManorBallroom_Test 씬에서 의뢰 44번의 목표 네 가지를 수행한다.
public sealed class ManorBallroomTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/ManorBallroom_Test.unity";
    private const float NearDistance = 0.9f;
    private const int RibbonCount = 6;
    private const int ScuffCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(RibbonCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(ScuffCount, QuestCleanupDriver.Dirt("ShoeScuffs").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator GlassAndWax_KeepProgress_ThenGather()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("BrokenGoblets " + i, NearDistance);
            yield return QuestCleanupDriver.PullClear("FloorWax " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Ribbons_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ShoeScuffs_NeedTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("ShoeScuffs", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator TwoDifferentWindowsRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckWindows();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckWindows()
    {
        var rose = Object.FindAnyObjectByType<BallroomRosePlacement>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(string _name, Key _key)
        {
            var anchor = GameObject.Find(_name).transform;
            view.position = anchor.position + new Vector3(0, .84f, -1.3f);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(_key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            yield return Press("Entrance -1", Key.F);
            Assert.AreEqual(0, GameObject.Find("Entrance -1").transform.childCount);
            yield return Press("Entrance -1", Key.R);
            Assert.AreEqual(1, GameObject.Find("Entrance -1").transform.childCount);
            yield return Press("Entrance 1", Key.F);
            yield return Press("Window -1", Key.F);
            Assert.AreEqual(1, GameObject.Find("Window -1").transform.childCount);
            yield return Press("Entrance -1", Key.F);
            yield return Press("Window -1", Key.F);
            Assert.IsFalse(rose.IsComplete);
            yield return Press("Window 1", Key.F);
            Assert.IsTrue(rose.IsComplete);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = focus;
            settings.editorInputBehaviorInPlayMode = mode;
        }
    }
}
