using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 08번 왕의 침실에서 모든 방을 걸어서 갈 수 있고 벽과 바닥이 뚫리지 않는지, 바닥과 가구의 오염, 호두 껍데기, 접시를 모두 치울 수 있는지 확인한다.
public sealed class KingBedchamberTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/KingBedchamber_Test.unity";
    private const float GridStep = 0.1f;
    private const float BodyRadius = 0.32f;
    private const float BodyHeight = 1.8f;
    private const float StepHeight = 0.3f;
    private const float Reach = 2.5f;
    private const float EyeHeight = 1.62f;
    private const int SurfaceCount = 64;
    private const int LitterCount = 30;
    private const float DaisHeight = 0.32f;
    private const int BagCapacity = 10;
    private const int AimTurns = 8;
    private const float Lift = 0.05f;
    private const float AimDistance = 0.75f;

    // 방마다 청소 도구를 쓸 수 있는 넓이가 남아야 한다
    private static readonly (string Name, Rect Area, float FreeArea)[] rooms =
    {
        ("침실", new Rect(-9f, 0f, 18f, 14f), 130f),
        ("서재", new Rect(-9f, -8.4f, 6.8f, 8f), 22f),
        ("응접실", new Rect(-1.8f, -8.4f, 10.8f, 8f), 40f),
        ("시종의 방", new Rect(9.4f, -8.4f, 7f, 14f), 45f),
        ("옷방", new Rect(9.4f, 6f, 7f, 8f), 25f),
        ("발코니", new Rect(-13f, 2.6f, 3.6f, 8.8f), 9f)
    };

    [Test]
    public void SceneIsStandaloneAndComplete()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
        Assert.IsNotNull(Object.FindAnyObjectByType<CharacterController>());
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>())
        {
            Assert.IsNotNull(part.GetComponent<MeshFilter>().sharedMesh, part.name);
            Assert.IsTrue(part.sharedMaterials.All(_material => _material != null && _material.shader.isSupported), part.name);
        }
        foreach (Transform item in Object.FindObjectsByType<Transform>())
        {
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject), item.name);
        }
    }

    [Test]
    public void EveryRoomIsReachableWithSpaceToClean()
    {
        List<Vector3> spots = Walk();
        foreach (var room in rooms)
        {
            float area = spots.Count(_spot => room.Area.Contains(new Vector2(_spot.x, _spot.z))) * GridStep * GridStep;
            Assert.GreaterOrEqual(area, room.FreeArea, room.Name);
        }
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        Assert.AreEqual("08", field.LetterId);
        DirtSurface[] surfaces = (DirtSurface[])QuestCleanupDriver.Read(field, "surfaces");
        HandItem[] litter = (HandItem[])QuestCleanupDriver.Read(field, "litter");
        Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.UI.Text>().Count(_text => _text.text == "왕의 침실"));
        Assert.AreEqual(SurfaceCount, surfaces.Length);
        Assert.AreEqual(LitterCount, litter.Length);
        // 열 개마다 보따리로 묶이므로 남는 것이 없어야 한다
        Assert.AreEqual(0, litter.Length % BagCapacity);
        CollectionAssert.AllItemsAreNotNull(surfaces);
        CollectionAssert.AllItemsAreNotNull(litter);
        // 치울 것은 모두 걸어서 간 자리에서 가리지 않고 조준할 수 있어야 한다
        GameObject plate = GameObject.Find("Crest plate under the pillow");
        foreach (GameObject target in surfaces.Select(_dirt => _dirt.gameObject).Concat(litter.Select(_item => _item.gameObject)).Append(plate))
        {
            Vector3 point = target.GetComponent<BoxCollider>().bounds.center;
            Assert.IsTrue(spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, point, target)), target.name);
        }
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, GameObject _target)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _target;
    }

    // 오염끼리 겹치거나 가구 속에 묻히면 조준이 안 되거나 떠 보인다
    [Test]
    public void DirtNeitherOverlapsNorSinksIntoFurniture()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        BoxCollider[] mess = Object.FindObjectsByType<FloorDirt>().Select(_dirt => _dirt.GetComponent<BoxCollider>()).Concat(QuestCleanupDriver.Litter().Select(_item => _item.GetComponent<BoxCollider>())).ToArray();
        List<string> faults = new List<string>();
        for (int i = 0; i < mess.Length; i++)
        {
            Transform item = mess[i].transform;
            for (int j = i + 1; j < mess.Length; j++)
            {
                if (Physics.ComputePenetration(mess[i], item.position, item.rotation, mess[j], mess[j].transform.position, mess[j].transform.rotation, out _, out float overlap) && overlap > 0.005f)
                {
                    faults.Add(mess[i].name + " / " + mess[j].name);
                }
            }
            foreach (Collider solid in Physics.OverlapSphere(mess[i].bounds.center, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                // 받치고 있는 바닥과 상판은 빼고, 옆에서 파고든 것만 본다
                if (!mess.Contains(solid) && Physics.ComputePenetration(mess[i], item.position + Vector3.up * Lift, item.rotation, solid, solid.transform.position, solid.transform.rotation, out _, out float depth) && depth > 0.02f)
                {
                    faults.Add(mess[i].name + " -> " + solid.name);
                }
            }
        }
        Assert.IsEmpty(faults, string.Join(", ", faults));
    }

    [UnityTest]
    public IEnumerator BroomStainsYieldOnlyToTheirTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CleanEvery("Broom");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator MopStainsYieldOnlyToTheirTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CleanEvery("Mop");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator BrushStainsYieldOnlyToTheirTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CleanEvery("Brush");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ClothStainsYieldOnlyToTheirTool()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CleanEvery("Cloth");
        yield return new ExitPlayMode();
    }

    // 오염마다 맞지 않는 도구 셋에는 그대로이고 맞는 도구로만 사라진다
    private static IEnumerator CleanEvery(string _tool)
    {
        // 시험은 카메라만 옮기므로 입구에 남은 몸통이 조준을 가리지 않게 끈다
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        string[] tools = { "Broom", "Mop", "Brush", "Cloth" };
        FloorDirt[] stains = Object.FindObjectsByType<FloorDirt>().Where(_dirt => ToolOf(_dirt) == _tool).ToArray();
        Assert.IsNotEmpty(stains);
        foreach (FloorDirt stain in stains)
        {
            Assert.IsTrue(AimFromClearSide(stain.gameObject), stain.name + ": 조준할 자리가 없다");
            foreach (string other in tools.Where(_other => _other != _tool))
            {
                QuestCleanupDriver.CleanWith(other);
                yield return null;
                Assert.AreEqual(0f, QuestCleanupDriver.ProgressOf(stain), stain.name + ": " + other + "에 반응하면 안 된다");
            }
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (stain.gameObject.activeSelf && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.CleanWith(_tool);
                yield return null;
            }
            Assert.IsFalse(stain.gameObject.activeSelf, stain.name);
        }
    }

    private static string ToolOf(FloorDirt _dirt)
    {
        return typeof(FloorDirt).GetProperty("RequiredTool", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_dirt).ToString();
    }

    // 둘레를 돌며 가리지 않는 쪽에 선다
    private static bool AimFromClearSide(GameObject _target)
    {
        Vector3 point = _target.GetComponent<BoxCollider>().bounds.center;
        Transform view = QuestCleanupDriver.Hands().transform;
        Transform body = view.GetComponentInParent<FirstPersonPlayer>().transform;
        float floor = Mathf.Min(point.y, DaisHeight);
        for (int turn = 0; turn < AimTurns; turn++)
        {
            Vector3 back = Quaternion.Euler(0f, 360f * turn / AimTurns, 0f) * Vector3.back;
            Vector3 eye = new Vector3(point.x, floor + EyeHeight, point.z) + back * AimDistance;
            if (CanAim(eye, point, _target))
            {
                body.position += eye - view.position;
                view.LookAt(point);
                Physics.SyncTransforms();
                return true;
            }
        }
        return false;
    }

    [UnityTest]
    public IEnumerator ShellsAndFeathersGoIntoBundles()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return QuestCleanupDriver.CollectAll(AimDistance);
        yield return new ExitPlayMode();
    }

    // 베개 밑 접시를 들어 찬장의 빈 가운데 칸에 내려놓는다
    [UnityTest]
    public IEnumerator PlateGoesBackOnTheEmptyShelf()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        HandItem plate = GameObject.Find("Crest plate under the pillow").GetComponent<HandItem>();
        Transform shelf = GameObject.Find("Empty shelf for the crest plate").transform;
        Vector3 eye = new Vector3(shelf.position.x + 0.95f, EyeHeight, shelf.position.z);
        plate.Hold(QuestCleanupDriver.Hands().transform);
        Assert.IsTrue(Physics.Raycast(eye, shelf.position + Vector3.right * 0.03f - eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
        Assert.AreEqual("Royal plate cupboard", hit.collider.name);
        // 접시를 어느 쪽으로 돌려 들었어도 놓을 수 있어야 한다
        foreach (float turn in new[] { 45f, 15f, 30f, 0f })
        {
            Assert.IsTrue(plate.Preview(hit, turn), "빈 칸에 놓을 수 있어야 한다: " + turn);
        }
        Assert.IsTrue(plate.TryPlace(hit));
        Assert.AreEqual(shelf.position.y, plate.transform.position.y, 0.03f);
        Assert.Less(Vector3.Distance(shelf.position, plate.transform.position), 0.2f);
        yield return new ExitPlayMode();
    }

    [Test]
    public void FurnitureNeitherOverlapsNorFloats()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Transform furniture = GameObject.Find("Furniture").transform;
        var problems = new List<string>();
        Collider[] solids = furniture.GetComponentsInChildren<Collider>();
        Collider[] walls = GameObject.Find("Colliders").GetComponentsInChildren<Collider>().Where(_wall => !_wall.name.StartsWith("Dais") && _wall.name != "Floor").ToArray();
        for (int i = 0; i < solids.Length; i++)
        {
            foreach (Collider other in solids.Skip(i + 1).Concat(walls).Where(_other => _other.transform != solids[i].transform))
            {
                if (Physics.ComputePenetration(solids[i], solids[i].transform.position, solids[i].transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.03f)
                {
                    problems.Add($"{solids[i].name} ↔ {other.name} {depth:F2}m");
                }
            }
        }
        foreach (Transform item in furniture)
        {
            // 초상화는 벽에 걸려 있고, 접시는 이불 위에 놓여 있다
            if (item.name == "Portrait of the king" || item.name == "Crest plate" || item.name == "Hearth fire")
            {
                continue;
            }
            Bounds bounds = item.GetComponent<Renderer>().bounds;
            Collider[] own = item.GetComponentsInChildren<Collider>();
            RaycastHit[] below = Physics.RaycastAll(new Vector3(bounds.center.x, bounds.min.y + 0.12f, bounds.center.z), Vector3.down, 0.6f).Where(_hit => !own.Contains(_hit.collider)).ToArray();
            float gap = below.Length == 0 ? 9f : 0.12f - below.Min(_hit => _hit.distance);
            if (Mathf.Abs(gap) > 0.04f)
            {
                problems.Add($"{item.name} 바닥과 {-gap:F2}m");
            }
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // 플레이어의 실제 몸으로 모든 방을 돌고, 벽과 난간으로 밀어 본다
    [UnityTest]
    public IEnumerator BodyWalksThroughEveryRoomAndStaysInside()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Vector3[] route =
        {
            new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, 1.5f), new Vector3(0f, 0f, 8f), new Vector3(0f, 0.32f, 9.7f), new Vector3(2.3f, 0.32f, 10.6f), new Vector3(2.3f, 0.32f, 12.6f), new Vector3(2.3f, 0.32f, 10.6f),
            new Vector3(4.6f, 0f, 9.5f), new Vector3(7.4f, 0f, 11f), new Vector3(10.8f, 0f, 11f), new Vector3(11.6f, 0f, 7.5f), new Vector3(11.6f, 0f, 4.4f), new Vector3(11.4f, 0f, 2.6f), new Vector3(7.6f, 0f, 2.6f), new Vector3(11.2f, 0f, 2.6f),
            new Vector3(11.4f, 0f, -4.4f), new Vector3(6.6f, 0f, -3f), new Vector3(3.6f, 0f, -2.6f), new Vector3(0f, 0f, -4.4f), new Vector3(-3.6f, 0f, -4f), new Vector3(-5.6f, 0f, -2.2f), new Vector3(-5.6f, 0f, 1.6f), new Vector3(-6.4f, 0f, 7f), new Vector3(-11f, 0f, 7f)
        };
        foreach (Vector3 goal in route)
        {
            Push(body, goal, 900);
            Vector3 left = goal - body.transform.position;
            Assert.Less(new Vector2(left.x, left.z).magnitude, 0.25f, $"{goal}에 닿지 못했다: {body.transform.position}");
            Assert.AreEqual(goal.y, body.transform.position.y, 0.12f, $"{goal}의 바닥 높이");
        }
        Vector3 balcony = body.transform.position;
        foreach (Vector3 start in route.Append(balcony))
        {
            for (int angle = 0; angle < 360; angle += 30)
            {
                body.enabled = false;
                body.transform.position = start + Vector3.up * 0.05f;
                body.enabled = true;
                Push(body, start + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 40f, 260);
                Vector3 end = body.transform.position;
                Assert.IsTrue(rooms.Any(_room => new Rect(_room.Area.x - 0.6f, _room.Area.y - 0.6f, _room.Area.width + 1.2f, _room.Area.height + 1.2f).Contains(new Vector2(end.x, end.z))), $"{start}에서 {angle}도로 밀어 밖으로 나갔다: {end}");
                Assert.Greater(end.y, -0.1f, $"{start}에서 {angle}도로 밀어 떨어졌다: {end}");
            }
        }
        yield return new ExitPlayMode();
    }

    private static void Push(CharacterController _body, Vector3 _goal, int _steps)
    {
        for (int i = 0; i < _steps; i++)
        {
            Vector3 way = _goal - _body.transform.position;
            way.y = 0f;
            if (way.magnitude < 0.1f)
            {
                return;
            }
            _body.Move(way.normalized * Mathf.Min(0.08f, way.magnitude) + Vector3.down * 0.08f);
        }
    }

    // 시작 위치에서 걸어서 닿는 자리를 모두 찾는다. 단을 오르내릴 수 있게 바닥 높이를 함께 본다
    private static List<Vector3> Walk()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        Collider body = Object.FindAnyObjectByType<CharacterController>();
        Vector3 start = body.transform.position;
        body.enabled = false;
        var spots = new List<Vector3>();
        var heights = new Dictionary<Vector2Int, float> { { Vector2Int.zero, start.y } };
        var queue = new Queue<Vector2Int>(heights.Keys);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            Vector3 spot = start + new Vector3(cell.x * GridStep, 0f, cell.y * GridStep);
            if (!Physics.Raycast(new Vector3(spot.x, heights[cell] + StepHeight, spot.z), Vector3.down, out RaycastHit floor, StepHeight * 2f + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            spot.y = floor.point.y;
            Vector3 low = spot + Vector3.up * (BodyRadius + StepHeight);
            Vector3 high = spot + Vector3.up * (BodyHeight - BodyRadius);
            if (Physics.CheckCapsule(low, high, BodyRadius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                continue;
            }
            spots.Add(spot);
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                if (heights.TryAdd(cell + side, spot.y))
                {
                    queue.Enqueue(cell + side);
                }
            }
            Assert.Less(spots.Count, 70000, "맵 밖으로 나갈 수 있다");
        }
        return spots;
    }
}
