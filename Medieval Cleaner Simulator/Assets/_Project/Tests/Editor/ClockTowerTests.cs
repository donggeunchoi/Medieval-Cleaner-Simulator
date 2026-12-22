using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// ClockTower_Test 씬에서 의뢰 56번의 목표 다섯 가지를 수행한다.
public sealed class ClockTowerTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/ClockTower_Test.unity";
    private const float WallDistance = 1.2f;
    private const float TableDistance = 1.1f;
    private const float FloorDistance = 0.9f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(1, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("BeamCobweb").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("GearDust").Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("AxleGrease").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("IronFilings").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator PulleyThread_KeepsProgress_ThenClears()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("PulleyThread", WallDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CobwebDustGreaseAndFilings_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("BeamCobweb", "Broom", WallDistance);
        yield return QuestCleanupDriver.CleanAll("GearDust", "Brush", TableDistance);
        yield return QuestCleanupDriver.CleanAll("AxleGrease", "Cloth", TableDistance);
        yield return QuestCleanupDriver.CleanAll("IronFilings", "Broom", FloorDistance);
        yield return new ExitPlayMode();
    }
}
