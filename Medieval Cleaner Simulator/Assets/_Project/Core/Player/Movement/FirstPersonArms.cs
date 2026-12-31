using System;
using UnityEngine;

// 그립마다 배치된 LeftHand/RightHand 위치 표식을 따라 1인칭 팔 모델을 뻗는다.
// 표식은 PlayerHands, BareArms, ToolWheel이 움직이므로 그 뒤에 실행한다.
[DefaultExecutionOrder(100)]
public sealed class FirstPersonArms : MonoBehaviour
{
    [Serializable]
    internal sealed class Arm
    {
        [SerializeField] private Transform upper;
        [SerializeField] private Transform fore;
        [SerializeField] private Transform hand;
        [SerializeField] private Vector3 gripCenter;
        [SerializeField] private Vector3 gripAxis;
        [SerializeField] private Vector3 pole;
        [SerializeField] private Transform[] targets;
        [SerializeField] private Transform openTarget;
        // 천을 눌러 닦을 때의 손바닥 자리. 표식의 앞쪽이 누르는 방향, 위쪽이 손끝 방향이다.
        [SerializeField] private Transform palmTarget;
        [SerializeField] private Vector3 palmAxis = Vector3.back;
        [SerializeField] private Vector3 fingerAxis = Vector3.up;
        [SerializeField] private Transform[] fingers;
        [SerializeField] private Quaternion[] openFingers;

        private Vector3 upperRestPosition;
        private Quaternion upperRest;
        private Quaternion foreRest;
        private Quaternion handRest;
        private float upperLength;
        private float foreLength;
        private Quaternion[] gripFingers;
        private Transform lastTarget;

        internal Transform Fore => fore;
        internal Transform Hand => hand;
        internal Transform[] Fingers => fingers;
        internal bool Visible { get; private set; }
        internal float Openness { get; private set; }

        internal void Initialize()
        {
            upperRestPosition = upper.localPosition;
            upperRest = upper.localRotation;
            foreRest = fore.localRotation;
            handRest = hand.localRotation;
            upperLength = Vector3.Distance(upper.position, fore.position);
            foreLength = Vector3.Distance(fore.position, hand.position);
            gripFingers = Array.ConvertAll(fingers, _finger => _finger.localRotation);
        }

        internal void Solve(Transform _view, float _reachRatio, float _twistShare, bool _gripping, bool _palm, float _press, float _size, bool _bare, Transform _floorGrip)
        {
            upper.localPosition = upperRestPosition;
            upper.localRotation = upperRest;
            fore.localRotation = foreRest;
            hand.localRotation = handRest;
            Transform target = _bare ? BareTarget() : ActiveTarget();
            Visible = target != null;
            upper.localScale = Vector3.one * (Visible ? _size : HiddenScale);
            float upperSpan = upperLength * _size;
            float foreSpan = foreLength * _size;
            if (!Visible)
            {
                lastTarget = null;
                return;
            }

            BendFingers(target, _gripping, _press);

            // 쥔 손의 막대 축을 표식의 위쪽에 맞추고, 아래팔은 어깨 쪽을 향하게 돌린다.
            Vector3 axis = hand.TransformDirection(gripAxis);
            Vector3 center = hand.TransformPoint(gripCenter);
            Vector3 toForearm = Vector3.ProjectOnPlane(fore.position - hand.position, axis);
            Vector3 toShoulder = Vector3.ProjectOnPlane(upper.position - target.position, target.up);
            Quaternion turn = Quaternion.LookRotation(target.up, toShoulder) * Quaternion.Inverse(Quaternion.LookRotation(axis, toForearm));
            Quaternion handGoal = turn * hand.rotation;
            Vector3 handPosition = target.position + turn * (hand.position - center);
            Transform flat = _palm ? target : palmTarget;
            float press = _palm ? 1f : _press;
            if (press > 0f)
            {
                Quaternion palm = Quaternion.LookRotation(flat.forward, flat.up) * Quaternion.Inverse(Quaternion.LookRotation(palmAxis, fingerAxis));
                Vector3 palmPosition = flat.position + palm * Quaternion.Inverse(hand.rotation) * (hand.position - center);
                handGoal = Quaternion.Slerp(handGoal, palm, press);
                handPosition = Vector3.Lerp(handPosition, palmPosition, press);
            }

            // 팔이 닿지 않으면 화면 밖의 어깨를 손 쪽으로 밀어 준다.
            float reach = (upperSpan + foreSpan) * _reachRatio;
            Vector3 offset = handPosition - upper.position;
            if (offset.magnitude > reach)
            {
                Vector3 directionToHand = offset.normalized;
                if (_floorGrip != null && target.parent == _floorGrip)
                {
                    // 팔뼈를 늘리지 않고 어깨를 화면 하단 쪽으로 내려 소매 끝을 숨긴다.
                    float blend = Mathf.InverseLerp(reach, reach * 2f, offset.magnitude);
                    Vector3 armDirection = _view.up + _view.forward * 0.65f - _view.right * (pole.x * 0.65f);
                    directionToHand = Vector3.Slerp(directionToHand, armDirection.normalized, blend).normalized;
                }
                upper.position = handPosition - directionToHand * reach;
            }

            Vector3 shoulder = upper.position;
            offset = handPosition - shoulder;
            float distance = Mathf.Clamp(offset.magnitude, 0.01f, upperSpan + foreSpan - 0.001f);
            Vector3 direction = offset.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(_view.TransformDirection(pole), direction).normalized;
            float cos = Mathf.Clamp((upperSpan * upperSpan + distance * distance - foreSpan * foreSpan) / (2f * upperSpan * distance), -1f, 1f);
            Vector3 elbow = shoulder + direction * (upperSpan * cos) + bend * (upperSpan * Mathf.Sqrt(1f - cos * cos));
            upper.rotation = Quaternion.FromToRotation(fore.position - shoulder, elbow - shoulder) * upper.rotation;
            fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, shoulder + direction * distance - fore.position) * fore.rotation;

            // 손목 비틀림 일부를 아래팔로 나눠 소매가 꼬이지 않게 한다.
            Vector3 foreAxis = (hand.position - fore.position).normalized;
            Quaternion delta = handGoal * Quaternion.Inverse(hand.rotation);
            Vector3 projected = Vector3.Project(new Vector3(delta.x, delta.y, delta.z), foreAxis);
            Vector4 twist = new Vector4(projected.x, projected.y, projected.z, delta.w);
            if (twist.sqrMagnitude > 1e-8f)
            {
                twist.Normalize();
                fore.rotation = Quaternion.Slerp(Quaternion.identity, new Quaternion(twist.x, twist.y, twist.z, twist.w), _twistShare) * fore.rotation;
            }

            hand.rotation = handGoal;
        }

        // 맨손일 때만 손가락을 편다. 도구로 바꿀 때는 자루가 손가락을 뚫지 않도록 바로 쥔다.
        private void BendFingers(Transform _target, bool _gripping, float _press)
        {
            float goal = _target == openTarget && !_gripping ? 1f : 0f;
            Openness = _target == lastTarget ? Mathf.MoveTowards(Openness, goal, Time.deltaTime * FingerSpeed) : goal;
            lastTarget = _target;
            for (int i = 0; i < fingers.Length; i++)
            {
                fingers[i].localRotation = Quaternion.Slerp(gripFingers[i], openFingers[i], Mathf.Max(Openness, _press));
            }
        }

        // 맨손을 숨기는 씬에서는 집는 오른손만 보인다
        private Transform BareTarget()
        {
            return openTarget.gameObject.activeInHierarchy ? openTarget : null;
        }

        private Transform ActiveTarget()
        {
            foreach (Transform t in targets)
            {
                if (t != null && t.gameObject.activeInHierarchy)
                {
                    return t;
                }
            }

            return null;
        }
    }

    private const float HiddenScale = 0.001f;
    private const float FingerSpeed = 8f;

    [SerializeField] private Transform view;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private WipingCloth cloth;
    [SerializeField, Range(0.5f, 1f)] private float reachRatio = 0.95f;
    [SerializeField, Range(0f, 1f)] private float twistShare = 0.6f;
    [SerializeField] private Arm left = new Arm();
    [SerializeField] private Arm right = new Arm();

    internal Arm Left => left;
    internal Arm Right => right;

    private void Awake()
    {
        left.Initialize();
        right.Initialize();
    }

    private void LateUpdate()
    {
        left.Solve(view, reachRatio, twistShare, hands.Arms.LeftGrips, hands.Arms.LeftPalm, 0f, hands.Arms.LeftSize, hands.IsGrabbing, hands.FloorGrip);
        right.Solve(view, reachRatio, twistShare, hands.Arms.RightGrips, hands.Arms.RightPalm, cloth.isActiveAndEnabled && !hands.IsGrabbing ? cloth.Pressure : 0f, hands.Arms.RightSize, hands.IsGrabbing, hands.FloorGrip);
    }
}
