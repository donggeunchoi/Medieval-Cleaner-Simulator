using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 가구에 올라가 점프해도 천장과 벽을 뚫고 맵 밖으로 나갈 수 없는지 검사한다
public sealed class MapBoundaryTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const float Radius = 0.32f;
    private const float Height = 1.8f;
    private const float JumpHeight = 1.2f;
    private const float StepHeight = 0.28f;
    private const float JumpDistance = 2.6f;
    private const float Skin = 0.03f;
    private static readonly Vector3[] ways = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };

    [Test]
    public void NoPlaceLetsThePlayerJumpOutOfTheMap()
    {
        GameObject[] roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        foreach (CharacterController body in roots.SelectMany(_root => _root.GetComponentsInChildren<CharacterController>(true)))
        {
            body.enabled = false;
        }
        var home = (Transform)Reference(roots.SelectMany(_root => _root.GetComponentsInChildren<WorkCycle>(true)).Single(), "boardReturn");
        HomeEntrance entrance = roots.SelectMany(_root => _root.GetComponentsInChildren<HomeEntrance>(true)).Single();
        var village = (Transform)Reference(entrance, "outsideArrival");
        var shop = (GameObject)Reference(entrance, "shop");
        var counter = (Transform)Reference(entrance, "shopArrival");
        var holes = new List<string>();
        Physics.SyncTransforms();
        Explore("집", home.position, 0.2f, holes);
        Explore("마을", village.position, 0.5f, holes);
        shop.SetActive(true);
        Physics.SyncTransforms();
        Explore("상점", counter.position, 0.2f, holes);
        shop.SetActive(false);
        foreach (QuestField field in roots.SelectMany(_root => _root.GetComponentsInChildren<QuestField>(true)))
        {
            field.gameObject.SetActive(true);
            Physics.SyncTransforms();
            Explore(field.LetterId, field.Entry.position, 0.2f, holes);
            field.gameObject.SetActive(false);
        }
        Assert.IsEmpty(holes, string.Join("\n", holes));
    }

    // 걷기와 점프로 닿는 자리를 넓혀 가며, 발밑에 바닥이 없는 곳으로 나가면 기록한다
    private static void Explore(string _place, Vector3 _start, float _cell, List<string> _holes)
    {
        const float levelHeight = 0.15f;
        Vector3Int Key(Vector3 _point) => Vector3Int.RoundToInt(new Vector3((_point.x - _start.x) / _cell, (_point.y - _start.y) / levelHeight, (_point.z - _start.z) / _cell));
        var stands = new HashSet<Vector3Int> { Key(_start) };
        var air = new Dictionary<Vector3Int, int>();
        var open = new Queue<Vector3>();
        var wave = new Queue<(Vector3 point, int left)>();
        open.Enqueue(_start);
        while (open.Count > 0)
        {
            Vector3 feet = open.Dequeue();
            float rise = JumpHeight;
            if (Physics.SphereCast(feet + Vector3.up * (Height - Radius), Radius - Skin, Vector3.up, out RaycastHit ceiling, JumpHeight, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                rise = Mathf.Max(Skin, ceiling.distance - Skin);
            }
            wave.Enqueue((feet + Vector3.up * StepHeight, 1));
            wave.Enqueue((feet + Vector3.up * rise, Mathf.CeilToInt(JumpDistance / _cell)));
            while (wave.Count > 0)
            {
                var (point, left) = wave.Dequeue();
                foreach (Vector3 way in ways)
                {
                    Vector3 next = point + way * _cell;
                    Vector3Int key = Key(next);
                    if (left == 0 || (air.TryGetValue(key, out int best) && best >= left - 1) || !CanMove(point, way, _cell))
                    {
                        continue;
                    }
                    air[key] = left - 1;
                    wave.Enqueue((next, left - 1));
                    if (!Physics.SphereCast(next + Vector3.up * Radius, Radius - Skin, Vector3.down, out RaycastHit floor, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        _holes.Add($"{_place}: {feet}에서 점프하면 {next}에서 맵 밖으로 떨어진다");
                        return;
                    }
                    Vector3 land = next + Vector3.down * Mathf.Max(0f, floor.distance - Skin);
                    if (stands.Add(Key(land)))
                    {
                        open.Enqueue(land);
                    }
                }
            }
        }
        Assert.Greater(stands.Count, 100, _place + ": 입장 위치에서 걸어 나가지 못한다");
    }

    private static bool CanMove(Vector3 _from, Vector3 _way, float _distance)
    {
        Vector3 low = _from + Vector3.up * (Radius + Skin);
        Vector3 high = _from + Vector3.up * (Height - Radius);
        return !Physics.CapsuleCast(low, high, Radius - Skin, _way, _distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !Physics.CheckCapsule(low + _way * _distance, high + _way * _distance, Radius - Skin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // 실제 이동 코드로 가구 위에서 모든 방향으로 계속 뛰어 본다
    [UnityTest]
    public IEnumerator JumpingOnHomeFurniture_StaysUnderTheCeiling()
    {
        const int directions = 16;
        const int frameRate = 60;
        const int frames = 5 * frameRate;
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        // 첫 아침 연출이 플레이어를 움직이지 않게 멈춘다
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var body = player.GetComponent<CharacterController>();
        MethodInfo move = typeof(FirstPersonPlayer).GetMethod("Move", BindingFlags.Instance | BindingFlags.NonPublic);
        player.enabled = false;
        Time.captureDeltaTime = 1f / frameRate;
        yield return null;
        yield return null;
        Transform room = GameObject.Find("CottageInterior").transform;
        Bounds ceiling = room.Find("Ceiling").GetComponent<Renderer>().bounds;
        Bounds floor = room.Find("Boards").GetComponent<Renderer>().bounds;
        foreach (string furniture in new[] { "Bed", "Dining table", "Trunk", "Log stack" })
        {
            Bounds top = room.Find(furniture).GetComponent<Collider>().bounds;
            for (int i = 0; i < directions; i++)
            {
                body.enabled = false;
                player.transform.SetPositionAndRotation(new Vector3(top.center.x, top.max.y + 0.05f, top.center.z), Quaternion.Euler(0f, 360f * i / directions, 0f));
                body.enabled = true;
                for (int frame = 0; frame < frames; frame++)
                {
                    move.Invoke(player, new object[] { Vector2.up, true, true, false });
                    Vector3 feet = player.transform.position;
                    Assert.Less(feet.y + Height, ceiling.max.y, $"{furniture}에서 {i}번 방향으로 뛰면 천장을 뚫는다");
                    Assert.Greater(feet.y, floor.min.y - 0.1f, $"{furniture}에서 {i}번 방향으로 뛰면 집 밖으로 떨어진다");
                }
            }
        }
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static Object Reference(Object _owner, string _field)
    {
        return new SerializedObject(_owner).FindProperty(_field).objectReferenceValue;
    }
}
