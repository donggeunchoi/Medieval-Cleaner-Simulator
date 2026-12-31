using UnityEngine;

// 마차 정비 실습에서 닦고, 떼어 내고, 끼우고, 박는 동작. 도구 끝을 작업하는 부품에 대고 부품이 밀리는 순간에 맞춰 힘을 준다.
public sealed class WagonMotions : PracticeMotions
{
    [SerializeField] private Transform brush;
    [SerializeField] private Transform lever;
    [SerializeField] private Transform cloth;
    [SerializeField] private Transform grease;
    [SerializeField] private Transform mallet;
    [SerializeField] private ParticleSystem crumbs;
    // 도구 원점에서 작업하는 끝까지의 거리
    [SerializeField, Min(0f)] private float leverLength = 0.46f;
    [SerializeField, Min(0f)] private float greaseLength = 0.32f;
    [SerializeField, Min(0f)] private float brushHead = 0.12f;
    [SerializeField, Min(0f)] private float malletHead = 0.22f;
    // 망치머리 가운데에서 때리는 면까지
    [SerializeField, Min(0f)] private float malletFace = 0.085f;

    private const float HandReach = 0.74f;
    private const float FollowTime = 0.12f;
    private const float WipeTurns = 3f;
    // 천이 차축 끝을 덮도록 앞으로 띄우는 거리
    private const float ClothGap = 0.13f;

    private void Awake()
    {
        Remember(brush, lever, cloth, grease, mallet);
    }

    internal override bool Plays(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.Scrub:
            case EPracticeWork.Jack:
            case EPracticeWork.Remove:
            case EPracticeWork.Wipe:
            case EPracticeWork.Grease:
            case EPracticeWork.Take:
            case EPracticeWork.Mount:
            case EPracticeWork.Fasten:
            case EPracticeWork.Loosen:
            case EPracticeWork.Detach:
            case EPracticeWork.Turn:
            {
                return true;
            }
            default:
            {
                return false;
            }
        }
    }

    protected override Transform Model(EPracticeWork _work)
    {
        switch (_work)
        {
            case EPracticeWork.Scrub:
            {
                return brush;
            }
            case EPracticeWork.Remove:
            {
                return lever;
            }
            case EPracticeWork.Wipe:
            {
                return cloth;
            }
            case EPracticeWork.Grease:
            {
                return grease;
            }
            case EPracticeWork.Fasten:
            case EPracticeWork.Loosen:
            {
                return mallet;
            }
            default:
            {
                return null;
            }
        }
    }

    protected override float FollowSeconds(EPracticeWork _work)
    {
        return FollowTime;
    }

    protected override void Follow(float _amount, float _delta)
    {
        if (Model(work) == null)
        {
            Grab(HandsAway, _delta);
        }
    }

    protected override void Perform(float _progress, float _delta)
    {
        switch (work)
        {
            case EPracticeWork.Scrub:
            {
                Scrub(brush, brushHead, 0.05f, crumbs, _progress, _delta);
                break;
            }
            case EPracticeWork.Wipe:
            {
                Wipe(_progress, _delta);
                break;
            }
            case EPracticeWork.Grease:
            {
                Spread(_progress, _delta);
                break;
            }
            case EPracticeWork.Remove:
            {
                Pry(_progress, _delta);
                break;
            }
            case EPracticeWork.Fasten:
            case EPracticeWork.Loosen:
            {
                Hammer(mallet, malletHead, malletFace, crumbs, _progress, _delta);
                break;
            }
            case EPracticeWork.Turn:
            {
                // 바퀴 테를 잡고 돌린 뒤 손을 뗀다
                float turn = Mathf.Min(_progress * 2f, 1f) * Mathf.PI;
                Hold(target.transform.position, new Vector3(0.12f * Mathf.Cos(turn), 0.1f * Mathf.Sin(turn), 0f), 0.09f, _delta);
                break;
            }
            default:
            {
                Hold(target.Part != null ? target.Part.Point : target.transform.position, Vector3.zero, 0.12f, _delta);
                break;
            }
        }
    }

    private void Wipe(float _progress, float _delta)
    {
        float turn = _progress * WipeTurns * 2f * Mathf.PI;
        Vector3 point = Touch(target.transform.position, out Vector3 into);
        Vector3 along = Vector3.ProjectOnPlane(Vector3.up, into).normalized;
        Vector3 offset = new Vector3(0.05f * Mathf.Cos(turn), 0.05f * Mathf.Sin(turn), 0f);
        Quaternion twist = Quaternion.AngleAxis(12f * Mathf.Sin(turn), into);
        Place(cloth, new Pose(point + offset - into * ClothGap, twist * Quaternion.LookRotation(along, -into)), _delta);
        Shrink(target.Before, _progress);
    }

    private void Spread(float _progress, float _delta)
    {
        float turn = _progress * WipeTurns * 2f * Mathf.PI;
        Vector3 offset = new Vector3(0.06f * Mathf.Sin(turn), 0.03f * Mathf.Cos(turn), 0f);
        Place(grease, Reach(grease, target.transform.position, greaseLength, offset, new Vector3(0.05f * Mathf.Sin(turn), 0f, 0f)), _delta);
    }

    // 지렛대 끝을 걸고 자루를 옆으로 젖힌다. 젖힐 때마다 부품이 빠진다
    private void Pry(float _progress, float _delta)
    {
        float part = Beat(_progress);
        float force = part < RaiseShare ? -0.35f * Ease(part / RaiseShare) : Mathf.Lerp(-0.35f, 1f, Ease((part - RaiseShare) / (1f - RaiseShare)));
        Place(lever, Reach(lever, target.Part.Point, leverLength, Vector3.zero, new Vector3(0.15f * force, -0.05f * force, 0f)), _delta);
    }

    private void Hold(Vector3 _point, Vector3 _offset, float _spread, float _delta)
    {
        Vector3 point = Clip(hands.transform.InverseTransformPoint(_point), HandReach);
        Grab(point + _offset, _delta, _spread);
    }
}
