using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// BorderFort_Test 씬에서 의뢰 59번의 목표 다섯 가지를 수행한다.
public sealed class BorderFortTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/BorderFort_Test.unity";
    private const float WallDistance = 1.2f;
    private const float TableDistance = 1f;
    private const float FloorDistance = 0.9f;
    private const int ArrowheadCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(5, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(ArrowheadCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("WindowSoot").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("TarnishedCrest").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator BannersAndWax_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("OldWarBanner 1", WallDistance);
        yield return QuestCleanupDriver.PullClear("OldWarBanner 2", WallDistance);
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("SealingWax " + i, TableDistance);
            Assert.IsFalse(GameObject.Find("SealingWax " + i).GetComponent<SkinnedMeshRenderer>().enabled, "뗀 봉랍은 남지 않아야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Arrowheads_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(FloorDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SootAndCrests_NeedTheCloth_AndCrestsStay()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("WindowSoot", "Cloth", WallDistance);
        yield return QuestCleanupDriver.CleanAll("TarnishedCrest", "Cloth", WallDistance);
        Assert.AreEqual(2, Object.FindObjectsByType<MeshRenderer>().Count(_part => _part.name.StartsWith("HouseCrest")));
        yield return new ExitPlayMode();
    }
}
