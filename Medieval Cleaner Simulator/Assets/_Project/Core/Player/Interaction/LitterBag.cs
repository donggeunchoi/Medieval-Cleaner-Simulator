using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
internal sealed class LitterBag
{
    internal const int Capacity = 10;
    private const float duration = 0.44f;
    [SerializeField] private Transform pouch;
    [SerializeField] private Transform contents;
    [SerializeField] private HandItem bundle;
    private readonly List<HandItem> bundles = new List<HandItem>();
    private HandItem incoming;
    private Vector3 start;
    private Vector3 ground;
    private float elapsed;
    internal int Count { get; private set; }
    internal float Progress => Mathf.Clamp01(elapsed / duration);
    internal bool Busy => incoming != null;
    internal Vector3 Mouth => pouch.position;

    // 주운 쓰레기 말고도 담긴 것이 있으면 그만큼 부풀린다. 다 차도 보따리로 묶지 않는다
    internal void Fill(int _extra)
    {
        contents.localPosition = Vector3.down * Mathf.Lerp(0.15f, 0.012f, (float)(Count + _extra) / Capacity);
    }

    internal void Collect(HandItem _item, Transform _view)
    {
        incoming = _item;
        elapsed = 0f;
        ground = _item.transform.position;
        BoxCollider box = _item.GetComponent<BoxCollider>();
        ground.y = box.bounds.min.y;
        box.enabled = false;
        _item.transform.SetParent(_view, true);
        start = _item.transform.localPosition;
    }

    internal HandItem Tick()
    {
        if (!Busy)
        {
            return null;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Progress);
        Vector3 rim = pouch.localPosition;
        Vector3 end = rim + Vector3.down * 0.055f;
        incoming.transform.localPosition = Vector3.Lerp(start, end, t) + Vector3.up * (0.68f * t * (1f - t));
        if (elapsed < duration)
        {
            return null;
        }

        incoming.transform.SetParent(null, true);
        incoming.Collect();
        incoming = null;
        Count++;
        contents.localPosition = Vector3.down * Mathf.Lerp(0.15f, 0.012f, (float)Count / Capacity);
        if (Count < Capacity)
        {
            return null;
        }

        Count = 0;
        contents.localPosition = Vector3.down * 0.15f;
        // 완성된 보따리는 내려놓거나 수레에 실은 뒤에도 현장에 남는다.
        HandItem full = Object.Instantiate(bundle, ground, Quaternion.identity);
        full.gameObject.SetActive(true);
        bundles.Add(full);
        return full;
    }

    // 다음 현장에 이전 쓰레기를 가져가지 않도록 보자기와 묶은 보따리를 모두 비운다
    internal void Clear()
    {
        foreach (HandItem item in bundles)
        {
            Object.Destroy(item.gameObject);
        }
        bundles.Clear();
        // 담는 중이던 쓰레기도 놓아야 다음에 손을 쓸 때 지워진 물건을 옮기지 않는다
        incoming = null;
        Count = 0;
        contents.localPosition = Vector3.down * 0.15f;
    }

    internal void Show(bool _visible)
    {
        if (pouch != null && pouch.gameObject.activeSelf != _visible)
        {
            pouch.gameObject.SetActive(_visible);
        }
    }
}
