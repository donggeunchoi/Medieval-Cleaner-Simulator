using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// RoyalKitchen_Test 씬에서 의뢰 57번의 목표 다섯 가지를 수행한다.
public sealed class RoyalKitchenTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/RoyalKitchen_Test.unity";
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
}
