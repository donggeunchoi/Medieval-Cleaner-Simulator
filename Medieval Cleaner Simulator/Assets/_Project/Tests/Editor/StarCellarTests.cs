using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// StarCellar_Test 씬에서 의뢰 61번의 목표 다섯 가지를 수행한다.
public sealed class StarCellarTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/StarCellar_Test.unity";
    private const float NearDistance = 0.9f;
    // 황동판은 궤짝 위에 있어 앞바퀴 앞에 선 만큼 떨어져 있다
    private const float ChestDistance = 1.2f;
    private const int WaxCount = 3;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(WaxCount + 1, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(2, QuestCleanupDriver.Dirt("CoverLeaves").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("PlateRust").Length);
        Assert.AreEqual(1, QuestCleanupDriver.Dirt("LensSmudge").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator AxleThread_KeepsProgress_ThenComesOff()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("AxleThread", NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator HoleWax_ComesOut_AndUncoversTheStars()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= WaxCount; i++)
        {
            string name = "HoleWax " + i;
            yield return QuestCleanupDriver.PullClear(name, ChestDistance);
            Assert.IsFalse(GameObject.Find(name).GetComponent<Renderer>().enabled, name + ": 밀랍이 사라져 별구멍이 드러나야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator LeavesRustAndLens_NeedTheirOwnTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("CoverLeaves", "Brush", NearDistance);
        yield return QuestCleanupDriver.CleanAll("PlateRust", "Brush", ChestDistance);
        yield return QuestCleanupDriver.CleanAll("LensSmudge", "Cloth", ChestDistance);
        yield return new ExitPlayMode();
    }
}
