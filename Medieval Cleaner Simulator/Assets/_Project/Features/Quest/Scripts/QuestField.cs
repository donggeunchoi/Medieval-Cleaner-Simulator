using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal interface IFieldSceneBinding
{
    void BindScene(Light _sun, Transform _eyes);
}

// 의뢰서 한 장의 현장. 선택한 배리언트만 불러와 씬 참조를 전달한 뒤 활성화한다.
public sealed class QuestField : MonoBehaviour
{
    [SerializeField] private string letterId;
    [SerializeField] private ValuableSpot[] valuables = Array.Empty<ValuableSpot>();
    [SerializeField] private Transform entry;
    [SerializeField] private DirtSurface[] surfaces;
    // 보자기에 주워 담을 쓰레기와 수레에 실을 시신
    [SerializeField] private HandItem[] litter;
    // 맨손으로 걷어야 하는 천막과 꽃줄. 없으면 비워 둔다
    [SerializeField] private PullAway[] pulls = Array.Empty<PullAway>();

    // 조경 의뢰에서 할 일. 청소 의뢰는 비워 둔다
    [SerializeField] private TrainingCourse[] gardens = Array.Empty<TrainingCourse>();

    [SerializeField] private MonoBehaviour[] sceneBindings = Array.Empty<MonoBehaviour>();

    // 조경은 카메라 기준을 한 번 읽고 작업 거리 안의 후보만 정렬 점수를 계산한다.
    internal static int FindGardenTarget(Transform _view, Transform[] _targets, float _reach, bool _active, float _alignment = 0.78f, float _minHorizontalSquared = 0f, Transform[] _states = null)
    {
        Vector3 origin = _view.position;
        Vector3 forward = _view.forward;
        float reachSquared = _reach * _reach;
        int best = -1;
        _states ??= _targets;
        for (int i = 0; i < _targets.Length; i++)
        {
            if (_states[i].gameObject.activeSelf != _active)
            {
                continue;
            }
            Vector3 delta = _targets[i].position - origin;
            if (delta.sqrMagnitude > reachSquared || (_minHorizontalSquared > 0f && delta.x * delta.x + delta.z * delta.z < _minHorizontalSquared))
            {
                continue;
            }
            float score = Vector3.Dot(forward, delta.normalized);
            if (score > _alignment)
            {
                _alignment = score;
                best = i;
            }
        }
        return best;
    }

    internal void BindScene(Light _sun, Transform _eyes)
    {
        foreach (MonoBehaviour target in sceneBindings)
        {
            ((IFieldSceneBinding)target).BindScene(_sun, _eyes);
        }
        foreach (TrainingCourse garden in gardens)
        {
            garden.Begin(_ => false);
        }
    }

    // 조경 의뢰는 청소 의뢰와 같은 맵을 쓰고 번호 뒤에 이 글자를 붙인다. 44G는 44번 맵의 조경 의뢰다
    private const char GardenSuffix = 'G';

    // 의뢰서 번호로 도면과 로딩 배경을 함께 쓰는 맵 번호를 구한다
    public static string MapOf(string _letterId)
    {
        return _letterId.TrimEnd(GardenSuffix);
    }

    public string LetterId => letterId;
    internal TrainingCourse Garden => gardens.FirstOrDefault();
    internal IEnumerable<PracticeTarget> GardenTargets => gardens.SelectMany(_garden => _garden.PracticeTargets);
    public Transform Entry => entry;
    internal IReadOnlyList<DirtSurface> Surfaces => surfaces;
    internal IReadOnlyList<HandItem> Litter => litter;
    internal IReadOnlyList<PullAway> Pulls => pulls;
    internal bool IsPlayable => entry && sceneBindings.All(_target => _target && _target is IFieldSceneBinding) && surfaces != null && litter != null && pulls != null && gardens.All(_garden => _garden) && Total > 0 &&
        surfaces.All(_surface => _surface) && litter.All(_item => _item) && pulls.All(_pull => _pull);
    internal int Total => surfaces.Length + litter.Length + pulls.Length + gardens.Sum(_garden => _garden.Needed);
    private bool totalsValid;
    private int remaining;
    private float progress;

    internal int Remaining
    {
        get
        {
            RefreshTotals();
            return remaining;
        }
    }

    internal float Progress
    {
        get
        {
            RefreshTotals();
            return progress;
        }
    }

    // 변경 알림을 받는 동안 HUD와 완료 판정이 같은 집계를 공유한다.
    private void RefreshTotals()
    {
        if (totalsValid)
        {
            return;
        }
        remaining = 0;
        float sum = 0f;
        foreach (DirtSurface surface in surfaces)
        {
            float value = surface.Progress;
            sum += value;
            if (value < 1f)
            {
                remaining++;
            }
        }
        foreach (HandItem item in litter)
        {
            if (item.IsCollected)
            {
                sum++;
            }
            else
            {
                remaining++;
            }
        }
        foreach (PullAway pull in pulls)
        {
            sum += pull.Progress;
            if (!pull.IsCleared)
            {
                remaining++;
            }
        }
        foreach (TrainingCourse garden in gardens)
        {
            sum += garden.Finished;
            remaining += garden.Remaining;
        }
        progress = Total == 0 ? 0f : sum / Total;
        totalsValid = isActiveAndEnabled;
    }

    internal void PrepareValuables(QuestValuables _finds)
    {
        // 조경 의뢰에는 귀중품이 없다
        if (valuables.Length == 0)
        {
            return;
        }
        _finds.Place(valuables.Length);
        _finds.Show(valuables);
    }

    internal int AimedValuable(QuestValuables _finds, Ray _ray, float _reach)
    {
        return valuables.Length == 0 ? -1 : _finds.AimedAt(valuables, _ray, _reach);
    }

    internal Transform TakeValuable(QuestValuables _finds, int _index)
    {
        return _finds.Take(valuables, _index);
    }

    internal event Action ProgressChanged;

    private void OnEnable()
    {
        totalsValid = false;
        foreach (DirtSurface surface in surfaces)
        {
            surface.ProgressChanged += OnProgressChanged;
        }
        foreach (HandItem item in litter)
        {
            item.Changed += OnProgressChanged;
        }
        foreach (PullAway pull in pulls)
        {
            pull.ProgressChanged += OnProgressChanged;
        }
        foreach (TrainingCourse garden in gardens)
        {
            garden.ProgressChanged += OnProgressChanged;
        }
    }

    private void OnDisable()
    {
        totalsValid = false;
        foreach (DirtSurface surface in surfaces)
        {
            surface.ProgressChanged -= OnProgressChanged;
        }
        foreach (HandItem item in litter)
        {
            item.Changed -= OnProgressChanged;
        }
        foreach (PullAway pull in pulls)
        {
            pull.ProgressChanged -= OnProgressChanged;
        }
        foreach (TrainingCourse garden in gardens)
        {
            garden.ProgressChanged -= OnProgressChanged;
        }
    }

    // 사본을 치운다. 보자기에 담긴 쓰레기와 바닥에 내려놓았던 시신은 현장 밖으로 옮겨져 있어 따로 지운다
    internal void Discard()
    {
        foreach (HandItem item in litter)
        {
            Destroy(item.gameObject);
        }
        Destroy(gameObject);
    }

    private void OnProgressChanged()
    {
        totalsValid = false;
        ProgressChanged?.Invoke();
    }
}
