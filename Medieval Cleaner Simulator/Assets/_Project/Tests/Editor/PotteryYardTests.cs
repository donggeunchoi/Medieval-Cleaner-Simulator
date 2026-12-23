using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// PotteryYard_Test 씬에서 의뢰 70번의 목표 네 가지를 수행한다.
public sealed class PotteryYardTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/PotteryYard_Test.unity";
    private const float NearDistance = 0.9f;
    private const int ShardCount = 6;
    // 가마 문턱 앞에 선 플레이어의 눈에서 손이 닿는 거리
    private const float Reach = 2f;
    private const float StandZ = 0.6f;
    private const float EyeHeight = 1.62f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(ShardCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SlipStain").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 가마 안의 재는 문턱 밖에 서서도 손이 닿아야 한다
    [Test]
    public void EveryAshHeap_IsWithinReachFromTheKilnDoor()
    {
        EditorSceneManager.OpenScene(TestScene);
        for (int i = 1; i <= 3; i++)
        {
            Vector3 ash = GameObject.Find("KilnAsh " + i).GetComponent<BoxCollider>().bounds.center;
            Assert.Less(Vector3.Distance(new Vector3(ash.x, EyeHeight, StandZ), ash), Reach, "KilnAsh " + i);
        }
    }

    [UnityTest]
    public IEnumerator Shards_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator AshFillsThePails_AndClayPadsComeOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("KilnAsh " + i, NearDistance);
            Assert.IsTrue(GameObject.Find("AshPail " + i).transform.Find("AshFill").gameObject.activeSelf, "걷은 재가 양동이에 담겨야 한다");
            yield return QuestCleanupDriver.PullClear("ClayPads " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SlipStain_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("SlipStain", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
