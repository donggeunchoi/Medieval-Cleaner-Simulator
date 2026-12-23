using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// BorderBridge_Test 씬에서 의뢰 51번의 목표 네 가지를 수행한다.
public sealed class BorderBridgeTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/BorderBridge_Test.unity";
    private const float NearDistance = 0.9f;
    private const int WalnutCount = 6;
    // 어느 영지도 아닌 다리 한가운데의 반 길이
    private const float MiddleHalf = 2.3f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(WalnutCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SpilledRice").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("MeadSpill").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 양쪽 집안이 제 땅만 치우고 갔으므로 치울 것은 다리 한가운데에만 있어야 한다
    [Test]
    public void EveryTarget_LiesOnTheMiddleOfTheBridge()
    {
        EditorSceneManager.OpenScene(TestScene);
        Transform targets = GameObject.Find("Quest 51 targets").transform;
        Assert.AreEqual(15, targets.childCount);
        foreach (Transform target in targets)
        {
            Assert.Less(Mathf.Abs(target.position.z), MiddleHalf, target.name);
        }
    }

    [UnityTest]
    public IEnumerator Garlands_KeepProgress_ThenComeOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("WetGarland " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WalnutShells_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RiceNeedsTheBroom_AndMeadNeedsTheMop()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("SpilledRice", "Broom", NearDistance);
        yield return QuestCleanupDriver.CleanAll("MeadSpill", "Mop", NearDistance);
        yield return new ExitPlayMode();
    }
}
