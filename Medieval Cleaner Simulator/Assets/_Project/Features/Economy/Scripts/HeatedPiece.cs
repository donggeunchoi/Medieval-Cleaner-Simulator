using UnityEngine;

// 달구고 식히는 쇠의 온도. 0은 차갑고 1은 녹기 직전이다. 온도에 맞춰 쇠의 색을 바꾼다.
public sealed class HeatedPiece : MonoBehaviour
{
    private static readonly int baseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int emission = Shader.PropertyToID("_EmissionColor");

    [SerializeField, Range(0f, 1f)] private float lowest = 0.6f;
    [SerializeField, Range(0f, 1f)] private float highest = 0.85f;
    // 이보다 달구면 쇠가 상한다
    [SerializeField, Range(0f, 1f)] private float limit = 0.95f;
    [SerializeField, Min(0f)] private float heatPerSecond = 0.2f;
    [SerializeField, Min(0f)] private float coolPerSecond = 0.012f;
    [SerializeField] private Color coldColor = new Color(0.3f, 0.3f, 0.32f);
    [SerializeField] private Color hotColor = new Color(1f, 0.45f, 0.12f);
    [SerializeField, Min(0f)] private float glow = 2.5f;
    [SerializeField] private Renderer[] looks;

    private MaterialPropertyBlock block;
    private bool heating;

    internal float Lowest => lowest;
    internal float Highest => highest;
    internal float Temperature { get; private set; }
    internal bool IsReady => Temperature >= lowest && Temperature <= highest;
    internal bool IsCold => Temperature < lowest;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        Paint();
    }

    private void Update()
    {
        if (!heating)
        {
            Temperature = Mathf.Max(0f, Temperature - coolPerSecond * Time.deltaTime);
            Paint();
        }
        heating = false;
    }

    // 쇠가 상할 만큼 달구면 식은 상태로 되돌리고 참을 돌려준다
    internal bool Heat(float _delta)
    {
        heating = true;
        Temperature += heatPerSecond * _delta;
        bool ruined = Temperature > limit;
        if (ruined)
        {
            Temperature = 0f;
        }
        Paint();
        return ruined;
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
        Color color = Color.Lerp(coldColor, hotColor, Temperature);
        block.SetColor(baseColor, color);
        block.SetColor(emission, hotColor * (glow * Temperature * Temperature));
        foreach (Renderer look in looks)
        {
            look.SetPropertyBlock(block);
        }
    }
}
