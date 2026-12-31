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
        // 잔디처럼 일부만 남아도 마친 것으로 보는 비율
        [SerializeField, Range(0.1f, 1f)] internal float required = 1f;

        // 마친 것으로 보기까지 필요한 대상의 수
        internal int Needed => Mathf.CeilToInt(Total * required - ShareTolerance);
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
    // 순서가 있는 실습에서 keepers를 안내할 단계
    [SerializeField, Min(0)] private int keeperStep;
    // 작업하면 안 되는 식물이나 멀쩡한 부품. 놓은 수로만 세는 조경 의뢰의 옮길 화분도 여기에 둔다
    [SerializeField] private PracticeTarget[] keepers = Array.Empty<PracticeTarget>();
    // 모두 마친 뒤 완성품을 비춰 주는 자리. 없으면 바로 끝난다
    [SerializeField] private AssemblyBench finale;
    private const float ShareTolerance = 0.0001f;
    private bool[] skipped;

    public string LicenseId => licenseId;
    public EPlace Place => place;
    internal AssemblyBench Finale => finale;
    internal int StepCount => steps.Length;
    internal IReadOnlyList<PracticeTarget> PracticeTargets => steps.SelectMany(_step => _step.targets).Concat(keepers).ToArray();
    private int CurrentStep => Enumerable.Range(0, steps.Length).FirstOrDefault(_index => !IsDone(_index));
    internal event Action ProgressChanged;

    // 의뢰 현장에서는 단계를 나누지 않고 남은 작업의 수로 완료를 판정한다
    internal int Needed => steps.Sum(_step => _step.Needed);
    internal int Remaining => Enumerable.Range(0, steps.Length).Where(_index => !IsDone(_index)).Sum(_index => Mathf.Max(1, steps[_index].Needed - steps[_index].Done));
    // 필요한 작업 가운데 마친 만큼
    internal float Finished => Enumerable.Range(0, steps.Length).Sum(_index => IsDone(_index) ? steps[_index].Needed : Mathf.Min(steps[_index].Needed, steps[_index].Share * steps[_index].Total));
    internal string CurrentHint => steps[CurrentStep].hint;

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
            }
            if (steps[i].bin != null)
            {
                steps[i].bin.Received += OnProgressChanged;
            }
        }
        gameObject.SetActive(true);
        UpdateAvailable();
    }

    private void UpdateAvailable()
    {
        if (!ordered)
        {
            return;
        }
        int current = CurrentStep;
        // 멀쩡하다는 안내는 손상을 찾는 단계에만 필요하다. 다른 단계에도 남기면 앞바퀴가 뒤쪽 진흙의 조준을 가린다
        foreach (PracticeTarget keeper in keepers)
        {
            keeper.SetAvailable(current == keeperStep);
        }
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (PracticeTarget target in steps[i].targets)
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

    // 모두 마친 뒤에는 남은 잔디처럼 하지 않아도 되는 대상도 더는 조준되지 않는다
    internal void Close()
    {
        foreach (PracticeTarget target in PracticeTargets)
        {
            target.SetAvailable(false);
        }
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
