using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 의뢰 34번 수확제 포도 압착장에서 마당, 포도밭, 압착실, 시음방, 지하 저장고를 걸어서 갈 수 있고, 벽과 바닥이 뚫리지 않으며, 모든 오염에 손이 닿아 맞는 도구로만 지워지고, 가구가 겹치거나 떠 있지 않은지 확인한다.
public sealed class HarvestPressTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/HarvestPress_Test.unity";
    private const float CellArea = 0.12f * 0.12f;
    private const float Reach = 2.5f;
    private const float EyeHeight = 1.62f;
    private const float CellarFloor = -2.6f;
    private const int SurfaceCount = 75;
    private const int LitterCount = 20;
    private const int BagCapacity = 10;
    private const int AimTurns = 8;
    private const float AimDistance = 0.75f;
    private const float Lift = 0.05f;
    private static readonly Rect[] bounds =
    {
        new Rect(-20.9f, -12.9f, 36f, 13.3f), new Rect(-9.3f, -0.4f, 21.7f, 12.8f), new Rect(9.2f, 7f, 12.6f, 9.8f)
    };

    // 구역마다 청소 도구를 쓸 수 있는 넓이가 남아야 한다
    private static readonly (string Name, Rect Area, float Floor, float FreeArea)[] rooms =
    {
        ("마당", new Rect(-9.4f, -12.3f, 24f, 12f), 0f, 150f),
        ("포도밭", new Rect(-20.3f, -12.3f, 10.9f, 12f), 0f, 55f),
        ("압착실", new Rect(-9f, 0f, 14f, 12f), 0f, 65f),
        ("시음방", new Rect(5.4f, 0f, 6.6f, 6.5f), 0f, 12f),
        ("저장고", new Rect(9.6f, 7.4f, 11.8f, 9f), CellarFloor, 45f)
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
        Assert.AreEqual("34", field.LetterId);
        DirtSurface[] surfaces = (DirtSurface[])QuestCleanupDriver.Read(field, "surfaces");
        HandItem[] litter = (HandItem[])QuestCleanupDriver.Read(field, "litter");
        Assert.AreEqual(SurfaceCount, surfaces.Length);
        Assert.AreEqual(LitterCount, litter.Length);
        // 열 개마다 보따리로 묶이므로 남는 것이 없어야 한다
        Assert.AreEqual(0, litter.Length % BagCapacity);
        string[] dirty = surfaces.Select(_dirt => _dirt.gameObject).Concat(litter.Select(_item => _item.gameObject)).Where(_target => !spots.Any(_spot => CanAim(_spot + Vector3.up * EyeHeight, _target.GetComponent<BoxCollider>().bounds.center, _target))).Select(_target => _target.name).ToArray();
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
            foreach (Collider other in solids.Skip(i + 1).Concat(walls).Where(_other => _other.transform != solids[i].transform))
            {
                if (Physics.ComputePenetration(solids[i], solids[i].transform.position, solids[i].transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > 0.03f)
                {
                    problems.Add($"{solids[i].name} ↔ {other.name} {depth:F2}m");
                }
            }
        }
        string[] hung = { "Harvest wreath", "Pomace shovel" };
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

    [UnityTest]
    public IEnumerator StalksAndShardsGoIntoBundles()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        yield return CollectEvery();
        yield return new ExitPlayMode();
    }

    // 저장고의 쓰레기는 바닥이 0보다 낮아 층에 맞춰 서서 줍는다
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
            float limit = Time.realtimeSinceStartup + QuestCleanupDriver.TimeLimit;
            while ((bool)busy.GetValue(bag) && Time.realtimeSinceStartup < limit)
            {
                QuestCleanupDriver.Call(bag, "Tick");
                yield return null;
            }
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

    // 작은 솔은 바닥의 오염에만 앉는다. 파인 배수로와 저장고도 바닥으로 알아보고, 압착판은 서서 긁는다
    [UnityTest]
    public IEnumerator BrushCrouchesForDrainsButNotForThePress()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<CharacterController>().enabled = false;
        ToolWheel wheel = QuestCleanupDriver.Hands().GetComponent<ToolWheel>();
        foreach (FloorDirt stain in Object.FindObjectsByType<FloorDirt>().Where(_dirt => ToolOf(_dirt) == "Brush"))
        {
            Assert.IsTrue(AimFromClearSide(stain.gameObject), stain.name);
            Assert.AreEqual(!stain.name.StartsWith("Pressed"), (bool)QuestCleanupDriver.Call(wheel, "IsOnFloor", stain), stain.name);
        }
        yield return new ExitPlayMode();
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
        // 배수로 바닥(-0.1)은 1층이고, 그보다 낮으면 저장고다
        float floor = point.y < -0.3f ? CellarFloor : 0f;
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

    // 플레이어의 실제 몸으로 마당에서 포도밭, 압착실, 시음방, 저장고까지 돌고, 벽과 난간으로 밀어 본다
    [UnityTest]
    public IEnumerator BodyWalksDownToTheCellarAndStaysInside()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        CharacterController body = Object.FindAnyObjectByType<CharacterController>();
        Vector3[] route =
        {
            new Vector3(-2f, 0f, -7f), new Vector3(3f, 0f, -6.2f), new Vector3(3.2f, 0f, -11.6f), new Vector3(9.5f, 0f, -11.6f), new Vector3(3.2f, 0f, -11.6f), new Vector3(3.2f, 0f, -6f), new Vector3(11.6f, 0f, -6f), new Vector3(3f, 0f, -4.4f), new Vector3(-3f, 0f, -6.6f), new Vector3(-11f, 0f, -6.6f), new Vector3(-11f, 0f, -9.1f), new Vector3(-19f, 0f, -9.1f), new Vector3(-11f, 0f, -9.1f), new Vector3(-11f, 0f, -3.9f), new Vector3(-19f, 0f, -3.9f), new Vector3(-11f, 0f, -3.9f), new Vector3(-10.6f, 0f, -1.1f), new Vector3(-9.8f, 0f, -3.9f), new Vector3(-3f, 0f, -6.6f), new Vector3(-2.6f, 0f, -3f), new Vector3(-2.6f, 0f, 1.6f), new Vector3(-5.4f, 0f, 3.4f), new Vector3(-4.4f, 0f, 5.6f), new Vector3(-4.4f, 0f, 8.6f), new Vector3(-4.6f, 0f, 11f), new Vector3(-4.4f, 0f, 8.6f), new Vector3(-4.4f, 0f, 5.6f), new Vector3(-1.2f, 0f, 3.4f), new Vector3(0.7f, 0f, 5.6f), new Vector3(0.7f, 0f, 9.4f), new Vector3(0.7f, 0f, 5.6f), new Vector3(1.2f, 0f, 3.4f), new Vector3(3.9f, 0f, 3.3f), new Vector3(6.3f, 0f, 3.2f), new Vector3(6.3f, 0f, 5.2f), new Vector3(6.3f, 0f, 1.82f), new Vector3(10.6f, 0f, 1.82f), new Vector3(10.6f, 0f, -2.2f), new Vector3(10.6f, 0f, 1.82f), new Vector3(6.3f, 0f, 1.82f), new Vector3(6.3f, 0f, 3.2f), new Vector3(3.9f, 0f, 3.3f), new Vector3(3.7f, 0f, 4.9f), new Vector3(3.75f, 0f, 8.4f), new Vector3(4.5f, 0f, 9.7f), new Vector3(10.4f, CellarFloor, 9.7f), new Vector3(11.4f, CellarFloor, 10.4f), new Vector3(12.3f, CellarFloor, 9.6f), new Vector3(18.0f, CellarFloor, 10.0f), new Vector3(18.4f, CellarFloor, 11.9f), new Vector3(18.0f, CellarFloor, 13.7f), new Vector3(12.3f, CellarFloor, 14.0f), new Vector3(12.0f, CellarFloor, 12.0f), new Vector3(10.6f, CellarFloor, 9.7f), new Vector3(4.5f, 0f, 9.7f)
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
                Assert.Greater(end.y, CellarFloor - 0.1f, $"{start}에서 {angle}도로 밀어 떨어졌다: {end}");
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
