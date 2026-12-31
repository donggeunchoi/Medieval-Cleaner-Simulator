using UnityEngine;

internal sealed class BareArms
{
    private readonly Transform left;
    private readonly Transform right;
    // 씬에 따라 맨손을 숨긴다. 도구를 놓으면 이 상태로 되돌린다
    private readonly bool leftShown;
    private readonly bool rightShown;
    private float phase;
    private float stride;
    private float crouch;
    private float lift;
    private float landing;
    private float fallSpeed;

    // 보자기나 물건을 잡는 동안에는 손가락을 펴지 않는다.
    internal bool LeftGrips { get; private set; }
    internal bool CarriesBag { get; private set; }
    internal bool RightGrips { get; private set; }
    // 막대를 쥐는 대신 손바닥을 댄다. 이때 표식의 앞쪽이 손바닥이 향하는 쪽, 위쪽이 손끝이다.
    internal bool LeftPalm { get; private set; }
    internal bool RightPalm { get; private set; }
    // 팔 모형의 배율. 멀리 있는 것을 쥘 때만 키운다
    internal float LeftSize { get; private set; } = 1f;
    internal float RightSize { get; private set; } = 1f;

    internal BareArms(Transform _left, Transform _right)
    {
        left = _left;
        right = _right;
        leftShown = _left.gameObject.activeSelf;
        rightShown = _right.gameObject.activeSelf;
        Pose(left, -1f);
        Pose(right, 1f);
    }

    internal void Move(Vector3 _velocity, bool _grounded, bool _crouching, float _runSpeed)
    {
        LeftGrips = false;
        RightGrips = false;
        LeftPalm = false;
        RightPalm = false;
        LeftSize = 1f;
        RightSize = 1f;
        float dt = Time.deltaTime;
        float blend = 1f - Mathf.Exp(-13f * dt);
        float speed = new Vector2(_velocity.x, _velocity.z).magnitude;
        float pace = Mathf.Clamp01(speed / Mathf.Max(_runSpeed, 0.1f));
        stride = Mathf.Lerp(stride, _grounded ? pace : 0f, blend);
        crouch = Mathf.Lerp(crouch, _crouching ? 1f : 0f, blend);
        if (_grounded)
        {
            phase = (phase + dt * (4f + 6.5f * pace)) % (Mathf.PI * 2f);
            landing = Mathf.Max(landing, Mathf.Clamp01(fallSpeed / 5f));
        }

        // 상승과 낙하를 이어 주고 착지 충격은 직전 낙하 속도에 맞춘다.
        fallSpeed = _grounded ? 0f : Mathf.Max(0f, -_velocity.y);
        float air = _grounded ? 0f : Mathf.Clamp(0.55f + _velocity.y * 0.1f, 0.15f, 1f);
        lift = Mathf.Lerp(lift, air - landing * 0.85f, blend);
        landing *= Mathf.Exp(-10f * dt);
        Pose(left, -1f);
        Pose(right, 1f);
    }

    internal void HoldBag(bool _tied, Vector3 _offset)
    {
        Vector3 grip = _tied ? new Vector3(-0.30f, -0.075f, 0.57f) : new Vector3(-0.39f, -0.125f, 0.55f);
        left.SetLocalPositionAndRotation(grip + _offset, Quaternion.Euler(-10f, 18f, -24f));
        LeftGrips = true;
    }

    // 맨손을 숨기는 씬에서도 보자기를 든 왼손은 보인다
    internal void CarryBag(bool _carries)
    {
        if (CarriesBag != _carries)
        {
            CarriesBag = _carries;
            left.gameObject.SetActive(leftShown || _carries);
        }
    }

    internal void Deposit(float _progress)
    {
        // 입구에서 쓰레기를 놓은 뒤 손을 먼저 거둔다.
        float reach = Mathf.SmoothStep(0f, 1f, _progress / 0.7f) * (1f - Mathf.SmoothStep(0f, 1f, (_progress - 0.7f) / 0.3f));
        Vector3 position = Vector3.Lerp(right.localPosition, new Vector3(-0.122f, -0.02f, 0.58f), reach);
        Quaternion rotation = Quaternion.Slerp(right.localRotation, Quaternion.Euler(-14f, -32f, -10f), reach);
        right.SetLocalPositionAndRotation(position, rotation);
        RightGrips = _progress < 0.7f;
    }

    // 오른손을 뻗어 물건을 집고 품으로 가져온 뒤 원래 자세로 돌아간다. 손의 위치를 돌려준다
    internal Vector3 Grab(Vector3 _target, float _reach, float _stow, float _rest, bool _grips)
    {
        right.gameObject.SetActive(true);
        Vector3 pose = right.localPosition;
        Vector3 chest = new Vector3(0.12f, -0.42f, 0.34f);
        Vector3 position = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(pose, _target, _reach), chest, _stow), pose, _rest);
        Quaternion rotation = Quaternion.Slerp(right.localRotation, Quaternion.Euler(8f, -24f, -10f), _reach * (1f - _rest));
        right.SetLocalPositionAndRotation(position, rotation);
        RightGrips = _grips;
        return position;
    }

    // 양손을 뻗어 붙잡고 번갈아 당긴다. 진행도가 늘 때만 손이 움직인다.
    internal void Pull(float _progress)
    {
        const float heaves = 3f;
        float heave = Mathf.Sin(_progress * heaves * 2f * Mathf.PI);
        left.SetLocalPositionAndRotation(new Vector3(-0.13f, -0.13f, 0.62f + 0.07f * heave), Quaternion.Euler(-14f, 28f, -16f));
        right.SetLocalPositionAndRotation(new Vector3(0.13f, -0.13f, 0.62f - 0.07f * heave), Quaternion.Euler(-14f, -28f, 16f));
        LeftGrips = true;
        RightGrips = true;
    }

    internal const float GrabSpread = 0.055f;

    // 두 손으로 화면 안의 한 곳을 모아 쥔다. 맨손을 숨기는 씬에서도 보이게 한다.
    internal void Grab(Vector3 _center, float _spread)
    {
        left.gameObject.SetActive(true);
        right.gameObject.SetActive(true);
        left.SetLocalPositionAndRotation(_center + new Vector3(-_spread, 0.02f, 0f), Quaternion.Euler(-14f, 28f, -16f));
        right.SetLocalPositionAndRotation(_center + new Vector3(_spread, -0.02f, 0f), Quaternion.Euler(-14f, -28f, 16f));
        LeftGrips = true;
        RightGrips = true;
        LeftPalm = false;
        RightPalm = false;
    }

    // 왼손에 보자기를 든 채 오른손만으로 쥔다
    internal void GrabRight(Vector3 _center)
    {
        right.gameObject.SetActive(true);
        right.SetLocalPositionAndRotation(_center, Quaternion.Euler(-14f, -28f, 16f));
        RightGrips = true;
        RightPalm = false;
    }

    // 오른손을 펴서 손바닥을 _into 쪽으로 향하게 댄다. _curled면 그대로 손가락만 오므린다
    internal void Touch(Vector3 _position, Vector3 _into, Vector3 _fingers, bool _curled)
    {
        right.gameObject.SetActive(true);
        right.SetLocalPositionAndRotation(_position, Quaternion.LookRotation(_into, _fingers));
        RightGrips = _curled;
        RightPalm = true;
    }

    // 두 손바닥을 마주 향하게 펴서 양옆을 받친다
    internal void Cup(Vector3 _center, float _spread)
    {
        left.gameObject.SetActive(true);
        right.gameObject.SetActive(true);
        Vector3 fingers = new Vector3(0f, -0.35f, 1f);
        left.SetLocalPositionAndRotation(_center + Vector3.left * _spread, Quaternion.LookRotation(new Vector3(1f, 0.45f, 0f), fingers));
        right.SetLocalPositionAndRotation(_center + Vector3.right * _spread, Quaternion.LookRotation(new Vector3(-1f, 0.45f, 0f), fingers));
        LeftGrips = false;
        RightGrips = false;
        LeftPalm = true;
        RightPalm = true;
    }

    // 오른손으로 가로 손잡이를 위에서 쥔다
    internal void Clench(Vector3 _position)
    {
        right.gameObject.SetActive(true);
        right.SetLocalPositionAndRotation(_position, Quaternion.LookRotation(Vector3.forward, Vector3.left));
        RightGrips = true;
        RightPalm = false;
    }

    // 오른손으로 도구의 손잡이를 쥔다. 왼손은 평소 자세를 유지한다.
    // 멀리 있는 것을 쥘 때는 _size로 팔을 키워 소매 끝이 화면에 들어오지 않게 한다.
    internal void Hold(Transform _grip, float _size = 1f)
    {
        RightSize = _size;
        right.gameObject.SetActive(true);
        right.SetPositionAndRotation(_grip.position, _grip.rotation);
        RightGrips = true;
        RightPalm = false;
    }

    // 가위처럼 두 손으로 쓰는 도구는 왼손도 손잡이를 쥔다.
    internal void HoldLeft(Transform _grip, float _size = 1f)
    {
        LeftSize = _size;
        left.gameObject.SetActive(true);
        left.SetPositionAndRotation(_grip.position, _grip.rotation);
        LeftGrips = true;
        LeftPalm = false;
    }

    internal void Release()
    {
        left.gameObject.SetActive(leftShown || CarriesBag);
        right.gameObject.SetActive(rightShown);
    }

    private void Pose(Transform _hand, float _side)
    {
        float swing = Mathf.Sin(phase) * stride * _side;
        float breath = Mathf.Sin(Time.time * 1.8f) * 0.004f * (1f - stride);
        // 걸을 때는 팔을 내려 앞으로 온 손만 화면에 올라오고 뒤로 간 손은 아래로 빠지게 한다.
        float walk = Mathf.Clamp01(stride * 2f);
        float x = 0.29f - walk * 0.015f - swing * 0.05f + lift * 0.028f;
        float y = -0.195f + breath - walk * 0.1f + swing * 0.17f + lift * 0.092f - crouch * 0.02f;
        float z = 0.54f - walk * 0.05f + swing * 0.17f - crouch * 0.03f;
        Vector3 position = new Vector3(x * _side, y, z);
        // 손을 세워 엄지가 위로, 손바닥이 안쪽으로 오게 한다. 손목은 팔뚝을 따라가도록 거의 꺾지 않는다.
        Quaternion rotation = Quaternion.Euler(-6f + walk * 6f + swing * 4f - lift * 14f, -_side * 12f, _side * (-31f + swing * 4f));
        _hand.SetLocalPositionAndRotation(position, rotation);
    }
}
