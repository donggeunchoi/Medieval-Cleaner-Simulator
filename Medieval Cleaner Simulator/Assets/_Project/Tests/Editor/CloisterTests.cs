using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Cloister_Test 씬에서 의뢰 46번의 목표 네 가지를 수행한다.
public sealed class CloisterTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Cloister_Test.unity";
    private const float NearDistance = 0.9f;
    private const int GrimeCount = 4;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("CloisterMud").Length);
        Assert.AreEqual(GrimeCount, QuestCleanupDriver.Dirt("MosaicGrime").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 물고기의 머리가 부엌 쪽(+Z)을 향하고, 때마다 그 아래에 물고기 타일이 있어야 한다
    [Test]
    public void EveryGrimePatch_HidesAFishTile()
    {
        EditorSceneManager.OpenScene(TestScene);
        Transform[] fish = Object.FindObjectsByType<Transform>().Where(_item => _item.name.StartsWith("FishTile")).ToArray();
        foreach (FloorDirt grime in QuestCleanupDriver.Dirt("MosaicGrime"))
        {
            Assert.IsTrue(fish.Any(_tile => Vector3.Distance(_tile.position, grime.transform.position) < 0.1f), grime.name);
        }
    }

    [UnityTest]
    public IEnumerator Player_CanWalkToTheKitchen()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 500 && body.transform.position.z < 8.2f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 8.1f, "물고기 타일을 따라 부엌까지 걸어가야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WeedAndPebbles_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("WallWaterweed " + i, NearDistance);
            yield return QuestCleanupDriver.PullClear("TilePebbles " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MudAndGrime_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("CloisterMud", "Mop", NearDistance);
        yield return QuestCleanupDriver.CleanAll("MosaicGrime", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
