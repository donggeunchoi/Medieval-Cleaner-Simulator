using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// CargoHold_Test 씬에서 의뢰 74번의 목표 다섯 가지를 수행한다.
public sealed class CargoHoldTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/CargoHold_Test.unity";
    private const float NearDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(7, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("GreaseStain").Length);
        Assert.AreEqual(4, QuestCleanupDriver.Dirt("DampPatch").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator StrawAndScales_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("BarrelStraw 1", NearDistance);
        yield return QuestCleanupDriver.PullClear("BarrelStraw 2", NearDistance);
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("PlankScales " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Brine_IsScoopedIntoTheBuckets()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            Transform fill = GameObject.Find("BrineBucket " + i).transform.Find("WaterFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("BrineLeak " + i, NearDistance);
            Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 소금물이 양동이에 담겨야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator GreaseAndDamp_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("GreaseStain", "Brush", NearDistance);
        yield return QuestCleanupDriver.CleanAll("DampPatch", "Mop", NearDistance);
        yield return new ExitPlayMode();
    }
}
