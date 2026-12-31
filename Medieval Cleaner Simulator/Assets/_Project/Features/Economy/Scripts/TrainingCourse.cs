using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 라이선스 한 종의 실습 배치. 씬에 꺼 둔 원본은 그대로 두고 실습할 때마다 사본을 켠다.
public sealed class TrainingCourse : MonoBehaviour
{
    // LicenseData.csv의 steps와 같은 순서로 둔다
    [Serializable]
    private sealed class Step
    {
        [SerializeField] internal string label;
        // 처음 쓰는 조작이면 보여 줄 안내. 직업이 달라도 control이 같으면 한 번만 안내한다
        [SerializeField] internal string control;
        [SerializeField] internal string hint;
        [SerializeField] internal DirtSurface[] surfaces = Array.Empty<DirtSurface>();
        [SerializeField] internal HandItem[] litter = Array.Empty<HandItem>();
        // 있으면 주운 쓰레기를 여기에 넣어야 센다
        [SerializeField] internal LitterBin bin;
        [SerializeField] internal PracticeTarget[] targets = Array.Empty<PracticeTarget>();
        // 고르면 이 단계를 처음부터 다시 하는 잘못된 부품
        [SerializeField] internal PracticeTarget[] wrong = Array.Empty<PracticeTarget>();
        // 잔디처럼 일부만 남아도 마친 것으로 보는 비율
        [SerializeField, Range(0.1f, 1f)] internal float required = 1f;
        // 단계 중에 다시 쓰는 대상. 수에 넣지 않고 마치면 바로 처음 상태로 돌린다
        [SerializeField] internal PracticeTarget[] helpers = Array.Empty<PracticeTarget>();
        [SerializeField] internal bool showsHeat;

        internal int Total => surfaces.Length + litter.Length + targets.Length;
        internal float Share => (surfaces.Count(_surface => _surface.Progress >= 1f) + LitterDone + targets.Sum(_target => _target.Share)) / Total;
        private int LitterDone => bin == null ? litter.Count(_item => _item.IsCollected) : Mathf.Min(bin.Count, litter.Length);
        internal int Done => surfaces.Count(_surface => _surface.Progress >= 1f) + LitterDone + targets.Count(_target => _target.IsDone);
    }

    [SerializeField] private string licenseId;
    // 실습하는 장소. 다른 곳에 있으면 먼저 옮긴다
    [SerializeField] private EPlace place = EPlace.Shop;
    // 앞 단계를 마쳐야 다음 단계의 대상을 고를 수 있다
    [SerializeField] private bool ordered;
    [SerializeField] private Step[] steps;
    // 작업하면 안 되는 식물이나 멀쩡한 부품
    [SerializeField] private PracticeTarget[] keepers = Array.Empty<PracticeTarget>();
    // 온도를 맞추는 실습에만 연결한다
    [SerializeField] private HeatedPiece piece;
    private const float ShareTolerance = 0.0001f;
    private bool[] skipped;

    public string LicenseId => licenseId;
    public EPlace Place => place;
    internal int StepCount => steps.Length;
    internal IReadOnlyList<PracticeTarget> PracticeTargets => steps.SelectMany(_step => _step.targets.Concat(_step.wrong).Concat(_step.helpers)).Concat(keepers).ToArray();
    // 지금 단계에서 보여 줄 온도. 없으면 null
    internal HeatedPiece ShownHeat => Enumerable.Range(0, steps.Length).Any(_index => !IsDone(_index)) && steps[CurrentStep].showsHeat ? piece : null;
    private int CurrentStep => Enumerable.Range(0, steps.Length).FirstOrDefault(_index => !IsDone(_index));
    internal event Action ProgressChanged;
    // 잘못된 부품을 골라 단계를 되돌렸을 때 이유를 알린다
    internal event Action<string> Mistaken;

    // 이어할 때는 이미 마친 단계의 대상을 치워 둔다
    internal void Begin(Func<int, bool> _isTrained)
    {
        skipped = steps.Select((_step, _index) => _isTrained(_index)).ToArray();
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (DirtSurface surface in steps[i].surfaces)
            {
                surface.gameObject.SetActive(!skipped[i]);
                surface.ProgressChanged += OnProgressChanged;
            }
            foreach (HandItem item in steps[i].litter)
            {
                item.gameObject.SetActive(!skipped[i]);
                item.Changed += OnProgressChanged;
            }
            foreach (PracticeTarget target in steps[i].targets)
            {
                if (skipped[i])
                {
                    target.Finish();
                }
                target.Changed += OnProgressChanged;
                target.Failed += _reason => Mistaken?.Invoke(_reason);
            }
            Step step = steps[i];
            foreach (PracticeTarget helper in step.helpers)
            {
                helper.Changed += () => RestartHelper(helper);
                helper.Failed += _reason => Mistaken?.Invoke(_reason);
            }
            foreach (PracticeTarget target in step.wrong)
            {
                target.Changed += () => Restart(step, target.Mistake);
            }
            if (steps[i].bin != null)
            {
                steps[i].bin.Received += OnProgressChanged;
            }
        }
        gameObject.SetActive(true);
        UpdateAvailable();
    }

    private void Restart(Step _step, string _reason)
    {
        foreach (PracticeTarget target in _step.targets.Concat(_step.wrong))
        {
            target.ResetWorks();
        }
        OnProgressChanged();
        Mistaken?.Invoke(_reason);
    }

    private void RestartHelper(PracticeTarget _helper)
    {
        if (_helper.IsDone)
        {
            _helper.ResetWorks();
        }
        UpdateAvailable();
    }

    private void UpdateAvailable()
    {
        if (!ordered)
        {
            return;
        }
        int current = CurrentStep;
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (PracticeTarget target in steps[i].targets.Concat(steps[i].wrong).Concat(steps[i].helpers))
            {
                target.SetAvailable(i == current && !IsDone(i));
            }
        }
    }

    internal bool IsDone(int _step)
    {
        return skipped[_step] || steps[_step].Share >= steps[_step].required - ShareTolerance;
    }

    internal string Label(int _step)
    {
        Step step = steps[_step];
        if (step.required < 1f)
        {
            // 순서가 있는 실습은 기준에 도달하면 즉시 다음 단계로 넘어간다.
            float share = skipped[_step] && ordered ? step.required : step.Share;
            int percent = Mathf.FloorToInt((share + ShareTolerance) * 100f);
            return $"{step.label}  {percent}%";
        }
        return $"{step.label}  {(skipped[_step] ? step.Total : step.Done)}/{step.Total}";
    }

    internal string Control(int _step)
    {
        return GameControls.Hint(steps[_step].control);
    }

    internal string Hint(int _step)
    {
        return GameControls.Hint(steps[_step].hint);
    }

    // 보자기에 담긴 쓰레기는 실습장 밖으로 옮겨져 있어 따로 지운다
    internal void Discard()
    {
        foreach (HandItem item in steps.SelectMany(_step => _step.litter))
        {
            Destroy(item.gameObject);
        }
        Destroy(gameObject);
    }

    private void OnProgressChanged()
    {
        UpdateAvailable();
        ProgressChanged?.Invoke();
    }
}
