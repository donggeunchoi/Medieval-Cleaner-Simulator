using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 의뢰 현장에 남은 오염과 쓰레기를 지도 위에 실제 위치와 모양으로 그린다.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MapDebrisView : MaskableGraphic
{
    [SerializeField] private Color dirtColor = new Color32(36, 48, 60, 235);
    // 다른 씬의 쓰레기 핀과 같은 색
    [SerializeField] private Color litterColor = new Color32(203, 67, 37, 255);
    [SerializeField] private Color litterEdge = new Color32(58, 20, 16, 255);
    [SerializeField, Min(0f)] private float edgeWidth = 1.5f;
    // 작은 물건과 벽에 붙은 오염도 지도에서 알아볼 수 있는 최소 크기
    [SerializeField, Min(1f)] private float minimumSize = 7f;

    private const int Cells = 8;
    // 넓은 현장은 오염 한 곳이 몇 픽셀뿐이라 모양을 나누지 않고 한 칸으로 그린다
    private const float WideFieldScale = 6f;
    private const float DirtyThreshold = 0.15f;
    private const float CleanedFade = 0.75f;
    private readonly Dictionary<HandItem, BoxCollider> litterShapes = new Dictionary<HandItem, BoxCollider>();
    [SerializeField] private SurfaceProgressView preview;
    private QuestField field;

    internal void ShowPreview(Vector2 _center, float _scale)
    {
        center = _center;
        scale = _scale;
        foreach (HandItem item in preview.Litter)
        {
            litterShapes.Add(item, item.GetComponent<BoxCollider>());
        }
        preview.TargetsChanged += SetVerticesDirty;
        SetVerticesDirty();
    }
    private Vector2 center;
    private float scale;
    private float lowest = float.NegativeInfinity;
    private float highest = float.PositiveInfinity;

    // 여러 층인 현장에서 한 층의 높이 범위에 있는 것만 그린다
    internal void ShowBetween(float _lowest, float _highest)
    {
        lowest = _lowest;
        highest = _highest;
        SetVerticesDirty();
    }

    private bool IsShown(Transform _item)
    {
        float height = field ? field.transform.InverseTransformPoint(_item.position).y : _item.position.y;
        return height >= lowest && height < highest;
    }

    internal void Show(QuestField _field, Vector2 _center, float _scale)
    {
        Unfollow();
        field = _field;
        center = _center;
        scale = _scale;
        lowest = float.NegativeInfinity;
        highest = float.PositiveInfinity;
        if (field)
        {
            foreach (HandItem item in field.Litter)
            {
                litterShapes.Add(item, item.GetComponent<BoxCollider>());
            }
            field.ProgressChanged += SetVerticesDirty;
        }
        SetVerticesDirty();
    }

    protected override void OnDestroy()
    {
        if (preview)
        {
            preview.TargetsChanged -= SetVerticesDirty;
        }
        Unfollow();
        base.OnDestroy();
    }

    private void Unfollow()
    {
        if (field)
        {
            field.ProgressChanged -= SetVerticesDirty;
        }
        field = null;
        litterShapes.Clear();
    }

    protected override void OnPopulateMesh(VertexHelper _helper)
    {
        _helper.Clear();
        if (!field && (!preview || scale <= 0f))
        {
            return;
        }

        foreach (PullAway pull in field ? field.Pulls : preview.PullTargets)
        {
            if (!pull.IsCleared && IsShown(pull.transform))
            {
                Vector2 size = Vector2.one * minimumSize;
                AddQuad(_helper, ToMap(pull.transform.position) - size * 0.5f, Vector2.right * minimumSize, Vector2.up * minimumSize, dirtColor);
            }
        }
        if (field)
        {
            foreach (PracticeTarget target in field.GardenTargets)
            {
                if (!target.IsDone && !target.MustKeep && IsShown(target.transform))
                {
                    Vector2 size = Vector2.one * minimumSize;
                    AddQuad(_helper, ToMap(target.transform.position) - size * 0.5f, Vector2.right * minimumSize, Vector2.up * minimumSize, dirtColor);
                }
            }
        }
        foreach (DirtSurface surface in field ? field.Surfaces : preview.Surfaces)
        {
            if (surface.Progress < 1f && IsShown(surface.transform))
            {
                AddDirt(_helper, surface);
            }
        }
        foreach (HandItem item in field ? field.Litter : preview.Litter)
        {
            if (!item.IsCollected && IsShown(item.transform))
            {
                AddLitter(_helper, litterShapes[item]);
            }
        }
    }

    private void AddDirt(VertexHelper _helper, DirtSurface _surface)
    {
        Transform plane = _surface.transform;
        Vector2 middle = ToMap(plane.position);
        Vector2 right = ToMap(plane.TransformPoint(Vector3.right)) - middle;
        Vector2 up = ToMap(plane.TransformPoint(Vector3.up)) - middle;
        Widen(ref right, ref up);
        Color tint = dirtColor * color;
        tint.a *= 1f - CleanedFade * _surface.Progress;
        if (scale < WideFieldScale)
        {
            AddQuad(_helper, middle - (right + up) * 0.5f, right, up, tint);
            return;
        }
        // 한 얼룩의 모든 칸이 같은 광원을 공유해야 격자 경계가 보이지 않는다.
        int startVertex = _helper.currentVertCount;
        Vector2 gradient = LightGradient(right, up) / Cells;
        for (int y = 0; y < Cells; y++)
        {
            for (int x = 0; x < Cells; x++)
            {
                if (_surface.DirtyShare(x, y, Cells) < DirtyThreshold)
                {
                    continue;
                }
                Vector2 corner = middle + right * ((float)x / Cells - 0.5f) + up * ((float)y / Cells - 0.5f);
                float light = (x - Cells * 0.5f) * gradient.x + (y - Cells * 0.5f) * gradient.y;
                AddShadedQuad(_helper, corner, right / Cells, up / Cells, tint, light, gradient.x, gradient.y);
            }
        }
        // 격자 표본보다 작은 잔여 오염도 실제 완료 전까지 찾을 수 있어야 한다.
        if (_helper.currentVertCount == startVertex)
        {
            Vector2 size = Vector2.one * minimumSize;
            AddQuad(_helper, middle - size * 0.5f, Vector2.right * minimumSize, Vector2.up * minimumSize, dirtColor * color);
        }
    }

    private void AddLitter(VertexHelper _helper, BoxCollider _box)
    {
        Transform item = _box.transform;
        Vector2 middle = ToMap(item.TransformPoint(_box.center));
        Vector2 right = ToMap(item.TransformPoint(_box.center + Vector3.right * _box.size.x)) - middle;
        Vector2 up = ToMap(item.TransformPoint(_box.center + Vector3.up * _box.size.y)) - middle;
        Vector2 forward = ToMap(item.TransformPoint(_box.center + Vector3.forward * _box.size.z)) - middle;
        // 옆으로 누운 물건도 위에서 보이는 두 변으로 그린다.
        if (right.sqrMagnitude < up.sqrMagnitude && right.sqrMagnitude < forward.sqrMagnitude)
        {
            right = forward;
        }
        else if (up.sqrMagnitude < forward.sqrMagnitude)
        {
            up = forward;
        }
        Widen(ref right, ref up);
        Vector2 outerRight = right + right.normalized * (edgeWidth * 2f);
        Vector2 outerUp = up + up.normalized * (edgeWidth * 2f);
        AddShadedQuad(_helper, middle - (outerRight + outerUp) * 0.5f, outerRight, outerUp, litterEdge * color, 0f, 0f, 0f);
        AddQuad(_helper, middle - (right + up) * 0.5f, right, up, litterColor * color);
    }

    // 현장 사본은 마을 바깥에 배치되므로 원본 도면의 로컬 좌표로 환산한다.
    private Vector2 ToMap(Vector3 _world)
    {
        Vector3 local = field ? field.transform.InverseTransformPoint(_world) : _world;
        return (new Vector2(local.x, local.z) - center) * scale;
    }

    // 벽면처럼 위에서 선으로 보이는 변은 직각 방향으로 두께를 준다.
    private void Widen(ref Vector2 _right, ref Vector2 _up)
    {
        if (_right.sqrMagnitude >= _up.sqrMagnitude)
        {
            _right = AtLeast(_right, Vector2.right);
            _up = AtLeast(_up, Vector2.Perpendicular(_right).normalized);
        }
        else
        {
            _up = AtLeast(_up, Vector2.up);
            _right = AtLeast(_right, -Vector2.Perpendicular(_up).normalized);
        }
    }

    private Vector2 AtLeast(Vector2 _side, Vector2 _fallback)
    {
        float length = _side.magnitude;
        if (length >= minimumSize)
        {
            return _side;
        }
        return (length > 1f ? _side / length : _fallback) * minimumSize;
    }

    private static void AddQuad(VertexHelper _helper, Vector2 _corner, Vector2 _right, Vector2 _up, Color _color)
    {
        Vector2 gradient = LightGradient(_right, _up);
        AddShadedQuad(_helper, _corner, _right, _up, _color, -0.5f * (gradient.x + gradient.y), gradient.x, gradient.y);
    }

    // 지도 왼쪽 위는 밝게, 오른쪽 아래는 어둡게 한다. 청소 진행도에 따른 알파는 보존한다.
    private static Vector2 LightGradient(Vector2 _right, Vector2 _up)
    {
        Vector2 direction = new Vector2(-0.65f, 1f);
        Vector2 gradient = new Vector2(Vector2.Dot(_right, direction), Vector2.Dot(_up, direction));
        return gradient / Mathf.Max(0.001f, Mathf.Abs(gradient.x) + Mathf.Abs(gradient.y));
    }

    private static Color Shade(Color _tint, float _light)
    {
        Color target = _light > 0f ? new Color(1f, 0.94f, 0.78f, _tint.a) : new Color(0f, 0f, 0f, _tint.a);
        return Color.Lerp(_tint, target, _light > 0f ? _light * 0.96f : -_light * 1.45f);
    }

    private static void AddShadedQuad(VertexHelper _helper, Vector2 _corner, Vector2 _right, Vector2 _up, Color _color, float _light, float _across, float _along)
    {
        int first = _helper.currentVertCount;
        _helper.AddVert(_corner, Shade(_color, _light), Vector2.zero);
        _helper.AddVert(_corner + _up, Shade(_color, _light + _along), Vector2.zero);
        _helper.AddVert(_corner + _right + _up, Shade(_color, _light + _across + _along), Vector2.zero);
        _helper.AddVert(_corner + _right, Shade(_color, _light + _across), Vector2.zero);
        _helper.AddTriangle(first, first + 1, first + 2);
        _helper.AddTriangle(first, first + 2, first + 3);
    }
}
