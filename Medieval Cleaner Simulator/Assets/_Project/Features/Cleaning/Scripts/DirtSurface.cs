using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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
    private sealed class Pattern
    {
        internal Color32[] colors;
        internal Texture2D normals;
        internal int users;
        internal int dirtyCount;
    }

    private static readonly Dictionary<int, Pattern> patterns = new Dictionary<int, Pattern>();
    private Pattern activePattern;
    private Color32[] pixels;
    private Texture2D surface;
    private Vector2 size;
    private Color32 clean;
    private int initialDirty;
    private float[] shares;
    private int cachedCells;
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
            ReleasePattern();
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
        clean = CleanColor;
        if (!patterns.TryGetValue(PatternId, out Pattern shared))
        {
            shared = new Pattern { colors = DrawPattern() };
            foreach (Color32 pixel in shared.colors)
            {
                if (pixel.a != clean.a)
                {
                    shared.dirtyCount++;
                }
            }
            patterns.Add(PatternId, shared);
        }
        if (activePattern != shared)
        {
            ReleasePattern();
            activePattern = shared;
            shared.users++;
        }
        if (shared.normals == null)
        {
            shared.normals = BuildNormalMap(shared.colors, clean.a);
        }
        // 초기 픽셀은 읽기 전용으로 공유하고 실제 마스크 텍스처는 표면마다 유지한다.
        pixels = shared.colors;
        remaining = shared.dirtyCount;
        cachedCells = 0;
        initialDirty = remaining;
        Upload();
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", surface);
        properties.SetTexture("_DirtNormal", shared.normals);
        properties.SetFloat("_CleanAlpha", clean.a / 255f);
        GetComponent<MeshRenderer>().SetPropertyBlock(properties);
    }

    // 모양마다 한 번만 생성한다. 닦인 부분은 각 표면의 알파로 가린다.
    private static Texture2D BuildNormalMap(Color32[] _colors, byte _cleanAlpha)
    {
        var map = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true, true)
        {
            name = "Dirt normal",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };
        var data = map.GetPixelData<Color32>(0);
        for (int y = 0; y < resolution; y++)
        {
            int row = y * resolution;
            int below = Mathf.Max(0, y - 1) * resolution;
            int above = Mathf.Min(resolution - 1, y + 1) * resolution;
            for (int x = 0; x < resolution; x++)
            {
                int index = row + x;
                if (_colors[index].a == _cleanAlpha)
                {
                    data[index] = new Color32(128, 128, 255, 255);
                    continue;
                }

                float dx = Height(_colors[row + Mathf.Max(0, x - 1)], _cleanAlpha) - Height(_colors[row + Mathf.Min(resolution - 1, x + 1)], _cleanAlpha);
                float dy = Height(_colors[below + x], _cleanAlpha) - Height(_colors[above + x], _cleanAlpha);
                Vector3 normal = new Vector3(dx, dy, 1f).normalized;
                data[index] = new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f);
            }
        }
        map.Apply(true, true);
        return map;
    }

    private static float Height(Color32 _pixel, byte _cleanAlpha)
    {
        // 덩어리의 두께는 불투명도에서, 표면의 작은 결은 밝기에서 얻는다.
        float coverage = (_pixel.a - _cleanAlpha) / 255f;
        float grain = (_pixel.r + 2f * _pixel.g + _pixel.b) / (4f * 255f);
        return coverage * (1.5f + 3f * grain);
    }

    private void ReleasePattern()
    {
        if (activePattern == null)
        {
            return;
        }
        Pattern shared = activePattern;
        activePattern = null;
        if (--shared.users == 0)
        {
            if (Application.IsPlaying(this))
            {
                Destroy(shared.normals);
            }
            else
            {
                DestroyImmediate(shared.normals);
            }
            shared.normals = null;
        }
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
        if (cachedCells != _cells)
        {
            if (shares == null || shares.Length != _cells * _cells)
            {
                shares = new float[_cells * _cells];
            }
            for (int y = 0; y < _cells; y++)
            {
                for (int x = 0; x < _cells; x++)
                {
                    shares[y * _cells + x] = SampleShare(x, y, _cells);
                }
            }
            cachedCells = _cells;
        }
        return shares[_y * _cells + _x];
    }

    private float SampleShare(int _x, int _y, int _cells)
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

    private bool uploadPending;

    private void FlushUpload(ScriptableRenderContext _context, Camera _camera)
    {
        RenderPipelineManager.beginCameraRendering -= FlushUpload;
        uploadPending = false;
        if (surface)
        {
            Upload();
        }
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
        float pathLengthSquared = path.sqrMagnitude;
        float radiusSquared = _radius * _radius;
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
                float t = pathLengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(offset, path) / pathLengthSquared) : 0f;
                if ((offset - path * t).sqrMagnitude <= radiusSquared)
                {
                    if (!changed)
                    {
                        if (ReferenceEquals(pixels, activePattern.colors))
                        {
                            pixels = (Color32[])pixels.Clone();
                        }
                        cachedCells = 0;
                        changed = true;
                    }
                    pixels[index] = clean;
                    remaining--;
                }
            }
        }

        if (changed)
        {
            if (!Application.IsPlaying(this) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Upload();
            }
            else if (!uploadPending)
            {
                uploadPending = true;
                RenderPipelineManager.beginCameraRendering += FlushUpload;
            }
            NotifyProgressChanged();
        }
    }

    protected void OnDestroy()
    {
        if (uploadPending)
        {
            RenderPipelineManager.beginCameraRendering -= FlushUpload;
        }
        ReleasePattern();
        if (Application.IsPlaying(this))
        {
            Destroy(surface);
        }
    }
}
