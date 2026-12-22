using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// GuildHall_Test 씬에서 의뢰 62번의 목표 다섯 가지를 수행한다.
public sealed class GuildHallTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/GuildHall_Test.unity";
    private const float WallDistance = 1.2f;
    private const float TableDistance = 1.2f;
    private const float FloorDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(1, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("HallCobweb").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("DrinkStains").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("FloorDust").Length);
        Assert.AreEqual(1, QuestCleanupDriver.Dirt("BootDirt").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Ash_IsScoopedIntoTheBucket()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Transform fill = GameObject.Find("AshBucket").transform.Find("AshFill");
        Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
        float bottom = fill.localPosition.y;
        yield return QuestCleanupDriver.PullClear("FireplaceAsh", FloorDistance);
        Assert.IsTrue(fill.gameObject.activeSelf);
        Assert.Greater(fill.localPosition.y, bottom, "퍼낸 재가 양동이에 차올라야 한다");
        Assert.IsFalse(GameObject.Find("FireplaceAsh").GetComponent<SkinnedMeshRenderer>().enabled);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CobwebStainsDustAndBoots_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("HallCobweb", "Broom", WallDistance);
        yield return QuestCleanupDriver.CleanAll("DrinkStains", "Cloth", TableDistance);
        yield return QuestCleanupDriver.CleanAll("FloorDust", "Broom", FloorDistance);
        yield return QuestCleanupDriver.CleanAll("BootDirt", "Cloth", FloorDistance);
        Assert.IsNotNull(GameObject.Find("CleanBoots"), "닦은 장화는 남아야 한다");
        yield return new ExitPlayMode();
    }
}
