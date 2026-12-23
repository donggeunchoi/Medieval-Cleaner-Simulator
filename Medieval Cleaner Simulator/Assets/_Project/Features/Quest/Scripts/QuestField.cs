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
    // 보자기에 주워 담아야 하는 쓰레기
    [SerializeField] private HandItem[] litter;

    public string LetterId => letterId;
    public Transform Entry => entry;
    internal IReadOnlyList<DirtSurface> Surfaces => surfaces;
    internal IReadOnlyList<HandItem> Litter => litter;
    internal int Total => surfaces.Length + litter.Length;
    internal int Remaining => surfaces.Count(_surface => _surface.Progress < 1f) + litter.Count(_item => !_item.IsCollected);
    internal float Progress => (surfaces.Sum(_surface => _surface.Progress) + litter.Count(_item => _item.IsCollected)) / Total;
    internal event Action ProgressChanged;

    private void OnEnable()
    {
        foreach (DirtSurface surface in surfaces)
        {
            surface.ProgressChanged += OnProgressChanged;
        }
        foreach (HandItem item in litter)
        {
            item.Collected += OnProgressChanged;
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
            item.Collected -= OnProgressChanged;
        }
    }

    // 사본을 치운다. 보자기에 담긴 쓰레기는 현장 밖으로 옮겨져 있어 따로 지운다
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
