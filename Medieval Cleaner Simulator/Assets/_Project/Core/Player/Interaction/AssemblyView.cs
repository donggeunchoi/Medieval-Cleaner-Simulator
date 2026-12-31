using UnityEngine;

// 조립하는 동안 시점을 부품 앞에 붙이고 다음 부품을 바라보게 한다. 몸은 제자리에 있어 끝나면 원래 시점으로 돌아간다.
internal sealed class AssemblyView
{
    private const float TransitionSeconds = 0.65f;
    // 마지막 부품이 자리 잡는 모습을 보여 준 뒤 돌아간다
    private const float LingerSeconds = 0.9f;
    private const float TurnSpeed = 4.5f;
    private const float ShowSpeed = 2.2f;
    private const float YawLimit = 80f;
    private const float PitchLimit = 75f;

    private readonly Transform view;
    private PracticeTarget shown;
    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 closePosition;
    private float closeYaw;
    private Quaternion look;
    private float blend;
    private float idle;
    private bool returning;
    private bool free;

    internal bool Active { get; private set; }
    // 부품 앞에 다 다가왔는지
    internal bool Arrived => Active && !returning && blend >= 1f;
    internal AssemblyBench Bench { get; private set; }
    // 단추를 누르고 있는 부품. 놓을 때까지 시점이 이 부품을 따라간다
    internal PracticeTarget Working { get; set; }
    // 조준하고 있어 단추를 누르면 작업할 부품
    internal PracticeTarget Aimed { get; set; }
    internal PracticeTarget Shown => Aimed != null && Aimed.IsReady ? Aimed : Next;
    internal PracticeTarget Next => Active && !returning && Bench != null ? Bench.Next : null;

    internal AssemblyView(Transform _view)
    {
        view = _view;
    }

    internal void Begin(AssemblyBench _bench)
    {
        if (!Active)
        {
            restPosition = view.localPosition;
            restRotation = view.localRotation;
            blend = 0f;
        }
        Bench = _bench;
        closeYaw = _bench.ViewPoint.eulerAngles.y;
        // 작업을 마치고 완성품을 비출 때는 보던 곳에서 이어서 물러난다
        if (!Active || !_bench.Shows)
        {
            closePosition = _bench.ViewPoint.position;
            look = _bench.ViewPoint.rotation;
        }
        shown = null;
        Working = null;
        idle = 0f;
        returning = false;
        free = false;
        Active = true;
    }

    internal void Tick(Vector2 _look, bool _cancel)
    {
        PracticeTarget next = Next;
        idle = next == null && Working == null ? idle + Time.deltaTime : 0f;
        if (_cancel || Bench == null || idle > (Bench.Shows ? Bench.ShowSeconds : LingerSeconds))
        {
            returning = true;
            Working = null;
        }
        blend = Mathf.MoveTowards(blend, returning ? 0f : 1f, Time.deltaTime / TransitionSeconds);
        if (returning && blend <= 0f)
        {
            Restore();
            return;
        }
        if (!returning)
        {
            Turn(next, _look);
        }
        Transform body = view.parent;
        float t = Mathf.SmoothStep(0f, 1f, blend);
        view.SetPositionAndRotation(Vector3.Lerp(body.TransformPoint(restPosition), closePosition, t), Quaternion.Slerp(body.rotation * restRotation, look, t));
    }

    // 둘러보다가도 다음 부품으로 넘어가면 다시 그쪽을 본다
    private void Turn(PracticeTarget _next, Vector2 _look)
    {
        if (Bench.Shows)
        {
            float step = 1f - Mathf.Exp(-ShowSpeed * Time.deltaTime);
            closePosition = Vector3.Lerp(closePosition, Bench.ViewPoint.position, step);
            look = Quaternion.Slerp(look, Bench.ViewPoint.rotation, step);
            return;
        }
        if (Bench.Still)
        {
            return;
        }
        PracticeTarget focus = Working != null ? Working : _next;
        if (focus != shown || Working != null)
        {
            shown = focus;
            free = false;
        }
        if (_look != Vector2.zero && Working == null)
        {
            free = true;
        }
        if (free)
        {
            Vector3 angles = look.eulerAngles;
            float yaw = Mathf.Clamp(Mathf.DeltaAngle(closeYaw, angles.y) + _look.x, -YawLimit, YawLimit);
            float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x) - _look.y, -PitchLimit, PitchLimit);
            look = Quaternion.Euler(pitch, closeYaw + yaw, 0f);
            return;
        }
        if (focus != null)
        {
            float share = 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime);
            closePosition = Vector3.Lerp(closePosition, Bench.ViewFrom(focus.FocusPoint), share);
            look = Quaternion.Slerp(look, Quaternion.LookRotation(focus.FocusPoint - closePosition), share);
        }
    }

    internal void Restore()
    {
        if (!Active)
        {
            return;
        }
        view.SetLocalPositionAndRotation(restPosition, restRotation);
        Active = false;
        Working = null;
        Aimed = null;
        Bench = null;
    }
}
