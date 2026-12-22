using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// FloodGate_Test 씬에서 의뢰 55번의 목표 다섯 가지를 수행한다.
public sealed class FloodGateTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/FloodGate_Test.unity";
    private const float NearDistance = 0.9f;
    // 창살과 눈금은 문턱과 기둥 앞에 선 만큼 떨어져 있다
    private const float GateDistance = 1.2f;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(8, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("GaugeMoss").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator LogsNetAndGravel_KeepProgress_ThenClear()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.PullClear("DriftLog 1", GateDistance);
        yield return QuestCleanupDriver.PullClear("DriftLog 2", GateDistance);
        yield return QuestCleanupDriver.PullClear("DriftLogLong", GateDistance);
        yield return QuestCleanupDriver.PullClear("TangledNet", NearDistance);
        yield return QuestCleanupDriver.PullClear("SillGravel 1", NearDistance);
        yield return QuestCleanupDriver.PullClear("SillGravel 2", NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Silt_IsScoopedIntoTheBuckets()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            Transform fill = GameObject.Find("SiltBucket " + i).transform.Find("SiltFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("RiverSilt " + i, NearDistance);
            Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 펄이 양동이에 담겨야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator GaugeMoss_NeedsTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("GaugeMoss", "Brush", GateDistance);
        yield return new ExitPlayMode();
    }
}
