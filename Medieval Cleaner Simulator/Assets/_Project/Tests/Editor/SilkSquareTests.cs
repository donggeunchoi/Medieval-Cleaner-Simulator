using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// SilkSquare_Test 씬에서 의뢰 71번의 목표 네 가지를 수행한다.
public sealed class SilkSquareTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/SilkSquare_Test.unity";
    private const float NearDistance = 0.9f;
    private const int ScrapCount = 6;
    private const int MudCount = 8;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(ScrapCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(4, QuestCleanupDriver.Dirt("SlabStraw").Length);
        Assert.AreEqual(MudCount, QuestCleanupDriver.Dirt("MarketMud").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 진흙은 모두 경계선 위에 있어야 씻었을 때 선이 드러난다
    [Test]
    public void EveryMudPatch_LiesOnAStallLine()
    {
        EditorSceneManager.OpenScene(TestScene);
        Bounds[] lines = { GameObject.Find("Stall line across").GetComponent<Renderer>().bounds, GameObject.Find("Stall line along").GetComponent<Renderer>().bounds };
        foreach (FloorDirt mud in QuestCleanupDriver.Dirt("MarketMud"))
        {
            // 진흙은 선보다 몇 mm 위에 떠 있으므로 높이는 빼고 바닥에서 겹치는지만 본다
            Bounds patch = mud.GetComponent<Renderer>().bounds;
            patch.Expand(new Vector3(0f, 1f, 0f));
            Assert.IsTrue(lines.Any(_line => _line.Intersects(patch)), mud.name);
        }
    }

    // 겹친 진흙은 조준한 것만 씻겨야 한다
    [Test]
    public void EveryMudCenter_IsNotCoveredByAnotherPatch()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        FloorDirt[] patches = QuestCleanupDriver.Dirt("MarketMud");
        foreach (FloorDirt mud in patches)
        {
            Vector3 center = mud.GetComponent<BoxCollider>().bounds.center;
            foreach (FloorDirt other in patches.Where(_patch => _patch != mud))
            {
                Vector3 nearest = other.GetComponent<BoxCollider>().ClosestPoint(center);
                nearest.y = center.y;
                Assert.Greater(Vector3.Distance(nearest, center), 0.05f, mud.name + ": " + other.name + "에 가려진다");
            }
        }
    }

    [UnityTest]
    public IEnumerator PackingCord_KeepsProgress_ThenFallsOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("PackingCord " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FabricScraps_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StrawNeedsTheBroom_AndMudNeedsTheMop()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("SlabStraw", "Broom", NearDistance);
        yield return QuestCleanupDriver.CleanAll("MarketMud", "Mop", NearDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator FourDistinctTubsRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckTubs();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckTubs()
    {
        var placement = Object.FindAnyObjectByType<MarketFlowerTubs>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(-Mathf.Sign(anchor.position.x) * distance, 1.62f, 0);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = placement.transform.Find("Basket 0");
            yield return Press(first, 4f);
            yield return Press(first, .35f);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(placement.transform.Find("Basket 1"));
            Assert.IsFalse(placement.IsComplete);
            yield return Press(placement.transform.Find("Basket 2"));
            Assert.IsFalse(placement.IsComplete);
            yield return Press(placement.transform.Find("Basket 3"));
            Assert.IsTrue(placement.IsComplete);
            for (int i = 0; i < 4; i++)
            {
                Assert.IsFalse(placement.transform.Find("Guide " + i).gameObject.activeSelf);
                var bounds = placement.transform.Find("Basket " + i).GetComponent<Collider>().bounds;
                Assert.Greater(Mathf.Abs(bounds.center.x) - bounds.extents.x, 2f);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = focus;
            settings.editorInputBehaviorInPlayMode = mode;
        }
    }
}
