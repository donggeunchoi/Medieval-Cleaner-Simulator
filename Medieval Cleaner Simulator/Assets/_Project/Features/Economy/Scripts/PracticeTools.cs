using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 실습 동안 대여한 도구를 쓴다. 빈손으로 대상을 조준하고 좌클릭을 유지하면 맞는 도구가 손에 들린다.
// 도구에 따라 마우스로 문지르거나, 박자에 맞춰 내리치거나, 내렸다 올려 담근다.
public sealed class PracticeTools : MonoBehaviour
{
    [Serializable]
    private sealed class Tool
    {
        [SerializeField] internal EPracticeWork work;
        [SerializeField] internal EPracticeGesture gesture;
        // 작업을 설명하는 짧은 안내
        [SerializeField] internal string hint;
        // 카메라 아래에 꺼 둔 도구 모형. 맨손으로 당기거나 살펴보는 작업은 비워 둔다
        [SerializeField] internal Transform model;
        // 오른손이 쥐는 자리
        [SerializeField] internal Transform grip;
        // 한 번 휘두르는 시간과 각도
        [SerializeField, Min(0.1f)] internal float strokeSeconds = 0.6f;
        [SerializeField] internal Vector3 stroke;
        // 한 번에 주변까지 작업하는 거리. 낫처럼 휘두르거나 철솔로 문지를 때 쓰고, 하나씩 하면 0
        [SerializeField, Min(0f)] internal float radius;
        // 가위처럼 벌어졌다 닫히는 두 날. 있으면 도구를 휘두르지 않고 날을 움직인다
        [SerializeField] internal Transform leftBlade;
        [SerializeField] internal Transform rightBlade;
        [SerializeField] internal float closeAngle;
        // 두 손으로 쓰면 왼손이 쥐는 자리
        [SerializeField] internal Transform leftGrip;
        // 삽처럼 멀리 뻗는 도구는 팔을 키워 소매 끝을 가린다
        [SerializeField, Min(1f)] internal float armSize = 1f;

        internal bool Snips => leftBlade != null;
    }

    [SerializeField] private PlayerHands hands;
    [SerializeField] private Tool[] tools;
    [SerializeField, Min(0f)] private float reach = 2.4f;

    private IReadOnlyList<PracticeTarget> targets = Array.Empty<PracticeTarget>();
    private Quaternion[] rests;
    private PracticeTarget aimed;
    // 문지르는 동안 솔이 닿는 곳. 화면 가운데에서 벗어난 각도로 기억한다
    private Tool rubbing;
    private Vector2 rubAngle;
    private float rubHeight;
    // 마우스를 1도 움직일 때 작업한 것으로 치는 시간
    private const float RubSecondsPerDegree = 0.06f;
    private const float RubAngleLimit = 28f;
    private const float RubFollow = 10f;
    // 망치질은 바늘이 가운데 칸에 있을 때 내리쳐야 한다. 한쪽 끝에서 다른 끝까지 가는 시간과 칸의 폭
    [SerializeField, Min(0.1f)] private float beatSeconds = 1.2f;
    [SerializeField, Range(0.05f, 1f)] private float beatZone = 0.3f;
    // 맞힐 때마다 칸이 줄어 마지막에는 이 폭이 된다
    [SerializeField, Range(0.05f, 1f)] private float lastBeatZone = 0.14f;
    // 주황색 칸 한가운데의 초록색 칸. 여기에 맞히면 한 번에 두 번 친 것으로 센다
    [SerializeField, Range(0.02f, 1f)] private float perfectZone = 0.07f;
    private bool perfect;
    private float perfectUntil;
    private int beatCount;
    // 풀을 베거나 잡초를 뽑거나 모종을 심는 동안 앉고, 손을 거둔 뒤 이만큼 지나면 일어선다
    private const float KneelSeconds = 0.6f;
    private float kneeling;
    private const float BlowSeconds = 0.11f;
    private const float MissSeconds = 1.2f;
    // 모루에서 이보다 벗어난 곳을 보면 망치를 내린다
    private const float TimingAngle = 28f;
    private float beatTime;
    // 내리치는 중이면 0 이상
    private float blow = -1f;
    private float blowFrom;
    private bool hits;
    private float missedUntil;
    private const float DipDegrees = 18f;
    private const float LiftSeconds = 0.4f;
    private const float UnderShare = 0.7f;
    private const float RaisedShare = 0.05f;
    private PracticeTarget dipping;
    private float depth;
    // 이번 프레임에 손을 움직인 각도와 스페이스를 눌렀는지
    private Vector2 hand;
    // 클릭 한 번으로 시작해 스스로 마치는 작업
    private PracticeTarget clicked;
    private bool wasUsing;
    private bool tap;
    private Tool active;
    private float strokeTime;
    private int snips;
    // 낫이 주변 풀을 함께 벨 때 쓴다
    [SerializeField] private GardenMotions garden;
    // 직업마다 작업별 동작을 정한 것. 여기에 없는 작업은 도구를 흔든다
    [SerializeField] private PracticeMotions[] motions;
    // 날이 닫힐 때마다 자른 자리에서 잎이 튄다
    [SerializeField] private ParticleSystem clippings;
    [SerializeField, Min(0)] private int leavesPerSnip = 6;
    [SerializeField, Min(0)] private int leavesPerCut = 18;
    // 조립 부품 하나를 마친 뒤에는 단추를 놓아야 다시 작업한다
    private bool waitingForRelease;
    // 청소 도구를 든 채 실습 대상을 보고 있다
    private bool needsBareHands;
    // 부르기에는 망아지가 걸어올 거리가 필요하다
    private bool tooClose;
    private const float CommandRange = 7f;
    private const float CommandAngle = 40f;
    private const float CallRoom = 2.3f;
    private const string BareHandsHint = "우클릭을 눌러 빈손을 고르면 작업할 수 있습니다";

    // 화면 가운데 아래에 보여 줄 안내. 대상이 없으면 비어 있다
    internal string Message { get; private set; } = "";
    // 박자를 맞추는 중이면 바늘의 위치
    internal float? Beat { get; private set; }
    internal float BeatZone { get; private set; }
    internal float PerfectZone => Mathf.Min(perfectZone, BeatZone * 0.5f);

    private void Awake()
    {
        rests = tools.Select(_tool => _tool.model == null ? Quaternion.identity : _tool.model.localRotation).ToArray();
        enabled = false;
    }

    internal void Begin(IReadOnlyList<PracticeTarget> _targets)
    {
        targets = _targets;
        hands.PracticeReach = reach;
        foreach (PracticeMotions motion in motions)
        {
            motion.Open(_targets);
        }
        enabled = true;
    }

    internal void End()
    {
        hands.PracticeReach = 0f;
        targets = Array.Empty<PracticeTarget>();
        enabled = false;
        foreach (PracticeMotions motion in motions)
        {
            motion.Close();
        }
    }

    private void OnDisable()
    {
        hands.HoldsView = false;
        hands.Glance = null;
        hands.Kneels = false;
        hands.HoldsBag = false;
        kneeling = 0f;
        perfectUntil = 0f;
        needsBareHands = false;
        beatCount = 0;
        clicked = null;
        wasUsing = false;
        rubbing = null;
        dipping = null;
        missedUntil = 0f;
        waitingForRelease = false;
        aimed = null;
        Message = "";
        Show(null);
    }

    // PlayerHands가 맨손 자세를 정한 뒤에 도구를 덧붙인다
    private void LateUpdate()
    {
        bool use = UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
        hand = hands.HandLook;
        tap = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame;
        Aim();
        if (!hands.IsFree)
        {
            clicked = null;
        }
        // 메뉴나 도구 휠을 열면 손을 놓은 것으로 친다
        Work(use && hands.IsFree, Time.deltaTime);
    }

    private void Aim()
    {
        aimed = null;
        Transform eyes = hands.transform;
        PracticeTarget command = NextCommand(eyes);
        needsBareHands = hands.HasTool && (command != null || Look(eyes) != null);
        tooClose = false;
        if (!hands.IsFree)
        {
            return;
        }
        // 조립 중에는 누르는 동안 시점이 부품을 따라가므로 처음 고른 부품을 놓치지 않는다
        AssemblyView assembly = hands.Assembly;
        // 연마처럼 다 마치기 전에 단계가 끝나는 작업은 그때 놓는다
        if (assembly.Working != null && assembly.Working.IsReady)
        {
            aimed = assembly.Working;
            return;
        }
        if (command != null)
        {
            aimed = command;
            tooClose = command.NextWork == EPracticeWork.CallFoal && Flat(command.transform.position - eyes.position).magnitude < CallRoom;
            return;
        }
        aimed = Look(eyes);
        if (aimed == null || (aimed.IsReady && ToolFor(aimed.NextWork).gesture == EPracticeGesture.Timing))
        {
            aimed = NextInTime(eyes);
        }
        if (assembly.Active && (aimed == null || !aimed.IsReady || aimed.Bench != assembly.Bench))
        {
            aimed = assembly.Next;
        }
        assembly.Aimed = aimed;
    }

    // 화면 가운데에 있는 대상. 설비를 보고 있으면 그 설비에서 지금 할 작업이다
    private PracticeTarget Look(Transform _eyes)
    {
        if (!Physics.Raycast(_eyes.position, hands.AimDirection, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            return null;
        }
        PracticeTarget found = hit.collider.TryGetComponent(out PracticeArea area) ? area.Ready : hit.collider.GetComponent<PracticeTarget>();
        return found != null && targets.Contains(found) ? found : null;
    }

    // 손짓은 맞힐 자리를 고르지 않는다. 망아지 쪽을 보고 있으면 지금 할 명령을 한다
    private PracticeTarget NextCommand(Transform _eyes)
    {
        PracticeTarget next = targets.FirstOrDefault(_target => _target.IsOffered && _target.NextWork is EPracticeWork.HoldFoal or EPracticeWork.CallFoal);
        if (next == null)
        {
            return null;
        }
        Vector3 way = Flat(next.transform.position - _eyes.position);
        return way.magnitude <= CommandRange && Vector3.Angle(Flat(_eyes.forward), way) <= CommandAngle ? next : null;
    }

    private static Vector3 Flat(Vector3 _vector)
    {
        return new Vector3(_vector.x, 0f, _vector.z);
    }

    // 망치질은 칠 자리를 고르지 않는다. 모루를 보고 있으면 순서대로 다음 자리를 친다
    private PracticeTarget NextInTime(Transform _eyes)
    {
        return targets.FirstOrDefault(_target => _target.IsReady && ToolFor(_target.NextWork).gesture == EPracticeGesture.Timing && Vector3.Distance(_target.transform.position, _eyes.position) <= reach && Vector3.Angle(_eyes.forward, _target.transform.position - _eyes.position) <= TimingAngle);
    }

    private Tool ToolFor(EPracticeWork _work)
    {
        return Array.Find(tools, _tool => _tool.work == _work);
    }

    private void Work(bool _use, float _delta)
    {
        // 부품 밖에서 단추를 놓아도 다음 클릭을 받을 수 있어야 한다.
        if (!_use)
        {
            waitingForRelease = false;
            strokeTime = 0f;
            snips = 0;
        }
        bool pressed = _use && !wasUsing;
        wasUsing = _use;
        if (clicked != null)
        {
            // 손을 떼거나 눈을 돌려도 시작한 동작은 마친다
            aimed = clicked;
            waitingForRelease = false;
            _use = true;
        }
        if (dipping != null && dipping.IsSoaked)
        {
            // 다 식은 것은 손을 떼도 꺼내는 것까지 마친다
            aimed = dipping;
            waitingForRelease = false;
            _use = true;
        }
        hands.HoldsView = false;
        hands.Glance = null;
        if (rubbing != null)
        {
            Rub(_use, _delta);
            return;
        }
        bool ready = aimed != null && !aimed.IsDone && aimed.Blocked.Length == 0;
        bool working = ready && _use && !waitingForRelease;
        PracticeMotions moving = active == null ? null : MotionsFor(active.work);
        Kneel(ready && !aimed.Raised && (aimed.NextWork == EPracticeWork.Mow || aimed.NextWork == EPracticeWork.Weed), working, moving != null && moving.StaysLow, _delta);
        // 뽑은 잡초를 던지는 것처럼 마무리 동작이 끝나야 다음 작업을 한다. 낫질은 멈추지 않고 이어 간다
        hands.Assembly.Working = working && aimed.Bench != null && hands.Assembly.Active ? aimed : null;
        if (!(working && aimed.NextWork == EPracticeWork.Mow) && moving != null && moving.Settle(working, _delta))
        {
            if (!Beat.HasValue)
            {
                Message = "";
            }
            Grip(active);
            return;
        }
        if (aimed == null || aimed.IsDone)
        {
            Message = needsBareHands ? BareHandsHint : "";
            Show(null);
            return;
        }
        if (aimed.Blocked.Length > 0)
        {
            Message = aimed.Blocked;
            Show(null);
            return;
        }
        string refusal = clicked == null ? Refusal(aimed.NextWork) : "";
        if (refusal.Length > 0)
        {
            Message = refusal;
            Show(null);
            return;
        }
        if (tooClose && clicked == null)
        {
            Message = "두어 걸음 물러서서 부르세요";
            Show(null);
            return;
        }
        if (aimed.Bench != null && !hands.Assembly.Active)
        {
            Message = "좌클릭   가까이에서 작업하기";
            Show(null);
            if (working)
            {
                hands.Assembly.Begin(aimed.Bench);
                waitingForRelease = !aimed.Bench.StartsAtOnce;
            }
            return;
        }
        EPracticeWork kind = aimed.NextWork;
        PracticeMotions acting = MotionsFor(kind);
        Tool tool = ToolFor(kind);
        Show(tool);
        switch (tool.gesture)
        {
            case EPracticeGesture.Rub:
            {
                Message = $"좌클릭 유지   마우스로 {tool.hint}";
                if (working)
                {
                    BeginRub(tool);
                    return;
                }
                break;
            }
            case EPracticeGesture.Timing:
            {
                Strike(tool, acting, _delta);
                Grip(tool);
                return;
            }
            case EPracticeGesture.Dip:
            {
                // 멀면 통 앞 허공에서 식는다. 누른 채 다가가면 닿는 곳에서 바로 담근다
                bool near = acting.Reaches(aimed);
                if (working && near)
                {
                    Dip(acting, _delta);
                    Grip(tool);
                    return;
                }
                dipping = null;
                Message = near ? "좌클릭 유지   " + tool.hint : "조금 더 가까이 가세요";
                if (!near)
                {
                    acting.Idle(kind, _delta);
                    Grip(tool);
                    return;
                }
                break;
            }
            case EPracticeGesture.Click:
            {
                Message = "좌클릭   " + HintFor(tool);
                if (clicked != null)
                {
                    break;
                }
                // 앞 작업에서 누르고 있던 단추로는 시작하지 않는다
                if (!working || !pressed)
                {
                    acting.Idle(kind, _delta);
                    Grip(tool);
                    return;
                }
                clicked = aimed;
                break;
            }
            case EPracticeGesture.Scrape:
            {
                float share = acting.Scrape(kind, aimed, hand, working, _delta);
                Message = $"좌클릭 유지   마우스로 {tool.hint}   {Mathf.FloorToInt(share * 100f)}%   ·   우클릭   나가기";
                Grip(tool);
                if (share >= 1f)
                {
                    Land(tool, acting, aimed);
                    waitingForRelease = wasUsing;
                }
                return;
            }
            default:
            {
                Message = HoldMessage(tool);
                break;
            }
        }
        if (!_use || waitingForRelease)
        {
            if (!_use)
            {
                CloseBlades(tool, 0f);
                if (acting != null)
                {
                    acting.Idle(kind, _delta);
                }
            }
            Grip(tool);
            return;
        }
        Swing(tool, _delta);
        Grip(tool);
        PracticeTarget target = aimed;
        GameObject before = target.Before;
        GameObject after = target.After;
        int finished = target.FinishedWorks;
        target.Tick(_delta);
        if (target.FinishedWorks > finished)
        {
            if (clicked != null)
            {
                clicked = null;
                waitingForRelease = wasUsing;
            }
            if (acting != null)
            {
                acting.Complete(kind, target, before, after);
            }
            // 조립은 부품마다 다시 눌러 하나씩 끼운다
            if (target.Bench != null)
            {
                waitingForRelease = true;
                hands.Assembly.Working = null;
            }
        }
        if (target.IsDone && target.Branch != null)
        {
            target.Branch.Fall();
            Clip(target, leavesPerCut);
        }
        if (_delta > 0f)
        {
            hands.PlayPracticeSound(kind);
        }
        float around = Mathf.Max(tool.radius, target.Spread);
        if (around > 0f && target.IsDone)
        {
            WorkAround(target.transform.position, tool, around);
        }
    }

    // 풀을 베거나 뽑기 시작하면 앉는다. 다음 포기를 보는 동안에는 일어서지 않는다
    private void Kneel(bool _low, bool _working, bool _finishing, float _delta)
    {
        if (_finishing || (_low && (_working || hands.Kneels)))
        {
            kneeling = KneelSeconds;
        }
        else
        {
            kneeling -= _delta;
        }
        hands.Kneels = kneeling > 0f;
    }

    private string HoldMessage(Tool _tool)
    {
        return $"좌클릭 길게   {HintFor(_tool)}   {Mathf.FloorToInt(aimed.Progress * 100f)}%" + (hands.Assembly.Active ? "   ·   우클릭   나가기" : "");
    }

    private string HintFor(Tool _tool)
    {
        return string.IsNullOrEmpty(aimed.Hint) ? _tool.hint : aimed.Hint;
    }

    // 화분을 든 채 다른 일을 하는 것처럼 지금 할 수 없는 작업이면 그 이유
    private string Refusal(EPracticeWork _work)
    {
        foreach (PracticeMotions motion in motions)
        {
            string reason = motion.Refusal(_work);
            if (reason.Length > 0)
            {
                return reason;
            }
        }
        return "";
    }

    private void BeginRub(Tool _tool)
    {
        rubbing = _tool;
        rubAngle = Vector2.zero;
        rubHeight = aimed.transform.position.y;
        hands.HoldsView = true;
        Grip(_tool);
    }

    // 시점을 멈추고 마우스로 솔을 움직인다. 솔이 지나간 만큼 닿은 녹이 벗겨진다
    private void Rub(bool _use, float _delta)
    {
        PracticeTarget[] left = targets.Where(_target => _target.IsReady && _target.NextWork == rubbing.work).ToArray();
        if (!_use || left.Length == 0)
        {
            // 다 벗겼으면 단추를 놓아야 다음 작업을 한다
            waitingForRelease = _use;
            rubbing = null;
            return;
        }
        hands.HoldsView = true;
        rubAngle = Vector2.ClampMagnitude(rubAngle + hand, RubAngleLimit);
        Transform eyes = hands.transform;
        Vector3 way = eyes.rotation * Quaternion.Euler(-rubAngle.y, rubAngle.x, 0f) * Vector3.forward;
        Ray ray = new Ray(eyes.position, way);
        PracticeTarget nearest = left.OrderBy(_target => Gap(ray, _target)).First();
        rubHeight = Mathf.Lerp(rubHeight, nearest.transform.position.y, 1f - Mathf.Exp(-RubFollow * _delta));
        // 작업대 밖을 가리키면 닿는 거리에서 멈춘다
        float far = way.y < 0f ? Mathf.Min((rubHeight - eyes.position.y) / way.y, reach) : reach;
        PracticeMotions acting = MotionsFor(rubbing.work);
        float stroke = hand.magnitude;
        acting.Rub(rubbing.work, ray.GetPoint(far), stroke, _delta);
        Grip(rubbing);
        Message = $"마우스로 {rubbing.hint}   남은 곳 {left.Length}";
        if (stroke <= 0f)
        {
            return;
        }
        foreach (PracticeTarget target in left.Where(_target => Gap(ray, _target) <= rubbing.radius))
        {
            target.Tick(stroke * RubSecondsPerDegree);
            if (target.IsDone)
            {
                acting.Rubbed(target);
            }
        }
    }

    private static float Gap(Ray _ray, PracticeTarget _target)
    {
        return Vector3.Cross(_ray.direction, _target.transform.position - _ray.origin).magnitude;
    }

    // 바늘이 가운데에 올 때 망치가 가장 높다. 그때 내리치면 한 번으로 치고, 빗맞아도 다시 치면 된다
    private void Strike(Tool _tool, PracticeMotions _acting, float _delta)
    {
        int left = targets.Count(_target => _target.IsReady && _target.NextWork == _tool.work);
        beatCount = Mathf.Max(beatCount, left);
        BeatZone = Mathf.Lerp(beatZone, lastBeatZone, beatCount > 1 ? (beatCount - left) / (beatCount - 1f) : 0f);
        if (blow < 0f)
        {
            beatTime += _delta;
            Beat = Mathf.PingPong(beatTime / beatSeconds, 1f);
            if (tap)
            {
                blow = 0f;
                blowFrom = Mathf.Sin(Beat.Value * Mathf.PI);
                hits = Mathf.Abs(Beat.Value - 0.5f) <= BeatZone * 0.5f;
                perfect = Mathf.Abs(Beat.Value - 0.5f) <= PerfectZone * 0.5f;
                perfectUntil = 0f;
            }
        }
        else
        {
            blow = Mathf.Min(1f, blow + _delta / BlowSeconds);
        }
        Message = Time.time < missedUntil ? "빗맞았습니다   바늘이 주황색 칸에 있을 때 누르세요" : Time.time < perfectUntil ? "정확합니다!   한 번에 두 번 친 만큼 펴졌습니다" : $"스페이스   주황색 칸에 맞춰 {_tool.hint}   ·   초록색은 두 배";
        _acting.Swing(_tool.work, aimed, blow < 0f ? Mathf.Sin(Beat.Value * Mathf.PI) : blowFrom * (1f - blow * blow), _delta);
        if (blow < 1f)
        {
            return;
        }
        blow = -1f;
        beatTime = 0f;
        PracticeTarget target = aimed;
        if (!hits)
        {
            missedUntil = Time.time + MissSeconds;
            _acting.Miss(_tool.work, target);
            return;
        }
        missedUntil = 0f;
        Land(_tool, _acting, target);
        PracticeTarget next = perfect ? targets.FirstOrDefault(_target => _target.IsReady && _target.NextWork == _tool.work) : null;
        if (next != null)
        {
            Land(_tool, _acting, next);
        }
        perfectUntil = perfect ? Time.time + MissSeconds : 0f;
    }

    private static void Land(Tool _tool, PracticeMotions _acting, PracticeTarget _target)
    {
        GameObject before = _target.Before;
        GameObject after = _target.After;
        _target.CompleteWork();
        _acting.Complete(_tool.work, _target, before, after);
    }

    // 마우스를 내린 만큼 담그고, 다 식으면 스스로 꺼낸다
    private void Dip(PracticeMotions _acting, float _delta)
    {
        if (dipping != aimed)
        {
            dipping = aimed;
            depth = 0f;
        }
        hands.HoldsView = true;
        depth = aimed.IsSoaked ? Mathf.MoveTowards(depth, 0f, _delta / LiftSeconds) : Mathf.Clamp01(depth - hand.y / DipDegrees);
        EPracticeWork kind = aimed.NextWork;
        if (depth >= UnderShare)
        {
            aimed.Soak(_delta);
        }
        _acting.Dip(kind, aimed, depth, _delta);
        if (!aimed.IsSoaked)
        {
            Message = depth >= UnderShare ? $"식히는 중   {Mathf.FloorToInt(aimed.Progress * 100f)}%" : "마우스를 아래로 내려 담그기";
            return;
        }
        Message = "꺼내는 중";
        if (depth > RaisedShare)
        {
            return;
        }
        PracticeTarget target = aimed;
        GameObject before = target.Before;
        GameObject after = target.After;
        target.CompleteWork();
        _acting.Complete(kind, target, before, after);
        dipping = null;
        hands.HoldsView = false;
        // 단추를 누른 채 다음 통을 보면 바로 이어서 담근다
        waitingForRelease = wasUsing && !targets.Any(_target => !_target.IsDone && ToolFor(_target.NextWork).gesture == EPracticeGesture.Dip);
    }

    private PracticeMotions MotionsFor(EPracticeWork _work)
    {
        return Array.Find(motions, _motions => _motions.Plays(_work));
    }

    private void WorkAround(Vector3 _center, Tool _tool, float _radius)
    {
        foreach (PracticeTarget other in targets.Where(_target => !_target.MustKeep && !_target.IsDone && _target.NextWork == _tool.work && Vector3.Distance(_target.transform.position, _center) <= _radius).ToArray())
        {
            GameObject before = other.Before;
            other.CompleteWork();
            if (_tool.work == EPracticeWork.Mow)
            {
                garden.Mow(other, before);
            }
        }
    }

    // 도구를 움직인 뒤에 쥐어야 손이 한 박자 늦지 않는다
    private void Grip(Tool _tool)
    {
        PracticeMotions acting = _tool == null ? null : MotionsFor(_tool.work);
        if (_tool == null || _tool.grip == null || (acting != null && acting.HandsFree))
        {
            return;
        }
        hands.Arms.Hold(_tool.grip, _tool.armSize);
        if (_tool.leftGrip != null)
        {
            hands.Arms.HoldLeft(_tool.leftGrip, _tool.armSize);
        }
    }

    private void Show(Tool _tool)
    {
        if (_tool == null || _tool.gesture != EPracticeGesture.Timing)
        {
            Beat = null;
            beatTime = 0f;
            blow = -1f;
        }
        if (active == _tool)
        {
            return;
        }
        PracticeMotions old = active == null ? null : MotionsFor(active.work);
        if (old != null)
        {
            old.Stow();
            hands.Arms.Release();
        }
        if (active != null && active.model != null)
        {
            active.model.localRotation = rests[Array.IndexOf(tools, active)];
            CloseBlades(active, 0f);
            active.model.gameObject.SetActive(false);
            hands.Arms.Release();
        }
        active = _tool;
        // 뽑은 잡초를 담던 보자기는 다른 도구를 들 때 내려놓는다
        if (_tool != null)
        {
            hands.HoldsBag = _tool.work == EPracticeWork.Weed;
        }
        strokeTime = 0f;
        snips = 0;
        if (active != null && active.model != null)
        {
            active.model.gameObject.SetActive(true);
        }
        PracticeMotions next = active == null ? null : MotionsFor(active.work);
        if (next != null)
        {
            next.Draw(active.work);
        }
    }

    private void Swing(Tool _tool, float _delta)
    {
        strokeTime += _delta;
        PracticeMotions acting = MotionsFor(_tool.work);
        if (acting != null)
        {
            acting.Work(_tool.work, aimed, _delta);
            return;
        }
        if (_tool.model == null)
        {
            if (_tool.work != EPracticeWork.Inspect)
            {
                hands.Arms.Pull(aimed.Progress);
            }
            return;
        }
        if (_tool.Snips)
        {
            Snip(_tool);
            return;
        }
        float swing = Mathf.Sin(strokeTime / _tool.strokeSeconds * Mathf.PI * 2f);
        _tool.model.localRotation = rests[Array.IndexOf(tools, _tool)] * Quaternion.Euler(_tool.stroke * swing);
    }

    // 벌어진 날이 닫히는 순간마다 가지가 흔들리고 잎이 튄다
    private void Snip(Tool _tool)
    {
        float turns = strokeTime / _tool.strokeSeconds;
        CloseBlades(_tool, 0.5f - 0.5f * Mathf.Cos(turns * 2f * Mathf.PI));
        int closed = Mathf.FloorToInt(turns + 0.5f);
        if (closed <= snips)
        {
            return;
        }
        snips = closed;
        if (aimed.Branch != null)
        {
            aimed.Branch.Shake();
        }
        Clip(aimed, leavesPerSnip);
    }

    private static void CloseBlades(Tool _tool, float _amount)
    {
        if (!_tool.Snips)
        {
            return;
        }
        _tool.leftBlade.localRotation = Quaternion.Euler(0f, -_tool.closeAngle * _amount, 0f);
        _tool.rightBlade.localRotation = Quaternion.Euler(0f, _tool.closeAngle * _amount, 0f);
    }

    private void Clip(PracticeTarget _target, int _leaves)
    {
        clippings.transform.position = _target.transform.position;
        clippings.Emit(_leaves);
    }
}
