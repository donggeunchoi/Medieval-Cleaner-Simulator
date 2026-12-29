using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// HillsidePottery_Test 씬에서 의뢰 70번의 목표 네 가지를 수행한다.
public sealed class HillsidePotteryTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HillsidePottery_Test.unity";
    private const float NearDistance = 0.9f;
    private const int ShardCount = 6;
    // 가마 문턱 앞에 선 플레이어의 눈에서 손이 닿는 거리
    private const float Reach = 2f;
    private const float StandZ = 0.6f;
    private const float EyeHeight = 1.62f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(ShardCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SlipStain").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 가마 안의 재는 문턱 밖에 서서도 손이 닿아야 한다
    [Test]
    public void EveryAshHeap_IsWithinReachFromTheKilnDoor()
    {
        EditorSceneManager.OpenScene(TestScene);
        for (int i = 1; i <= 3; i++)
        {
            Vector3 ash = GameObject.Find("KilnAsh " + i).GetComponent<BoxCollider>().bounds.center;
            Assert.Less(Vector3.Distance(new Vector3(ash.x, EyeHeight, StandZ), ash), Reach, "KilnAsh " + i);
        }
    }

    [UnityTest]
    public IEnumerator Shards_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator AshFillsThePails_AndClayPadsComeOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("KilnAsh " + i, NearDistance);
            Assert.IsTrue(GameObject.Find("AshPail " + i).transform.Find("AshFill").gameObject.activeSelf, "걷은 재가 양동이에 담겨야 한다");
            yield return QuestCleanupDriver.PullClear("ClayPads " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SlipStain_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("SlipStain", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator ThreeDistinctPotsRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckPots();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckPots()
    {
        var planting = Object.FindAnyObjectByType<PotteryLavender>();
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
            var first = planting.transform.Find("Lavender 0");
            yield return Press(first, 4f);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(planting.transform.Find("Lavender 1"));
            Assert.IsFalse(planting.IsComplete);
            yield return Press(planting.transform.Find("Lavender 2"));
            Assert.IsTrue(planting.IsComplete);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = focus;
            settings.editorInputBehaviorInPlayMode = mode;
        }
    }
}
