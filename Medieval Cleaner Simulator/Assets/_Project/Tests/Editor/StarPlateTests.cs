using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// StarPlate_Test 씬에서 의뢰 52번의 목표 네 가지를 수행한다.
public sealed class StarPlateTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/StarPlate_Test.unity";
    private const float NearDistance = 0.9f;
    private const int HoleCount = 12;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("BeamCobweb").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("CopperDust").Length);
        Assert.AreEqual(HoleCount, QuestCleanupDriver.Dirt("StarHolePlugs").Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("LampSoot").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Cobwebs_NeedTheBroom_DustAndSootNeedTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("BeamCobweb", "Broom", NearDistance);
        yield return QuestCleanupDriver.CleanAll("CopperDust", "Cloth", NearDistance);
        yield return QuestCleanupDriver.CleanAll("LampSoot", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }

    // 막힌 구멍을 솔로 뚫으면 천장의 별을 가리던 덮개가 사라져야 한다
    [UnityTest]
    public IEnumerator StarHoles_NeedTheBrush_AndLightTheCeiling()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        GameObject[] caps = Object.FindObjectsByType<Transform>().Where(_part => _part.name.StartsWith("StarCap")).Select(_part => _part.gameObject).ToArray();
        Transform stars = GameObject.Find("Ceiling stars").transform;
        Assert.AreEqual(stars.childCount, caps.Length);
        Assert.IsTrue(caps.All(_cap => _cap.activeInHierarchy), "뚫기 전에는 별이 모두 가려져 있어야 한다");
        yield return QuestCleanupDriver.CleanAll("StarHolePlugs", "Brush", NearDistance);
        Assert.IsFalse(caps.Any(_cap => _cap.activeInHierarchy), "다 뚫으면 별이 모두 드러나야 한다");
        Assert.IsTrue(stars.Cast<Transform>().All(_star => _star.gameObject.activeInHierarchy));
        yield return new ExitPlayMode();
    }
}
