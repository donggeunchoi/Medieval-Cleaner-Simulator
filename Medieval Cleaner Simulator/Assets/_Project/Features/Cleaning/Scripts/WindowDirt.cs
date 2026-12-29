using UnityEngine;

public sealed class WindowDirt : DirtSurface
{
    private enum EStain
    {
        Grime,
        LampSoot,
        ThickSoot,
        LampSootOnClearGlass,
        GrimeOnClearGlass
    }

    [SerializeField] private EStain stain;
    [SerializeField, Range(0, 1)] private int variation;
    protected override Color32 CleanColor => (stain == EStain.LampSootOnClearGlass || stain == EStain.GrimeOnClearGlass) ? new Color32(64, 64, 64, 2) : new Color32(100, 190, 218, 52);
    // 창살과 유리 앞의 천을 메우는 폭
    protected override float OutlineGap => 0.15f;
    private const int Variations = 2;
    // 바닥 오염의 번호와 겹치지 않게 음수를 쓴다
    protected override int PatternId => -1 - ((int)stain * Variations + variation);

    protected override Color32 Sample(float _u, float _v)
    {
        if (stain != EStain.Grime && stain != EStain.GrimeOnClearGlass)
        {
            return SampleLampSoot(_u, _v);
        }
        float smudge = Mathf.PerlinNoise(_u * 6.5f, _v * 6.5f);
        float streak = Mathf.PerlinNoise(_u * 38f, _v * 4.8f);
        float opacity = Mathf.SmoothStep(0f, 1f, smudge * 0.75f + streak * 0.55f);
        return Color.Lerp(CleanColor, new Color32(115, 81, 48, 225), opacity);
    }

    // 짙은 검댕은 며칠 동안 켜 둔 등잔처럼 유리 전체가 거의 비치지 않는다.
    // 창가에 건 등불의 그을음. 0은 가운데에서 위로 번지고 1은 양옆 두 곳에서 번진다.
    private Color32 SampleLampSoot(float _u, float _v)
    {
        float cloud = Mathf.PerlinNoise(_u * 5f + 13f + variation * 17f, _v * 4f + 13f);
        float wisp = Mathf.PerlinNoise(_u * 17f + 29f, _v * 6f + 29f + variation * 11f);
        float plume = variation == 0 ? Plume(_u, _v, 0.5f, 0.34f) : Mathf.Max(Plume(_u, _v, 0.24f, 0.2f), Plume(_u, _v, 0.77f, 0.24f));
        float film = stain == EStain.ThickSoot ? 0.95f + 0.35f * _v : 0.3f + 0.35f * _v;
        float density = Mathf.Clamp01(Mathf.Max(film, plume) * (0.62f + 0.5f * cloud) + (wisp - 0.5f) * 0.22f);
        return Color.Lerp(CleanColor, new Color32(24, 21, 20, 240), density);
    }

    private static float Plume(float _u, float _v, float _center, float _spread)
    {
        float width = Mathf.Lerp(0.07f, _spread, Mathf.SmoothStep(0f, 1f, _v));
        float side = (_u - _center) / width;
        return Mathf.Exp(-side * side) * Mathf.Clamp01(_v * 4f - 0.3f);
    }
}
