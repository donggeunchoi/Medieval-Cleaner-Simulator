using System;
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
        [SerializeField] internal DirtSurface[] surfaces = Array.Empty<DirtSurface>();
        [SerializeField] internal HandItem[] litter = Array.Empty<HandItem>();

        internal int Total => surfaces.Length + litter.Length;
        internal int Done => surfaces.Count(_surface => _surface.Progress >= 1f) + litter.Count(_item => _item.IsCollected);
    }

    [SerializeField] private string licenseId;
    [SerializeField] private Step[] steps;
    private bool[] skipped;

    public string LicenseId => licenseId;
    internal int StepCount => steps.Length;
    internal event Action ProgressChanged;

    // 이어할 때는 이미 마친 단계의 오염을 치워 둔다
    internal void Begin(Func<int, bool> _isTrained)
    {
        skipped = steps.Select((_step, _index) => _isTrained(_index)).ToArray();
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (DirtSurface surface in steps[i].surfaces)
            {
                surface.ProgressChanged += OnProgressChanged;
                surface.gameObject.SetActive(!skipped[i]);
            }
            foreach (HandItem item in steps[i].litter)
            {
                item.Collected += OnProgressChanged;
                item.gameObject.SetActive(!skipped[i]);
            }
        }
        gameObject.SetActive(true);
    }

    internal bool IsDone(int _step)
    {
        return skipped[_step] || steps[_step].Done == steps[_step].Total;
    }

    internal string Label(int _step)
    {
        int total = steps[_step].Total;
        return $"{steps[_step].label}  {(skipped[_step] ? total : steps[_step].Done)}/{total}";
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
