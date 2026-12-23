using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// DyeYard_Test 씬에서 의뢰 69번의 목표 네 가지를 수행한다.
public sealed class DyeYardTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/DyeYard_Test.unity";
    private const float NearDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("DyeSplatter").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("TubResidue").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Roots_ComeOut_AndTheRedWaterDrains()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            GameObject water = GameObject.Find("DyeWater " + i);
            yield return QuestCleanupDriver.PullClear("DrainRoots " + i, NearDistance);
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (water.activeSelf && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }
            Assert.IsFalse(water.activeSelf, "뿌리를 건지면 고인 붉은 물이 빠져야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BoardSoil_IsScoopedIntoTheBuckets()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("BoardSoil " + i, NearDistance);
            Assert.IsTrue(GameObject.Find("SoilBucket " + i).transform.Find("SoilFill").gameObject.activeSelf, "퍼낸 흙이 양동이에 담겨야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SplatterNeedsTheCloth_AndTubsNeedTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("DyeSplatter", "Cloth", NearDistance);
        yield return QuestCleanupDriver.CleanAll("TubResidue", "Brush", NearDistance);
        yield return new ExitPlayMode();
    }
}
