using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 던진 보따리가 끼거나 맵을 벗어나지 않고 언제나 다시 집을 수 있는 자리에 놓이는지 실제 물리로 검사한다
public sealed class BundleThrowTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string PlayerScene = "Assets/_Project/Scenes/TestScenes/Player_Test.unity";
    private const string BundlePath = "Assets/_Project/Prefabs/Interaction/TrashBundle.prefab";
    private const float Reach = 2f;
    private const float FrameTime = 0.02f;
    private const int FrameLimit = 1500;
    private static readonly Vector3 arena = new Vector3(300f, 100f, 300f);

    [UnityTest]
    public IEnumerator ShortPressDrops_LongPressThrows()
    {
        EditorSceneManager.OpenScene(PlayerScene);
        yield return new EnterPlayMode();
        yield return null;
        Begin();
        Build(Vector3.down * 0.5f, new Vector3(30f, 1f, 30f));
        Stand(arena, 0f, 0f);
        yield return null;

        HandItem bundle = PickUpNew();
        ChargeThrow(true, true);
        ChargeThrow(false, false);
        Assert.IsNull(Held(), "짧게 눌렀는데 내려놓지 않았다");
        Assert.Less(Flat(bundle.transform.position - arena), 1.6f, "내려놓기가 멀리 날아갔다");

        float weak = 0f;
        foreach (int frames in new[] { 15, 80 })
        {
            bundle = PickUpNew();
            ChargeThrow(true, true);
            for (int i = 0; i < frames; i++)
            {
                ChargeThrow(false, true);
            }
            ChargeThrow(false, false);
            Assert.IsNull(Held(), "길게 눌렀다 뗐는데 던지지 않았다");
            Assert.IsTrue(InFlight(bundle));
            yield return Settle(new[] { bundle });
            float distance = Flat(bundle.transform.position - arena);
            Debug.Log($"던진 거리 {frames}프레임 {distance:F2}m");
            Assert.Greater(distance, weak + 1f, "오래 누를수록 멀리 가야 한다");
            Assert.IsNull(Problem(bundle, false));
            weak = distance;
        }
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator UnreachablePlaces_ReturnBundleInsideTheMap()
    {
        EditorSceneManager.OpenScene(PlayerScene);
        yield return new EnterPlayMode();
        yield return null;
        Begin();
        // 앞쪽 담 너머에 바닥이 있고, 오른쪽은 바닥이 끊긴 낭떠러지다
        Build(new Vector3(0f, -0.5f, 0f), new Vector3(6f, 1f, 6f));
        Build(new Vector3(0f, 0.9f, 3f), new Vector3(6f, 1.8f, 0.1f));
        Build(new Vector3(0f, -0.5f, 8f), new Vector3(6f, 1f, 9f));
        // 왼쪽 두 벽 사이는 보따리만 들어가고 사람은 못 들어가는 틈이다
        Build(new Vector3(-2.2f, 1f, -1f), new Vector3(1.6f, 2f, 0.8f));
        Build(new Vector3(-2.2f, 1f, 0.25f), new Vector3(1.6f, 2f, 0.8f));

        foreach (var (name, yaw, pitch) in new[] { ("담 너머", 0f, -35f), ("낭떠러지", 90f, -20f) })
        {
            Stand(arena, yaw, pitch);
            yield return null;
            HandItem bundle = PickUpNew();
            Throw(1f);
            Assert.IsNull(Held(), name);
            float outside = 0f;
            for (int i = 0; i < FrameLimit && InFlight(bundle); i++)
            {
                Vector3 at = bundle.transform.position - arena;
                outside = Mathf.Max(outside, at.x, at.z);
                yield return null;
            }
            Assert.Greater(outside, 3f, name + ": 시험용 보따리가 경계를 넘지 않았다");
            Vector3 rest = bundle.transform.position - arena;
            Assert.Less(Mathf.Max(Mathf.Abs(rest.x), Mathf.Abs(rest.z)), 3f, name + ": 맵 밖에 남았다");
            Assert.IsNull(Problem(bundle, false), name);
        }

        // 틈의 안쪽 끝에 떨어진 경우
        Stand(arena + new Vector3(1f, 0f, 1.5f), 0f, 0f);
        yield return null;
        HandItem stuck = PickUpNew();
        Throw(0f);
        var body = stuck.GetComponent<Rigidbody>();
        body.position = arena + new Vector3(-2.7f, 0.3f, -0.375f);
        body.rotation = Quaternion.identity;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        yield return Settle(new[] { stuck });
        Assert.IsNull(Problem(stuck, false));
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ThrowingIntoCart_LoadsBundle()
    {
        EditorSceneManager.OpenScene(PlayerScene);
        yield return new EnterPlayMode();
        yield return null;
        Begin();
        HandItem cart = Object.FindObjectsByType<HandItem>(FindObjectsSortMode.None).Single(_item => _item.Kind == HandItem.EKind.Cart);
        Bounds bed = cart.GetComponent<Collider>().bounds;
        HandItem bundle = PickUpNew();
        Throw(0f);
        var body = bundle.GetComponent<Rigidbody>();
        body.position = new Vector3(bed.center.x, bed.max.y + 0.6f, bed.center.z);
        body.linearVelocity = Vector3.zero;
        yield return Settle(new[] { bundle });
        var cargo = (Transform)typeof(HandItem).GetField("cargo", Hidden).GetValue(cart);
        Assert.AreSame(cargo, bundle.transform.parent, "수레에 실리지 않았다");
        Assert.IsFalse(bundle.GetComponent<BoxCollider>().enabled);
        Assert.IsTrue(bundle.GetComponent<Rigidbody>().isKinematic);
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EveryQuestField_KeepsThrownBundlesReachable()
    {
        const int directions = 8;
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        Begin();
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        WorkCycle cycle = Object.FindAnyObjectByType<WorkCycle>();
        cycle.enabled = false;
        foreach (GameObject item in (GameObject[])typeof(WorkCycle).GetField("villageOnly", Hidden).GetValue(cycle))
        {
            item.SetActive(false);
        }
        var problems = new List<string>();
        int returned = 0;
        int total = 0;
        foreach (QuestField field in Object.FindObjectsByType<QuestField>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            field.gameObject.SetActive(true);
            var bundles = new List<HandItem>();
            for (int i = 0; i < directions; i++)
            {
                Stand(field.Entry.position, field.Entry.eulerAngles.y + 360f * i / directions, i % 2 == 0 ? -30f : 0f);
                yield return null;
                HandItem bundle = PickUpNew();
                Throw(1f);
                if (Held() != null)
                {
                    problems.Add($"{field.LetterId} {i}: 입장 위치에서 던지지 못했다");
                    Call(Hands(), "Release");
                    Object.Destroy(bundle.gameObject);
                    continue;
                }
                bundles.Add(bundle);
                // 먼저 던진 보따리가 눈앞을 지나갈 시간을 준다
                for (int frame = 0; frame < 40; frame++)
                {
                    yield return null;
                }
            }
            yield return Settle(bundles, field.LetterId);
            foreach (HandItem bundle in bundles)
            {
                total++;
                returned += (bool)typeof(ThrownBundle).GetProperty("WasReturned", Hidden).GetValue(bundle.GetComponent<ThrownBundle>()) ? 1 : 0;
                // 입장 위치에서 닿는 수레에 실린 보따리는 충돌체가 꺼진 채로 남는 것이 맞다
                if (IsLoaded(bundle))
                {
                    Object.Destroy(bundle.gameObject);
                    continue;
                }
                string problem = Problem(bundle, true);
                if (problem != null)
                {
                    problems.Add($"{field.LetterId} {bundle.transform.position}: {problem}");
                }
                Object.Destroy(bundle.gameObject);
            }
            field.gameObject.SetActive(false);
            yield return null;
        }
        Debug.Log($"현장 던지기 {total}회, 자리 옮김 {returned}회");
        Assert.IsEmpty(problems, string.Join("\n", problems));
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static void Begin()
    {
        Assert.IsTrue(Application.isPlaying);
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        Time.captureDeltaTime = FrameTime;
    }

    private static void Build(Vector3 _center, Vector3 _size)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.transform.position = arena + _center;
        block.transform.localScale = _size;
    }

    private static void Stand(Vector3 _feet, float _yaw, float _pitch)
    {
        var body = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponent<CharacterController>();
        body.enabled = false;
        body.transform.SetPositionAndRotation(_feet + Vector3.up * 0.04f, Quaternion.Euler(0f, _yaw, 0f));
        Hands().transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        // 첫 아침 연출이 침대로 옮긴 눈을 선 자세로 되돌린다
        Hands().transform.localPosition = (Vector3)typeof(FirstPersonPlayer).GetField("standingView", Hidden).GetValue(body.GetComponent<FirstPersonPlayer>());
        body.enabled = true;
        Physics.SyncTransforms();
    }

    private static PlayerHands Hands()
    {
        return Object.FindAnyObjectByType<PlayerHands>();
    }

    private static HandItem Held()
    {
        return (HandItem)typeof(PlayerHands).GetField("held", Hidden).GetValue(Hands());
    }

    private static object Call(object _target, string _method, params object[] _arguments)
    {
        return _target.GetType().GetMethod(_method, Hidden).Invoke(_target, _arguments);
    }

    private static HandItem PickUpNew()
    {
        var bundle = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(BundlePath)).GetComponent<HandItem>();
        Call(Hands(), "PickUp", bundle);
        return bundle;
    }

    private static void ChargeThrow(bool _pressed, bool _holding)
    {
        Call(Hands(), "ChargeThrow", _pressed, _holding);
    }

    private static void Throw(float _power)
    {
        Call(Hands(), "Throw", _power);
    }

    private static bool InFlight(HandItem _bundle)
    {
        return (bool)typeof(HandItem).GetProperty("InFlight", Hidden).GetValue(_bundle);
    }

    private static IEnumerator Settle(IReadOnlyCollection<HandItem> _bundles, string _place = "")
    {
        for (int i = 0; i < FrameLimit && _bundles.Any(InFlight); i++)
        {
            yield return null;
        }
        HandItem moving = _bundles.FirstOrDefault(InFlight);
        if (moving != null)
        {
            var thrown = moving.GetComponent<ThrownBundle>();
            object search = typeof(ThrownBundle).GetField("search", Hidden).GetValue(thrown);
            int stands = search == null ? 0 : ((ICollection)search.GetType().GetField("stands", Hidden).GetValue(search)).Count;
            Assert.Fail($"던진 보따리가 멈추지 않는다: {_place} {moving.transform.position} {typeof(ThrownBundle).GetField("stage", Hidden).GetValue(thrown)} 살핀 자리 {stands}, 플레이어 {Hands().transform.position}");
        }
    }

    private static bool IsLoaded(HandItem _bundle)
    {
        Transform rack = _bundle.transform.parent;
        HandItem cart = rack == null ? null : rack.GetComponentInParent<HandItem>();
        return cart != null && cart.Kind == HandItem.EKind.Cart && (Transform)typeof(HandItem).GetField("cargo", Hidden).GetValue(cart) == rack;
    }

    private static float Flat(Vector3 _offset)
    {
        return new Vector2(_offset.x, _offset.z).magnitude;
    }

    // 구현과 따로, 겹침과 바닥, 주변 어딘가의 눈높이에서 조준되는지를 확인한다
    private static string Problem(HandItem _bundle, bool _crowded)
    {
        Physics.SyncTransforms();
        var box = _bundle.GetComponent<BoxCollider>();
        var body = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponent<CharacterController>();
        if (!box.enabled || !_bundle.GetComponent<Rigidbody>().isKinematic)
        {
            return "멈춘 뒤 충돌체가 꺼졌거나 물리가 남았다";
        }
        Vector3 center = _bundle.transform.TransformPoint(box.center);
        Collider[] inside = Physics.OverlapBox(center + Vector3.up * 0.03f, box.size * 0.5f - Vector3.one * 0.04f, _bundle.transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Collider wall = inside.FirstOrDefault(_other => _other != box && _other != body && !(_crowded && _other.GetComponent<ThrownBundle>()));
        if (wall != null)
        {
            return wall.name + "에 끼었다";
        }
        if (!Physics.RaycastAll(center, Vector3.down, 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(_hit => _hit.collider != box))
        {
            return "바닥이 없다";
        }
        for (int i = 0; i < 192; i++)
        {
            Vector3 side = Quaternion.Euler(0f, 360f * i / 16f, 0f) * Vector3.forward * (0.35f + 0.3f * (i / 16 % 4));
            Vector3 eye = center + side + Vector3.up * (1.35f - 0.5f * (i / 64));
            foreach (Vector3 point in new[] { center, center + Vector3.up * 0.15f })
            {
                if (Physics.Raycast(eye, point - eye, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == box)
                {
                    return null;
                }
            }
        }
        return "눈높이에서 조준할 수 없다";
    }
}
