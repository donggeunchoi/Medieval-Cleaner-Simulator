using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 의뢰서 한 장의 현장. 씬에 꺼 둔 원본은 그대로 두고 입장할 때마다 사본을 켠다.
public sealed class QuestField : MonoBehaviour
{
    [SerializeField] private string letterId;
    [SerializeField] private Transform entry;
    [SerializeField] private DirtSurface[] surfaces;
    // 보자기에 주워 담을 쓰레기와 수레에 실을 시신
    [SerializeField] private HandItem[] litter;
    // 맨손으로 걷어야 하는 천막과 꽃줄. 없으면 비워 둔다
    [SerializeField] private PullAway[] pulls = Array.Empty<PullAway>();

    public string LetterId => letterId;
    public Transform Entry => entry;
    internal IReadOnlyList<DirtSurface> Surfaces => surfaces;
    internal IReadOnlyList<HandItem> Litter => litter;
    internal IReadOnlyList<PullAway> Pulls => pulls;
    internal bool IsPlayable => entry && surfaces != null && litter != null && pulls != null && Total > 0 &&
        surfaces.All(_surface => _surface) && litter.All(_item => _item) && pulls.All(_pull => _pull);
    internal int Total => surfaces.Length + litter.Length + pulls.Length;
    internal int Remaining => surfaces.Count(_surface => _surface.Progress < 1f) + litter.Count(_item => !_item.IsCollected) + pulls.Count(_pull => !_pull.IsCleared);
    internal float Progress => Total == 0 ? 0f : (surfaces.Sum(_surface => _surface.Progress) + litter.Count(_item => _item.IsCollected) + pulls.Sum(_pull => _pull.Progress)) / Total;
    internal event Action ProgressChanged;

    private void OnEnable()
    {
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
    }

    private void OnDisable()
    {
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
        ProgressChanged?.Invoke();
    }
}
