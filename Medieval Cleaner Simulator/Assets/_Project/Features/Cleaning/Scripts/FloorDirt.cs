using UnityEngine;

public sealed class FloorDirt : DirtSurface
{
    private enum EResidue
    {
        Dust,
        Mud,
        Crust,
        DriedBlood,
        FreshBlood,
        HoofMud
    }

    [SerializeField] private EResidue residue;
    private ToolWheel.ETool RequiredTool => residue switch
    {
        EResidue.Dust => ToolWheel.ETool.Broom,
        EResidue.HoofMud => ToolWheel.ETool.Mop,
        EResidue.Mud => ToolWheel.ETool.Mop,
        EResidue.Crust => ToolWheel.ETool.Brush,
        EResidue.DriedBlood => ToolWheel.ETool.Brush,
        EResidue.FreshBlood => ToolWheel.ETool.Mop,
        _ => ToolWheel.ETool.Empty
    };
    protected override Color32 CleanColor => new Color32(0, 0, 0, 0);

    private static readonly int opacity = Shader.PropertyToID("_Opacity");
    private float progress;
    private MeshRenderer surfaceRenderer;
    private MaterialPropertyBlock properties;

    private void PrepareSurface()
    {
        if (properties == null)
        {
            surfaceRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
            surfaceRenderer.GetPropertyBlock(properties);
        }

    }

    internal bool Clean(ToolWheel.ETool _tool, float _amount)
    {
        if (_tool != RequiredTool)
        {
            return false;
        }

        PrepareSurface();
        // 오염별 진행도를 보존해 버튼을 놓거나 조준을 옮겼을 때 그 자리에서 멈춘다.
        progress = Mathf.Clamp01(progress + _amount);
        properties.SetFloat(opacity, 1f - progress);
        surfaceRenderer.SetPropertyBlock(properties);
        if (progress >= 1f)
        {
            gameObject.SetActive(false);
            return true;
        }
        return false;
    }

    protected override Color32 Sample(float _u, float _v)
    {
        float grain = Mathf.PerlinNoise(_u * 96f, _v * 96f);
        float clump = Mathf.PerlinNoise(_u * 12f, _v * 12f);
        Vector2 point = new Vector2(_u - 0.5f, _v - 0.5f);
        float fade = Mathf.Clamp01((0.49f - point.magnitude) * 14f);
        if (residue == EResidue.HoofMud)
        {
            return SampleHoofMud(point, grain, clump);
        }
        if (residue == EResidue.FreshBlood)
        {
            return SampleFreshBlood(point);
        }
        if (residue == EResidue.Crust || residue == EResidue.DriedBlood)
        {
            return SampleStain(point, grain, clump, fade);
        }

        if (residue == EResidue.Dust)
        {
            float specks = Mathf.SmoothStep(0f, 1f, (grain - 0.57f) * 6f);
            float powder = Mathf.Clamp01((clump - point.magnitude - 0.12f) * 2f);
            Color dust = Color.Lerp(new Color32(131, 81, 30, 255), new Color32(224, 176, 93, 255), grain);
            dust.a = fade * Mathf.Max(powder * 0.85f, specks);
            return dust;
        }

        // 좌우로 엇갈린 발자국에 밑창 홈과 가장자리 튄 진흙을 더한다.
        float coverage = 0f;
        for (int i = -1; i <= 1; i++)
        {
            float side = i == 0 ? 1f : -1f;
            float y = point.y - i * 0.28f;
            float x = point.x - side * (0.115f + y * 0.2f);
            float sole = new Vector2(x * 12f, (y - 0.035f) * 10f).magnitude;
            float heel = new Vector2(x * 15f, (y + 0.095f) * 22f).magnitude;
            float distance = Mathf.Min(sole, heel);
            float footprint = Mathf.Clamp01((1.04f - distance + (grain - 0.5f) * 0.35f) * 8f);
            if (Mathf.Cos(y * 185f) > 0.65f && distance < 0.82f)
            {
                footprint *= 0.48f;
            }
            float splash = Mathf.Clamp01((grain + clump * 0.45f - distance * 0.14f - 0.65f) * 8f);
            coverage = Mathf.Max(coverage, Mathf.Max(footprint, splash));
        }

        Color mud = Color.Lerp(new Color32(57, 32, 19, 255), new Color32(130, 76, 43, 255), clump);
        mud.a = coverage * fade * 0.95f;
        return mud;
    }

    private static Color32 SampleHoofMud(Vector2 _point, float _grain, float _clump)
    {
        float coverage = 0f;
        for (int step = 0; step < 2; step++)
        {
            float side = step == 0 ? -1f : 1f;
            float x = (_point.x - side * 0.135f) * 8f;
            float y = (_point.y - side * 0.235f) * 6.8f;
            float radius = new Vector2(x + side * y * 0.14f, y).magnitude;
            float edge = radius + (_clump - 0.5f) * 0.22f + (_grain - 0.5f) * 0.16f;
            float rim = Mathf.Clamp01((1f - edge) * 18f) * Mathf.Clamp01((edge - 0.59f) * 12f);
            float heel = Mathf.Clamp01((y + 0.68f) * 11f);
            float fill = Mathf.Clamp01((0.8f - edge) * 4f) * _clump * 0.55f;
            float flecks = Mathf.Clamp01((_grain + _clump * 0.42f - 0.89f) * 10f);
            float spatter = flecks * Mathf.Clamp01((1.68f - radius) * 2f);
            coverage = Mathf.Max(coverage, Mathf.Max(heel * (rim + fill), spatter));
        }

        Color mud = Color.Lerp(new Color32(41, 22, 13, 255), new Color32(112, 66, 32, 255), _clump);
        float border = 0.5f - Mathf.Max(Mathf.Abs(_point.x), Mathf.Abs(_point.y));
        mud.a = Mathf.Clamp01(coverage) * Mathf.Clamp01(border * 36f);
        return mud;
    }

    private static Color32 SampleFreshBlood(Vector2 _point)
    {
        float ripple = Mathf.PerlinNoise(7f + _point.x * 6f, 3f + _point.y * 6f);
        Vector2 pool = new Vector2(_point.x + 0.05f, _point.y * 1.25f + _point.x * 0.24f);
        float distance = pool.magnitude - 0.31f + (ripple - 0.5f) * 0.21f;
        distance = Mathf.Min(distance, (_point - new Vector2(0.28f, -0.12f)).magnitude - 0.093f);
        distance = Mathf.Min(distance, (_point - new Vector2(0.38f, 0.065f)).magnitude - 0.034f);
        distance = Mathf.Min(distance, (_point - new Vector2(-0.2f, 0.35f)).magnitude - 0.041f);
        float rim = Mathf.Clamp01(1f - Mathf.Abs(distance + 0.018f) * 90f);
        Color blood = Color.Lerp(new Color32(108, 5, 12, 255), new Color32(189, 20, 26, 255), ripple);
        blood = Color.Lerp(blood, new Color32(255, 170, 150, 255), rim * Mathf.Clamp01(_point.y * 3f));
        blood.a = Mathf.Clamp01(-distance * 120f);
        return blood;
    }

    private Color32 SampleStain(Vector2 _point, float _grain, float _clump, float _fade)
    {
        bool blood = residue == EResidue.DriedBlood;
        Vector2 shape = new Vector2(_point.x, _point.y * 1.32f + _point.x * 0.34f);
        if (blood)
        {
            shape = new Vector2((_point.x + 0.06f) * 1.2f, _point.y - _point.x * 0.48f);
        }
        float edge = shape.magnitude + (_clump - 0.5f) * 0.23f + (_grain - 0.5f) * 0.06f;
        float coverage = Mathf.Clamp01((0.33f - edge) * 55f);
        if (blood)
        {
            float drops = Mathf.Clamp01((_grain + _clump * 0.2f - 0.88f) * 18f);
            float smear = new Vector2((_point.x - 0.18f) * 4f, (_point.y - 0.5f * _point.x) * 14f).magnitude;
            float trail = Mathf.Clamp01((1f - smear + (_grain - 0.5f) * 0.4f) * 6f);
            coverage = Mathf.Max(coverage, Mathf.Max(drops, trail));
            Color stain = Color.Lerp(new Color32(57, 13, 15, 255), new Color32(139, 36, 28, 255), _clump);
            stain.a = _fade * coverage * (0.86f + _grain * 0.14f);
            return stain;
        }

        float cracks = Mathf.SmoothStep(0f, 1f, Mathf.Abs(_clump - 0.48f) * 25f);
        Color crust = Color.Lerp(new Color32(53, 47, 32, 255), new Color32(167, 139, 82, 255), _grain * cracks);
        crust.a = _fade * coverage * (0.6f + cracks * 0.4f);
        return crust;
    }
}
