using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

// 별 5개 의뢰 테스트 씬에서 플레이어의 조준과 손동작을 대신한다.
// 자동 시험에는 초점이 있는 Game 창이 없어 마우스 입력 대신 입력을 처리하는 메서드를 직접 부른다.
internal static class QuestCleanupDriver
{
    internal const float TimeLimit = 15f;
    private const float EyeHeight = 1.62f;
    private const float TableHeight = 1.5f;
    private const int AimTurns = 8;
    private const int BagCapacity = 10;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly string[] tools = { "Broom", "Mop", "Brush", "Cloth" };

    internal static object Call(object _target, string _method, params object[] _arguments)
    {
        return _target.GetType().GetMethod(_method, Hidden).Invoke(_target, _arguments);
    }

    internal static object Read(object _target, string _field)
    {
        return _target.GetType().GetField(_field, Hidden).GetValue(_target);
    }

    internal static PlayerHands Hands()
    {
        return Object.FindAnyObjectByType<PlayerHands>();
    }

    // 선 자세의 눈높이에서 대상의 앞쪽(-Z)에 서서 바라본다. _floor는 서 있는 바닥의 높이다
    internal static void AimAt(Collider _target, float _distance, float _floor = 0f)
    {
        Vector3 point = _target.bounds.center;
        Transform view = Hands().transform;
        // 조작이 돌아오면 카메라가 몸 위로 복귀하므로 카메라만 옮기지 않고 몸을 함께 옮긴다
        Transform body = view.GetComponentInParent<FirstPersonPlayer>().transform;
        body.position += new Vector3(point.x, _floor + EyeHeight, point.z - _distance) - view.position;
        view.LookAt(point);
        Physics.SyncTransforms();
    }

    internal static void Use(bool _click, bool _hold)
    {
        Call(Hands(), "Interact", false, _click, _hold, false, 0f);
    }

    internal static void CleanWith(string _tool)
    {
        ToolWheel wheel = Hands().GetComponent<ToolWheel>();
        Type type = typeof(ToolWheel).GetNestedType("ETool", Hidden);
        Call(wheel, "CleanFloor", Enum.Parse(type, _tool));
    }

    internal static FloorDirt[] Dirt(string _name)
    {
        return Object.FindObjectsByType<FloorDirt>().Where(_dirt => _dirt.name.StartsWith(_name)).ToArray();
    }

    internal static float ProgressOf(FloorDirt _dirt)
    {
        return (float)Read(_dirt, "progress");
    }

    internal static HandItem[] Litter()
    {
        return Object.FindObjectsByType<HandItem>().Where(_item => _item.Kind == HandItem.EKind.Litter).ToArray();
    }

    // 수동 Tick과 LateUpdate가 동시에 마지막 물건을 처리하면 보따리가 손에 남는다.
    internal static IEnumerator FinishCollection(object _bag, PropertyInfo _busy)
    {
        PlayerHands hands = Hands();
        bool enabled = hands.enabled;
        hands.enabled = false;
        try
        {
            float limit = Time.realtimeSinceStartup + TimeLimit;
            while ((bool)_busy.GetValue(_bag) && Time.realtimeSinceStartup < limit)
            {
                Call(_bag, "Tick");
                yield return null;
            }
            Assert.IsFalse((bool)_busy.GetValue(_bag), "수거 시간 초과");
        }
        finally
        {
            if (hands != null)
            {
                hands.enabled = enabled;
            }
        }
    }

    // 씬의 줍는 물건을 하나씩 보자기에 담는다
    internal static IEnumerator CollectAll(float _distance)
    {
        object bag = Read(Hands(), "bag");
        PropertyInfo count = bag.GetType().GetProperty("Count", Hidden);
        PropertyInfo busy = bag.GetType().GetProperty("Busy", Hidden);
        HandItem[] items = Litter();
        Assert.IsNotEmpty(items);
        for (int i = 0; i < items.Length; i++)
        {
            AimAtLitter(items[i].GetComponent<BoxCollider>(), _distance);
            Use(true, true);
            Assert.IsTrue((bool)busy.GetValue(bag), "조준한 물건을 집지 못했다: " + items[i].name);
            yield return FinishCollection(bag, busy);
            // 가득 차면 보자기가 저절로 보따리로 묶이고 다시 비어 있다
            Assert.AreEqual((i + 1) % BagCapacity, (int)count.GetValue(bag));
            Assert.IsFalse(items[i].gameObject.activeSelf);
        }
        Assert.AreEqual(items.Length / BagCapacity, Object.FindObjectsByType<HandItem>().Count(_item => _item.Kind == HandItem.EKind.Bundle));
    }

    // 벽이나 가구 옆에 떨어진 쓰레기는 앞쪽(-Z)이 막혀 있으면 보이는 쪽으로 돌아가 조준한다
    private static void AimAtLitter(Collider _target, float _distance)
    {
        Vector3 point = _target.bounds.center;
        float floor = point.y < TableHeight ? 0f : point.y;
        Transform view = Hands().transform;
        for (int turn = 0; turn < AimTurns; turn++)
        {
            Vector3 back = Quaternion.Euler(0f, 360f * turn / AimTurns, 0f) * Vector3.back;
            view.position = new Vector3(point.x, floor + EyeHeight, point.z) + back * _distance;
            view.LookAt(point);
            Physics.SyncTransforms();
            if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, EyeHeight * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == _target)
            {
                return;
            }
        }
    }

    // 누르지 않으면 그대로, 손을 떼면 진행이 남고, 다시 누르면 끝까지 걷힌다
    internal static IEnumerator PullClear(string _name, float _distance, float _floor = 0f)
    {
        PullAway target = GameObject.Find(_name).GetComponent<PullAway>();
        BoxCollider box = target.GetComponent<BoxCollider>();
        AimAt(box, _distance, _floor);
        Use(true, false);
        Assert.AreEqual(0f, target.Progress, _name + ": 누르지 않으면 걷히지 않아야 한다");
        float limit = Time.realtimeSinceStartup + TimeLimit;
        while (target.Progress < 0.4f && Time.realtimeSinceStartup < limit)
        {
            Use(false, true);
            yield return null;
        }
        float partial = target.Progress;
        Assert.IsTrue(partial >= 0.4f && !target.IsCleared, _name);
        yield return null;
        Assert.AreEqual(partial, target.Progress, _name + ": 손을 떼도 진행이 남아야 한다");
        while (!target.IsCleared && Time.realtimeSinceStartup < limit)
        {
            Use(false, true);
            yield return null;
        }
        Assert.IsTrue(target.IsCleared, _name);
        Assert.IsFalse(box.enabled, _name);
        Assert.AreEqual(100f, target.GetComponent<SkinnedMeshRenderer>().GetBlendShapeWeight(0), 0.01f, _name);
    }

    // 다른 도구에는 변하지 않고 지정한 도구로만 사라진다
    internal static IEnumerator CleanAll(string _name, string _requiredTool, float _distance, float _floor = 0f, Action<FloorDirt> _aim = null)
    {
        FloorDirt[] targets = Dirt(_name);
        Assert.IsNotEmpty(targets, _name);
        foreach (FloorDirt dirt in targets)
        {
            if (_aim == null)
            {
                AimAt(dirt.GetComponent<BoxCollider>(), _distance, _floor);
            }
            else
            {
                _aim(dirt);
            }
            foreach (string tool in tools)
            {
                if (tool == _requiredTool)
                {
                    continue;
                }
                CleanWith(tool);
                yield return null;
                Assert.AreEqual(0f, ProgressOf(dirt), dirt.name + ": " + tool + "에 반응하면 안 된다");
            }
            float limit = Time.realtimeSinceStartup + TimeLimit;
            while (dirt.gameObject.activeSelf && Time.realtimeSinceStartup < limit)
            {
                CleanWith(_requiredTool);
                yield return null;
            }
            Assert.IsFalse(dirt.gameObject.activeSelf, dirt.name);
        }
    }
}
