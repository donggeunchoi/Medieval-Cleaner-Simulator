using UnityEngine;

// 대걸레가 문지르는 바닥에 비누 거품을 남긴다. 청소 판정에는 영향을 주지 않는다.
// 두 파티클은 Player.prefab에 한 벌만 두고 재사용한다. 동시에 보이는 수는 각 파티클의 Max Particles가 정한다.
public sealed class MopFoam : MonoBehaviour
{
    [SerializeField] private ParticleSystem suds;
    [SerializeField] private ParticleSystem bubbles;
    [SerializeField, Min(0f)] private float sudsPerSecond = 22f;
    [SerializeField, Min(0f)] private float bubblesPerSecond = 4f;
    // 얼룩이 없는 바닥에서는 거품이 덜 난다
    [SerializeField, Range(0f, 1f)] private float cleanFloorAmount = 0.4f;
    // 걸레 머리의 좌우 절반 폭과 앞뒤 절반 폭
    [SerializeField, Min(0f)] private float halfWidth = 0.3f;
    [SerializeField, Min(0f)] private float halfDepth = 0.12f;
    [SerializeField, Min(0f)] private float strokeLength = 0.24f;

    private const float floorProbe = 0.1f;
    private const float floorSlope = 0.7f;
    // 평면 거품이 바닥과 얼룩에 묻히지 않을 만큼만 띄운다
    private const float lift = 0.012f;
    private const float dirtHeight = 0.08f;
    private float pendingSuds;
    private float pendingBubbles;

    internal float HalfWidth => halfWidth;
    internal float HalfDepth => halfDepth;

    internal Vector3 StrokeCenter(Vector3 _point, Vector3 _ahead, float _push)
    {
        return _point + _ahead * ((_push - 0.5f) * strokeLength);
    }

    // _push는 걸레를 민 정도(0~1), _toolRadius는 등급에 따라 닦이는 반경이다
    internal void Rub(Vector3 _point, Vector3 _forward, float _push, float _toolRadius, bool _onDirt)
    {
        float amount = Time.deltaTime * (_onDirt ? 1f : cleanFloorAmount);
        Vector3 ahead = _forward.normalized;
        Vector3 center = StrokeCenter(_point, ahead, _push);
        Vector3 depth = ahead * halfDepth;
        Vector3 width = Vector3.Cross(Vector3.up, ahead) * Mathf.Max(halfWidth, _toolRadius);
        pendingSuds += amount * sudsPerSecond;
        pendingBubbles += amount * bubblesPerSecond;
        Emit(suds, ref pendingSuds, center, width, depth);
        Emit(bubbles, ref pendingBubbles, center, width, depth);
    }

    private static void Emit(ParticleSystem _particles, ref float _pending, Vector3 _center, Vector3 _width, Vector3 _depth)
    {
        for (; _pending >= 1f; _pending -= 1f)
        {
            Vector2 offset = Random.insideUnitCircle;
            Vector3 above = _center + _width * offset.x + _depth * offset.y + Vector3.up * floorProbe;
            // 계단 끝이나 벽 속에 거품이 떠 있지 않도록 발밑이 있는 자리에만 놓는다.
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit floor, floorProbe * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || floor.normal.y < floorSlope)
            {
                continue;
            }
            float dirt = _center.y - floor.point.y;
            dirt = dirt > 0f && dirt < dirtHeight ? dirt : 0f;
            _particles.Emit(new ParticleSystem.EmitParams { position = floor.point + Vector3.up * (dirt + lift), applyShapeToPosition = false }, 1);
        }
    }
}
