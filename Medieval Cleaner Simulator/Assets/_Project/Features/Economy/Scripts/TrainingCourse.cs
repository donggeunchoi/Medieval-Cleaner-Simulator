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
        [SerializeField] internal GardenTarget[] targets = Array.Empty<GardenTarget>();
        // 잔디처럼 일부만 남아도 마친 것으로 보는 비율
        [SerializeField, Range(0.1f, 1f)] internal float required = 1f;

        internal int Total => surfaces.Length + litter.Length + targets.Length;
        internal int Needed => Mathf.CeilToInt(Total * required);
        private int LitterDone => bin == null ? litter.Count(_item => _item.IsCollected) : Mathf.Min(bin.Count, litter.Length);
        internal int Done => surfaces.Count(_surface => _surface.Progress >= 1f) + LitterDone + targets.Count(_target => _target.IsDone);
    }

    [SerializeField] private string licenseId;
    // 실습하는 장소. 다른 곳에 있으면 먼저 옮긴다
    [SerializeField] private EPlace place = EPlace.Shop;
    [SerializeField] private Step[] steps;
    // 제거하면 안 되는 식물
    [SerializeField] private GardenTarget[] keepers = Array.Empty<GardenTarget>();
    private bool[] skipped;

    public string LicenseId => licenseId;
    public EPlace Place => place;
    internal int StepCount => steps.Length;
    internal IReadOnlyList<GardenTarget> GardenTargets => steps.SelectMany(_step => _step.targets).Concat(keepers).ToArray();
    internal event Action ProgressChanged;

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
            foreach (GardenTarget target in steps[i].targets)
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
    }

    internal bool IsDone(int _step)
    {
        return skipped[_step] || steps[_step].Done >= steps[_step].Needed;
    }

    internal string Label(int _step)
    {
        Step step = steps[_step];
        if (step.required < 1f)
        {
            int percent = skipped[_step] ? 100 : Mathf.FloorToInt(step.Done * 100f / step.Total);
            return $"{step.label}  {percent}%";
        }
        return $"{step.label}  {(skipped[_step] ? step.Total : step.Done)}/{step.Total}";
    }

    internal string Control(int _step)
    {
        return steps[_step].control;
    }

    internal string Hint(int _step)
    {
        return steps[_step].hint;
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
        ProgressChanged?.Invoke();
    }
}
