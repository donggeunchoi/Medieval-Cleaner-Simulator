using System;
using UnityEngine;

// 정원 실습의 대상 하나. 잡초, 잔디 포기, 표시된 가지와 모종 자리가 쓴다. 남겨 둘 식물은 작업 없이 안내만 한다.
[RequireComponent(typeof(Collider))]
public sealed class GardenTarget : MonoBehaviour, IMess
{
    // 한 대상에 순서대로 하는 작업. 모종은 심은 뒤 물을 준다
    [Serializable]
    private sealed class Work
    {
        [SerializeField] internal EGardenWork kind;
        [SerializeField, Min(0.1f)] internal float seconds = 1f;
        // 작업을 마치면 끄고 켤 모습
        [SerializeField] internal GameObject before;
        [SerializeField] internal GameObject after;
    }

    [SerializeField] private Work[] works = Array.Empty<Work>();
    // 잘못 고르면 보여 줄 안내. 비어 있으면 작업 대상이다
    [SerializeField] private string keepReason;

    private Renderer[] parts;
    private int current;
    private float elapsed;

    internal bool MustKeep => keepReason.Length > 0;
    internal string KeepReason => keepReason;
    internal bool IsDone => !MustKeep && current == works.Length;
    internal EGardenWork NextWork => works[current].kind;
    internal float Progress => IsDone ? 1f : elapsed / works[current].seconds;
    internal event Action Changed;
    bool IMess.NeedsCleaning => !MustKeep && !IsDone;
    bool IMess.IsPainted => false;
    float IMess.Gap => 0.05f;
    Renderer[] IMess.Parts => parts;

    private void Awake()
    {
        parts = GetComponentsInChildren<Renderer>(true);
    }

    internal void Tick(float _delta)
    {
        elapsed += _delta;
        if (elapsed >= works[current].seconds)
        {
            CompleteWork();
        }
    }

    // 낫은 휘두른 자리의 잔디를 함께 벤다
    internal void CompleteWork()
    {
        Work work = works[current];
        if (work.before != null)
        {
            work.before.SetActive(false);
        }
        if (work.after != null)
        {
            work.after.SetActive(true);
        }
        elapsed = 0f;
        current++;
        if (IsDone)
        {
            GetComponent<Collider>().enabled = false;
        }
        Changed?.Invoke();
    }

    internal void Finish()
    {
        while (!IsDone)
        {
            CompleteWork();
        }
    }
}
