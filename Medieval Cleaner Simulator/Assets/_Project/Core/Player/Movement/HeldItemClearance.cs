using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 벽에 붙어 섰을 때 손과 도구가 벽을 뚫지 않게 한다.
// 카메라 자식을 눈 위치 기준으로 줄이면 화면의 크기와 위치는 그대로이고 깊이만 벽 앞으로 당겨진다.
// 팔과 그림자가 원래 크기로 계산된 뒤에 줄이고, 그리기가 끝나면 바로 되돌린다.
[DefaultExecutionOrder(120)]
[RequireComponent(typeof(Camera))]
public sealed class HeldItemClearance : MonoBehaviour
{
    private struct Rest
    {
        internal Transform part;
        internal Vector3 position;
        internal Vector3 scale;
    }

    private const float WallGap = 0.02f;
    private const float FingerLength = 0.12f;
    private const float OpenFingerLength = 0.22f;
    private const float SampleGap = 0.08f;

    [SerializeField] private FirstPersonArms arms;
    [SerializeField, Range(0.1f, 1f)] private float minScale = 0.15f;

    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly List<Rest> rests = new List<Rest>();
    private Camera view;
    private float nearPlane;

    private void Awake()
    {
        view = GetComponent<Camera>();
        nearPlane = view.nearClipPlane;
    }

    private void OnEnable()
    {
        RenderPipelineManager.endContextRendering += OnRendered;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endContextRendering -= OnRendered;
        Restore();
    }

    private void Update()
    {
        // 화면을 그리지 않은 프레임에도 줄어든 크기가 다음 계산에 남지 않게 한다.
        Restore();
    }

    private void LateUpdate()
    {
        Restore();
        float scale = FreeScale();
        if (scale >= 1f)
        {
            return;
        }

        foreach (Transform part in transform)
        {
            rests.Add(new Rest { part = part, position = part.localPosition, scale = part.localScale });
            part.localPosition *= scale;
            part.localScale *= scale;
        }
        // 가까워진 팔이 잘려 소매 속이 보이지 않도록 근평면도 같은 비율로 당긴다.
        view.nearClipPlane = nearPlane * scale;
    }

    private void OnRendered(ScriptableRenderContext _context, List<Camera> _cameras)
    {
        // 에디터의 Scene 창 등 다른 카메라가 먼저 그려져도 플레이어 화면까지는 유지한다.
        if (_cameras.Contains(view))
        {
            Restore();
        }
    }

    private void Restore()
    {
        if (rests.Count == 0)
        {
            return;
        }

        view.nearClipPlane = nearPlane;
        foreach (Rest rest in rests)
        {
            if (rest.part != null)
            {
                rest.part.localPosition = rest.position;
                rest.part.localScale = rest.scale;
            }
        }
        rests.Clear();
    }

    // 눈에서 손과 도구의 전체까지 막힌 곳이 없도록 하는 가장 큰 배율
    private float FreeScale()
    {
        float scale = 1f;
        GetComponentsInChildren(false, renderers);
        foreach (Renderer part in renderers)
        {
            // 팔은 경계 상자에 어깨까지 들어가므로 아래에서 손끝만 따로 확인한다.
            // 바닥에 퍼지는 먼지는 손에 든 물건이 아니므로 제외한다.
            if (!part.enabled || part is SkinnedMeshRenderer || part is ParticleSystemRenderer)
            {
                continue;
            }

            Bounds bounds = part.localBounds;
            Matrix4x4 matrix = part.localToWorldMatrix;
            // 각 구간을 감싼 구로 검사해 모서리 사이의 얇은 기둥과 굽은 표면도 잡는다.
            Vector3 size = Vector3.Scale(bounds.size, part.transform.lossyScale);
            size.Set(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            int length = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            int steps = Mathf.Max(1, Mathf.CeilToInt(size[length] / SampleGap));
            size[length] /= steps;
            float radius = size.magnitude * 0.5f;
            Vector3 center = bounds.center;
            for (int step = 0; step < steps; step++)
            {
                center[length] = bounds.min[length] + bounds.size[length] * ((step + 0.5f) / steps);
                scale = Mathf.Min(scale, FreeScale(matrix.MultiplyPoint3x4(center), radius));
            }
        }
        scale = Mathf.Min(scale, FreeScale(arms.Left));
        scale = Mathf.Min(scale, FreeScale(arms.Right));
        return Mathf.Max(scale, minScale);
    }

    private float FreeScale(FirstPersonArms.Arm _arm)
    {
        if (!_arm.Visible)
        {
            return 1f;
        }

        Vector3 hand = _arm.Hand.position;
        float length = Mathf.Lerp(FingerLength, OpenFingerLength, _arm.Openness);
        float knuckles = FreeScale(hand + (hand - _arm.Fore.position).normalized * length);
        return Mathf.Min(knuckles, FreeScale(hand + transform.forward * length));
    }

    private float FreeScale(Vector3 _point, float _radius = 0f)
    {
        Vector3 offset = _point - transform.position;
        float distance = offset.magnitude;
        if (distance <= WallGap)
        {
            return 1f;
        }

        Ray ray = new Ray(transform.position, offset);
        bool blocked = _radius > 0f
            ? Physics.SphereCast(ray, _radius, out RaycastHit hit, distance + WallGap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            : Physics.Raycast(ray, out hit, distance + WallGap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (!blocked)
        {
            return 1f;
        }
        return Mathf.Max(0f, hit.distance - WallGap) / distance;
    }
}
