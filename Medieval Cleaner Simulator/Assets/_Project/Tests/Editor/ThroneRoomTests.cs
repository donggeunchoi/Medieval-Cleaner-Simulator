using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// ThroneRoom_Test 씬에서 의뢰 43번의 목표 네 가지를 수행한다.
public sealed class ThroneRoomTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/ThroneRoom_Test.unity";
    private const float NearDistance = 0.9f;
    private const float HallFloor = 1f;
    private const float DaisFloor = 1.2f;
    private const int CushionCount = 3;
    // 두 번째 블렌드 셰이프가 방석의 들썩임이다
    private const int BounceShape = 1;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(CushionCount, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("BreadCrumbs").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("StepMud").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("ButterSmear").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Player_CanWalkFromYardToThrone()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        const float step = 0.05f;
        for (int i = 0; i < 500 && body.transform.position.z < 6.15f; i++)
        {
            body.Move(new Vector3(0f, -step, step));
            if (i % 20 == 0)
            {
                yield return null;
            }
        }
        Assert.Greater(body.transform.position.z, 6.1f, "계단과 융단을 지나 왕좌 앞까지 걸어가야 한다");
        Assert.AreEqual(DaisFloor, body.transform.position.y, 0.15f, "왕좌가 놓인 단에 서야 한다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Cushions_BounceThenRest()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= CushionCount; i++)
        {
            string name = "DustyCushion " + i;
            yield return QuestCleanupDriver.PullClear(name, NearDistance);
            SkinnedMeshRenderer cushion = GameObject.Find(name).GetComponent<SkinnedMeshRenderer>();
            Assert.IsTrue(cushion.enabled, name + ": 턴 방석은 걸상에 남아 있어야 한다");
            Assert.AreEqual(0f, cushion.GetBlendShapeWeight(BounceShape), 0.01f, name + ": 다 털면 제자리에 놓여야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CrumbsMudAndButter_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("StepMud", "Mop", NearDistance);
        yield return QuestCleanupDriver.CleanAll("BreadCrumbs", "Broom", NearDistance, HallFloor);
        yield return QuestCleanupDriver.CleanAll("ButterSmear", "Cloth", NearDistance, DaisFloor);
        yield return new ExitPlayMode();
    }
}
