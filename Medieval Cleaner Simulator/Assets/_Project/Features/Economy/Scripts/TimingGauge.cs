using UnityEngine;
using UnityEngine.UI;

// 박자를 맞추는 작업에서 바늘과 맞춰야 할 칸을 보여 준다.
public sealed class TimingGauge : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    // 앵커의 X가 막대 안의 위치다
    [SerializeField] private RectTransform zone;
    // 칸 한가운데에 있는, 두 번 친 것으로 세는 좁은 칸
    [SerializeField] private RectTransform perfect;
    [SerializeField] private RectTransform needle;
    [SerializeField] private Text state;

    // _beat는 바늘의 위치, _width와 _perfect는 가운데에 있는 두 칸의 폭이다. 박자를 맞추는 중이 아니면 null
    internal void Show(float? _beat, float _width, float _perfect)
    {
        if (panel.activeSelf != _beat.HasValue)
        {
            panel.SetActive(_beat.HasValue);
        }
        if (!_beat.HasValue)
        {
            return;
        }
        Widen(zone, _width);
        Widen(perfect, _perfect);
        needle.anchorMin = new Vector2(_beat.Value, 0f);
        needle.anchorMax = new Vector2(_beat.Value, 1f);
        float gap = Mathf.Abs(_beat.Value - 0.5f) * 2f;
        state.text = gap <= _perfect ? "두 배!" : gap <= _width ? "지금!" : "";
    }

    private static void Widen(RectTransform _zone, float _width)
    {
        _zone.anchorMin = new Vector2(0.5f - _width * 0.5f, 0f);
        _zone.anchorMax = new Vector2(0.5f + _width * 0.5f, 1f);
    }
}
