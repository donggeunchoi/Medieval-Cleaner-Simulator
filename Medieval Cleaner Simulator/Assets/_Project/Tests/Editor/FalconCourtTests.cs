using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// FalconCourt_Test 씬에서 의뢰 48번의 목표 네 가지를 수행한다.
public sealed class FalconCourtTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/FalconCourt_Test.unity";
    private const float NearDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(5, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("PerchDroppings").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("TroughMoss").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator FeathersFall_AndStrawFillsTheSacks()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("BarFeathers " + i, NearDistance);
        }
        for (int i = 1; i <= 2; i++)
        {
            Transform fill = GameObject.Find("OpenSack " + i).transform.Find("StrawFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "담기 전에는 자루가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("OldStraw " + i, NearDistance);
            Assert.IsTrue(fill.gameObject.activeSelf, "걷은 짚이 자루에 담겨야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator DroppingsAndMoss_NeedTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("PerchDroppings", "Brush", NearDistance);
        yield return QuestCleanupDriver.CleanAll("TroughMoss", "Brush", NearDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator ThreeDistinctBranchesRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckBranches();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckBranches()
    {
        var pruning = Object.FindAnyObjectByType<MewsPruning>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(-distance, 0, 0);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = GameObject.Find("Cut 0").transform;
            yield return Press(first, 4f);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(GameObject.Find("Cut 1").transform);
            Assert.IsFalse(pruning.IsComplete);
            yield return Press(GameObject.Find("Cut 2").transform);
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
