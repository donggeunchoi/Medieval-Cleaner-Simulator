using UnityEngine;

// 찾은 귀중품을 오른손으로 집어 품에 넣는 동작. 손을 뻗고, 물건이 손에 잡히면 몸쪽으로 가져온다.
// 들고 있던 도구는 그동안 화면 아래로 내렸다가 다시 든다.
internal sealed class FindGrab
{
    private const float Duration = 0.7f;
    // 전체 동작에서 손이 다 뻗는 때, 물건이 손에 닿는 때, 품에 넣는 때
    private const float ReachEnd = 0.35f;
    private const float CatchEnd = 0.52f;
    private const float StowEnd = 0.82f;
    private const float ArmLength = 0.72f;
    private const float ToolDrop = 0.7f;
    // 손목이 아니라 손가락 끝에 물건이 오게 한다
    private static readonly Vector3 palm = new Vector3(0f, 0.02f, 0.13f);

    private Transform item;
    private Vector3 start;
    private Vector3 hold;
    private float elapsed;
    private bool playing;

    internal bool Busy => playing;

    internal void Begin(Transform _item, Transform _view)
    {
        item = _item;
        elapsed = 0f;
        playing = true;
        item.SetParent(_view, true);
        start = item.localPosition;
        hold = start.normalized * Mathf.Min(ArmLength, start.magnitude);
    }

    internal void Tick(BareArms _arms, Transform _tool)
    {
        if (!playing)
        {
            return;
        }
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / Duration);
        float reach = Mathf.SmoothStep(0f, 1f, t / ReachEnd);
        float stow = Mathf.SmoothStep(0f, 1f, (t - CatchEnd) / (StowEnd - CatchEnd));
        float rest = Mathf.SmoothStep(0f, 1f, (t - StowEnd) / (1f - StowEnd));
        Vector3 hand = _arms.Grab(hold - palm, reach, stow, rest, t >= CatchEnd && t < StowEnd);
        _tool.localPosition = Vector3.down * (ToolDrop * reach * (1f - rest));
        if (item != null)
        {
            item.localPosition = Vector3.Lerp(start, hand + palm, Mathf.SmoothStep(0f, 1f, (t - ReachEnd) / (CatchEnd - ReachEnd)));
        }
        if (t >= StowEnd)
        {
            Discard();
        }
        if (t >= 1f)
        {
            Finish(_arms, _tool);
        }
    }

    // 끝까지 움직였거나 화면이 바뀌어 동작을 끊을 때 부른다. 물건은 가방에 이미 들어가 있다
    internal void Finish(BareArms _arms, Transform _tool)
    {
        if (!playing)
        {
            return;
        }
        playing = false;
        Discard();
        _arms.Release();
        _tool.localPosition = Vector3.zero;
    }

    private void Discard()
    {
        if (item != null)
        {
            Object.Destroy(item.gameObject);
            item = null;
        }
    }
}
