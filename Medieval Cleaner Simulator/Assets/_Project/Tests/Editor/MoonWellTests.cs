using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// MoonWell_Test 씬에서 의뢰 50번의 목표 네 가지를 수행한다.
public sealed class MoonWellTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/MoonWell_Test.unity";
    private const float NearDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(7, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("DiscTarnish").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator VinesAndLeaves_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("WellVines " + i, NearDistance);
        }
        yield return QuestCleanupDriver.PullClear("BucketLeaves 1", NearDistance);
        yield return QuestCleanupDriver.PullClear("BucketLeaves 2", NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Sand_IsScoopedOut_AndTheChannelDrains()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            GameObject water = GameObject.Find("ChannelWater " + i);
            yield return QuestCleanupDriver.PullClear("ChannelSand " + i, NearDistance);
            Assert.IsTrue(GameObject.Find("SandBucket " + i).transform.Find("SandFill").gameObject.activeSelf, "퍼낸 모래가 양동이에 담겨야 한다");
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (water.activeSelf && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }
            Assert.IsFalse(water.activeSelf, "모래를 다 퍼내면 고인 물이 빠져야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MoonDisc_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("DiscTarnish", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
