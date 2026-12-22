using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// DressingRoom_Test 씬에서 의뢰 54번의 목표 다섯 가지를 수행한다.
public sealed class DressingRoomTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/DressingRoom_Test.unity";
    private const float TableDistance = 1.25f;
    private const float ChestDistance = 0.9f;
    private const int SplinterCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(1, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(SplinterCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("ChestWaterDrops").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("RobeMudSpots").Length);
        Assert.AreEqual(4, QuestCleanupDriver.Dirt("ButtonTarnish").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Cover_HidesTheWater_UntilPulledAway()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        foreach (FloorDirt water in QuestCleanupDriver.Dirt("ChestWaterDrops"))
        {
            QuestCleanupDriver.AimAt(water.GetComponent<BoxCollider>(), ChestDistance);
            QuestCleanupDriver.CleanWith("Cloth");
            yield return null;
            Assert.AreEqual(0f, QuestCleanupDriver.ProgressOf(water), water.name + ": 덮개를 걷기 전에는 닦이지 않아야 한다");
        }
        yield return QuestCleanupDriver.PullClear("WetDustCover", ChestDistance);
        yield return QuestCleanupDriver.CleanAll("ChestWaterDrops", "Cloth", ChestDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Splinters_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(TableDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MudAndTarnish_NeedTheCloth_AndButtonsStay()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("RobeMudSpots", "Cloth", TableDistance);
        yield return QuestCleanupDriver.CleanAll("ButtonTarnish", "Cloth", TableDistance);
        Assert.AreEqual(4, Object.FindObjectsByType<MeshRenderer>().Count(_part => _part.name.StartsWith("SilverButton")));
        yield return new ExitPlayMode();
    }
}
