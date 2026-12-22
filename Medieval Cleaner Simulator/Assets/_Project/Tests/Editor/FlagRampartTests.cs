using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// FlagRampart_Test 씬에서 의뢰 53번의 목표 다섯 가지를 수행한다.
public sealed class FlagRampartTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/FlagRampart_Test.unity";
    private const float NearDistance = 0.9f;
    private const float DeckFloor = 1.4f;
    private const int RingCount = 5;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(4, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(RingCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("MuddyWater").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("FlagMudSpots").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanClimbToTheRampart()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 300 && body.transform.position.z < 1.5f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 1.4f, "계단을 지나 성루까지 걸어가야 한다");
        Assert.AreEqual(DeckFloor, body.transform.position.y, 0.15f, "성루 바닥에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RopeComesOff_AndGutterDrainsIntoBuckets()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            yield return QuestCleanupDriver.PullClear("PoleRope " + i, NearDistance, DeckFloor);
            GameObject water = GameObject.Find("GutterWater " + i);
            Transform fill = GameObject.Find("LeafBucket " + i).transform.Find("LeafFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("GutterLeaves " + i, NearDistance, DeckFloor);
            Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 낙엽이 양동이에 담겨야 한다");
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (water.activeSelf && Time.realtimeSinceStartup < limit)
            {
                yield return null;
            }
            Assert.IsFalse(water.activeSelf, "낙엽을 다 퍼내면 고인 물이 빠져야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Rings_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MuddyWaterAndFlag_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("MuddyWater", "Mop", NearDistance, DeckFloor);
        yield return QuestCleanupDriver.CleanAll("FlagMudSpots", "Cloth", NearDistance, DeckFloor);
        yield return new ExitPlayMode();
    }
}
