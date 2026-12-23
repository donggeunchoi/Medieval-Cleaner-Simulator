using System;
using UnityEngine;

// 1인칭 화면에는 보이지 않고 그림자만 드리우는 전신을 플레이어 자세에 맞춘다.
// 화면의 팔과 그림자의 팔이 어긋나지 않도록 FirstPersonArms 뒤에 실행한다.
[DefaultExecutionOrder(110)]
public sealed class PlayerBodyShadow : MonoBehaviour
{
    [Serializable]
    private sealed class Leg
    {
        [SerializeField] private Transform upper;
        [SerializeField] private Transform lower;
        [SerializeField] private Transform foot;

        private Quaternion upperRest;
        private Quaternion lowerRest;
        private Quaternion footRest;
        private Vector3 footPosition;
        private Quaternion footRotation;
        private float upperLength;
        private float lowerLength;

        internal void Initialize(Transform _body)
        {
            upperRest = upper.localRotation;
            lowerRest = lower.localRotation;
            footRest = foot.localRotation;
            footPosition = _body.InverseTransformPoint(foot.position);
            footRotation = Quaternion.Inverse(_body.rotation) * foot.rotation;
            upperLength = Vector3.Distance(upper.position, lower.position);
            lowerLength = Vector3.Distance(lower.position, foot.position);
        }

        internal void Solve(Transform _body, Vector3 _step)
        {
            upper.localRotation = upperRest;
            lower.localRotation = lowerRest;
            foot.localRotation = footRest;

            Vector3 hip = upper.position;
            Vector3 offset = _body.TransformPoint(footPosition) + _step - hip;
            float distance = Mathf.Clamp(offset.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            Vector3 direction = offset.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(_body.forward, direction).normalized;
            float cos = Mathf.Clamp((upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance), -1f, 1f);
            Vector3 knee = hip + direction * (upperLength * cos) + bend * (upperLength * Mathf.Sqrt(1f - cos * cos));
            upper.rotation = Quaternion.FromToRotation(lower.position - hip, knee - hip) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, hip + direction * distance - lower.position) * lower.rotation;
            foot.rotation = _body.rotation * footRotation;
        }
    }

    [Serializable]
    private sealed class ShadowArm
    {
        [SerializeField] private Transform upper;
        [SerializeField] private Transform fore;
        [SerializeField] private Transform hand;
        [SerializeField] private Transform[] fingers;

        private Quaternion upperRest;
        private Quaternion foreRest;
        private Quaternion handRest;
        private Vector3 forePosition;
        private Vector3 handPosition;

        internal void Initialize()
        {
            upperRest = upper.localRotation;
            foreRest = fore.localRotation;
            handRest = hand.localRotation;
            forePosition = fore.localPosition;
            handPosition = hand.localPosition;
        }

        internal void Follow(FirstPersonArms.Arm _arm, Vector3 _side, float _swing)
        {
            upper.localRotation = upperRest;
            fore.localPosition = forePosition;
            fore.localRotation = foreRest;
            hand.localPosition = handPosition;
            hand.localRotation = handRest;
            if (!_arm.Visible)
            {
                upper.rotation = Quaternion.AngleAxis(_swing, _side) * upper.rotation;
                return;
            }

            // 어깨는 몸통에 두고 팔꿈치부터 손까지 화면의 팔과 겹친다.
            upper.rotation = Quaternion.FromToRotation(fore.position - upper.position, _arm.Fore.position - upper.position) * upper.rotation;
            fore.SetPositionAndRotation(_arm.Fore.position, _arm.Fore.rotation);
            hand.SetPositionAndRotation(_arm.Hand.position, _arm.Hand.rotation);
            for (int i = 0; i < fingers.Length; i++)
            {
                fingers[i].localRotation = _arm.Fingers[i].localRotation;
            }
        }
    }

    private const float StepRate = 10f;
    private const float StepLift = 0.12f;
    private const float ArmSwing = 25f;
    private const float SpeedSmoothing = 20f;
    private const float MaxSpeed = 10f;

    [SerializeField] private Transform view;
    [SerializeField] private FirstPersonArms arms;
    [SerializeField] private Transform hips;
    [SerializeField] private Transform head;
    [SerializeField, Min(0f)] private float maxHipDrop = 0.5f;
    [SerializeField, Min(0.01f)] private float maxStride = 0.4f;
    [SerializeField] private Leg leftLeg = new Leg();
    [SerializeField] private Leg rightLeg = new Leg();
    [SerializeField] private ShadowArm leftArm = new ShadowArm();
    [SerializeField] private ShadowArm rightArm = new ShadowArm();

    private Vector3 hipsPosition;
    private Quaternion hipsRotation;
    private float torsoLength;
    private float standingView;
    private Vector3 lastPosition;
    private Vector3 velocity;
    private float phase;

    private void Awake()
    {
        hipsPosition = transform.InverseTransformPoint(hips.position);
        hipsRotation = Quaternion.Inverse(transform.rotation) * hips.rotation;
        torsoLength = Vector3.Distance(hips.position, head.position);
        standingView = view.localPosition.y;
        leftLeg.Initialize(transform);
        rightLeg.Initialize(transform);
        leftArm.Initialize();
        rightArm.Initialize();
    }

    private void OnEnable()
    {
        lastPosition = transform.position;
        velocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        UpdateVelocity();
        float stride = Mathf.Min(velocity.magnitude / StepRate, maxStride);
        if (stride > 0f)
        {
            phase = Mathf.Repeat(phase + velocity.magnitude / stride * Time.deltaTime, Mathf.PI * 2f);
        }

        // 앉은 높이는 무릎을 굽혀 먼저 맞추고, 모자란 만큼 상체를 숙인다.
        float drop = Mathf.Max(0f, standingView - view.localPosition.y);
        float hipDrop = Mathf.Min(drop, maxHipDrop);
        float lean = Mathf.Acos(Mathf.Clamp(1f - (drop - hipDrop) / torsoLength, 0f, 1f));
        Vector3 offset = Vector3.down * hipDrop + Vector3.back * (torsoLength * Mathf.Sin(lean));
        hips.position = transform.TransformPoint(hipsPosition + offset);
        hips.rotation = transform.rotation * Quaternion.Euler(lean * Mathf.Rad2Deg, 0f, 0f) * hipsRotation;

        leftLeg.Solve(transform, Step(phase, stride));
        rightLeg.Solve(transform, Step(phase + Mathf.PI, stride));
        float swing = ArmSwing * Mathf.Sin(phase) * stride / maxStride;
        leftArm.Follow(arms.Left, transform.right, swing);
        rightArm.Follow(arms.Right, transform.right, -swing);
    }

    private void UpdateVelocity()
    {
        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            return;
        }

        Vector3 moved = Vector3.ProjectOnPlane(transform.position - lastPosition, Vector3.up) / deltaTime;
        lastPosition = transform.position;
        // 순간이동은 걸음으로 보지 않는다.
        if (moved.magnitude > MaxSpeed)
        {
            moved = Vector3.zero;
        }
        velocity = Vector3.MoveTowards(velocity, moved, SpeedSmoothing * deltaTime);
    }

    private Vector3 Step(float _phase, float _stride)
    {
        return velocity.normalized * (Mathf.Sin(_phase) * _stride) + Vector3.up * (Mathf.Max(0f, Mathf.Cos(_phase)) * StepLift * _stride / maxStride);
    }
}
