using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 의뢰 현장마다 치울 것이 쓰레기까지 합쳐 100개를 넘지 않고, 섞어 둔 쓰레기를 모두 걸어가서 주울 수 있는지 확인한다.
public sealed class FieldMixTests
{
    private const string Folder = "Assets/_Project/Prefabs/Quest/";
    private const int MostWork = 100;
    private const int LeastLitter = 10;
    private const float EyeHeight = 1.62f;
    private const float Reach = 2.5f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.12f;
    private const float LevelHeight = 0.25f;
    private const float GroundGap = 0.05f;
    private const float FootRadius = 0.05f;

    [TestCase("05", "Washbank")]
    [TestCase("06", "ManorCourt")]
    [TestCase("23", "CheeseVault")]
    [TestCase("24", "PuppetMarket")]
    [TestCase("25", "Bathhouse")]
    [TestCase("26", "HatShop")]
    [TestCase("27", "FlowerMarket")]
    [TestCase("28", "KeepPantry")]
    [TestCase("29", "FruitStore")]
    [TestCase("30", "BowRange")]
    [TestCase("31", "PaperMill")]
    public void ExteriorMatchesAuthoringScene(string _id, string _name)
    {
        var scene = EditorSceneManager.OpenScene($"Assets/_Project/Scenes/TestScenes/Q{_id}{_name}_Test.unity");
        var source = scene.GetRootGameObjects().SelectMany(_root => _root.GetComponentsInChildren<Transform>(true)).Single(_item => _item.name == "Fortifications");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + _name + "Field.prefab");
        var instance = prefab.GetComponentsInChildren<Transform>(true).Single(_item => _item.name == "Fortifications");
        Assert.Greater(source.childCount, 0);
        Assert.AreEqual(source.childCount, instance.childCount);
        for (int i = 0; i < source.childCount; i++)
        {
            Transform expected = source.GetChild(i);
            Transform actual = instance.GetChild(i);
            string part = $"{_id} / {i} / {expected.name}";
            Assert.AreEqual(expected.name, actual.name, part);
            Assert.AreEqual(expected.gameObject.activeSelf, actual.gameObject.activeSelf, part);
            Assert.AreEqual(expected.localPosition, actual.localPosition, part);
            Assert.AreEqual(expected.localScale, actual.localScale, part);
            Assert.AreEqual(expected.localRotation, actual.localRotation, part);
            Mesh mesh = actual.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh, part);
            Assert.AreEqual(expected.GetComponent<MeshFilter>().sharedMesh, mesh, part);
            MeshRenderer original = expected.GetComponent<MeshRenderer>();
            MeshRenderer renderer = actual.GetComponent<MeshRenderer>();
            Assert.AreEqual(original.shadowCastingMode, renderer.shadowCastingMode, part);
            Material[] materials = renderer.sharedMaterials;
            CollectionAssert.AreEqual(original.sharedMaterials, materials, part);
            Assert.IsTrue(materials.All(_material => _material && _material.shader), part);
        }
    }

    private static string[] Fields()
    {
        return Directory.GetFiles(Folder, "*Field.prefab").Select(Path.GetFileNameWithoutExtension).ToArray();
    }

    [TestCaseSource(nameof(Fields))]
    public void WorkIsCapped_AndEveryLitterCanBeReached(string _field)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + _field + ".prefab"));
        copy.SetActive(true);
        Physics.SyncTransforms();
        HandItem[] litter = copy.GetComponentsInChildren<HandItem>(true).Where(_item => _item.Kind == HandItem.EKind.Litter).ToArray();
        int total = litter.Length + copy.GetComponentsInChildren<DirtSurface>(true).Length + copy.GetComponentsInChildren<PullAway>(true).Length;
        Assert.LessOrEqual(total, MostWork);
        Assert.GreaterOrEqual(litter.Length, LeastLitter);
        List<Vector3> spots = WalkableSpots(copy.GetComponent<QuestField>().Entry.position);
        string[] missed = litter.Where(_item => !spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, _item.GetComponent<Collider>()))).Select(_item => _item.name).ToArray();
        Assert.IsEmpty(missed, "손이 닿지 않는다: " + string.Join(", ", missed));
        string[] floating = litter.Where(_item => !RestsOnGround(_item.GetComponent<Collider>())).Select(_item => _item.name).ToArray();
        Assert.IsEmpty(floating, "바닥에서 떠 있다: " + string.Join(", ", floating));
    }

    internal static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector3Int>();
        var queue = new Queue<Vector3>();
        queue.Enqueue(_start);
        while (queue.Count > 0)
        {
            Vector3 from = queue.Dequeue();
            // 계단 단 사이의 틈으로 광선이 빠지지 않도록 발 너비로 내려 본다
            if (!Physics.SphereCast(from + Vector3.up * (StepHeight + FootRadius), FootRadius, Vector3.down, out RaycastHit ground, StepHeight * 2f + FootRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            var spot = new Vector3(from.x, ground.point.y, from.z);
            if (!seen.Add(new Vector3Int(Mathf.RoundToInt((spot.x - _start.x) / GridStep), Mathf.RoundToInt(spot.y / LevelHeight), Mathf.RoundToInt((spot.z - _start.z) / GridStep))))
            {
                continue;
            }
            if (Physics.CheckCapsule(spot + Vector3.up * (BodyRadius + StepHeight + GroundGap), spot + Vector3.up * (BodyHeight - BodyRadius), BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            spots.Add(spot);
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                queue.Enqueue(spot + side * GridStep);
            }
        }
        return spots;
    }

    internal static bool CanAim(Vector3 _eye, Collider _target)
    {
        Vector3 way = _target.bounds.center - _eye;
        return way.sqrMagnitude < Reach * Reach && Physics.Raycast(_eye, way, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == _target;
    }

    private static bool RestsOnGround(Collider _item)
    {
        Bounds box = _item.bounds;
        return Physics.RaycastAll(box.center, Vector3.down, box.extents.y + GroundGap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(_hit => _hit.collider != _item);
    }
}
