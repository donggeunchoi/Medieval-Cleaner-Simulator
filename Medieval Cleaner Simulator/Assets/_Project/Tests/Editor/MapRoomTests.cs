using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// MapRoom_Test 씬에서 의뢰 49번의 목표 네 가지를 수행한다.
public sealed class MapRoomTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/MapRoom_Test.unity";
    private const float NearDistance = 0.9f;
    private const int TinCount = 6;
    // 탁자 앞에 선 플레이어의 눈에서 손이 닿는 거리
    private const float Reach = 2f;
    private const float StandZ = 0.05f;
    private const float EyeHeight = 1.62f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(TinCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("MapWater").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("RulerStain").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 큰 탁자의 안쪽에 놓인 주석 말도 탁자 앞에 서서 집을 수 있어야 한다
    [Test]
    public void EveryTinPiece_IsWithinReachFromTheTableFront()
    {
        EditorSceneManager.OpenScene(TestScene);
        foreach (HandItem tin in QuestCleanupDriver.Litter())
        {
            Vector3 eye = new Vector3(tin.transform.position.x, EyeHeight, StandZ);
            Assert.Less(Vector3.Distance(eye, tin.transform.position), Reach, tin.name);
        }
    }

    [UnityTest]
    public IEnumerator TinPieces_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ParchmentWax_KeepsProgress_ThenComesOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("ParchmentWax " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WaterAndRulerStain_NeedTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("MapWater", "Cloth", NearDistance);
        yield return QuestCleanupDriver.CleanAll("RulerStain", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
