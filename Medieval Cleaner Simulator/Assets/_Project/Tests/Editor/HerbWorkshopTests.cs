using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// HerbWorkshop_Test 씬에서 의뢰 10번의 목표 네 가지를 수행한다.
public sealed class HerbWorkshopTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HerbWorkshop_Test.unity";
    private const float NearDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(5, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("DryHerbLeaves").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("GreenFootprints").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator StemsAndResidue_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("RackStems " + i, NearDistance);
        }
        yield return QuestCleanupDriver.PullClear("MortarResidue 1", NearDistance);
        yield return QuestCleanupDriver.PullClear("MortarResidue 2", NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LeavesAndFootprints_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("DryHerbLeaves", "Broom", NearDistance);
        yield return QuestCleanupDriver.CleanAll("GreenFootprints", "Mop", NearDistance);
        yield return new ExitPlayMode();
    }
}
