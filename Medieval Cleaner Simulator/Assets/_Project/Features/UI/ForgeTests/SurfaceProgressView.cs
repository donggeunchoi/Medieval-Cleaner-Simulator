using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class SurfaceProgressView : MonoBehaviour
{
    [SerializeField] private DirtSurface[] surfaces;
    [SerializeField] private RectTransform fill;
    [SerializeField] private Text percentage;
    [SerializeField] private Text remaining;
    // 의뢰를 맡은 동안에는 배치된 오염 대신 그 현장을 표시한다
    private QuestField field;
    private int lastPercent = -1;
    private int lastCount = -1;

    private void OnEnable()
    {
        foreach (DirtSurface surface in surfaces)
        {
            surface.ProgressChanged += Refresh;
        }
        if (lastPercent >= 0)
        {
            Refresh();
        }
    }

    // All surfaces have sampled their masks by Start.
    private void Start()
    {
        StoreManager.Instance.Changed.Subscribe(_ => Refresh()).AddTo(this);
        Refresh();
    }

    private void OnDisable()
    {
        foreach (DirtSurface surface in surfaces)
        {
            surface.ProgressChanged -= Refresh;
        }
    }

    // 현장을 떠나면 null을 넘긴다
    internal void Follow(QuestField _field)
    {
        if (field != null)
        {
            field.ProgressChanged -= Refresh;
        }
        field = _field;
        if (field != null)
        {
            field.ProgressChanged += Refresh;
        }
        Refresh();
    }

    private void Refresh()
    {
        if (field != null)
        {
            DisplayWork(field.Progress, field.Remaining, field.Total);
            return;
        }
        var run = StoreManager.Instance.Run;
        if (run != null)
        {
            int required = 0;
            int unfinished = 0;
            float complete = 0f;
            foreach (var target in run.Contract.Targets)
            {
                if (!target.Required || target.Amount <= 0)
                {
                    continue;
                }
                required++;
                int amount = run.ProgressOf(target.Id);
                complete += (float)amount / target.Amount;
                if (amount < target.Amount)
                {
                    unfinished++;
                }
            }
            int value = required == 0 ? 0 : Mathf.FloorToInt(100f * complete / required);
            Display(value, unfinished, $"남은 필수 목표  {unfinished} / {required}");
            return;
        }
        if (surfaces.Length == 0)
        {
            Display(0, 0, "의뢰 대기 중");
            return;
        }

        float sum = 0f;
        int count = 0;
        foreach (DirtSurface surface in surfaces)
        {
            sum += surface.Progress;
            if (surface.Progress < 1f)
            {
                count++;
            }
        }

        // One unit per placed stain or pane, independent of quest rewards.
        DisplayWork(sum / surfaces.Length, count, surfaces.Length);
    }

    private void DisplayWork(float _fraction, int _remaining, int _total)
    {
        int percent = _remaining == 0 ? 100 : Mathf.Min(99, Mathf.FloorToInt(_fraction * 100f));
        Display(percent, _remaining, _remaining == 0 ? "오염 제거 완료" : $"남은 오염  {_remaining} / {_total}");
    }

    private void Display(int _percent, int _count, string _message)
    {
        if (lastPercent != _percent)
        {
            lastPercent = _percent;
            percentage.text = $"{_percent}%";
            fill.anchorMax = new Vector2(_percent / 100f, 1f);
        }
        if (lastCount != _count || remaining.text != _message)
        {
            lastCount = _count;
            remaining.text = _message;
        }
    }
}
