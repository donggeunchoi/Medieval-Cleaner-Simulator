using System.Linq;
using UnityEngine;

// 조경 의뢰에서 화분이나 모종을 들어 옮기는 동작. 맵에 놓인 것을 그대로 들고 다니다가 정해진 자리에 내려놓는다.
// 걷는 동안에도 들고 있어야 하므로 PracticeTools가 도구를 정한 뒤에 손에 붙인다.
[DefaultExecutionOrder(50)]
public sealed class PotMotions : PracticeMotions
{
    // 앞을 볼 수 있게 화면 아래쪽에 작게 든다
    private static readonly Vector3 CarryPoint = new Vector3(0f, -0.46f, 0.72f);
    private const float CarryWidth = 0.38f;
    private const float CarryHeight = 0.42f;
    private const float RaiseSeconds = 0.35f;
    private const float HandReach = 0.72f;
    // 두 손으로 받치는 높이와 가장 좁게 잡는 폭
    private const float HoldHeight = 0.08f;
    private const float NarrowHold = 0.1f;
    // 내려놓는 도중 손을 떼는 순간
    private const float LetGoAt = 0.7f;
    private const float WithdrawSeconds = 0.25f;

    private Transform carried;
    private Vector3 fullScale;
    private float shrink;
    private float spread = NarrowHold;
    private Vector3 raisedFrom;
    private float sizeFrom;
    private float raising;

    private bool Placing => phase == EPhase.Work && work == EPracticeWork.PlacePot;

    internal override bool Plays(EPracticeWork _work)
    {
        return _work == EPracticeWork.LiftPot || _work == EPracticeWork.PlacePot;
    }

    internal override string Refusal(EPracticeWork _work)
    {
        if (carried == null)
        {
            return _work == EPracticeWork.PlacePot ? "여기에 놓을 것을 먼저 들어 오세요" : "";
        }
        return _work == EPracticeWork.PlacePot ? "" : "들고 있는 것부터 제자리에 내려놓으세요";
    }

    internal override void Close()
    {
        if (carried != null)
        {
            hands.Arms.Release();
        }
        carried = null;
    }

    protected override Transform Model(EPracticeWork _work)
    {
        return null;
    }

    protected override float FollowSeconds(EPracticeWork _work)
    {
        return WithdrawSeconds;
    }

    // 내려놓다가 그만두면 그 자리에서 다시 들어 올린다
    protected override void Leave()
    {
        base.Leave();
        if (carried != null && Placing)
        {
            Raise();
        }
    }

    protected override void Perform(float _progress, float _delta)
    {
        if (work == EPracticeWork.LiftPot)
        {
            Vector3 pot = Clip(hands.transform.InverseTransformPoint(target.transform.position), HandReach);
            Hold(Vector3.Lerp(HandsAway, pot, Ease(_progress)));
            return;
        }
        float lowered = Ease(_progress);
        Transform eyes = hands.transform;
        carried.SetPositionAndRotation(Vector3.Lerp(eyes.TransformPoint(CarryPoint), target.transform.position, lowered), Quaternion.Slerp(Facing(eyes), target.transform.rotation, lowered));
        carried.localScale = fullScale * Mathf.Lerp(shrink, target.transform.localScale.x, lowered);
        Vector3 held = Clip(eyes.InverseTransformPoint(carried.position + Vector3.up * HoldHeight), HandReach);
        Hold(Vector3.Lerp(held, HandsAway, Ease((_progress - LetGoAt) / (1f - LetGoAt))));
    }

    protected override void Withdraw(float _delta)
    {
        if (carried == null)
        {
            Hold(Vector3.Lerp(fromCenter, HandsAway, Fade(_delta)));
        }
    }

    internal override void Complete(EPracticeWork _work, PracticeTarget _target, GameObject _before, GameObject _after)
    {
        if (_work == EPracticeWork.LiftPot)
        {
            // 작업을 마치면 앞 모습이 꺼지지만 들고 다녀야 하므로 다시 켠다
            _before.SetActive(true);
            Take(_before.transform);
        }
        else
        {
            carried.SetPositionAndRotation(_target.transform.position, _target.transform.rotation);
            carried.localScale = fullScale * _target.transform.localScale.x;
            Solidify(true);
            carried = null;
        }
        base.Complete(_work, _target, _before, _after);
    }

    private void Take(Transform _pot)
    {
        carried = _pot;
        fullScale = _pot.localScale;
        Renderer[] shapes = _pot.GetComponentsInChildren<Renderer>();
        Bounds size = shapes[0].bounds;
        foreach (Renderer shape in shapes.Skip(1))
        {
            size.Encapsulate(shape.bounds);
        }
        float width = Mathf.Max(size.size.x, size.size.z);
        shrink = Mathf.Min(1f, CarryWidth / width, CarryHeight / size.size.y);
        spread = Mathf.Max(NarrowHold, width * shrink * 0.5f);
        Solidify(false);
        Raise();
    }

    // 들고 다니는 동안에는 플레이어를 밀지 않게 한다
    private void Solidify(bool _solid)
    {
        foreach (Collider body in carried.GetComponentsInChildren<Collider>(true))
        {
            body.enabled = _solid;
        }
    }

    private void Raise()
    {
        raisedFrom = carried.position;
        sizeFrom = carried.localScale.x / fullScale.x;
        raising = 0f;
    }

    private void LateUpdate()
    {
        if (carried == null || Placing)
        {
            return;
        }
        raising = Mathf.Min(RaiseSeconds, raising + Time.deltaTime);
        float raised = Ease(raising / RaiseSeconds);
        Transform eyes = hands.transform;
        carried.SetPositionAndRotation(Vector3.Lerp(raisedFrom, eyes.TransformPoint(CarryPoint), raised), Facing(eyes));
        carried.localScale = fullScale * Mathf.Lerp(sizeFrom, shrink, raised);
        Hold(Clip(eyes.InverseTransformPoint(carried.position + Vector3.up * HoldHeight), HandReach));
    }

    // 고개를 숙여도 화분은 똑바로 선다
    private static Quaternion Facing(Transform _eyes)
    {
        return Quaternion.Euler(0f, _eyes.eulerAngles.y, 0f);
    }

    private void Hold(Vector3 _center)
    {
        center = _center;
        hands.Arms.Cup(center, spread);
    }
}
