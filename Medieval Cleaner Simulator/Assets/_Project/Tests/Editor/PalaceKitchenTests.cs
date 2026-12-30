using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// PalaceKitchen_Test 씬에서 의뢰 57번의 목표 다섯 가지를 수행한다.
public sealed class PalaceKitchenTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/PalaceKitchen_Test.unity";
    private const float FloorDistance = 0.9f;
    private const float TableDistance = 1f;
    private const int PeelCount = 5;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(PeelCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(1, QuestCleanupDriver.Dirt("PotSoot").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SoupSplash").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [Test]
    public void PantryFurniture_RetainsMaterialsAndFloorPlacement()
    {
        EditorSceneManager.OpenScene(TestScene);
        foreach (string asset in new[] { "PantryShelf", "PrepTable" })
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                $"Assets/_Project/Art/House/HarborInn/M_{asset}.mat");
            Assert.IsNotNull(material);
            Assert.IsNotNull(material.GetTexture("_BaseMap"));
            var furniture = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .Where(r => r.sharedMaterial == material).ToArray();
            Assert.AreEqual(asset == "PantryShelf" ? 2 : 1, furniture.Length);
            foreach (var item in furniture)
            {
                Assert.That(item.bounds.min.y, Is.EqualTo(0f).Within(.01f));
                Assert.That(item.bounds.size.y, Is.EqualTo(asset == "PantryShelf" ? 3.36f : 1.45f).Within(.02f));
            }
        }
    }

    [UnityTest]
    public IEnumerator AshAndBarley_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Transform fill = GameObject.Find("AshBucket").transform.Find("AshFill");
        Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
        yield return QuestCleanupDriver.PullClear("HearthAsh", FloorDistance);
        Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 재가 양동이에 담겨야 한다");
        yield return QuestCleanupDriver.PullClear("SpilledBarley 1", FloorDistance);
        yield return QuestCleanupDriver.PullClear("SpilledBarley 2", FloorDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Peels_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(FloorDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SootAndSoup_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("PotSoot", "Brush", TableDistance);
        yield return QuestCleanupDriver.CleanAll("SoupSplash", "Cloth", TableDistance);
        yield return new ExitPlayMode();
    }
    [UnityTest]
    public IEnumerator ThreeDistinctBedsRequired()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckBeds();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckBeds()
    {
        var planting = Object.FindAnyObjectByType<RoyalBasil>();
        var view = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var settings = InputSystem.settings;
        var focus = settings.backgroundBehavior;
        var mode = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        IEnumerator Press(Transform anchor, float distance = 1.3f)
        {
            view.position = anchor.position + new Vector3(0, .8f, distance);
            view.LookAt(anchor);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        try
        {
            var first = planting.transform.Find("Basil 0");
            yield return Press(first, 4f);
            Assert.IsFalse(first.gameObject.activeSelf);
            yield return Press(first);
            Assert.IsTrue(first.gameObject.activeSelf);
            yield return Press(first);
            yield return Press(planting.transform.Find("Basil 1"));
            Assert.IsFalse(planting.IsComplete);
            yield return Press(planting.transform.Find("Basil 2"));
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
