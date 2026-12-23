using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// RoyalMews_Test 씬에서 의뢰 48번의 목표 네 가지를 수행한다.
public sealed class RoyalMewsTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/RoyalMews_Test.unity";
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
}
