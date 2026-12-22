using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// MarketBridge_Test 씬에서 의뢰 72번의 목표 다섯 가지를 수행한다.
public sealed class MarketBridgeTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/MarketBridge_Test.unity";
    private const float NearDistance = 0.9f;
    // 갈대는 기둥 굵기만큼 떨어져 선다
    private const float PillarDistance = 1.3f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(4, QuestCleanupDriver.Dirt("StallMud").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("StairMoss").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator ReedsAndSilt_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            yield return QuestCleanupDriver.PullClear("PillarReeds " + i, PillarDistance);
            Transform fill = GameObject.Find("SiltBucket " + i).transform.Find("SiltFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("MarketSilt " + i, NearDistance);
            Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 펄이 양동이에 담겨야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Gravel_IsPickedOut_AndTheChannelDrains()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            GameObject water = GameObject.Find("ChannelWater " + i);
            yield return QuestCleanupDriver.PullClear("ChannelGravel " + i, NearDistance);
            Assert.IsTrue(GameObject.Find("GravelBucket " + i).transform.Find("GravelFill").gameObject.activeSelf, "골라낸 자갈이 양동이에 담겨야 한다");
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (water.activeSelf && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }
            Assert.IsFalse(water.activeSelf, "자갈을 다 골라내면 고인 물이 빠져야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StallMudAndStairMoss_NeedTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("StallMud", "Brush", NearDistance);
        yield return QuestCleanupDriver.CleanAll("StairMoss", "Brush", NearDistance);
        yield return new ExitPlayMode();
    }
}
