using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Crypt_Test 씬에서 의뢰 11번의 목표 네 가지를 수행한다.
public sealed class CryptTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Crypt_Test.unity";
    private const float NearDistance = 0.9f;
    // 손이 닿는 2m 안에 들도록 촛농 바로 윗단에 선다
    private const float StairsAbove = 0.2f;
    private const float StairDistance = 0.4f;
    private const int ChipCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(ChipCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("CryptCobweb").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("SarcophagusDust").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanWalkDownIntoTheCrypt()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 300 && body.transform.position.z < 1.6f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 1.5f, "계단을 지나 납골당까지 걸어가야 한다");
        Assert.AreEqual(0f, body.transform.position.y, 0.15f, "납골당 바닥에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StairWax_KeepsProgress_ThenComesOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            string name = "StairWax " + i;
            yield return QuestCleanupDriver.PullClear(name, StairDistance, GameObject.Find(name).transform.position.y + StairsAbove);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StoneChips_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CobwebsAndDust_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("CryptCobweb", "Broom", NearDistance);
        yield return QuestCleanupDriver.CleanAll("SarcophagusDust", "Brush", NearDistance);
        yield return new ExitPlayMode();
    }
}
