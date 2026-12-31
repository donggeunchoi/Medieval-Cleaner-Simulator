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
        // 마치면 쇠를 이 온도까지 식힌다. 1이면 바꾸지 않는다
        [SerializeField, Range(0f, 1f)] internal float coolTo = 1f;
        // 도구의 안내 대신 보여 줄 말. 비워 두면 도구의 안내를 쓴다
        [SerializeField] internal string hint = "";
    }

    [SerializeField] private Work[] works = Array.Empty<Work>();
    // 조준할 때 테두리를 그릴 모습. 비워 두면 이 오브젝트 아래의 모습을 쓴다
    [SerializeField] private GameObject[] shapes = Array.Empty<GameObject>();
    // 잘못 고르면 보여 줄 안내. 비어 있으면 작업 대상이다
    [SerializeField] private string keepReason;
    // 먼저 마쳐야 하는 대상. 남아 있으면 이유를 안내하고 작업하지 않는다
    [SerializeField] private PracticeTarget[] needs = Array.Empty<PracticeTarget>();
    [SerializeField] private string needReason;
    // 이 모습이 보일 때만 작업할 수 있다. 옮겨 다니는 쇠가 아직 여기에 없으면 이유를 안내한다
    [SerializeField] private GameObject present;
    [SerializeField] private string absentReason;
    [SerializeField] private HeatedPiece piece;
    // 조금씩 나아지는 정도를 단계의 진행률로 쓴다
    [SerializeField] private bool gradual;
    // 가위로 자르는 가지면 연결한다
    [SerializeField] private CutBranch branch;
    // 조립하거나 떼어 내는 부품이면 연결한다
    [SerializeField] private AssemblyPart part;
    // 같은 자리에서 이어지는 조립은 차례가 된 것만 조준한다
    [SerializeField] private bool appearWhenReady;
    // 화분이나 높은 화단에 있어 앉지 않고 선 채로 작업한다
    [SerializeField] private bool raised;
    // 마치면 이 거리 안에 있는 같은 작업도 함께 마친다. 화단에 한 번에 물을 줄 때 쓴다
    [SerializeField, Min(0f)] private float spread;

    private const float SoakedShare = 0.99f;
    private Renderer[] parts;
    private int current;
    private float elapsed;
    private Collider area;

    // 이어하기에서는 배치를 켜기 전에 앞 단계를 마치므로 Awake를 기다리지 않는다
    private Collider Area => area != null ? area : area = GetComponent<Collider>();

    internal CutBranch Branch => branch;
    internal AssemblyPart Part => part;
    internal bool Raised => raised;
    internal float Spread => spread;
    internal string Hint => IsDone ? "" : works[current].hint;
    internal AssemblyBench Bench { get; set; }
    internal bool IsReady => !IsDone && Blocked.Length == 0 && Area.enabled;
    // 지금 단계에 나와 있는 대상인지. 아직 할 수 없는 이유가 남아 있어도 참이다
    internal bool IsOffered => !IsDone && !MustKeep && Area.enabled;
    // 조립할 때 바라볼 곳. 옮기는 중이면 부품과 끼울 자리 사이를 본다
    internal Vector3 FocusPoint => part == null ? transform.position : Vector3.Lerp(part.Point, transform.position, 0.5f);
    // 지금 작업을 마치면 끄고 켤 모습
    internal GameObject Before => IsDone ? null : works[current].before;
    internal GameObject After => IsDone ? null : works[current].after;
    internal int FinishedWorks => current;
    // 지금 작업을 마쳤을 때의 쇠 온도
    internal float CoolTo => IsDone ? 1f : works[current].coolTo;
    internal bool MustKeep => keepReason.Length > 0;
    // 지금 작업할 수 없으면 그 이유, 할 수 있으면 빈 문자열
    internal string Blocked
    {
        get
        {
            if (MustKeep)
            {
                return keepReason;
            }
            if (Array.Exists(needs, _need => !_need.IsDone))
            {
                return needReason;
            }
            if (present != null && !present.activeInHierarchy)
            {
                return absentReason;
            }
            return "";
        }
    }
    internal bool IsDone => !MustKeep && current == works.Length;
    internal EPracticeWork NextWork => works[current].kind;
    internal bool IsSoaked => IsDone || Progress >= SoakedShare - 0.001f;
    internal float Progress => IsDone ? 1f : elapsed / works[current].seconds;
    // 단계 진행률에 더할 몫
    internal float Share => IsDone ? 1f : gradual ? Progress : 0f;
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
            return;
        }
        Warm(Progress);
        if (part != null)
        {
            part.Show(Progress);
        }
        if (gradual)
        {
            Changed?.Invoke();
        }
    }

    // 담가 두는 작업은 다 식어도 꺼내야 끝나므로 마치기 직전에서 멈춘다
    internal void Soak(float _delta)
    {
        elapsed = Mathf.Min(elapsed + _delta, works[current].seconds * SoakedShare);
    }

    // 풀무질은 한 만큼 쇠를 달군다. 손을 놓아도 식지 않는다
    private void Warm(float _share)
    {
        if (piece != null && NextWork == EPracticeWork.Heat)
        {
            piece.WarmTo(_share);
        }
    }

    // 낫은 휘두른 자리의 잔디를 함께 벤다
    internal void CompleteWork()
    {
        Work work = works[current];
        Warm(1f);
        if (work.before != null)
        {
            work.before.SetActive(false);
        }
        if (work.after != null)
        {
            work.after.SetActive(true);
        }
        if (piece != null)
        {
            piece.CoolTo(work.coolTo);
        }
        if (part != null)
        {
            part.Finish();
        }
        elapsed = 0f;
        current++;
        if (IsDone)
        {
            Area.enabled = false;
        }
        Changed?.Invoke();
    }

    // 순서가 있는 실습은 지금 단계의 대상만 조준할 수 있다
    internal void SetAvailable(bool _available)
    {
        bool shown = _available && !IsDone && (!appearWhenReady || Blocked.Length == 0);
        Area.enabled = shown;
        if (part != null)
        {
            part.ShowGhost(shown && Blocked.Length == 0);
        }
    }

    internal void Finish()
    {
        while (!IsDone)
        {
            CompleteWork();
        }
    }
}
