using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// CoastBeacon_Test 씬에서 의뢰 60번의 목표 다섯 가지를 수행한다.
public sealed class CoastBeaconTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/CoastBeacon_Test.unity";
    private const float FloorDistance = 0.9f;
    private const float WallDistance = 1.2f;
    private const float LanternFloor = 2.4f;
    // 대상 앞에 서면 계단 세 단 아래를 딛는다
    private const float StairsBelow = 0.6f;
    private const int PebbleCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(5, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(PebbleCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SaltCrust").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanWalkFromBreakwaterToLantern()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 400 && body.transform.position.z < 3f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 2.9f, "문턱과 계단을 지나 등실까지 걸어가야 한다");
        Assert.AreEqual(LanternFloor, body.transform.position.y, 0.15f, "등실 바닥에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SeaweedWaterAndWick_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            string name = "StairSeaweed " + i;
            float stair = GameObject.Find(name).transform.position.y;
            yield return QuestCleanupDriver.PullClear(name, FloorDistance, stair - StairsBelow);
        }
        Transform fill = GameObject.Find("WaterBucket").transform.Find("WaterFill");
        Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
        yield return QuestCleanupDriver.PullClear("StandingWater", FloorDistance, LanternFloor);
        Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 물이 양동이에 담겨야 한다");
        yield return QuestCleanupDriver.PullClear("WetWick", FloorDistance, LanternFloor);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Pebbles_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(FloorDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SaltCrust_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("SaltCrust", "Cloth", WallDistance, LanternFloor);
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
        var planting = Object.FindAnyObjectByType<SeaThrift>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(-distance, .8f, 0);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = planting.transform.Find("Thrift 0");
            yield return Press(first, 4f);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(planting.transform.Find("Thrift 1"));
            Assert.IsFalse(planting.IsComplete);
            yield return Press(planting.transform.Find("Thrift 2"));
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
