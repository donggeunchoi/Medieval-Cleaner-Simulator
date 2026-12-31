using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 실습 동안 대여한 도구를 쓴다. 빈손으로 대상을 조준하고 좌클릭을 유지하면 맞는 도구가 손에 들린다.
public sealed class PracticeTools : MonoBehaviour
{
    [Serializable]
    private sealed class Tool
    {
        [SerializeField] internal EPracticeWork work;
        // 작업을 설명하는 짧은 안내
        [SerializeField] internal string hint;
        // 카메라 아래에 꺼 둔 도구 모형. 맨손으로 당기거나 살펴보는 작업은 비워 둔다
        [SerializeField] internal Transform model;
        // 오른손이 쥐는 자리
        [SerializeField] internal Transform grip;
        // 한 번 휘두르는 시간과 각도
        [SerializeField, Min(0.1f)] internal float strokeSeconds = 0.6f;
        [SerializeField] internal Vector3 stroke;
        // 낫이나 철솔처럼 한 번에 주변까지 작업하는 거리. 하나씩 하면 0
        [SerializeField, Min(0f)] internal float radius;
    }

    [SerializeField] private PlayerHands hands;
    [SerializeField] private Tool[] tools;
    [SerializeField, Min(0f)] private float reach = 2.4f;

    private IReadOnlyList<PracticeTarget> targets = Array.Empty<PracticeTarget>();
    private Quaternion[] rests;
    private PracticeTarget aimed;
    private Tool active;
    private float strokeTime;
    // 잘못된 부품을 고른 뒤에는 단추를 놓아야 다시 작업한다
    private bool waitingForRelease;

    // 화면 가운데 아래에 보여 줄 안내. 대상이 없으면 비어 있다
    internal string Message { get; private set; } = "";

    private void Awake()
    {
        rests = tools.Select(_tool => _tool.model == null ? Quaternion.identity : _tool.model.localRotation).ToArray();
        enabled = false;
    }

    internal void Begin(IReadOnlyList<PracticeTarget> _targets)
    {
        targets = _targets;
        hands.PracticeReach = reach;
        enabled = true;
    }

    internal void End()
    {
        hands.PracticeReach = 0f;
        targets = Array.Empty<PracticeTarget>();
        enabled = false;
    }

    private void OnDisable()
    {
        waitingForRelease = false;
        aimed = null;
        Message = "";
        Show(null);
    }

    // PlayerHands가 맨손 자세를 정한 뒤에 도구를 덧붙인다
    private void LateUpdate()
    {
        Aim();
        bool use = UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
        Work(use, Time.deltaTime);
    }

    private void Aim()
    {
        aimed = null;
        if (!hands.IsFree)
        {
            return;
        }
        Transform eyes = hands.transform;
        if (Physics.Raycast(eyes.position, eyes.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider.TryGetComponent(out PracticeTarget found) && targets.Contains(found))
        {
            aimed = found;
        }
    }

    private void Work(bool _use, float _delta)
    {
        // 부품 밖에서 단추를 놓아도 다음 클릭을 받을 수 있어야 한다.
        if (!_use)
        {
            waitingForRelease = false;
            strokeTime = 0f;
        }
        if (aimed == null || aimed.IsDone)
        {
            Message = "";
            Show(null);
            return;
        }
        if (aimed.Blocked.Length > 0)
        {
            Message = aimed.Blocked;
            Show(null);
            return;
        }
        EPracticeWork kind = aimed.NextWork;
        Tool tool = tools.First(_tool => _tool.work == kind);
        Show(tool);
        if (tool.grip != null)
        {
            hands.Arms.Hold(tool.grip);
        }
        Message = aimed.IsHeating ? $"좌클릭 유지   {tool.hint}   ·   적정 온도에서 놓기" : $"좌클릭 길게   {tool.hint}   {Mathf.FloorToInt(aimed.Progress * 100f)}%";
        if (!_use || waitingForRelease)
        {
            if (!_use)
            {
                aimed.Release();
            }
            return;
        }
        Swing(tool, _delta);
        PracticeTarget target = aimed;
        if (target.Tick(_delta))
        {
            waitingForRelease = true;
            return;
        }
        if (_delta > 0f)
        {
            hands.PlayPracticeSound(kind);
        }
        if (tool.radius > 0f && target.IsDone)
        {
            WorkAround(target.transform.position, tool);
        }
    }

    private void WorkAround(Vector3 _center, Tool _tool)
    {
        foreach (PracticeTarget other in targets.Where(_target => !_target.MustKeep && !_target.IsDone && _target.NextWork == _tool.work && Vector3.Distance(_target.transform.position, _center) <= _tool.radius).ToArray())
        {
            other.CompleteWork();
        }
    }

    private void Show(Tool _tool)
    {
        if (active == _tool)
        {
            return;
        }
        if (active != null && active.model != null)
        {
            active.model.localRotation = rests[Array.IndexOf(tools, active)];
            active.model.gameObject.SetActive(false);
            hands.Arms.Release();
        }
        active = _tool;
        strokeTime = 0f;
        if (active != null && active.model != null)
        {
            active.model.gameObject.SetActive(true);
        }
    }

    private void Swing(Tool _tool, float _delta)
    {
        strokeTime += _delta;
        if (_tool.model == null)
        {
            if (_tool.work != EPracticeWork.Inspect)
            {
                hands.Arms.Pull(aimed.Progress);
            }
            return;
        }
        float swing = Mathf.Sin(strokeTime / _tool.strokeSeconds * Mathf.PI * 2f);
        _tool.model.localRotation = rests[Array.IndexOf(tools, _tool)] * Quaternion.Euler(_tool.stroke * swing);
    }
}
