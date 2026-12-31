using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 마차, 말, 대장간만 있는 의뢰용 훈련장의 배치를 검사한다
public sealed class GuildWorkYardTests
{
    private const string Yard = "Assets/_Project/Prefabs/Art/Training/GuildWorkYard.prefab";
    private static readonly string[] works = { "LC-03", "LC-04", "LC-05" };
    private static readonly string[] stations = { "Station 3", "Station 4", "Station 5" };
    private GameObject yard;

    [SetUp]
    public void Place()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yard = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Yard));
        Physics.SyncTransforms();
    }

    [TearDown]
    public void Remove()
    {
        Object.DestroyImmediate(yard);
    }

    [Test]
    public void OnlyWagonForgeAndHorseRemain()
    {
        CollectionAssert.AreEquivalent(works, yard.GetComponentsInChildren<TrainingCourse>(true).Select(_course => _course.LicenseId));
        CollectionAssert.AreEquivalent(stations, yard.transform.Cast<Transform>().Where(_item => _item.name.StartsWith("Station ")).Select(_item => _item.name));
    }

    // 작업 배치는 같은 구역의 전시물을 대신하므로 자리가 어긋나면 설비가 겹친다
    [Test]
    public void WorksSitOnTheirStationsAndStartHidden()
    {
        foreach (TrainingCourse course in yard.GetComponentsInChildren<TrainingCourse>(true))
        {
            Transform station = yard.transform.Find("Station " + course.LicenseId.Substring(4));
            Assert.IsFalse(course.gameObject.activeSelf, course.LicenseId);
            Assert.AreEqual(0f, Vector3.Distance(station.position, course.transform.position), 0.001f, course.LicenseId);
        }
    }

    [Test]
    public void ArrivalsAreClearAndTheYardIsClosed()
    {
        var holes = new List<string>();
        foreach (string name in works.Select(_id => _id + " entry").Append("Yard arrival"))
        {
            Vector3 feet = yard.transform.Find(name).position;
            Assert.IsTrue(Physics.Raycast(feet + Vector3.up, Vector3.down, 1.2f), name);
            Assert.IsFalse(Physics.CheckCapsule(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.6f, 0.28f), name);
            MapBoundaryTests.Explore(name, feet, 0.5f, holes);
        }
        Assert.IsEmpty(holes, string.Join("\n", holes));
    }

    [Test]
    public void EveryStationIsReachedOnFootFromTheGate()
    {
        Vector3 gate = yard.transform.Find("Yard arrival").position;
        foreach (string id in works)
        {
            Vector3 entry = yard.transform.Find(id + " entry").position;
            // 정문 길로 올라가 가로길에서 꺾는다
            var turn = new Vector3(gate.x, gate.y, 1f);
            var front = new Vector3(entry.x, gate.y, 1f);
            AssertWalkable(gate, turn, id);
            AssertWalkable(turn, front, id);
            AssertWalkable(front, entry, id);
        }
    }

    // 의뢰별 맵은 맡은 구역만 열어 둔다
    [TestCase("WagonWorkYard", "LC-03")]
    [TestCase("ForgeWorkYard", "LC-04")]
    [TestCase("HorseWorkYard", "LC-05")]
    public void OnlyTheAcceptedStationCanBeEntered(string _map, string _open)
    {
        Object.DestroyImmediate(yard);
        yard = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Art/Training/" + _map + ".prefab"));
        Physics.SyncTransforms();
        List<Vector3> stands = Walk(yard.transform.Find(_open + " entry").position);
        foreach (string id in works)
        {
            // 구역 앞줄에서 안쪽으로 1m 넘게 들어간 자리가 있으면 들어간 것으로 본다
            Vector3 station = yard.transform.Find("Station " + id.Substring(4)).position;
            bool entered = stands.Any(_feet => Mathf.Abs(_feet.x - station.x) < 6.5f && _feet.z > station.z - 4.5f);
            Assert.AreEqual(id == _open, entered, _map + " " + id);
        }
    }

    private static List<Vector3> Walk(Vector3 _start)
    {
        const float cell = 0.25f;
        Vector3[] ways = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        var stands = new List<Vector3> { _start };
        for (int i = 0; i < stands.Count; i++)
        {
            foreach (Vector3 way in ways)
            {
                Vector3 next = stands[i] + way * cell;
                var key = new Vector2Int(Mathf.RoundToInt((next.x - _start.x) / cell), Mathf.RoundToInt((next.z - _start.z) / cell));
                if (!seen.Contains(key) && !Physics.CheckCapsule(next + Vector3.up * 0.4f, next + Vector3.up * 1.5f, 0.32f))
                {
                    seen.Add(key);
                    stands.Add(next);
                }
            }
            Assert.Less(stands.Count, 50000, "맵 밖으로 나간다");
        }
        return stands;
    }

    private static void AssertWalkable(Vector3 _from, Vector3 _to, string _id)
    {
        Vector3 way = _to - _from;
        bool blocked = Physics.CapsuleCast(_from + Vector3.up * 0.4f, _from + Vector3.up * 1.5f, 0.32f, way.normalized, out RaycastHit hit, way.magnitude);
        Assert.IsFalse(blocked, _id + " 가는 길이 막혔다: " + (blocked ? hit.collider.name : ""));
    }
}
