using System;
using System.Linq;
using UnityEngine;

// 실습의 대상 하나. 잡초, 표시된 가지, 마차 부품처럼 조준해서 정해진 작업을 하는 것이 쓴다.
// 건드리면 안 되는 대상은 작업 없이 안내만 한다.
[RequireComponent(typeof(Collider))]
public sealed class PracticeTarget : MonoBehaviour, IMess
{
    // 한 대상에 순서대로 하는 작업. 모종은 심은 뒤 물을 준다
    [Serializable]
    private sealed class Work
    {
        [SerializeField] internal EPracticeWork kind;
        [SerializeField, Min(0.1f)] internal float seconds = 1f;
        // 작업을 마치면 끄고 켤 모습
        [SerializeField] internal GameObject before;
        [SerializeField] internal GameObject after;
    }

    [SerializeField] private Work[] works = Array.Empty<Work>();
    // 조준할 때 테두리를 그릴 모습. 비워 두면 이 오브젝트 아래의 모습을 쓴다
    [SerializeField] private GameObject[] shapes = Array.Empty<GameObject>();
    // 잘못 고르면 보여 줄 안내. 비어 있으면 작업 대상이다
    [SerializeField] private string keepReason;
    // 먼저 마쳐야 하는 대상. 남아 있으면 이유를 안내하고 작업하지 않는다
    [SerializeField] private PracticeTarget[] needs = Array.Empty<PracticeTarget>();
    [SerializeField] private string needReason;
    // 고르면 안 되는 부품이다. 작업을 마치면 이 이유를 알리고 단계를 처음부터 다시 한다
    [SerializeField] private string mistake;

    private Renderer[] parts;
    private int current;
    private float elapsed;

    internal bool MustKeep => keepReason.Length > 0;
    internal bool IsMistake => mistake.Length > 0;
    internal string Mistake => mistake;
    // 지금 작업할 수 없으면 그 이유, 할 수 있으면 빈 문자열
    internal string Blocked => MustKeep ? keepReason : Array.Exists(needs, _need => !_need.IsDone) ? needReason : "";
    internal bool IsDone => !MustKeep && current == works.Length;
    internal EPracticeWork NextWork => works[current].kind;
    internal float Progress => IsDone ? 1f : elapsed / works[current].seconds;
    internal event Action Changed;
    // 테두리는 첫 모습의 위치로 굵기를 정하므로 그릴 모습이 없으면 표시하지 않는다
    bool IMess.NeedsCleaning => !MustKeep && !IsDone && parts.Length > 0;
    bool IMess.IsPainted => false;
    float IMess.Gap => 0.05f;
    Renderer[] IMess.Parts => parts;

    private void Awake()
    {
        parts = shapes.Length == 0 ? GetComponentsInChildren<Renderer>(true) : shapes.SelectMany(_shape => _shape.GetComponentsInChildren<Renderer>(true)).ToArray();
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

    // 순서가 있는 실습은 지금 단계의 대상만 조준할 수 있다
    internal void SetAvailable(bool _available)
    {
        GetComponent<Collider>().enabled = _available && !IsDone;
    }

    // 조립을 잘못하면 작업 전 모습으로 되돌린다
    internal void ResetWorks()
    {
        for (int i = current - 1; i >= 0; i--)
        {
            if (works[i].after != null)
            {
                works[i].after.SetActive(false);
            }
            if (works[i].before != null)
            {
                works[i].before.SetActive(true);
            }
        }
        current = 0;
        elapsed = 0f;
        GetComponent<Collider>().enabled = true;
    }

    internal void Finish()
    {
        while (!IsDone)
        {
            CompleteWork();
        }
    }
}
