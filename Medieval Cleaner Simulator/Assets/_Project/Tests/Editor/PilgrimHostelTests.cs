using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 67번 남쪽 순례자 숙소에서 앞마당, 현관, 식당, 2층 침실, 부엌, 예배실을 걸어서 갈 수 있고, 벽과 바닥이 뚫리지 않으며, 모든 오염에 손이 닿아 맞는 도구로만 지워지고, 받침통의 흙물이 통에 비워지고, 가구가 겹치거나 떠 있지 않은지 확인한다.
public sealed class PilgrimHostelTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/PilgrimHostel_Test.unity";
    private const float CellArea = 0.12f * 0.12f;
    private const float Reach = 2.5f;
    private const float EyeHeight = 1.62f;
    private const float LoftFloor = 3.8f;
    private const int SurfaceCount = 76;
    private const int LitterCount = 20;
    private const int PullCount = 3;
    private const int StaffCount = 17;
    private const int ThresholdCount = 5;
    private const int BagCapacity = 10;
    private const int AimTurns = 8;
    private const float Lift = 0.05f;
    private static readonly float[] floors = { 0f, LoftFloor };
    private static readonly float[] aimDistances = { 0.75f, 1.1f, 1.4f };
    private static readonly Rect[] bounds =
    {
        new Rect(-19f, -16f, 38f, 21.6f), new Rect(-7.2f, -0.9f, 14.4f, 17.1f), new Rect(-14.7f, 5.4f, 7.5f, 10.8f), new Rect(7.2f, 5.4f, 6.5f, 10.8f)
    };

    // 구역마다 청소 도구를 쓸 수 있는 넓이가 남아야 한다
    private static readonly (string Name, Rect Area, float Floor, float FreeArea)[] rooms =
    {
        ("앞마당", new Rect(-18.7f, -15.7f, 37.4f, 15.2f), 0f, 390f),
        ("현관", new Rect(-7f, 0f, 14f, 5.5f), 0f, 36f),
        ("공동 식당", new Rect(-7f, 6f, 14f, 10f), 0f, 62f),
        ("2층 침실", new Rect(-7f, 0f, 14f, 6f), LoftFloor, 40f),
        ("부엌", new Rect(-14.5f, 6f, 7f, 10f), 0f, 36f),
        ("예배실", new Rect(7.5f, 6f, 6f, 10f), 0f, 28f)
    };

    [Test]
    public void SceneIsStandaloneAndComplete()
    {
        EditorSceneManager.OpenScene(TestScene);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
        Assert.IsNotNull(Object.FindAnyObjectByType<CharacterController>());
        foreach (MeshRenderer part in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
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
        EditorSceneManager.OpenScene(TestScene);
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        body.enabled = false;
        Physics.SyncTransforms();
        List<Vector3> spots = FieldMixTests.WalkableSpots(body.transform.position);
        Assert.IsTrue(spots.All(Inside), "맵 밖으로 걸어 나갈 수 있다");
        foreach (var room in rooms)
        {
            float area = spots.Count(_spot => Mathf.Abs(_spot.y - room.Floor) < 0.2f && room.Area.Contains(new Vector2(_spot.x, _spot.z))) * CellArea;
            Assert.GreaterOrEqual(area, room.FreeArea, room.Name);
        }
        QuestField field = Object.FindAnyObjectByType<QuestField>();
        Assert.AreEqual("67", field.LetterId);
        DirtSurface[] surfaces = (DirtSurface[])QuestCleanupDriver.Read(field, "surfaces");
        HandItem[] litter = (HandItem[])QuestCleanupDriver.Read(field, "litter");
        Assert.AreEqual(SurfaceCount, surfaces.Length);
        Assert.AreEqual(LitterCount, litter.Length);
        PullAway[] pulls = (PullAway[])QuestCleanupDriver.Read(field, "pulls");
        Assert.AreEqual(PullCount, pulls.Length);
        // 열 개마다 보따리로 묶이므로 남는 것이 없어야 한다
        Assert.AreEqual(0, litter.Length % BagCapacity);
        string[] dirty = surfaces.Select(_dirt => _dirt.gameObject).Concat(litter.Select(_item => _item.gameObject)).Concat(pulls.Select(_pull => _pull.gameObject)).Where(_target => !spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, _target.GetComponent<BoxCollider>().bounds.center, _target))).Select(_target => _target.name).ToArray();
        Assert.IsEmpty(dirty, "손이 닿지 않는다: " + string.Join(", ", dirty));
        // 조경 담당자가 쓸 자리도 가리지 않고 손이 닿아야 한다
        string[] missed = GameObject.Find("Cleaning spots").GetComponentsInChildren<Transform>().Skip(1).Where(_mark => !spots.Any(_spot => CanSee(_spot + Vector3.up * EyeHeight, _mark.position))).Select(_mark => _mark.name).ToArray();
        Assert.IsEmpty(missed, "손이 닿지 않는다: " + string.Join(", ", missed));
    }

    private static bool Inside(Vector3 _spot)
    {
        return bounds.Any(_area => _area.Contains(new Vector2(_spot.x, _spot.z)));
    }

    private static bool CanSee(Vector3 _eye, Vector3 _mark)
    {
        Vector3 way = _mark - _eye;
        return way.magnitude <= Reach && (!Physics.Raycast(_eye, way, out RaycastHit hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Vector3.Distance(hit.point, _mark) < 0.25f);
    }

    [Test]
    public void FurnitureNeitherOverlapsNorFloats()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        var problems = new List<string>();
        Transform furniture = GameObject.Find("Furniture").transform;
        Collider[] solids = furniture.GetComponentsInChildren<Collider>();
        Collider[] walls = GameObject.Find("Colliders").GetComponentsInChildren<Collider>();
        for (int i = 0; i < solids.Length; i++)
        {
            foreach (Collider other in solids.Skip(i + 1).Concat(walls).Where(_other => ItemOf(_other.transform, furniture) != ItemOf(solids[i].transform, furniture)))
            {
                if (Physics.ComputePenetration(solids[i], solids[i].transform.position, solids[i].transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.03f)
                {
                    problems.Add($"{solids[i].name} ↔ {other.name} {depth:F2}m");
                }
            }
        }
        string[] hung = { "Hostel sign" };
        foreach (Transform item in furniture)
        {
            if (hung.Contains(item.name))
            {
                continue;
            }
            Bounds box = item.GetComponent<Renderer>().bounds;
            Collider[] own = item.GetComponentsInChildren<Collider>();
            RaycastHit[] below = Physics.RaycastAll(new Vector3(box.center.x, box.min.y + 0.12f, box.center.z), Vector3.down, 0.6f).Where(_hit => !own.Contains(_hit.collider)).ToArray();
            // 탁자 위 소품은 탁자를 감싼 충돌체가 소품보다 높아 시작점을 덮는다
            bool resting = Physics.OverlapSphere(box.center, 0.02f).Any(_solid => !own.Contains(_solid) && _solid.transform.parent == furniture);
            float gap = below.Length == 0 ? 9f : 0.12f - below.Min(_hit => _hit.distance);
            if (!resting && Mathf.Abs(gap) > 0.04f)
            {
                problems.Add($"{item.name} 바닥과 {-gap:F2}m");
            }
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    // 오염끼리 겹치거나 가구 속에 묻히면 조준이 안 되거나 떠 보인다
    [Test]
    public void DirtNeitherOverlapsNorSinksIntoFurniture()
    {
        EditorSceneManager.OpenScene(TestScene);
        Physics.SyncTransforms();
        BoxCollider[] mess = Object.FindObjectsByType<FloorDirt>().Select(_dirt => _dirt.GetComponent<BoxCollider>()).Concat(QuestCleanupDriver.Litter().Select(_item => _item.GetComponent<BoxCollider>())).Concat(Object.FindObjectsByType<PullAway>().Select(_pull => _pull.GetComponent<BoxCollider>())).ToArray();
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
                if (!mess.Contains(solid) && !item.IsChildOf(solid.transform) && Physics.ComputePenetration(mess[i], item.position + Vector3.up * Lift, item.rotation, solid, solid.transform.position, solid.transform.rotation, out _, out float depth) && depth > 0.02f)
                {
                    faults.Add(mess[i].name + " -> " + solid.name);
                }
            }
        }
        Assert.IsEmpty(faults, string.Join(", ", faults));
    }

    // 오염 28곳의 개별 제한 시간과 씬 전환 여유 1분을 합산한다.
    [UnityTest, Timeout((int)(28 * QuestCleanupDriver.TimeLimit + 60) * 1000)]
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

    [UnityTest]
    public IEnumerator ScrapsAndShardsGoIntoBundles()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return PrepareManualAim();
        yield return CollectEvery();
        yield return new ExitPlayMode();
    }

    // 층에 맞춰 서서 줍는다
    private static IEnumerator CollectEvery()
    {
        object bag = QuestCleanupDriver.Read(QuestCleanupDriver.Hands(), "bag");
        PropertyInfo busy = bag.GetType().GetProperty("Busy", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        HandItem[] items = QuestCleanupDriver.Litter();
        Assert.AreEqual(LitterCount, items.Length);
        foreach (HandItem item in items)
        {
            Assert.IsTrue(AimFromClearSide(item.gameObject), item.name + ": 조준할 자리가 없다");
            QuestCleanupDriver.Use(true, true);
            Assert.IsTrue((bool)busy.GetValue(bag), "조준한 물건을 집지 못했다: " + item.name);
            yield return QuestCleanupDriver.FinishCollection(bag, busy);
            Assert.IsFalse(item.gameObject.activeSelf, item.name);
        }
        Assert.AreEqual(LitterCount / BagCapacity, Object.FindObjectsByType<HandItem>().Count(_item => _item.Kind == HandItem.EKind.Bundle));
    }

    private static bool CanAim(Vector3 _eye, Vector3 _point, GameObject _target)
    {
        return Physics.Raycast(_eye, _point - _eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.gameObject == _target;
    }

    // 오염마다 맞지 않는 도구 셋에는 그대로이고 맞는 도구로만 사라진다
    private static IEnumerator CleanEvery(string _tool)
    {
        yield return PrepareManualAim();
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

    // 물받이의 흙물은 옆의 통에 담긴다. 누르지 않으면 그대로다
    [UnityTest]
    public IEnumerator TrayWaterIsEmptiedIntoThePailByHand()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return PrepareManualAim();
        foreach (PullAway target in Object.FindObjectsByType<PullAway>())
        {
            Assert.IsTrue(AimFromClearSide(target.gameObject), target.name + ": 조준할 자리가 없다");
            QuestCleanupDriver.Use(true, false);
            Assert.AreEqual(0f, target.Progress, target.name);
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while (!target.IsCleared && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.Use(false, true);
                yield return null;
            }
            Assert.IsTrue(target.IsCleared, target.name);
        }
        Transform[] slops = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Where(_part => _part.name == "SlopWater").ToArray();
        Assert.AreEqual(PullCount, slops.Length);
        Assert.IsTrue(slops.All(_slop => _slop.gameObject.activeInHierarchy), "비운 흙물이 통에 담겨야 한다");
        yield return new ExitPlayMode();
    }

    // 지팡이마다 손잡이에 흙이 하나씩 묻고, 굳은 진흙은 문턱 위에, 흙물은 물받이 안에 있어야 한다
    [Test]
    public void GoalDirtLiesOnStaffsThresholdAndTrays()
    {
        EditorSceneManager.OpenScene(TestScene);
        FloorDirt[] stains = Object.FindObjectsByType<FloorDirt>();
        FloorDirt[] handles = stains.Where(_dirt => _dirt.name.StartsWith("Mud on a staff handle")).ToArray();
        Transform[] staffs = Object.FindObjectsByType<Transform>().Where(_part => _part.name.StartsWith("Pilgrim staff")).ToArray();
        Assert.AreEqual(StaffCount, staffs.Length);
        Assert.AreEqual(StaffCount, handles.Length);
        Assert.IsTrue(handles.All(_dirt => ToolOf(_dirt) == "Cloth"));
        Assert.IsTrue(staffs.All(_staff => handles.Count(_dirt => Vector3.Distance(_dirt.transform.position, _staff.position) < 0.01f) == 1), "지팡이마다 흙 하나");
        FloorDirt[] crusts = stains.Where(_dirt => _dirt.name.StartsWith("Dried mud")).ToArray();
        Bounds threshold = GameObject.Find("Threshold").GetComponent<Collider>().bounds;
        Assert.AreEqual(ThresholdCount, crusts.Length);
        Assert.IsTrue(crusts.All(_dirt => ToolOf(_dirt) == "Brush"));
        foreach (FloorDirt crust in crusts)
        {
            Assert.Less(Vector3.Distance(threshold.ClosestPoint(crust.transform.position), crust.transform.position), 0.02f, crust.name);
        }
        Bounds[] stands = Object.FindObjectsByType<MeshRenderer>().Where(_part => _part.name.StartsWith("Staff stand")).Select(_part => _part.bounds).ToArray();
        Assert.IsTrue(stands.All(_stand => Object.FindObjectsByType<PullAway>().Count(_pull => _stand.Contains(_pull.GetComponent<BoxCollider>().bounds.center)) == 1), "물받이마다 흙물 하나");
    }

    private static string ToolOf(FloorDirt _dirt)
    {
        return typeof(FloorDirt).GetProperty("RequiredTool", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_dirt).ToString();
    }

    // 둘레를 돌며 가리지 않는 쪽에 선다
    // 미리보기의 조작 복구가 끝난 뒤 실제 마우스 입력과 검사 조준을 분리한다.
    private static IEnumerator PrepareManualAim()
    {
        FirstPersonPlayer player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        double deadline = Time.realtimeSinceStartupAsDouble + QuestCleanupDriver.TimeLimit;
        while (!player.enabled && Time.realtimeSinceStartupAsDouble < deadline)
        {
            yield return null;
        }
        Assert.IsTrue(player.enabled, "숙소 로딩 완료 후 조작 복구");
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
    }

    private static bool AimFromClearSide(GameObject _target)
    {
        Vector3 point = _target.GetComponent<BoxCollider>().bounds.center;
        Transform view = QuestCleanupDriver.Hands().transform;
        Transform body = view.GetComponentInParent<FirstPersonPlayer>().transform;
        foreach (float floor in floors.Where(_floor => point.y > _floor - 0.2f && point.y < _floor + EyeHeight + 1.2f))
        {
            for (int step = 0; step < AimTurns * aimDistances.Length; step++)
            {
                int turn = step % AimTurns;
                Vector3 back = Quaternion.Euler(0f, 360f * turn / AimTurns, 0f) * Vector3.back;
                Vector3 eye = new Vector3(point.x, floor + EyeHeight, point.z) + back * aimDistances[step / AimTurns];
                if (CanAim(eye, point, _target))
                {
                    body.position += eye - view.position;
                    view.LookAt(point);
                    Physics.SyncTransforms();
                    return true;
                }
            }
        }
        return false;
    }

    // 투구처럼 충돌체를 여러 개로 나눈 가구는 한 물건으로 본다
    private static Transform ItemOf(Transform _part, Transform _furniture)
    {
        while (_part.parent != null && _part.parent != _furniture)
        {
            _part = _part.parent;
        }
        return _part;
    }

    // 플레이어의 실제 몸으로 앞마당에서 현관, 식당, 2층 침실, 부엌, 예배실까지 돌고, 벽과 난간으로 밀어 본다
    [UnityTest]
    public IEnumerator BodyWalksFromTheYardToTheBedroomAndStaysInside()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Vector3[] route =
        {
            new Vector3(0f, 0f, -10f), new Vector3(0f, 0f, -4f), new Vector3(0f, 0f, -1.4f), new Vector3(0f, 0f, 1.2f), new Vector3(0f, 0f, 3.4f), new Vector3(-3.2f, 0f, 3.6f), new Vector3(0f, 0f, 3.4f), new Vector3(4.2f, 0f, 3.4f), new Vector3(0f, 0f, 3.4f), new Vector3(0f, 0f, 6.9f), new Vector3(-1.6f, 0f, 7.3f), new Vector3(-1.6f, 0f, 13.9f), new Vector3(-4.6f, 0f, 14.1f), new Vector3(-6.3f, 0f, 13.2f), new Vector3(-6.3f, 0f, 12.2f), new Vector3(-6.3f, LoftFloor, 5.4f), new Vector3(-4.6f, LoftFloor, 4.9f), new Vector3(-1.6f, LoftFloor, 5.2f), new Vector3(4.6f, LoftFloor, 5.2f), new Vector3(4.8f, LoftFloor, 3.1f), new Vector3(4.6f, LoftFloor, 5.2f), new Vector3(-1.6f, LoftFloor, 5.2f), new Vector3(-6.3f, LoftFloor, 5.3f), new Vector3(-6.3f, 0f, 12.2f), new Vector3(-6.3f, 0f, 13.4f), new Vector3(-9.4f, 0f, 13.4f), new Vector3(-12.8f, 0f, 13.4f), new Vector3(-12.8f, 0f, 9.6f), new Vector3(-9.5f, 0f, 9.4f), new Vector3(-9.4f, 0f, 4.4f), new Vector3(-8.3f, 0f, 0.6f), new Vector3(-8f, 0f, -4f), new Vector3(-3f, 0f, -5.2f), new Vector3(-3.6f, 0f, -6.4f), new Vector3(-11.4f, 0f, -6.4f), new Vector3(-17.4f, 0f, -6.6f), new Vector3(-13.6f, 0f, -6.8f), new Vector3(-13.6f, 0f, -11.6f), new Vector3(-17.4f, 0f, -12f), new Vector3(-17.4f, 0f, -14.8f), new Vector3(-6f, 0f, -14.6f), new Vector3(0f, 0f, -14.4f), new Vector3(8f, 0f, -14.6f), new Vector3(17.6f, 0f, -14.6f), new Vector3(17.6f, 0f, -8.4f), new Vector3(12.2f, 0f, -8.4f), new Vector3(9f, 0f, -4.6f), new Vector3(10.5f, 0f, 1.5f), new Vector3(10.5f, 0f, 7.4f), new Vector3(10.5f, 0f, 13.6f), new Vector3(10.5f, 0f, 10f), new Vector3(8.3f, 0f, 10f), new Vector3(5.7f, 0f, 10f), new Vector3(5.5f, 0f, 14f), new Vector3(5.6f, 0f, 7.2f), new Vector3(1.7f, 0f, 7.2f), new Vector3(0f, 0f, 6.6f), new Vector3(0f, 0f, 3f), new Vector3(0f, 0f, -3f)
        };
        foreach (Vector3 goal in route)
        {
            Push(body, goal, 900);
            Vector3 left = goal - body.transform.position;
            Assert.Less(new Vector2(left.x, left.z).magnitude, 0.25f, $"{goal}에 닿지 못했다: {body.transform.position}");
            Assert.AreEqual(goal.y, body.transform.position.y, 0.15f, $"{goal}의 바닥 높이");
        }
        foreach (Vector3 start in route)
        {
            for (int angle = 0; angle < 360; angle += 30)
            {
                body.enabled = false;
                body.transform.position = start + Vector3.up * 0.05f;
                body.enabled = true;
                Push(body, start + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 40f, 260);
                Vector3 end = body.transform.position;
                Assert.IsTrue(Inside(end), $"{start}에서 {angle}도로 밀어 밖으로 나갔다: {end}");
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
}
