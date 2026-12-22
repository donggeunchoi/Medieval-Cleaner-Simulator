using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// BeddingStore_Test 씬에서 의뢰 73번의 목표 다섯 가지를 수행한다.
public sealed class BeddingStoreTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/BeddingStore_Test.unity";
    private const float NearDistance = 0.9f;
    private const int SachetCount = 5;
    private const int BlanketCount = 3;
    // 두 번째 블렌드 셰이프가 담요의 펄럭임이다
    private const int FlutterShape = 1;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(BlanketCount, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(SachetCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("MothCocoons").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("ShelfDust").Length);
        Assert.AreEqual(4, QuestCleanupDriver.Dirt("WoolLint").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanWalkFromStoreToYard()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 250 && body.transform.position.z < 4f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 3.9f, "열린 문을 지나 뜰까지 걸어가야 한다");
        Assert.AreEqual(0f, body.transform.position.y, 0.15f, "뜰 바닥에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Sachets_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Blankets_FlutterThenHangStill()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= BlanketCount; i++)
        {
            string name = "DustyBlanket " + i;
            yield return QuestCleanupDriver.PullClear(name, NearDistance);
            SkinnedMeshRenderer cloth = GameObject.Find(name).GetComponent<SkinnedMeshRenderer>();
            Assert.IsTrue(cloth.enabled, name + ": 턴 담요는 줄에 남아 있어야 한다");
            Assert.AreEqual(0f, cloth.GetBlendShapeWeight(FlutterShape), 0.01f, name + ": 다 털면 펄럭임이 멎어야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CocoonsDustAndLint_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("MothCocoons", "Brush", NearDistance);
        yield return QuestCleanupDriver.CleanAll("ShelfDust", "Cloth", NearDistance);
        yield return QuestCleanupDriver.CleanAll("WoolLint", "Broom", NearDistance);
        yield return new ExitPlayMode();
    }
}
