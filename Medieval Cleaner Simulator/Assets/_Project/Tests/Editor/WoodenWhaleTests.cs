using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// WoodenWhale_Test 씬에서 의뢰 45번의 목표 네 가지를 수행한다.
public sealed class WoodenWhaleTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/WoodenWhale_Test.unity";
    private const float NearDistance = 0.9f;
    private const float BellyFloor = 0.6f;
    private const int FruitCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(4, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(FruitCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("FruitJuice").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanWalkIntoTheBelly()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 바구니 조각을 뺀 뒤에 지나가는 길을 확인한다
        foreach (PullAway piece in Object.FindObjectsByType<PullAway>())
        {
            piece.GetComponent<BoxCollider>().enabled = false;
        }
        foreach (HandItem fruit in QuestCleanupDriver.Litter())
        {
            fruit.gameObject.SetActive(false);
        }
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 400 && body.transform.position.z < 5f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 4.9f, "입을 지나 꼬리 쪽까지 걸어가야 한다");
        Assert.AreEqual(BellyFloor, body.transform.position.y, 0.15f, "고래 배 속 바닥에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Fruit_GoesIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BasketsComeOut_AndTheDrainEmptiesTheBelly()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("BasketPieces " + i, NearDistance, BellyFloor);
        }
        GameObject juice = GameObject.Find("Belly juice");
        yield return QuestCleanupDriver.PullClear("DrainPlug", NearDistance, BellyFloor);
        Assert.IsTrue(juice.activeSelf, "마개를 뺀 직후에는 과즙이 남아 있어야 한다");
        float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
        while (juice.activeSelf && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsFalse(juice.activeSelf, "물구멍을 뚫으면 고인 과즙이 빠져야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator FruitJuice_NeedsTheMop()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("FruitJuice", "Mop", NearDistance, BellyFloor);
        yield return new ExitPlayMode();
    }
}
