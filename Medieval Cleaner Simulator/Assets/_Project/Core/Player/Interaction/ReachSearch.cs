using System.Collections.Generic;
using UnityEngine;

// 플레이어가 서 있는 곳부터 걸어서 갈 수 있는 자리를 목표에 가까운 순서로 넓혀 가며 찾는다.
// 여러 프레임에 나누어 계산해 던질 때 화면이 끊기지 않게 한다.
internal sealed class ReachSearch
{
    private const float Cell = 0.25f;
    private const float LevelHeight = 0.15f;
    private const float StepHeight = 0.28f;
    private const float DropHeight = 1.2f;
    private const float Skin = 0.03f;
    private const float Range = 16f;
    private const int StandLimit = 10000;
    private const float CloseEnough = 0.4f;
    private static readonly Vector3[] ways = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
    private static readonly RaycastHit[] hits = new RaycastHit[32];

    private readonly List<Vector3> open = new List<Vector3>();
    private readonly HashSet<Vector3Int> seen = new HashSet<Vector3Int>();
    private readonly List<Vector3> stands = new List<Vector3>();
    private readonly CharacterController walker;
    private readonly Collider item;
    private readonly bool mustSee;
    private readonly float eyeHeight;
    private readonly float reach;
    private readonly Vector3 start;
    private readonly Vector3 goal;

    internal bool Found { get; private set; }
    internal bool Exhausted => open.Count == 0 || stands.Count >= StandLimit;

    // _mustSee가 참이면 걸어가서 실제로 조준할 수 있는지까지 확인하고, 거짓이면 가까운 자리만 모은다.
    internal ReachSearch(CharacterController _walker, float _eyeY, float _reach, Collider _item, Vector3 _goal, bool _mustSee)
    {
        walker = _walker;
        item = _item;
        mustSee = _mustSee;
        reach = _reach;
        goal = _goal;
        Bounds body = _walker.bounds;
        start = new Vector3(body.center.x, body.min.y, body.center.z);
        eyeHeight = _eyeY - start.y;
        seen.Add(Key(start));
        open.Add(start);
    }

    // 더 살필 자리가 없거나 목표에 맞는 자리를 찾으면 참을 반환한다. 찾은 자리에 놓지 못했으면 이어서 부른다.
    internal bool Step(int _count)
    {
        for (int i = 0; i < _count; i++)
        {
            if (Exhausted)
            {
                return true;
            }

            Vector3 feet = TakeNearest();
            stands.Add(feet);
            if (mustSee ? CanSee(feet) : (feet - goal).sqrMagnitude < CloseEnough * CloseEnough)
            {
                Found = true;
            }
            Expand(feet);
        }
        return Found;
    }

    internal List<Vector3> NearestStands()
    {
        stands.Sort((_a, _b) => (_a - goal).sqrMagnitude.CompareTo((_b - goal).sqrMagnitude));
        return stands;
    }

    private Vector3 TakeNearest()
    {
        int best = 0;
        for (int i = 1; i < open.Count; i++)
        {
            if ((open[i] - goal).sqrMagnitude < (open[best] - goal).sqrMagnitude)
            {
                best = i;
            }
        }
        Vector3 feet = open[best];
        open[best] = open[open.Count - 1];
        open.RemoveAt(open.Count - 1);
        return feet;
    }

    private void Expand(Vector3 _feet)
    {
        foreach (Vector3 way in ways)
        {
            // 낮은 문은 그대로 지나가고, 막히면 계단 한 단만큼 올라가 본다.
            if ((TryWalk(_feet, way, Skin, out Vector3 next) || TryWalk(_feet, way, StepHeight, out next)) && InRange(next) && seen.Add(Key(next)))
            {
                open.Add(next);
            }
        }
    }

    // 멀리 떨어진 보따리도 돌려놓을 수 있도록 던진 사람 주변은 언제나 살핀다.
    private bool InRange(Vector3 _point)
    {
        return Mathf.Min((_point - goal).sqrMagnitude, (_point - start).sqrMagnitude) < Range * Range;
    }

    private bool TryWalk(Vector3 _feet, Vector3 _way, float _lift, out Vector3 _next)
    {
        float radius = walker.radius;
        Vector3 low = _feet + Vector3.up * (_lift + radius);
        Vector3 high = _feet + Vector3.up * (_lift + walker.height - radius);
        _next = _feet + _way * Cell;
        int count = Physics.CapsuleCastNonAlloc(low, high, radius - Skin, _way, hits, Cell, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (FindBlock(count, out _))
        {
            return false;
        }

        count = Physics.SphereCastNonAlloc(low + _way * Cell, radius - Skin, Vector3.down, hits, _lift + DropHeight, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (!FindBlock(count, out RaycastHit floor))
        {
            return false;
        }
        _next.y += _lift + Skin - floor.distance;
        return true;
    }

    // 바닥의 보따리는 플레이어가 집어서 치울 수 있으므로 길을 막는 것으로 보지 않는다.
    private bool FindBlock(int _count, out RaycastHit _nearest)
    {
        int kept = 0;
        for (int i = 0; i < _count; i++)
        {
            if (!hits[i].collider.TryGetComponent(out ThrownBundle _))
            {
                hits[kept] = hits[i];
                kept++;
            }
        }
        return Nearest(hits, kept, walker, item, out _nearest);
    }

    private bool CanSee(Vector3 _feet)
    {
        Vector3 eye = _feet + Vector3.up * eyeHeight;
        Bounds bounds = item.bounds;
        return CanSee(eye, bounds.center) || CanSee(eye, bounds.center + Vector3.up * (bounds.extents.y * 0.8f));
    }

    private bool CanSee(Vector3 _eye, Vector3 _point)
    {
        int count = Physics.RaycastNonAlloc(_eye, _point - _eye, hits, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return Nearest(hits, count, walker, null, out RaycastHit hit) && hit.collider == item;
    }

    private Vector3Int Key(Vector3 _point)
    {
        Vector3 offset = _point - start;
        return Vector3Int.RoundToInt(new Vector3(offset.x / Cell, offset.y / LevelHeight, offset.z / Cell));
    }

    internal static bool Nearest(RaycastHit[] _hits, int _count, Collider _ignored, Collider _alsoIgnored, out RaycastHit _nearest)
    {
        _nearest = default;
        bool found = false;
        for (int i = 0; i < _count; i++)
        {
            Collider other = _hits[i].collider;
            if (other == _ignored || other == _alsoIgnored || (found && _hits[i].distance >= _nearest.distance))
            {
                continue;
            }
            _nearest = _hits[i];
            found = true;
        }
        return found;
    }
}
