using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// RoyalSquare_Test 씬에서 의뢰 12번의 목표 다섯 가지를 수행한다.
public sealed class RoyalSquareTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/RoyalSquare_Test.unity";
    private const float FloorDistance = 0.9f;
    private const int NailCount = 8;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(2, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(NailCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("WoodSplinters").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("RedPaint").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator AwningAndGarland_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("WetAwning", FloorDistance);
        yield return QuestCleanupDriver.PullClear("FlowerGarland", FloorDistance);
        GameObject water = GameObject.Find("DrainWater");
        float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
        while (water.activeSelf && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsFalse(water.activeSelf, "꽃줄을 빼면 고인 물이 내려가야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Nails_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(FloorDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SplintersAndPaint_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("WoodSplinters", "Broom", FloorDistance);
        yield return QuestCleanupDriver.CleanAll("RedPaint", "Mop", FloorDistance);
        yield return new ExitPlayMode();
    }
}
