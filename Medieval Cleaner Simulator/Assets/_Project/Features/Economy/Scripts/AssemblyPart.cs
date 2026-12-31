using UnityEngine;

// 조립하거나 떼어 낼 부품 하나의 움직임. 작업 진행도만큼 놓인 자리에서 끼울 자리로 옮긴다.
// 위치는 배치 프리팹에 둔 표시들로 정한다. 떼어 낼 때는 놓인 자리와 맞춘 자리가 같다.
public sealed class AssemblyPart : MonoBehaviour
{
    private enum EPath
    {
        // 밀어 넣거나 빼낸다
        Slide,
        // 망치질이나 지렛대질에 맞춰 조금씩 움직인다
        Beats,
        // 제자리에서 돈다
        Turn
    }

    [SerializeField] private Transform piece;
    // 도구나 손을 대는 자리. 없으면 부품 가운데
    [SerializeField] private Transform touch;
    [SerializeField] private Transform from;
    [SerializeField] private Transform align;
    [SerializeField] private Transform to;
    // 떼어 낸 부품을 내려놓을 자리. 없으면 끼운 자리에 남는다
    [SerializeField] private Transform rest;
    [SerializeField] private EPath path;
    [SerializeField, Min(1)] private int beats = 3;
    // 끼울 자리를 보여 주는 반투명한 모습
    [SerializeField] private GameObject ghost;

    private const float CarryShare = 0.55f;
    private const float BeatCarryShare = 0.35f;
    private const float CarryLift = 0.12f;
    // 한 번 칠 때 부품이 밀리는 시간의 몫
    private const float KickShare = 0.18f;
    private const float GhostUntil = 0.8f;
    private const float SnapSeconds = 0.08f;
    private const float RestSeconds = 0.7f;
    private const float Spins = 2f;

    private Pose settleFrom;
    private float settling;

    internal Vector3 Point => touch == null ? piece.position : touch.position;
    // 끼우거나 빼는 방향
    internal Vector3 Direction => path == EPath.Turn ? to.forward : (to.position - align.position).normalized;
    internal int Beats => beats;
    internal float Carry => from == align ? 0f : path == EPath.Beats ? BeatCarryShare : CarryShare;

    private void Awake()
    {
        enabled = false;
    }

    internal void Show(float _progress)
    {
        enabled = false;
        if (ghost != null && _progress > GhostUntil)
        {
            ghost.SetActive(false);
        }
        if (path == EPath.Turn)
        {
            // 처음에 힘껏 돌리고 천천히 멈춘다
            float left = 1f - _progress;
            piece.SetPositionAndRotation(to.position, to.rotation * Quaternion.Euler(0f, 0f, -360f * Spins * (1f - left * left)));
            return;
        }
        float carry = Carry;
        if (_progress < carry)
        {
            float share = Mathf.SmoothStep(0f, 1f, _progress / carry);
            Vector3 lift = Vector3.up * (CarryLift * Mathf.Sin(share * Mathf.PI));
            piece.SetPositionAndRotation(Vector3.Lerp(from.position, align.position, share) + lift, Quaternion.Slerp(from.rotation, align.rotation, share));
            return;
        }
        float push = (_progress - carry) / (1f - carry);
        push = path == EPath.Beats ? Beat(push) : Mathf.SmoothStep(0f, 1f, push);
        piece.SetPositionAndRotation(Vector3.Lerp(align.position, to.position, push), Quaternion.Slerp(align.rotation, to.rotation, push));
    }

    // 칠 때마다 한 칸씩 밀린다. 마지막 한 칸은 작업을 마친 순간에 들어간다
    private float Beat(float _amount)
    {
        float hits = _amount * beats;
        int done = Mathf.FloorToInt(hits);
        return done == 0 ? 0f : (done - 1 + Mathf.SmoothStep(0f, 1f, (hits - done) / KickShare)) / beats;
    }

    // 끝까지 마쳤다. 화면에 있으면 마지막 움직임을 이어 보여 준다
    internal void Finish()
    {
        if (ghost != null)
        {
            ghost.SetActive(false);
        }
        settleFrom = new Pose(piece.position, piece.rotation);
        settling = 0f;
        enabled = true;
        if (!isActiveAndEnabled)
        {
            Settle(1f);
        }
    }

    internal void ShowGhost(bool _shown)
    {
        if (ghost != null)
        {
            ghost.SetActive(_shown);
        }
    }

    private void Update()
    {
        settling += Time.deltaTime / (rest == null ? SnapSeconds : RestSeconds);
        Settle(Mathf.Clamp01(settling));
    }

    private void Settle(float _amount)
    {
        Transform goal = rest == null ? to : rest;
        float share = Mathf.SmoothStep(0f, 1f, _amount);
        Vector3 lift = rest == null ? Vector3.zero : Vector3.up * (CarryLift * Mathf.Sin(share * Mathf.PI));
        Quaternion turn = path == EPath.Turn ? to.rotation : Quaternion.Slerp(settleFrom.rotation, goal.rotation, share);
        piece.SetPositionAndRotation(Vector3.Lerp(settleFrom.position, goal.position, share) + lift, turn);
        if (_amount >= 1f)
        {
            enabled = false;
        }
    }
}
