using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 의뢰 59번 국경 요새를 서문 안에서부터 걸어 다니며 모든 대상과 수레에 손이 닿는지 확인한다.
public sealed class BorderFortFieldTests
{
    private const string FieldPrefab = "Assets/_Project/Prefabs/Quest/BorderFortField.prefab";
    private const float EyeHeight = 1.62f;
    private const float Reach = 2f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float GridStep = 0.25f;
    private const float WestLimit = -49f;
    private const float EastWall = 36f;
    private const float SideWall = 30f;
    private const int BagCapacity = 10;

    private static QuestField OpenField()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var field = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(FieldPrefab))).GetComponent<QuestField>();
        Physics.SyncTransforms();
        return field;
    }

    [Test]
    public void EveryObjectiveHasItsTargets()
    {
        QuestField field = OpenField();
        FloorDirt[] dirt = field.GetComponentsInChildren<FloorDirt>();
        HandItem[] items = field.GetComponentsInChildren<HandItem>();
        Assert.AreEqual(16, dirt.Count(_dirt => QuestCleanupDriver.Call(_dirt, "get_RequiredTool").ToString() == "Mop"), "회담장 핏자국 12곳과 시신마다 한 곳");
        Assert.AreEqual(6, dirt.Count(_dirt => QuestCleanupDriver.Call(_dirt, "get_RequiredTool").ToString() == "Brush"), "시신 주변의 굳은 피");
        Assert.AreEqual(4, dirt.Count(_dirt => QuestCleanupDriver.Call(_dirt, "get_RequiredTool").ToString() == "Cloth"), "창틀 그을음");
        Assert.AreEqual(4, items.Count(_item => _item.Kind == HandItem.EKind.Body));
        Assert.AreEqual(4, items.Where(_item => _item.Kind == HandItem.EKind.Body).Select(_item => _item.GetComponent<MeshFilter>().sharedMesh).Distinct().Count(), "시신마다 쓰러진 자세가 다르다");
        Assert.AreEqual(2, items.Count(_item => _item.Kind == HandItem.EKind.Cart));
        Assert.AreEqual(BagCapacity * 3, items.Count(_item => _item.Kind == HandItem.EKind.Litter), "모두 주우면 남김없이 자루 셋으로 묶인다");
        foreach (MeshRenderer part in field.GetComponentsInChildren<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null), part.name);
        }
    }

    [Test]
    public void EverythingCanBeReachedOnFootFromTheGate()
    {
        QuestField field = OpenField();
        List<Vector3> spots = WalkableSpots(field.Entry.position);
        var missed = new List<string>();
        foreach (Component target in field.GetComponentsInChildren<DirtSurface>().Cast<Component>().Concat(field.GetComponentsInChildren<HandItem>()))
        {
            Vector3 point = target.GetComponent<Collider>().bounds.center;
            if (!spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, target)))
            {
                missed.Add(target.name);
            }
        }
        Assert.IsEmpty(missed, string.Join(", ", missed));
    }

    [Test]
    public void CartHoldsTwoBodiesInsideItsBed()
    {
        QuestField field = OpenField();
        foreach (HandItem cart in field.GetComponentsInChildren<HandItem>().Where(_item => _item.Kind == HandItem.EKind.Cart))
        {
            Assert.IsNotNull(new SerializedObject(cart).FindProperty("cargo").objectReferenceValue, "옆 선반에 자루를 놓는다");
            SerializedProperty bodies = new SerializedObject(cart).FindProperty("wrappedBodies");
            Assert.AreEqual(2, bodies.arraySize);
            Bounds bed = cart.GetComponent<BoxCollider>().bounds;
            var shapes = new List<Bounds>();
            for (int i = 0; i < bodies.arraySize; i++)
            {
                var body = (GameObject)bodies.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsFalse(body.activeSelf, "싣기 전에는 보이지 않는다");
                body.SetActive(true);
                Bounds shape = body.GetComponentInChildren<Renderer>().bounds;
                Assert.IsTrue(shape.min.x > bed.min.x && shape.max.x < bed.max.x && shape.min.z > bed.min.z && shape.max.z < bed.max.z, "수레 밖으로 삐져나온다");
                shapes.Add(shape);
            }
            Assert.IsFalse(shapes[0].Intersects(shapes[1]), "두 구가 겹친다");
        }
    }

    private static List<Vector3> WalkableSpots(Vector3 _start)
    {
        var spots = new List<Vector3>();
        var seen = new HashSet<Vector2Int>();
        var queue = new Queue<Vector3>();
        queue.Enqueue(_start);
        while (queue.Count > 0)
        {
            Vector3 from = queue.Dequeue();
            var cell = new Vector2Int(Mathf.RoundToInt(from.x / GridStep), Mathf.RoundToInt(from.z / GridStep));
            if (!seen.Add(cell) || !Physics.Raycast(from + Vector3.up * (StepHeight + 0.02f), Vector3.down, out RaycastHit ground, StepHeight * 2f + 0.04f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Vector3 spot = ground.point;
            Vector3 low = spot + Vector3.up * (BodyRadius + StepHeight + 0.05f);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            Assert.IsTrue(spot.x > WestLimit && spot.x < EastWall && Mathf.Abs(spot.z) < SideWall, "요새 밖으로 나갈 수 있다: " + spot);
            spots.Add(spot);
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                queue.Enqueue(spot + side * GridStep);
            }
        }
        return spots;
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, Component _target)
    {
        return (_point - _eye).sqrMagnitude < Reach * Reach && Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _target.gameObject;
    }
}
