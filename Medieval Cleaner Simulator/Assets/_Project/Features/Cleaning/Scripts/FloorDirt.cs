using UnityEngine;

public sealed class FloorDirt : DirtSurface
{
    internal enum EResidue
    {
        Dust,
        Mud,
        Crust,
        DriedBlood,
        FreshBlood,
        HoofMud,
        HoofClod,
        Ink,
        FishScales,
        Ash,
        Straw,
        Leaves,
        Water,
        Wine,
        Slop,
        Moss,
        Wax,
        Rust,
        Soot,
        Grease,
        Handprints,
        DriedDroppings,
        Cobweb,
        ReedFluff,
        WoodShavings,
        FloorWater,
        PaintChips,
        RustWater,
        BrassTarnish,
        WoodSplinters,
        RedPaint,
        GearDust,
        AxleGrease,
        IronFilings,
        SurfaceWater,
        RobeMud,
        ButtonTarnish,
        BasketLeaves,
        SpilledSeeds,
        DrinkStain,
        HallDust,
        BootDirt,
        PotSoot,
        SoupSplash,
        WindowSoot,
        CrestTarnish,
        SaltCrust,
        PlateRust,
        LensSmudge,
        MuddyWater,
        GaugeMoss,
        StallMud,
        MothCocoons,
        ShelfDust,
        BulkheadGrease,
        DoorwaySand,
        HerbLeaves,
        GreenFootprints,
        FruitJuice,
        MeadSpill,
        Flour,
        Sawdust,
        ThreadScraps,
        DyeSpill,
        BlueHandprints,
        SnoutPrints,
        JamFootprints
    }

    [SerializeField] private EResidue residue;
    [SerializeField, Range(0, 2)] private int variation;
    internal ToolWheel.ETool RequiredTool => residue switch
    {
        EResidue.Dust => ToolWheel.ETool.Broom,
        EResidue.HoofMud => ToolWheel.ETool.Mop,
        EResidue.Mud => ToolWheel.ETool.Mop,
        EResidue.Crust => ToolWheel.ETool.Brush,
        EResidue.DriedBlood => ToolWheel.ETool.Brush,
        EResidue.FreshBlood => ToolWheel.ETool.Mop,
        EResidue.DriedDroppings => ToolWheel.ETool.Brush,
        EResidue.HoofClod => ToolWheel.ETool.Mop,
        EResidue.Ink => ToolWheel.ETool.Cloth,
        EResidue.FishScales => ToolWheel.ETool.Brush,
        EResidue.Ash => ToolWheel.ETool.Broom,
        EResidue.Straw => ToolWheel.ETool.Broom,
        EResidue.Leaves => ToolWheel.ETool.Broom,
        EResidue.Water => ToolWheel.ETool.Mop,
        EResidue.Wine => ToolWheel.ETool.Mop,
        EResidue.Slop => ToolWheel.ETool.Mop,
        EResidue.Moss => ToolWheel.ETool.Brush,
        EResidue.Wax => ToolWheel.ETool.Brush,
        EResidue.Rust => ToolWheel.ETool.Brush,
        EResidue.Soot => ToolWheel.ETool.Cloth,
        EResidue.Grease => ToolWheel.ETool.Cloth,
        EResidue.Handprints => ToolWheel.ETool.Cloth,
        EResidue.Cobweb => ToolWheel.ETool.Broom,
        EResidue.ReedFluff => ToolWheel.ETool.Broom,
        EResidue.WoodShavings => ToolWheel.ETool.Broom,
        EResidue.FloorWater => ToolWheel.ETool.Mop,
        EResidue.PaintChips => ToolWheel.ETool.Brush,
        EResidue.RustWater => ToolWheel.ETool.Cloth,
        EResidue.BrassTarnish => ToolWheel.ETool.Cloth,
        EResidue.WoodSplinters => ToolWheel.ETool.Broom,
        EResidue.RedPaint => ToolWheel.ETool.Mop,
        EResidue.GearDust => ToolWheel.ETool.Brush,
        EResidue.AxleGrease => ToolWheel.ETool.Cloth,
        EResidue.IronFilings => ToolWheel.ETool.Broom,
        EResidue.SurfaceWater => ToolWheel.ETool.Cloth,
        EResidue.RobeMud => ToolWheel.ETool.Cloth,
        EResidue.ButtonTarnish => ToolWheel.ETool.Cloth,
        EResidue.BasketLeaves => ToolWheel.ETool.Brush,
        EResidue.SpilledSeeds => ToolWheel.ETool.Broom,
        EResidue.DrinkStain => ToolWheel.ETool.Cloth,
        EResidue.HallDust => ToolWheel.ETool.Broom,
        EResidue.BootDirt => ToolWheel.ETool.Cloth,
        EResidue.PotSoot => ToolWheel.ETool.Brush,
        EResidue.SoupSplash => ToolWheel.ETool.Cloth,
        EResidue.WindowSoot => ToolWheel.ETool.Cloth,
        EResidue.CrestTarnish => ToolWheel.ETool.Cloth,
        EResidue.SaltCrust => ToolWheel.ETool.Cloth,
        EResidue.PlateRust => ToolWheel.ETool.Brush,
        EResidue.LensSmudge => ToolWheel.ETool.Cloth,
        EResidue.MuddyWater => ToolWheel.ETool.Mop,
        EResidue.GaugeMoss => ToolWheel.ETool.Brush,
        EResidue.StallMud => ToolWheel.ETool.Brush,
        EResidue.MothCocoons => ToolWheel.ETool.Brush,
        EResidue.ShelfDust => ToolWheel.ETool.Cloth,
        EResidue.BulkheadGrease => ToolWheel.ETool.Brush,
        EResidue.DoorwaySand => ToolWheel.ETool.Broom,
        EResidue.HerbLeaves => ToolWheel.ETool.Broom,
        EResidue.GreenFootprints => ToolWheel.ETool.Mop,
        EResidue.FruitJuice => ToolWheel.ETool.Mop,
        EResidue.MeadSpill => ToolWheel.ETool.Mop,
        EResidue.Flour => ToolWheel.ETool.Broom,
        EResidue.Sawdust => ToolWheel.ETool.Brush,
        EResidue.ThreadScraps => ToolWheel.ETool.Broom,
        EResidue.DyeSpill => ToolWheel.ETool.Mop,
        EResidue.BlueHandprints => ToolWheel.ETool.Cloth,
        EResidue.SnoutPrints => ToolWheel.ETool.Cloth,
        EResidue.JamFootprints => ToolWheel.ETool.Mop,
        _ => ToolWheel.ETool.Empty
    };
    protected override Color32 CleanColor => new Color32(0, 0, 0, 0);
    private const int Variations = 3;
    protected override int PatternId => (int)residue * Variations + variation;

    private static readonly int opacity = Shader.PropertyToID("_Opacity");
    private float progress;
    internal override float Progress => progress;
    private MeshRenderer surfaceRenderer;
    private MaterialPropertyBlock properties;
    // 쓸리는 더미가 다 줄었을 때의 폭과 높이, 그리고 흐려지기 시작하는 남은 양
    private const float sweptWidth = 0.5f;
    private const float sweptHeight = 0.3f;
    private const float fadeShare = 0.3f;
    private BoxCollider touch;
    private Vector3 restScale;
    private Vector3 restPosition;
    private Vector3 touchSize;
    private Vector3 touchCenter;
    private Vector3 anchor;
    private int upAxis;
    // 거미줄은 바닥에 쌓인 것이 아니라 벽에 걸려 있다
    internal bool CanUseCleaner => isActiveAndEnabled && progress < 1f && residue == EResidue.Crust;
    internal bool IsLeaves => residue == EResidue.Leaves;
    internal bool IsPile => RequiredTool == ToolWheel.ETool.Broom && residue != EResidue.Cobweb;
    internal Color Powder => residue switch
    {
        EResidue.Ash => new Color32(196, 193, 188, 255),
        EResidue.Straw => new Color32(214, 190, 134, 255),
        EResidue.Leaves => new Color32(156, 132, 102, 255),
        EResidue.Flour => new Color32(244, 240, 230, 255),
        EResidue.IronFilings => new Color32(140, 140, 144, 255),
        _ => new Color32(194, 172, 138, 255)
    };

    // 가루가 아니라 조각이 쓸려 나가는 오염. 값은 SweepBits 메시의 순서다
    internal bool TryGetBits(out int _mesh, out Color _from, out Color _to)
    {
        _mesh = residue == EResidue.Leaves ? 1 : 0;
        _from = residue == EResidue.Leaves ? new Color32(176, 62, 30, 255) : new Color32(178, 140, 62, 255);
        _to = residue == EResidue.Leaves ? new Color32(222, 146, 44, 255) : new Color32(236, 204, 116, 255);
        return residue == EResidue.Straw || residue == EResidue.Leaves;
    }

    private void PrepareSurface()
    {
        if (properties == null)
        {
            surfaceRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
            surfaceRenderer.GetPropertyBlock(properties);
            RememberPile();
        }

    }

    private void RememberPile()
    {
        touch = GetComponent<BoxCollider>();
        restScale = transform.localScale;
        restPosition = transform.localPosition;
        touchSize = touch.size;
        touchCenter = touch.center;
        // 모델마다 위쪽 축과 원점이 달라 모델이 바닥에 닿는 가운데를 기준으로 줄인다.
        Vector3 up = transform.InverseTransformDirection(Vector3.up);
        upAxis = Mathf.Abs(up.y) >= Mathf.Abs(up.x) && Mathf.Abs(up.y) >= Mathf.Abs(up.z) ? 1 : Mathf.Abs(up.z) >= Mathf.Abs(up.x) ? 2 : 0;
        Bounds shape = surfaceRenderer.localBounds;
        anchor = shape.center;
        anchor[upAxis] = up[upAxis] > 0f ? shape.min[upAxis] : shape.max[upAxis];
    }

    private void ShrinkPile()
    {
        Vector3 shrink = Vector3.one * Mathf.Lerp(1f, sweptWidth, progress);
        shrink[upAxis] = Mathf.Lerp(1f, sweptHeight, progress);
        Vector3 scale = Vector3.Scale(restScale, shrink);
        transform.localScale = scale;
        transform.localPosition = restPosition + transform.localRotation * (Vector3.Scale(restScale, anchor) - Vector3.Scale(scale, anchor));
        // 조준하던 더미가 작아져 빗나가지 않도록 닿는 범위는 처음 크기로 둔다.
        Vector3 grow = new Vector3(1f / shrink.x, 1f / shrink.y, 1f / shrink.z);
        touch.size = Vector3.Scale(touchSize, grow);
        touch.center = anchor + Vector3.Scale(touchCenter - anchor, grow);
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
        // 더미는 줄어드는 모습이 보이도록 거의 다 쓸 때까지 흐려지지 않는다.
        properties.SetFloat(opacity, IsPile ? Mathf.Clamp01((1f - progress) / fadeShare) : 1f - progress);
        surfaceRenderer.SetPropertyBlock(properties);
        if (IsPile)
        {
            ShrinkPile();
        }
        NotifyProgressChanged();
        if (progress >= 1f)
        {
            gameObject.SetActive(false);
            return true;
        }
        return false;
    }

    protected override Color32 Sample(float _u, float _v)
    {
        // 모양 번호마다 다른 위치의 잡음을 읽는다. 0번은 원래 모양이다.
        float seed = variation * 31.7f;
        float grain = Mathf.PerlinNoise(_u * 96f + seed, _v * 96f + seed);
        float clump = Mathf.PerlinNoise(_u * 12f + seed, _v * 12f + seed);
        Vector2 point = new Vector2(_u - 0.5f, _v - 0.5f);
        float fade = Mathf.Clamp01((0.49f - point.magnitude) * 14f);
        if (residue == EResidue.HoofMud)
        {
            return SampleHoofMud(point, grain, clump);
        }
        if (residue == EResidue.DriedDroppings)
        {
            return SampleDroppings(point, grain, clump);
        }
        if (residue is EResidue.BlueHandprints or EResidue.SnoutPrints)
        {
            return DirtPatterns.Sample(residue, variation, point, grain, clump);
        }
        if (residue >= EResidue.Cobweb || residue is EResidue.Dust or EResidue.Ash or EResidue.Straw or EResidue.Leaves)
        {
            return SampleModel(grain, clump);
        }
        if (residue >= EResidue.Ash)
        {
            return DirtPatterns.Sample(residue, variation, point, grain, clump);
        }
        if (residue == EResidue.FreshBlood)
        {
            return SampleFreshBlood(point);
        }
        // 의뢰 소품은 모델이 윤곽과 명암을 정하므로 바탕색만 칠한다.
        if (residue == EResidue.HoofClod)
        {
            return Color.Lerp(new Color32(70, 42, 25, 255), new Color32(128, 82, 50, 255), clump * 0.6f + grain * 0.4f);
        }
        if (residue == EResidue.Ink)
        {
            return Color.Lerp(new Color32(9, 11, 24, 255), new Color32(22, 27, 52, 255), clump);
        }
        if (residue == EResidue.FishScales)
        {
            return Color.Lerp(new Color32(168, 180, 188, 255), new Color32(226, 231, 230, 255), grain);
        }
        if (residue == EResidue.Crust || residue == EResidue.DriedBlood)
        {
            return SampleStain(point, grain, clump, fade);
        }

        // 좌우로 엇갈린 발자국에 밑창 홈과 가장자리 튄 진흙을 더한다.
        float coverage = 0f;
        foreach (Vector3 print in DirtShapes.Footprints(variation))
        {
            float y = point.y - print.y;
            float x = point.x - print.x - print.z * y * 0.2f;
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
        coverage = Mathf.Max(coverage, MudSmear(point, grain, clump));

        Color mud = Color.Lerp(new Color32(57, 32, 19, 255), new Color32(130, 76, 43, 255), clump);
        mud.a = coverage * fade * 0.95f;
        return mud;
    }

    // 거미줄과 별 2·3·5개 의뢰의 모델도 윤곽과 명암을 모델이 정한다. 물과 녹물만 아래가 비치도록 반투명하다.
    private Color32 SampleModel(float _grain, float _clump)
    {
        return residue switch
        {
            // 빗자루로 쓰는 공통 오염은 더미의 높낮이와 낱개의 색을 모델의 정점 색이 정한다.
            EResidue.Dust => Color.Lerp(new Color32(166, 142, 108, 255), new Color32(212, 190, 152, 255), _grain),
            EResidue.Ash => Color.Lerp(new Color32(168, 165, 161, 255), new Color32(214, 211, 205, 255), _grain),
            EResidue.Straw => Color.Lerp(new Color32(222, 222, 222, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.Leaves => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.Cobweb => Color.Lerp(new Color32(196, 194, 188, 255), new Color32(246, 245, 240, 255), _grain),
            EResidue.ReedFluff => Color.Lerp(new Color32(196, 178, 142, 255), new Color32(236, 224, 196, 255), _grain),
            EResidue.WoodShavings => Color.Lerp(new Color32(186, 126, 66, 255), new Color32(232, 184, 116, 255), _clump * 0.6f + _grain * 0.4f),
            // 칠 조각과 황동 때는 한 모델에 여러 색이 섞여 있어 색도 모델이 정한다.
            EResidue.PaintChips => Color.Lerp(new Color32(214, 214, 214, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.RustWater => Color.Lerp(new Color32(158, 76, 26, 208), new Color32(204, 110, 42, 230), _clump),
            EResidue.BrassTarnish => Color.Lerp(new Color32(205, 205, 205, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.WoodSplinters => Color.Lerp(new Color32(196, 150, 92, 255), new Color32(226, 184, 124, 255), _clump * 0.5f + _grain * 0.5f),
            EResidue.RedPaint => Color.Lerp(new Color32(188, 34, 22, 255), new Color32(222, 58, 36, 255), _clump),
            EResidue.GearDust => Color.Lerp(new Color32(150, 138, 118, 255), new Color32(196, 186, 166, 255), _clump * 0.4f + _grain * 0.6f),
            EResidue.AxleGrease => Color.Lerp(new Color32(40, 28, 15, 255), new Color32(78, 56, 30, 255), _clump),
            EResidue.RobeMud => Color.Lerp(new Color32(74, 50, 32, 255), new Color32(116, 82, 54, 255), _clump * 0.5f + _grain * 0.5f),
            EResidue.ButtonTarnish => Color.Lerp(new Color32(44, 38, 34, 235), new Color32(84, 74, 64, 235), _grain),
            EResidue.WindowSoot => Color.Lerp(new Color32(24, 22, 21, 235), new Color32(66, 60, 56, 235), _grain),
            EResidue.CrestTarnish => Color.Lerp(new Color32(46, 40, 34, 240), new Color32(88, 78, 62, 240), _grain),
            EResidue.SaltCrust => Color.Lerp(new Color32(206, 210, 208, 225), new Color32(248, 248, 244, 225), _grain),
            EResidue.MuddyWater => Color.Lerp(new Color32(92, 66, 42, 215), new Color32(132, 100, 66, 228), _clump),
            EResidue.GaugeMoss => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.StallMud => Color.Lerp(new Color32(200, 200, 200, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.MothCocoons => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.ShelfDust => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.BulkheadGrease => Color.Lerp(new Color32(34, 26, 18, 235), new Color32(72, 54, 32, 240), _clump),
            EResidue.DoorwaySand => Color.Lerp(new Color32(222, 222, 222, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.HerbLeaves => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.GreenFootprints => Color.Lerp(new Color32(52, 92, 34, 225), new Color32(104, 150, 62, 235), _clump),
            EResidue.FruitJuice => Color.Lerp(new Color32(186, 70, 46, 215), new Color32(222, 104, 68, 225), _clump),
            EResidue.MeadSpill => Color.Lerp(new Color32(196, 124, 28, 200), new Color32(232, 168, 62, 220), _clump),
            EResidue.Flour => Color.Lerp(new Color32(232, 224, 206, 255), new Color32(255, 252, 243, 255), _grain),
            EResidue.Sawdust => Color.Lerp(new Color32(236, 208, 160, 255), new Color32(255, 238, 202, 255), _grain),
            // 색실과 염료는 색이 여러 가지라 모델의 정점 색이 정한다.
            EResidue.ThreadScraps => Color.Lerp(new Color32(222, 222, 222, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.DyeSpill => Color.Lerp(new Color32(214, 214, 214, 232), new Color32(255, 255, 255, 240), _clump),
            EResidue.JamFootprints => Color.Lerp(new Color32(126, 14, 34, 235), new Color32(186, 34, 56, 240), _clump),
            EResidue.PlateRust => Color.Lerp(new Color32(210, 210, 210, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.LensSmudge => Color.Lerp(new Color32(96, 88, 76, 190), new Color32(148, 138, 120, 205), _grain),
            EResidue.PotSoot => Color.Lerp(new Color32(20, 18, 18, 255), new Color32(58, 54, 52, 255), _grain),
            // 잎, 씨앗과 국물은 색이 여러 가지라 모델의 정점 색이 정한다.
            EResidue.BasketLeaves => Color.Lerp(new Color32(214, 214, 214, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.SpilledSeeds => Color.Lerp(new Color32(214, 214, 214, 255), new Color32(255, 255, 255, 255), _grain),
            EResidue.DrinkStain => Color.Lerp(new Color32(78, 22, 30, 225), new Color32(120, 44, 46, 225), _clump),
            EResidue.HallDust => Color.Lerp(new Color32(158, 148, 130, 255), new Color32(204, 195, 176, 255), _clump * 0.4f + _grain * 0.6f),
            EResidue.BootDirt => Color.Lerp(new Color32(104, 84, 62, 255), new Color32(158, 134, 104, 255), _clump * 0.5f + _grain * 0.5f),
            EResidue.SoupSplash => Color.Lerp(new Color32(222, 222, 222, 255), new Color32(255, 255, 255, 255), _clump),
            EResidue.IronFilings => Color.Lerp(new Color32(112, 112, 114, 255), new Color32(178, 180, 184, 255), _grain),
            _ => Color.Lerp(new Color32(46, 66, 80, 150), new Color32(74, 102, 118, 165), _clump)
        };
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

    private float MudSmear(Vector2 _point, float _grain, float _clump)
    {
        if (variation == 1)
        {
            // 왼발이 미끄러지며 뒤로 길게 끌린 자국
            Vector2 skid = new Vector2((_point.x + 0.13f + (_point.y - 0.1f) * 0.12f) * 15f, (_point.y - 0.13f) * 4.2f);
            float streak = Mathf.PerlinNoise(_point.x * 70f + 40f, _point.y * 5f + 40f);
            return Mathf.Clamp01((1f - skid.magnitude + (streak - 0.5f) * 0.9f) * 5f) * (0.55f + streak * 0.45f);
        }
        if (variation == 2)
        {
            // 두 발 사이에 밟혀 퍼진 진흙 웅덩이
            float puddle = new Vector2(_point.x + 0.02f, _point.y * 1.35f).magnitude;
            return Mathf.Clamp01((0.185f - puddle + (_clump - 0.5f) * 0.2f + (_grain - 0.5f) * 0.05f) * 30f);
        }
        return 0f;
    }

    // 윤곽은 굳은 똥 모델이 정하므로 색만 칠한다. 흰 가장자리 안쪽에 어두운 덩어리를 둔다.
    private static Color32 SampleDroppings(Vector2 _point, float _grain, float _clump)
    {
        float core = _point.magnitude + (_clump - 0.5f) * 0.14f + (_grain - 0.5f) * 0.05f;
        Color chalk = Color.Lerp(new Color32(176, 170, 150, 255), new Color32(238, 234, 220, 255), _grain * 0.6f + _clump * 0.4f);
        Color dark = Color.Lerp(new Color32(58, 52, 34, 255), new Color32(116, 104, 66, 255), _grain);
        return Color.Lerp(dark, chalk, Mathf.SmoothStep(0f, 1f, (core - 0.075f) * 16f));
    }

    private Color32 SampleFreshBlood(Vector2 _point)
    {
        float ripple = Mathf.PerlinNoise(7f + variation * 9f + _point.x * 6f, 3f + _point.y * 6f);
        Vector2 pool = new Vector2(_point.x + 0.05f, _point.y * 1.25f + _point.x * 0.24f);
        float distance = pool.magnitude - 0.31f + (ripple - 0.5f) * 0.21f;
        distance = Mathf.Min(distance, (_point - new Vector2(0.28f, -0.12f)).magnitude - 0.093f);
        distance = Mathf.Min(distance, (_point - new Vector2(0.38f, 0.065f)).magnitude - 0.034f);
        distance = Mathf.Min(distance, (_point - new Vector2(-0.2f, 0.35f)).magnitude - 0.041f);
        if (variation > 0)
        {
            distance = DirtShapes.FreshBlood(_point, variation) + (ripple - 0.5f) * 0.045f;
        }
        float rim = Mathf.Clamp01(1f - Mathf.Abs(distance + 0.018f) * 90f);
        if (variation > 0)
        {
            // 작은 방울이 고리처럼 보이지 않도록 반사를 약하게 한다.
            rim *= 0.2f;
        }
        Color blood = Color.Lerp(new Color32(108, 5, 12, 255), new Color32(189, 20, 26, 255), ripple);
        blood = Color.Lerp(blood, new Color32(255, 170, 150, 255), rim * Mathf.Clamp01(_point.y * 3f));
        blood.a = Mathf.Clamp01(-distance * 120f);
        return blood;
    }

    private Color32 SampleStain(Vector2 _point, float _grain, float _clump, float _fade)
    {
        bool blood = residue == EResidue.DriedBlood;
        float spread = blood ? new Vector2((_point.x + 0.06f) * 1.2f, _point.y - _point.x * 0.48f).magnitude : DirtShapes.Crust(_point, variation);
        float edge = spread + (_clump - 0.5f) * 0.23f + (_grain - 0.5f) * 0.06f;
        float coverage = Mathf.Clamp01((0.33f - edge) * 55f);
        if (blood)
        {
            float drops = Mathf.Clamp01((_grain + _clump * 0.2f - 0.88f) * 18f);
            float smear = new Vector2((_point.x - 0.18f) * 4f, (_point.y - 0.5f * _point.x) * 14f).magnitude;
            float trail = Mathf.Clamp01((1f - smear + (_grain - 0.5f) * 0.4f) * 6f);
            coverage = Mathf.Max(coverage, Mathf.Max(drops, trail));
            if (variation == 1)
            {
                // 한쪽으로 튀어 말라붙은 방울
                coverage = Mathf.Clamp01((0.004f - DirtShapes.DriedSpatter(_point) + (_grain - 0.5f) * 0.012f) * 160f);
            }
            else if (variation == 2)
            {
                // 무언가를 끌고 가며 갈라진 핏줄기
                float bend = _point.y - 0.16f * Mathf.Sin(_point.x * 4.5f);
                float width = Mathf.Lerp(0.15f, 0.05f, _point.x + 0.5f);
                float streak = Mathf.PerlinNoise(_point.x * 5f + 20f, bend * 85f + 20f);
                coverage = Mathf.Clamp01((width - Mathf.Abs(bend) + (streak - 0.5f) * 0.12f) * 26f) * Mathf.Clamp01((streak - 0.16f - (_point.x + 0.5f) * 0.3f) * 6f);
            }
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
