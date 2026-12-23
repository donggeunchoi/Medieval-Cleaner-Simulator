using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Glassworks_Test 씬에서 의뢰 47번의 목표 네 가지를 수행한다.
public sealed class GlassworksTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Glassworks_Test.unity";
    private const float NearDistance = 0.9f;
    private const int LumpCount = 6;
    // 두 번째 블렌드 셰이프가 물에 흔들리는 유리알이다
    private const int ShakeShape = 1;

    [Test]
    public void SceneHasEveryTarget_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(4, Object.FindObjectsByType<PullAway>().Length);
        Assert.AreEqual(LumpCount, QuestCleanupDriver.Litter().Length);
        Assert.AreEqual(3, QuestCleanupDriver.Dirt("WorkbenchSoot").Length);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    [UnityTest]
    public IEnumerator Ash_GoesIntoBuckets_AndBeadsStayInTheSieve()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        for (int i = 1; i <= 2; i++)
        {
            Transform fill = GameObject.Find("AshBucket " + i).transform.Find("AshFill");
            Assert.IsFalse(fill.gameObject.activeSelf, "퍼내기 전에는 양동이가 비어 있어야 한다");
            yield return QuestCleanupDriver.PullClear("FurnaceAsh " + i, NearDistance);
            Assert.IsTrue(fill.gameObject.activeSelf, "퍼낸 재가 양동이에 담겨야 한다");
            yield return QuestCleanupDriver.PullClear("GlassBeads " + i, NearDistance);
            SkinnedMeshRenderer beads = GameObject.Find("GlassBeads " + i).GetComponent<SkinnedMeshRenderer>();
            Assert.IsTrue(beads.enabled, "헹군 유리알은 체에 남아 있어야 한다");
            Assert.AreEqual(0f, beads.GetBlendShapeWeight(ShakeShape), 0.01f, "다 헹구면 유리알이 가라앉아야 한다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Lumps_GoIntoTheBag()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CollectAll(NearDistance);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WorkbenchSoot_NeedsTheCloth()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return QuestCleanupDriver.CleanAll("WorkbenchSoot", "Cloth", NearDistance);
        yield return new ExitPlayMode();
    }
}
