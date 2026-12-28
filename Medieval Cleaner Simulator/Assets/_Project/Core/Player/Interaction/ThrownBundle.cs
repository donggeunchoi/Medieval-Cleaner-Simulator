using System.Collections.Generic;
using UnityEngine;

// 던진 보따리가 날아가 멈출 때까지 맡는다.
// 멈춘 자리가 끼었거나 플레이어가 다시 집을 수 없는 곳이면 걸어갈 수 있는 가장 가까운 바닥으로 옮긴다.
[RequireComponent(typeof(HandItem), typeof(Rigidbody), typeof(BoxCollider))]
public sealed class ThrownBundle : MonoBehaviour
{
    private enum EStage
    {
        Idle,
        Flying,
        Settling,
        Checking,
        Returning
    }

    [SerializeField] private HandItem item;
    [SerializeField] private Rigidbody body;
    [SerializeField] private BoxCollider box;
    [SerializeField, Min(0f)] private float weakSpeed = 3.5f;
    [SerializeField, Min(0f)] private float strongSpeed = 8f;

    private const float LaunchDistance = 0.6f;
    private const float Skin = 0.02f;
    private const float Loft = 0.2f;
    private const float Tumble = 4f;
    private const float CarriedSpeed = 0.5f;
    private const float StillSpeed = 0.15f;
    private const float StillTime = 0.25f;
    private const float FlightLimit = 6f;
    private const float FloorDepth = 40f;
    private const float NoFloorLimit = 0.3f;
    private const float FallLimit = 12f;
    private const float SettleTime = 0.15f;
    private const float NoticeTime = 2.5f;
    private const float ProbeHeight = 0.5f;
    private const int StandsPerFrame = 120;
    private static readonly RaycastHit[] hits = new RaycastHit[32];
    private static readonly Collider[] overlaps = new Collider[32];

    private EStage stage;
    private CharacterController thrower;
    private Transform view;
    private ReachSearch search;
    private float reach;
    private float age;
    private float stillTime;
    private float floorlessTime;
    private float launchHeight;
    private float noticeUntil;
    private bool passingThrower;
    private Transform support;
    private Vector3 fromPosition;
    private Quaternion fromRotation;
    private Vector3 restPosition;
    private Quaternion restRotation;

    internal bool Active => stage != EStage.Idle;
    internal bool WasReturned => Time.time < noticeUntil;

    // 눈앞이 막혀 던질 공간이 없으면 거짓을 반환하고 계속 들고 있는다.
    internal bool TryLaunch(Transform _view, CharacterController _thrower, float _power, float _reach)
    {
        Vector3 scale = transform.lossyScale;
        Vector3 extents = Vector3.Scale(box.size, scale) * 0.5f;
        Quaternion rotation = Quaternion.Euler(0f, _view.eulerAngles.y, 0f);
        int count = Physics.OverlapBoxNonAlloc(_view.position, extents, overlaps, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (overlaps[i] != _thrower)
            {
                return false;
            }
        }

        // 눈에서 상자째로 밀어 보아 벽 너머에서 출발하지 않게 한다.
        float distance = LaunchDistance;
        count = Physics.BoxCastNonAlloc(_view.position, extents, _view.forward, hits, rotation, LaunchDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (ReachSearch.Nearest(hits, count, _thrower, null, out RaycastHit wall))
        {
            distance = Mathf.Max(0f, wall.distance - Skin);
        }

        thrower = _thrower;
        view = _view;
        reach = _reach;
        Vector3 center = _view.position + _view.forward * distance;
        item.Fly(center - rotation * Vector3.Scale(box.center, scale), rotation);
        Physics.SyncTransforms();
        Physics.IgnoreCollision(box, thrower, true);
        passingThrower = true;
        launchHeight = center.y;
        age = 0f;
        stillTime = 0f;
        floorlessTime = 0f;
        noticeUntil = 0f;

        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        Vector3 carried = Vector3.ProjectOnPlane(_thrower.velocity, Vector3.up) * CarriedSpeed;
        body.linearVelocity = (_view.forward + Vector3.up * Loft).normalized * Mathf.Lerp(weakSpeed, strongSpeed, _power) + carried;
        body.angularVelocity = _view.right * Tumble;
        stage = EStage.Flying;
        enabled = true;
        return true;
    }

    private void FixedUpdate()
    {
        if (stage != EStage.Flying)
        {
            return;
        }

        if (passingThrower && !box.bounds.Intersects(thrower.bounds))
        {
            passingThrower = false;
            Physics.IgnoreCollision(box, thrower, false);
        }

        float step = Time.fixedDeltaTime;
        age += step;
        bool still = body.linearVelocity.sqrMagnitude < StillSpeed * StillSpeed && body.angularVelocity.sqrMagnitude < 1f;
        stillTime = still ? stillTime + step : 0f;
        floorlessTime = HasFloorBelow() ? 0f : floorlessTime + step;
        if (floorlessTime > NoFloorLimit || body.position.y < launchHeight - FallLimit)
        {
            Stop();
            Return();
        }
        else if (stillTime > StillTime || age > FlightLimit)
        {
            Stop();
            Settle();
        }
    }

    private bool HasFloorBelow()
    {
        int count = Physics.RaycastNonAlloc(box.bounds.center, Vector3.down, hits, FloorDepth, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return ReachSearch.Nearest(hits, count, box, thrower, out _);
    }

    private void OnCollisionEnter(Collision _collision)
    {
        // 수레 옆면 아래쪽에 부딪힌 것은 튕겨 나오고, 위로 들어온 것만 싣는다.
        if (stage != EStage.Flying || !_collision.collider.TryGetComponent(out HandItem cart) || !cart.CanReceive(item) || box.bounds.center.y < _collision.collider.bounds.center.y)
        {
            return;
        }

        Stop();
        item.TryDeliverTo(cart);
        Finish();
    }

    private void Update()
    {
        switch (stage)
        {
            case EStage.Settling:
            {
                age += Time.deltaTime;
                float t = Mathf.Clamp01(age / SettleTime);
                transform.SetPositionAndRotation(Vector3.Lerp(fromPosition, restPosition, t), Quaternion.Slerp(fromRotation, restRotation, t));
                if (t >= 1f)
                {
                    Rest();
                    search = new ReachSearch(thrower, view.position.y, reach, box, box.bounds.center, true);
                    stage = EStage.Checking;
                }
                break;
            }
            case EStage.Checking:
            {
                if (!search.Step(StandsPerFrame))
                {
                    break;
                }
                if (search.Found)
                {
                    Finish();
                }
                else
                {
                    box.enabled = false;
                    if (!TryPlaceNearest())
                    {
                        Return();
                    }
                }
                break;
            }
            case EStage.Returning:
            {
                if (search.Step(StandsPerFrame) && !TryPlaceNearest() && search.Exhausted)
                {
                    // 플레이어가 비좁은 곳에 있어 놓을 자리가 없으면 움직인 뒤의 위치에서 다시 찾는다.
                    Return();
                }
                break;
            }
        }
    }

    // 물리를 멈추고 자리 검사에 보따리 자신이 걸리지 않게 충돌체를 끈다.
    private void Stop()
    {
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.interpolation = RigidbodyInterpolation.None;
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
        if (passingThrower)
        {
            passingThrower = false;
            Physics.IgnoreCollision(box, thrower, false);
        }
        fromPosition = transform.position;
        fromRotation = transform.rotation;
        box.enabled = false;
    }

    private void Settle()
    {
        Vector3 center = transform.TransformPoint(box.center);
        if (!FindRest(center))
        {
            Return();
            return;
        }
        age = 0f;
        stage = EStage.Settling;
    }

    private void Return()
    {
        search = new ReachSearch(thrower, view.position.y, reach, box, transform.position, false);
        stage = EStage.Returning;
    }

    private bool FindRest(Vector3 _above)
    {
        Quaternion facing = Quaternion.LookRotation(FlatForward(), Vector3.up);
        return Physics.Raycast(_above, Vector3.down, out RaycastHit hit, ProbeHeight * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && item.TryFindRest(hit, facing, out restPosition, out restRotation, out support);
    }

    private Vector3 FlatForward()
    {
        Vector3 forward = Vector3.ProjectOnPlane(fromRotation * Vector3.forward, Vector3.up);
        return forward.sqrMagnitude > 0.01f ? forward : Vector3.forward;
    }

    private bool TryPlaceNearest()
    {
        List<Vector3> stands = search.NearestStands();
        foreach (Vector3 stand in stands)
        {
            if (FindRest(stand + Vector3.up * ProbeHeight))
            {
                Rest();
                noticeUntil = Time.time + NoticeTime;
                Finish();
                return true;
            }
        }
        return false;
    }

    private void Rest()
    {
        transform.SetParent(support, true);
        transform.SetPositionAndRotation(restPosition, restRotation);
        box.enabled = true;
        Physics.SyncTransforms();
    }

    private void Finish()
    {
        search = null;
        stage = EStage.Idle;
        enabled = false;
        item.Land();
    }
}
