using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 의뢰 18번 항구 생선 가판대의 비늘을 작은 솔로 닦고, 부두에서 걸어서 모두 닿는지 확인한다.
public sealed class HerringQuayTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HerringQuay_Test.unity";
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Scales = "FishScales";
    private const int ScaleCount = 3;
    private const float AimDistance = 0.9f;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float GridStep = 0.15f;

    [Test]
    public void SceneHasScalesAndEveryMesh_AndStaysOutOfBuild()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.AreEqual(ScaleCount, QuestCleanupDriver.Dirt(Scales).Length);
        Assert.AreEqual(ScaleCount, Object.FindObjectsByType<DirtSurface>().Length);
        // 브랜치를 합칠 때 종류 번호가 밀려 다른 오염으로 바뀌지 않았는지 확인한다
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt(Scales))
        {
            SerializedProperty residue = new SerializedObject(dirt).FindProperty("residue");
            Assert.AreEqual("FishScales", residue.enumNames[residue.enumValueIndex], dirt.name);
        }
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
        }
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 긴 장소 이름이 HUD에서 잘리지 않는다
    [Test]
    public void PlaceNameFitsItsFrame()
    {
        EditorSceneManager.OpenScene(TestScene);
        Text place = Object.FindObjectsByType<Text>().Single(_text => _text.text == "항구 생선 가판대");
        Canvas.ForceUpdateCanvases();
        place.cachedTextGenerator.Populate(place.text, place.GetGenerationSettings(place.rectTransform.rect.size));
        Assert.AreEqual(place.text.Length, place.cachedTextGenerator.characterCountVisible);
        Assert.AreEqual(1, place.cachedTextGenerator.lineCount);
    }

    // 울타리 안에서 걸어서 갈 수 있는 자리에서만 조준해 본다
    [Test]
    public void EveryScalePatch_CanBeAimedAtOnFoot()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Collider body = Object.FindAnyObjectByType<CharacterController>();
        body.enabled = false;
        List<Vector3> spots = WalkableSpots(Object.FindAnyObjectByType<QuestField>().Entry.position);
        foreach (FloorDirt dirt in QuestCleanupDriver.Dirt(Scales))
        {
            Vector3 point = dirt.GetComponent<BoxCollider>().bounds.center;
            Assert.IsTrue(spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, dirt)), dirt.name);
        }
    }

    private static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        var queue = new Queue<Vector2Int>(seen);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            Vector3 spot = _start + new Vector3(cell.x * GridStep, 0f, cell.y * GridStep);
            Vector3 low = spot + Vector3.up * (BodyRadius + 0.05f);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            spots.Add(spot);
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                if (seen.Add(cell + side))
                {
                    queue.Enqueue(cell + side);
                }
            }
            Assert.Less(spots.Count, 10000, "울타리 밖으로 나갈 수 있다");
        }
        Assert.IsNotEmpty(spots, "시작 자리가 막혀 있다");
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, FloorDirt _dirt)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _dirt.gameObject;
    }

    [UnityTest]
    public IEnumerator Scales_NeedTheBrush()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CleanAll(Scales, "Brush", AimDistance);
        Assert.IsEmpty(QuestCleanupDriver.Dirt(Scales));
        yield return new ExitPlayMode();
    }

    // 야외 현장이라 마을과 겹치거나 서로 보이면 안 된다
    [Test]
    public void FieldIsOutOfSightOfTheVillage()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        QuestField quay = roots.SelectMany(_root => _root.GetComponentsInChildren<QuestField>(true)).Single(_field => _field.LetterId == "18");
        FirstPersonPlayer player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
        float sight = player.GetComponentInChildren<Camera>(true).farClipPlane;
        Assert.Greater(Vector3.Distance(quay.transform.position, player.transform.position), sight);
        Assert.IsNotNull(new SerializedObject(quay.GetComponent<FieldAtmosphere>()).FindProperty("villageSun").objectReferenceValue);
    }
}
