using System;
using System.Collections.Generic;
using UnityEngine;

// 마구간 실습의 망아지. 걷고 서는 동작은 애니메이션이 맡고, 고개를 숙이거나 발을 드는 반응은 뼈를 더 돌려 만든다.
// 손과 도구가 몸에 붙은 진흙을 따라가야 하므로 PracticeTools보다 먼저 자세를 정한다.
[DefaultExecutionOrder(-10)]
public sealed class StableFoal : MonoBehaviour
{
    // 자세 하나에서 뼈가 도는 각도. 망아지의 좌우 축을 기준으로 앞으로 숙이는 쪽이 +
    [Serializable]
    private struct Bend
    {
        [SerializeField] internal Transform bone;
        [SerializeField] internal float angle;
    }

    [Serializable]
    private sealed class Leg
    {
        [SerializeField] internal PracticeTarget target;
        [SerializeField] internal Bend[] lift = Array.Empty<Bend>();
        internal float amount;
        internal float goal;
    }

    private enum EState
    {
        Pen,
        ToTrough,
        Eating,
        Coming,
        Beside
    }

    [SerializeField] private Animator animator;
    [SerializeField] private Bend[] graze = Array.Empty<Bend>();
    [SerializeField] private Bend[] alert = Array.Empty<Bend>();
    // 모형은 고개가 왼쪽으로 돌아가 있어 늘 이만큼 되돌린다
    [SerializeField] private Bend[] posture = Array.Empty<Bend>();
    // 수직 축으로 돌아 옆을 본다
    [SerializeField] private Bend[] turn = Array.Empty<Bend>();
    [SerializeField] private Bend[] swish = Array.Empty<Bend>();
    [SerializeField] private Leg[] legs = Array.Empty<Leg>();
    [SerializeField] private Transform home;
    [SerializeField] private Transform trough;
    [SerializeField] private PracticeTarget calm;
    // 먹이를 다 준 뒤 여물통으로 간다
    [SerializeField] private PracticeTarget fed;
    [SerializeField] private PracticeTarget call;
    // 놀라지 않았을 때와 다 먹었을 때 켜서 작업할 수 있게 한다
    [SerializeField] private GameObject steadyMark;
    [SerializeField] private GameObject fullMark;
    [SerializeField, Min(0f)] private float walkSpeed = 0.85f;
    [SerializeField, Min(0f)] private float turnSpeed = 75f;
    [SerializeField, Min(0f)] private float eatSeconds = 5f;

    private const float NoticeRange = 2.3f;
    private const float StartleRange = 3f;
    // 걷기보다 빠르고 달리기보다 느린 값
    private const float StartleSpeed = 4f;
    // 순간 이동은 달려온 것으로 치지 않는다
    private const float LongestStride = 0.6f;
    private const float StartleSeconds = 1.8f;
    private const float BackSeconds = 0.9f;
    private const float BackDistance = 0.35f;
    private const float SwishSeconds = 1.4f;
    private const float StopRange = 1.45f;
    private const float FadeTime = 0.25f;
    private const float ForwardTurn = 0.45f;
    private const float Acceleration = 1.1f;
    // 서기 직전과 제자리에서 돌 때의 가장 느린 걸음
    private const float SlowestStep = 0.12f;
    private const float SlowestPace = 0.4f;
    // 짚을 깐 우리 바닥에서 마당으로 내려서는 구간. 우리 안 제자리에서 잰 거리다
    private const float PenEdge = 1f;
    private const float PenStep = 0.6f;
    // 사람에게 갈 때 여물통과 울타리를 돌아간다
    private const float BodyHeight = 0.6f;
    private const float BodyRadius = 0.32f;
    private const float DetourSide = 1.9f;
    private const float DetourBack = 1f;
    private const string IdleState = "Idle";
    private const string WalkState = "Walk";
    private const string BackState = "Back";
    private const string StartleState = "Startle";

    private Transform visitor;
    private Vector3 visitorBefore;
    private EState state;
    private string shown;
    private bool noticed;
    private float backing;
    private float startled;
    private float swishing;
    private float eaten;
    private float grazing;
    private float alertness;
    private float turning;
    private float soothed;
    private float look;
    private bool looking;
    private float speed;
    private readonly Queue<Vector3> route = new Queue<Vector3>();

    // 이어하기에서는 이미 먹이를 준 뒤일 수 있다
    internal void Open(Transform _visitor)
    {
        visitor = _visitor;
        visitorBefore = _visitor.position;
        noticed = calm.IsDone;
        soothed = calm.IsDone ? 1f : 0f;
        state = fed.IsDone ? EState.Eating : EState.Pen;
        speed = 0f;
        route.Clear();
        Transform place = fed.IsDone ? trough : home;
        transform.SetPositionAndRotation(place.position, place.rotation);
        steadyMark.SetActive(true);
        fullMark.SetActive(false);
    }

    internal void Soothe(float _amount)
    {
        soothed = Mathf.Max(soothed, _amount);
    }

    // 손이 닿은 쪽을 돌아본다. 닿아 있는 동안 매 프레임 부른다
    internal void Attend(Vector3 _point)
    {
        look = Mathf.Sign(transform.InverseTransformPoint(_point).x);
        looking = true;
    }

    internal void Raise(PracticeTarget _target)
    {
        Leg leg = Array.Find(legs, _leg => _leg.target == _target);
        leg.goal = 1f;
    }

    // 다리를 다 들어야 발바닥이 보인다
    internal float Raised(PracticeTarget _target)
    {
        return Array.Find(legs, _leg => _leg.target == _target).amount;
    }

    internal void Swish()
    {
        swishing = SwishSeconds;
    }

    private void LateUpdate()
    {
        if (visitor == null)
        {
            return;
        }
        float delta = Time.deltaTime;
        Sense(delta);
        Move(delta);
        Pose(delta);
    }

    private void Sense(float _delta)
    {
        Vector3 step = Vector3.ProjectOnPlane(visitor.position - visitorBefore, Vector3.up);
        visitorBefore = visitor.position;
        startled = Mathf.Max(0f, startled - _delta);
        if (state == EState.Pen && !calm.IsDone)
        {
            float distance = Flat(visitor.position - transform.position).magnitude;
            bool rushing = _delta > 0f && step.magnitude < LongestStride && step.magnitude / _delta > StartleSpeed;
            if (rushing && distance < StartleRange && startled <= 0f)
            {
                startled = StartleSeconds;
                soothed = 0f;
                Play(StartleState);
            }
            else if (!noticed && distance < NoticeRange)
            {
                noticed = true;
                backing = BackSeconds;
            }
        }
        steadyMark.SetActive(startled <= 0f);
    }

    private void Move(float _delta)
    {
        if (state == EState.Pen && fed.IsDone)
        {
            state = EState.ToTrough;
            speed = 0f;
        }
        if (state == EState.Eating && call.IsDone)
        {
            state = EState.Coming;
            FindRoute();
        }
        switch (state)
        {
            case EState.Pen:
            {
                Step(_delta);
                break;
            }
            case EState.ToTrough:
            {
                if (Walk(trough.position, _delta) && Face(trough.forward, _delta))
                {
                    state = EState.Eating;
                }
                break;
            }
            case EState.Eating:
            {
                Play(IdleState);
                eaten += _delta;
                fullMark.SetActive(eaten >= eatSeconds);
                break;
            }
            case EState.Coming:
            {
                if (route.Count > 0)
                {
                    if (Walk(route.Peek(), _delta, route.Count > 1))
                    {
                        route.Dequeue();
                    }
                    break;
                }
                if (Face(visitor.position - transform.position, _delta))
                {
                    state = EState.Beside;
                }
                break;
            }
            case EState.Beside:
            {
                Play(IdleState);
                break;
            }
        }
    }

    // 낯선 사람이 다가오면 물러섰다가, 진정하면 제자리로 돌아온다
    private void Step(float _delta)
    {
        if (startled > 0f)
        {
            return;
        }
        if (backing > 0f)
        {
            backing -= _delta;
            transform.position -= transform.forward * (BackDistance / BackSeconds * _delta);
            Play(BackState);
            return;
        }
        if (calm.IsDone && !Reached(home.position))
        {
            Walk(home.position, _delta);
            return;
        }
        Play(IdleState);
    }

    // 몸을 돌리면서 나아가고, 출발과 도착에서 속도를 줄인다. 지나가는 곳이면 멈추지 않는다
    private bool Walk(Vector3 _goal, float _delta, bool _passing = false)
    {
        Vector3 way = Flat(_goal - transform.position);
        if (_passing ? way.magnitude < BodyRadius : Reached(_goal))
        {
            return true;
        }
        Quaternion goal = Quaternion.LookRotation(way, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * _delta);
        float ahead = Mathf.Max(0f, Vector3.Dot(transform.forward, way.normalized));
        float braking = _passing ? walkSpeed : Mathf.Sqrt(2f * Acceleration * way.magnitude);
        float wanted = Mathf.Min(walkSpeed * ahead * ahead, Mathf.Max(SlowestStep, braking));
        speed = Mathf.MoveTowards(speed, wanted, Acceleration * _delta);
        Vector3 position = transform.position + Vector3.ClampMagnitude(way, speed * ahead * _delta);
        position.y = GroundHeight(position);
        transform.position = position;
        Stride();
        return !_passing && Reached(_goal);
    }

    private bool Face(Vector3 _forward, float _delta)
    {
        Quaternion goal = Quaternion.LookRotation(Flat(_forward), Vector3.up);
        if (Quaternion.Angle(transform.rotation, goal) < 1f)
        {
            return true;
        }
        speed = Mathf.MoveTowards(speed, 0f, Acceleration * _delta);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, goal, turnSpeed * _delta);
        Stride();
        return false;
    }

    // 발이 미끄러지지 않게 나아가는 속도만큼 다리를 움직인다
    private void Stride()
    {
        Play(WalkState);
        animator.speed = Mathf.Max(SlowestPace, speed / walkSpeed);
    }

    private float GroundHeight(Vector3 _position)
    {
        float outside = (Flat(_position - home.position).magnitude - PenEdge) / PenStep;
        return Mathf.Lerp(home.position.y, trough.position.y, Mathf.SmoothStep(0f, 1f, outside));
    }

    // 곧장 갈 수 없으면 옆으로 한 번 돌아간다. 돌아갈 길도 없으면 제자리에서 사람을 돌아본다
    private void FindRoute()
    {
        route.Clear();
        Vector3 from = Flat(transform.position);
        if (IsClear(from, Beside(from)))
        {
            route.Enqueue(Beside(from));
            return;
        }
        foreach (float back in new[] { 0f, DetourBack })
        {
            foreach (float side in new[] { DetourSide, -DetourSide })
            {
                Vector3 corner = from + Flat(transform.right * side - transform.forward * back);
                if (IsClear(from, corner) && IsClear(corner, Beside(corner)))
                {
                    route.Enqueue(corner);
                    route.Enqueue(Beside(corner));
                    return;
                }
            }
        }
    }

    // _from에서 다가갈 때 사람 앞에서 멈출 자리
    private Vector3 Beside(Vector3 _from)
    {
        Vector3 person = Flat(visitor.position);
        Vector3 away = _from - person;
        return away.magnitude <= StopRange ? _from : person + away.normalized * StopRange;
    }

    private bool IsClear(Vector3 _from, Vector3 _to)
    {
        Vector3 way = _to - _from;
        Vector3 start = _from + Vector3.up * (transform.position.y + BodyHeight);
        foreach (RaycastHit hit in Physics.SphereCastAll(start, BodyRadius, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(transform) && !visitor.IsChildOf(hit.collider.transform))
            {
                return false;
            }
        }
        return true;
    }

    private bool Reached(Vector3 _goal)
    {
        return Flat(_goal - transform.position).magnitude < 0.02f;
    }

    private void Play(string _state)
    {
        if (shown == _state)
        {
            return;
        }
        shown = _state;
        animator.speed = 1f;
        animator.CrossFadeInFixedTime(_state, FadeTime);
    }

    private void Pose(float _delta)
    {
        bool eating = state == EState.Eating && !fullMark.activeSelf;
        // 진정할수록 고개를 숙이고, 다 먹으면 고개를 들어 사람을 본다
        float rest = state == EState.Pen ? 0.22f * soothed : 0f;
        // 씹는 동안 고개를 조금씩 움직인다
        float chew = 0.04f * Mathf.Sin(Time.time * 5f);
        grazing = Toward(grazing, eating ? 1f + chew : rest, 2.2f, _delta);
        bool wary = state == EState.Pen && !calm.IsDone && noticed;
        alertness = Toward(alertness, startled > 0f ? 1f : wary ? 0.75f * (1f - soothed) : 0f, 5f, _delta);
        // 걷거나 사람을 볼 때는 왼쪽으로 남은 고개를 마저 돌려 앞을 본다
        bool forward = state is EState.ToTrough or EState.Coming or EState.Beside;
        turning = Toward(turning, looking ? look * 0.6f : forward ? ForwardTurn : 0f, 2.5f, _delta);
        looking = false;
        swishing = Mathf.Max(0f, swishing - _delta);
        Rotate(posture, 1f, Vector3.up);
        Rotate(graze, grazing, transform.right);
        Rotate(alert, alertness, transform.right);
        Rotate(turn, turning, Vector3.up);
        float wag = swishing / SwishSeconds;
        Rotate(swish, Mathf.Sin((1f - wag) * 3f * 2f * Mathf.PI) * wag, transform.forward);
        foreach (Leg leg in legs)
        {
            leg.amount = Mathf.MoveTowards(leg.amount, leg.goal, _delta * 2.2f);
            leg.goal = 0f;
            Rotate(leg.lift, Mathf.SmoothStep(0f, 1f, leg.amount), transform.right);
        }
    }

    private static void Rotate(Bend[] _bends, float _amount, Vector3 _axis)
    {
        foreach (Bend bend in _bends)
        {
            bend.bone.rotation = Quaternion.AngleAxis(bend.angle * _amount, _axis) * bend.bone.rotation;
        }
    }

    private static float Toward(float _from, float _to, float _speed, float _delta)
    {
        return Mathf.Lerp(_from, _to, 1f - Mathf.Exp(-_speed * _delta));
    }

    private static Vector3 Flat(Vector3 _vector)
    {
        return new Vector3(_vector.x, 0f, _vector.z);
    }
}
