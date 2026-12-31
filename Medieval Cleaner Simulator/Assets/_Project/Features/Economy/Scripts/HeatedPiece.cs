using UnityEngine;

// 달구고 식히는 쇠. 0은 차갑고 1은 녹기 직전이다. 뜨거운 만큼 쇠의 색을 바꾼다.
public sealed class HeatedPiece : MonoBehaviour
{
    private static readonly int baseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int emission = Shader.PropertyToID("_EmissionColor");

    // 풀무질을 마쳤을 때의 온도
    [SerializeField, Range(0f, 1f)] private float hottest = 0.75f;
    [SerializeField] private Color coldColor = Color.white;
    [SerializeField] private Color hotColor = new Color(1f, 0.45f, 0.12f);
    [SerializeField, Min(0f)] private float glow = 1.5f;
    [SerializeField] private Renderer[] looks;

    private MaterialPropertyBlock block;

    internal float Temperature { get; private set; }

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        Paint();
    }

    // _share는 풀무질을 한 정도다
    internal void WarmTo(float _share)
    {
        Temperature = Mathf.Max(Temperature, _share * hottest);
        Paint();
    }

    internal void CoolTo(float _temperature)
    {
        Temperature = Mathf.Min(Temperature, _temperature);
        Paint();
    }

    private void Paint()
    {
        // 실습장을 켜기 전에 마친 단계를 건너뛰면 아직 준비되지 않았을 수 있다
        if (block == null)
        {
            return;
        }
        foreach (Renderer look in looks)
        {
            Paint(look, 1f);
        }
    }

    // 손에 든 쇠도 같은 온도로 칠한다. 숫돌에 갈기 전에는 _shade로 어둡게 한다
    internal void Paint(Renderer _look, float _shade)
    {
        block.SetColor(baseColor, Color.Lerp(coldColor * _shade, hotColor, Temperature));
        block.SetColor(emission, hotColor * (glow * Temperature * Temperature));
        _look.SetPropertyBlock(block);
    }
}
