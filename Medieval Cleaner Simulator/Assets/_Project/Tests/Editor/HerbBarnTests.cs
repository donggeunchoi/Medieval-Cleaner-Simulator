using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// HerbBarn_Test 씬에서 의뢰 58번의 목표 다섯 가지를 수행한다.
public sealed class HerbBarnTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HerbBarn_Test.unity";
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
}
