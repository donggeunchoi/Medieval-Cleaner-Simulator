using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// HerbalistBarn_Test 씬에서 의뢰 58번의 목표 다섯 가지를 수행한다.
public sealed class HerbalistBarnTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HerbalistBarn_Test.unity";
    private const float FloorDistance = 0.9f;
    private const float TableDistance = 1f;
    private const int BasketCount = 9;
    private const int WetHerbCount = 5;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(2, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(WetHerbCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(BasketCount, QuestCleanupDriver.Dirt("BasketLeaves").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("ShelfWaterDrops").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SpilledSeeds").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator WetHerbs_AreSortedOut_AndDryHerbsStay()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        int dry = DryHerbs();
        Assert.Greater(dry, 0);
        yield return QuestCleanupDriver.CollectAll(TableDistance);
        Assert.AreEqual(dry, DryHerbs(), "마른 약초는 그대로 남아야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PineNeedles_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("PineNeedles 1", TableDistance);
        yield return QuestCleanupDriver.PullClear("PineNeedles 2", TableDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BasketsShelfAndSeeds_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("BasketLeaves", "Brush", FloorDistance);
        yield return QuestCleanupDriver.CleanAll("ShelfWaterDrops", "Cloth", TableDistance);
        yield return QuestCleanupDriver.CleanAll("SpilledSeeds", "Broom", FloorDistance);
        yield return new ExitPlayMode();
    }

    private static int DryHerbs()
    {
        return Object.FindObjectsByType<MeshRenderer>().Count(_part => _part.name.StartsWith("DryHerbs"));
    }
    [UnityTest]
    public IEnumerator ThreeMatchingHerbsRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckHerbs();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckHerbs()
    {
        var planting = Object.FindAnyObjectByType<HerbTransplant>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(anchor.name.StartsWith("Start") ? -distance : distance, 1.62f - anchor.position.y, 0);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = planting.transform.Find("Start 0");
            yield return Press(first, 4f);
            Assert.IsTrue(first.gameObject.activeSelf);
            for (int i = 0; i < 3; i++)
            {
                var seedling = planting.transform.Find("Start " + i);
                var pot = planting.transform.Find("Pot " + i);
                Assert.Greater(pot.childCount, 0);
                Assert.AreEqual(pot.childCount, seedling.childCount);
                yield return Press(seedling);
                Assert.IsFalse(seedling.gameObject.activeSelf);
                if (i == 0)
                {
                    var wrong = planting.transform.Find("Pot 1");
                    yield return Press(wrong);
                    Assert.IsFalse(wrong.gameObject.activeSelf);
                    Assert.IsFalse(pot.gameObject.activeSelf);
                }
                yield return Press(pot);
                Assert.IsTrue(pot.gameObject.activeSelf);
                yield return Press(pot);
                Assert.AreEqual(i == 2, planting.IsComplete);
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
