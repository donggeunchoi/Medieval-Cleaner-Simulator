using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Ballroom_Test 씬에서 의뢰 44번의 목표 네 가지를 수행한다.
public sealed class BallroomTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Ballroom_Test.unity";
    private const float NearDistance = 0.9f;
    private const int RibbonCount = 6;
    private const int ScuffCount = 6;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(6, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(RibbonCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(ScuffCount, QuestCleanupDriver.Dirt("ShoeScuffs").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator GlassAndWax_KeepProgress_ThenGather()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 3; i++)
        {
            yield return QuestCleanupDriver.PullClear("BrokenGoblets " + i, NearDistance);
            yield return QuestCleanupDriver.PullClear("FloorWax " + i, NearDistance);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Ribbons_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ShoeScuffs_NeedTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("ShoeScuffs", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
