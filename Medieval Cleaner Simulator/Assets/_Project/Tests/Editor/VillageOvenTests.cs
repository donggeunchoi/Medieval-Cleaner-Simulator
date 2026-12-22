using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// VillageOven_Test 씬에서 의뢰 75번의 목표 다섯 가지를 수행한다.
public sealed class VillageOvenTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/VillageOven_Test.unity";
    private const float NearDistance = 0.9f;
    private const int RubbleCount = 5;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(RubbleCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("StoneDust").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("DoorwaySand").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Rubble_GoesIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator AshAndDough_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Transform fill = GameObject.Find("AshBucket").transform.Find("AshFill");
        Assert.IsFalse(fill.gameObject.activeSelf, "비우기 전에는 양동이가 비어 있어야 한다");
        yield return QuestCleanupDriver.PullClear("AshpanAsh", NearDistance);
        Assert.IsTrue(fill.gameObject.activeSelf, "재받이의 재가 양동이에 담겨야 한다");
        yield return QuestCleanupDriver.PullClear("OldDough 1", NearDistance);
        yield return QuestCleanupDriver.PullClear("OldDough 2", NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StoneDustAndSand_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("StoneDust", "Cloth", NearDistance);
        yield return QuestCleanupDriver.CleanAll("DoorwaySand", "Broom", NearDistance);
        yield return new ExitPlayMode();
    }
}
