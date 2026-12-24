using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer), typeof(BoxCollider))]
public abstract class DirtSurface : MonoBehaviour, IMess
{
    private const int resolution = 192;
    private const int shareStep = 4;
    protected abstract Color32 CleanColor { get; }
    protected abstract Color32 Sample(float _u, float _v);
    // 같은 번호의 오염은 그림이 같다. 넓은 현장에 들어갈 때 같은 그림을 수백 번 계산하지 않도록 나눠 쓴다
    protected abstract int PatternId { get; }
    private static readonly Dictionary<int, Color32[]> patterns = new Dictionary<int, Color32[]>();
    private readonly Color32[] pixels = new Color32[resolution * resolution];
    private Texture2D surface;
    private Vector2 size;
    private Color32 clean;
    private int initialDirty;
    private int remaining;
    private Renderer[] parts;
    internal bool IsClean => remaining == 0;
    bool IMess.NeedsCleaning => !IsClean;
    bool IMess.IsPainted => true;
    float IMess.Gap => OutlineGap;
    protected virtual float OutlineGap => 0.12f;
    Renderer[] IMess.Parts => parts;
    internal event System.Action ProgressChanged;
    internal virtual float Progress => initialDirty == 0 ? 1f : 1f - (float)remaining / initialDirty;

    protected void Awake()
    {
        if (Application.IsPlaying(this))
        {
            parts = new Renderer[] { GetComponent<MeshRenderer>() };
            Paint();
        }
    }

#if UNITY_EDITOR
    // Play 전에도 배치를 확인하도록 편집 화면에 같은 그림을 보여 준다. 씬에는 저장하지 않는다.
    protected void OnEnable()
    {
        if (!Application.IsPlaying(this))
        {
            Paint();
        }
    }

    protected void OnValidate()
    {
        if (surface != null && !Application.IsPlaying(this))
        {
            Paint();
        }
    }

    protected void OnDisable()
    {
        if (!Application.IsPlaying(this))
        {
            GetComponent<MeshRenderer>().SetPropertyBlock(null);
            DestroyImmediate(surface);
        }
    }
#endif

    private void Paint()
    {
        size = transform.lossyScale;
        if (surface == null)
        {
            surface = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            surface.wrapMode = TextureWrapMode.Clamp;
            surface.hideFlags = HideFlags.DontSave;
        }
        remaining = 0;
        clean = CleanColor;
        if (!patterns.TryGetValue(PatternId, out Color32[] pattern))
        {
            pattern = DrawPattern();
            patterns.Add(PatternId, pattern);
        }
        for (int i = 0; i < pattern.Length; i++)
        {
            pixels[i] = pattern[i];
            if (pattern[i].a != clean.a)
            {
                remaining++;
            }
        }
        initialDirty = remaining;
        Upload();
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", surface);
        properties.SetFloat("_CleanAlpha", clean.a / 255f);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }

    private Color32[] DrawPattern()
    {
        var pattern = new Color32[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                pattern[y * resolution + x] = Sample((x + 0.5f) / resolution, (y + 0.5f) / resolution);
            }
        }
        return pattern;
    }

    protected void NotifyProgressChanged()
    {
        ProgressChanged?.Invoke();
    }

    // 오염 면을 격자로 나눈 한 칸에서 아직 남은 오염의 비율. 지도처럼 작게 그리는 곳에 쓴다.
    internal float DirtyShare(int _x, int _y, int _cells)
    {
        int span = resolution / _cells;
        int dirty = 0;
        int samples = 0;
        for (int y = shareStep / 2; y < span; y += shareStep)
        {
            for (int x = shareStep / 2; x < span; x += shareStep)
            {
                samples++;
                if (pixels[(_y * span + y) * resolution + _x * span + x].a != clean.a)
                {
                    dirty++;
                }
            }
        }
        return (float)dirty / samples;
    }

    private void Upload()
    {
        surface.SetPixels32(pixels);
        surface.Apply(false);
    }

    internal void Wipe(Vector2 _from, Vector2 _to, float _radius)
    {
        // 오염 평면의 두 접촉점 사이를 연결해 빠른 마우스 이동에도 빈틈을 남기지 않는다.
        Vector2 start = Vector2.Scale(_from + Vector2.one * 0.5f, size);
        Vector2 end = Vector2.Scale(_to + Vector2.one * 0.5f, size);
        Vector2 path = end - start;
        Vector2 cell = size / resolution;
        Vector2 min = Vector2.Min(start, end) - Vector2.one * _radius;
        Vector2 max = Vector2.Max(start, end) + Vector2.one * _radius;
        int xMin = Mathf.Max(0, Mathf.FloorToInt(min.x / cell.x));
        int yMin = Mathf.Max(0, Mathf.FloorToInt(min.y / cell.y));
        int xMax = Mathf.Min(resolution, Mathf.CeilToInt(max.x / cell.x));
        int yMax = Mathf.Min(resolution, Mathf.CeilToInt(max.y / cell.y));
        bool changed = false;
        for (int y = yMin; y < yMax; y++)
        {
            for (int x = xMin; x < xMax; x++)
            {
                int index = y * resolution + x;
                if (pixels[index].a == clean.a)
                {
                    continue;
                }

                Vector2 offset = new Vector2((x + 0.5f) * cell.x, (y + 0.5f) * cell.y) - start;
                float t = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(offset, path) / path.sqrMagnitude) : 0f;
                if ((offset - path * t).sqrMagnitude <= _radius * _radius)
                {
                    pixels[index] = clean;
                    remaining--;
                    changed = true;
                }
            }
        }

        if (changed)
        {
            Upload();
            NotifyProgressChanged();
        }
    }

    protected void OnDestroy()
    {
        if (Application.IsPlaying(this))
        {
            Destroy(surface);
        }
    }
}
