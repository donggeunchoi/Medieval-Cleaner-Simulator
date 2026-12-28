using UnityEngine;
using UnityEngine.UI;

// 쇠의 온도와 적정 범위를 막대로 보여 준다.
public sealed class HeatGauge : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    // 막대 안에서 적정 범위와 지금 온도를 나타낸다. 앵커의 X가 온도다
    [SerializeField] private RectTransform zone;
    [SerializeField] private RectTransform needle;
    [SerializeField] private Text state;

    private HeatedPiece piece;

    internal void Follow(HeatedPiece _piece)
    {
        piece = _piece;
        panel.SetActive(piece != null);
        if (piece != null)
        {
            zone.anchorMin = new Vector2(piece.Lowest, 0f);
            zone.anchorMax = new Vector2(piece.Highest, 1f);
            Show();
        }
    }

    private void Update()
    {
        if (piece != null)
        {
            Show();
        }
    }

    private void Show()
    {
        needle.anchorMin = new Vector2(piece.Temperature, 0f);
        needle.anchorMax = new Vector2(piece.Temperature, 1f);
        state.text = piece.IsReady ? "적정 온도" : piece.IsCold ? "온도 낮음" : "너무 뜨거움";
    }
}
