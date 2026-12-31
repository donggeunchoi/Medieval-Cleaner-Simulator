using System.Collections.Generic;
using UnityEngine;

// 실습 도구와 손의 자세를 작업 진행도에 맞춰 움직이는 공통 부분. 직업마다 이어받아 작업별 동작을 정한다.
// 자세가 바뀌는 순간에는 직전 자세에서 이어 가 튀지 않게 한다.
public abstract class PracticeMotions : MonoBehaviour
{
    protected enum EPhase
    {
        None,
        Idle,
        Work,
        Follow,
        Retreat
    }

    [SerializeField] protected PlayerHands hands;

    private const float DrawSeconds = 0.18f;
    private const float FadeSeconds = 0.12f;
    private const float RetreatSeconds = 0.16f;
    // 안아 들 건초의 절반 폭
    private const float CupSpread = 0.15f;
    protected static readonly Vector3 HandsAway = new Vector3(0f, -0.6f, 0.4f);
    // 이보다 멀면 팔이 닿지 않아 화면 안에서 앞쪽에 댄다
    protected const float ToolReach = 1.1f;
    // 자루가 짧은 솔과 천은 이보다 멀리 대면 소매 끝이 드러난다
    private const float TouchReach = 0.8f;
    private const float ScrubStrokes = 4f;
    private const float DropSeconds = 0.32f;
    private const float RaiseAngle = 62f;
    // 앞을 향해 칠 때는 망치머리가 시야를 가리지 않게 덜 젖힌다
    private const float ForwardRaiseAngle = 38f;
    protected const float RaiseShare = 0.62f;
    private static readonly Vector3 HandAnchor = new Vector3(0.24f, -0.26f, 0.34f);

    protected readonly Dictionary<Transform, Pose> rests = new Dictionary<Transform, Pose>();
    protected EPhase phase;
    protected EPracticeWork work;
    protected PracticeTarget target;
    protected Vector3 fromCenter;
    protected Vector3 center = HandsAway;
    protected float time;
    private Pose from;
    private float fade;
    private float fadeSeconds;
    private float lastProgress;
    private float drops;
    private float lastBeats;
    // 닦는 동안 줄어드는 진흙. 손을 놓으면 원래 크기로 되돌린다
    private Transform stain;
    private Vector3 stainScale;

    internal abstract bool Plays(EPracticeWork _work);
    // 작업에 쓰는 도구 모형. 맨손이면 null
    protected abstract Transform Model(EPracticeWork _work);
    protected abstract void Perform(float _progress, float _delta);
    protected abstract float FollowSeconds(EPracticeWork _work);

    protected virtual void Follow(float _amount, float _delta)
    {
    }

    // 작업 대상을 바꾸거나 손을 놓기 직전
    protected virtual void Leave()
    {
        if (stain != null)
        {
            stain.localScale = stainScale;
        }
        stain = null;
    }

    // 실습을 시작하고 끝낼 때
    internal virtual void Open(IReadOnlyList<PracticeTarget> _targets)
    {
    }

    internal virtual void Close()
    {
    }

    // 마무리 동작을 앉아서 하는지
    internal virtual bool StaysLow => false;
    // 도구를 내려놓고 손으로 마무리하는 중인지
    internal virtual bool HandsFree => false;

    // 들고 있는 것 때문에 지금 할 수 없는 작업이면 그 이유, 할 수 있으면 빈 문자열
    internal virtual string Refusal(EPracticeWork _work)
    {
        return "";
    }

    protected virtual void Begin(EPhase _previous, EPracticeWork _previousWork)
    {
    }

    protected virtual void Finished()
    {
    }

    // 작업 도중 단추를 놓은 순간
    protected virtual void Pause()
    {
    }

    protected void Remember(params Transform[] _tools)
    {
        foreach (Transform tool in _tools)
        {
            rests[tool] = new Pose(tool.localPosition, tool.localRotation);
        }
    }

    // 도구를 아래에서 들어 올린다
    internal virtual void Draw(EPracticeWork _work)
    {
        phase = EPhase.None;
        work = _work;
        Transform model = Model(_work);
        if (model != null)
        {
            Pose rest = rests[model];
            model.SetLocalPositionAndRotation(rest.position + Vector3.down * 0.35f, rest.rotation);
        }
    }

    internal virtual void Stow()
    {
        Leave();
        Transform model = Model(work);
        if (model != null)
        {
            model.SetLocalPositionAndRotation(rests[model].position, rests[model].rotation);
        }
        center = HandsAway;
        phase = EPhase.None;
        target = null;
    }

    // 단추를 누르지 않고 조준만 할 때는 도구를 든 자세로 돌아간다
    internal void Idle(EPracticeWork _work, float _delta)
    {
        if (phase == EPhase.Work)
        {
            Pause();
        }
        Enter(EPhase.Idle, _work, null, phase == EPhase.None ? DrawSeconds : RetreatSeconds);
        Transform model = Model(_work);
        if (model != null)
        {
            Place(model, rests[model], _delta);
        }
    }

    internal void Work(EPracticeWork _work, PracticeTarget _target, float _delta)
    {
        if (Join(_work, _target))
        {
            lastBeats = 0f;
            lastProgress = _target.Progress;
        }
        float progress = _target.Progress;
        Perform(progress, _delta);
        lastProgress = progress;
    }

    // 새 작업을 시작하면 참. 직전 자세에서 이어 간다
    protected bool Join(EPracticeWork _work, PracticeTarget _target)
    {
        if (phase == EPhase.Work && target == _target && work == _work)
        {
            return false;
        }
        Begin(phase, work);
        Leave();
        Enter(EPhase.Work, _work, _target, FadeSeconds);
        return true;
    }

    // 마우스로 문지르는 작업. _stroke는 이번 프레임에 움직인 각도다
    internal virtual void Rub(EPracticeWork _work, Vector3 _point, float _stroke, float _delta)
    {
    }

    // 가까이 붙어서 긁어내는 작업. _hand는 마우스를 움직인 각도, 돌려주는 값은 긁어낸 정도다
    internal virtual float Scrape(EPracticeWork _work, PracticeTarget _target, Vector2 _hand, bool _pressed, float _delta)
    {
        return 1f;
    }

    // 문질러서 대상 하나를 마친 순간
    internal virtual void Rubbed(PracticeTarget _target)
    {
    }

    // 박자에 맞춰 내리치는 작업. _raise가 1이면 다 들어 올린 자세다
    internal virtual void Swing(EPracticeWork _work, PracticeTarget _target, float _raise, float _delta)
    {
    }

    // 박자가 어긋난 순간
    internal virtual void Miss(EPracticeWork _work, PracticeTarget _target)
    {
        Leave();
        Enter(EPhase.Follow, _work, _target, 0f);
    }

    // 마우스로 담그는 작업. _depth가 1이면 다 잠긴 자세다
    // 지금 선 자리에서 담글 수 있는지
    internal virtual bool Reaches(PracticeTarget _target)
    {
        return true;
    }

    internal virtual void Dip(EPracticeWork _work, PracticeTarget _target, float _depth, float _delta)
    {
    }

    // 작업을 마친 순간
    internal virtual void Complete(EPracticeWork _work, PracticeTarget _target, GameObject _before, GameObject _after)
    {
        Leave();
        Enter(EPhase.Follow, _work, _target, 0f);
    }

    // 마무리 동작이 남아 있으면 참을 돌려준다
    internal bool Settle(bool _working, float _delta)
    {
        if (phase == EPhase.Work && Model(work) == null && !_working)
        {
            Leave();
            Enter(EPhase.Retreat, work, target, RetreatSeconds);
        }
        if (phase != EPhase.Follow && phase != EPhase.Retreat)
        {
            return false;
        }
        time += _delta;
        float length = phase == EPhase.Retreat ? RetreatSeconds : FollowSeconds(work);
        if (time >= length)
        {
            // 다음 자세는 마지막 자세에서 이어 간다
            phase = EPhase.Idle;
            target = null;
            center = HandsAway;
            Finished();
            if (Model(work) == null)
            {
                hands.Arms.Release();
            }
            return false;
        }
        if (phase == EPhase.Retreat)
        {
            Withdraw(_delta);
            return true;
        }
        Follow(time / length, _delta);
        return true;
    }

    // 빈손을 화면 아래로 거둔다
    protected virtual void Withdraw(float _delta)
    {
        Grab(HandsAway, _delta);
    }

    protected void Grab(Vector3 _center, float _delta, float _spread = BareArms.GrabSpread)
    {
        center = Vector3.Lerp(fromCenter, _center, Fade(_delta));
        hands.Arms.Grab(center, _spread);
    }

    // 놓을 때도 같은 자세로 손을 거둔다
    protected void Palm(Vector3 _center, Vector3 _into, Vector3 _fingers, bool _curled, float _delta)
    {
        center = Vector3.Lerp(fromCenter, _center, Fade(_delta));
        hands.Arms.Touch(center, _into, _fingers, _curled);
    }

    protected void Cup(Vector3 _center, float _delta)
    {
        center = Vector3.Lerp(fromCenter, _center, Fade(_delta));
        hands.Arms.Cup(center, CupSpread);
    }

    protected void Clench(Vector3 _center, float _delta)
    {
        center = Vector3.Lerp(fromCenter, _center, Fade(_delta));
        hands.Arms.Clench(center);
    }

    protected void Place(Transform _model, Pose _pose, float _delta)
    {
        Pose shown = Blend(from, _pose, Fade(_delta));
        _model.SetLocalPositionAndRotation(shown.position, shown.rotation);
    }

    // 솔을 눕혀 솔 면을 판자에 대고 위아래로 문지른다
    protected void Scrub(Transform _brush, float _head, float _gap, ParticleSystem _crumbs, float _progress, float _delta)
    {
        float stroke = Mathf.Sin(_progress * ScrubStrokes * 2f * Mathf.PI);
        Vector3 point = Touch(target.transform.position, out Vector3 into);
        Vector3 along = Vector3.ProjectOnPlane(new Vector3(-0.55f, 0.8f, 0f), into).normalized;
        Vector3 head = point + along * (0.06f * stroke) + Vector3.right * (0.05f * (_progress - 0.5f));
        Place(_brush, new Pose(head - into * _gap - along * _head, Quaternion.LookRotation(along, -into)), _delta);
        Shrink(target.Before, _progress);
        for (int i = 1; i <= ScrubStrokes; i++)
        {
            if (Reached((i - 0.75f) / ScrubStrokes, _progress))
            {
                Burst(_crumbs, target.transform.position, 5);
            }
        }
    }

    // 망치를 뒤로 젖혔다가 부품이 들어갈 방향으로 내리친다
    protected void Hammer(Transform _hammer, float _head, float _face, ParticleSystem _crumbs, float _progress, float _delta)
    {
        AssemblyPart piece = target.Part;
        if (_progress < piece.Carry)
        {
            // 부품을 맞추는 동안에는 망치를 옆에 들고 기다린다
            Place(_hammer, rests[_hammer], _delta);
            return;
        }
        float part = Beat(_progress);
        float raise = part < RaiseShare ? Ease(part / RaiseShare) : 1f - Square((part - RaiseShare) / (1f - RaiseShare));
        Pound(_hammer, piece.Point, piece.Direction, _head, _face, raise, _delta);
        if (Mathf.FloorToInt(Beats(_progress)) > Mathf.FloorToInt(lastBeats))
        {
            Burst(_crumbs, piece.Point, 3);
        }
        lastBeats = Beats(_progress);
    }

    // 망치 면을 _point에 _direction으로 댄다. _raise가 1이면 다 젖힌 자세다
    protected void Pound(Transform _hammer, Vector3 _point, Vector3 _direction, float _head, float _face, float _raise, float _delta)
    {
        Transform view = hands.transform;
        Vector3 strike = view.InverseTransformDirection(_direction);
        bool forward = strike.z > 0.6f;
        Vector3 along = forward ? new Vector3(-0.85f, 0.5f, 0f) : new Vector3(-0.35f, 0f, 1f);
        along = Vector3.ProjectOnPlane(along, strike).normalized;
        Vector3 up = Vector3.Cross(along, strike);
        Vector3 head = Clip(view.InverseTransformPoint(_point), ToolReach) - strike * (_face + 0.03f);
        Vector3 grip = head - along * (_head + 0.09f);
        // 손을 축으로 망치머리만 크게 움직인다
        Quaternion swing = Quaternion.AngleAxis(-(forward ? ForwardRaiseAngle : RaiseAngle) * _raise, up);
        Vector3 origin = grip + swing * (along * 0.09f);
        Place(_hammer, new Pose(origin, swing * Quaternion.LookRotation(along, up)), _delta);
    }

    private float Beats(float _progress)
    {
        AssemblyPart piece = target.Part;
        return Mathf.Max(0f, (_progress - piece.Carry) / (1f - piece.Carry)) * piece.Beats;
    }

    protected float Beat(float _progress)
    {
        return Mathf.Repeat(Beats(_progress), 1f);
    }

    protected static float Square(float _amount)
    {
        return _amount * _amount;
    }

    // 도구 끝을 부품에 맞추고 자루는 오른손 쪽으로 눕힌다
    protected Pose Reach(Transform _tool, Vector3 _point, float _length, Vector3 _offset, Vector3 _hand, float _reach = ToolReach)
    {
        Vector3 tip = Clip(hands.transform.InverseTransformPoint(_point), _reach) + _offset;
        Vector3 along = (tip - HandAnchor - _hand).normalized;
        Quaternion rest = rests[_tool].rotation;
        return new Pose(tip - along * _length, Quaternion.FromToRotation(rest * Vector3.forward, along) * rest);
    }

    protected Vector3 Touch(Vector3 _point, out Vector3 _into)
    {
        Vector3 point = Clip(hands.transform.InverseTransformPoint(_point), TouchReach);
        _into = point.normalized;
        return point;
    }

    protected static Vector3 Clip(Vector3 _point, float _reach)
    {
        return Vector3.ClampMagnitude(_point, _reach);
    }

    protected void Shrink(GameObject _stain, float _progress)
    {
        if (_stain == null)
        {
            return;
        }
        if (stain == null)
        {
            stain = _stain.transform;
            stainScale = stain.localScale;
        }
        stain.localScale = stainScale * (1f - 0.55f * _progress);
    }

    protected float Fade(float _delta)
    {
        fade = Mathf.Max(0f, fade - _delta);
        return fadeSeconds <= 0f ? 1f : Ease(1f - fade / fadeSeconds);
    }

    private void Enter(EPhase _phase, EPracticeWork _work, PracticeTarget _target, float _fade)
    {
        if (phase == _phase && work == _work && target == _target)
        {
            return;
        }
        phase = _phase;
        work = _work;
        target = _target;
        time = 0f;
        fade = _fade;
        fadeSeconds = _fade;
        fromCenter = center;
        Transform model = Model(_work);
        if (model != null)
        {
            from = new Pose(model.localPosition, model.localRotation);
        }
    }

    protected bool Reached(float _mark, float _progress)
    {
        return lastProgress < _mark && _progress >= _mark;
    }

    protected static void Burst(ParticleSystem _particles, Vector3 _position, int _count)
    {
        _particles.transform.position = _position;
        _particles.Emit(_count);
    }

    // 정해진 시간에 _goal에 떨어지는 포물선으로 물방울을 흘린다
    protected void Drip(ParticleSystem _water, Vector3 _spout, float _width, Vector3 _goal, float _perSecond, float _delta, float _size = 0f)
    {
        drops += _perSecond * _delta;
        int count = Mathf.Min((int)drops, 12);
        drops -= (int)drops;
        for (int i = 0; i < count; i++)
        {
            Vector3 start = _spout + Random.insideUnitSphere * _width;
            Vector3 goal = _goal + Random.insideUnitSphere * _width;
            Vector3 velocity = (goal - start) / DropSeconds - 0.5f * DropSeconds * Physics.gravity;
            var drop = new ParticleSystem.EmitParams { position = start, velocity = velocity, startLifetime = DropSeconds };
            if (_size > 0f)
            {
                drop.startSize = _size;
            }
            _water.Emit(drop, 1);
        }
    }

    protected static Pose Blend(Pose _from, Pose _to, float _amount)
    {
        return new Pose(Vector3.Lerp(_from.position, _to.position, _amount), Quaternion.Slerp(_from.rotation, _to.rotation, _amount));
    }

    protected static float Ease(float _amount)
    {
        return Mathf.SmoothStep(0f, 1f, _amount);
    }

    protected static float EaseOut(float _amount)
    {
        float left = 1f - Mathf.Clamp01(_amount);
        return 1f - left * left;
    }
}
