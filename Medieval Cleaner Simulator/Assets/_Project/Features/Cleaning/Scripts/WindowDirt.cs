using UnityEngine;

public sealed class WindowDirt : DirtSurface
{
    protected override Color32 CleanColor => new Color32(100, 190, 218, 52);

    protected override Color32 Sample(float _u, float _v)
    {
        float stain = Mathf.PerlinNoise(_u * 6.5f, _v * 6.5f);
        float streak = Mathf.PerlinNoise(_u * 38f, _v * 4.8f);
        float opacity = Mathf.SmoothStep(0f, 1f, stain * 0.75f + streak * 0.55f);
        return Color.Lerp(CleanColor, new Color32(115, 81, 48, 225), opacity);
    }
}
