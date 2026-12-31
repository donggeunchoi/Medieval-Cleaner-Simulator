using UnityEngine;

// 가위로 자르는 가지의 모습. 날이 닫힐 때 흔들리고, 다 자르면 바깥으로 밀려나 바닥에 떨어진다.
// 충돌체가 없어 떨어진 가지가 다른 대상의 조준을 막지 않는다. 실습을 마치면 배치와 함께 사라진다.
public sealed class CutBranch : MonoBehaviour
{
    [SerializeField] private Transform shape;
    [SerializeField, Min(0f)] private float shakeAngle = 7f;
    [SerializeField, Min(0.05f)] private float shakeSeconds = 0.25f;
    [SerializeField, Min(0f)] private float pushSpeed = 0.7f;
    [SerializeField, Min(0f)] private float liftSpeed = 0.8f;
    [SerializeField, Min(0f)] private float spinSpeed = 220f;
    // 바닥에 누웠을 때 가지 두께의 절반
    [SerializeField, Min(0f)] private float restHeight = 0.07f;

    private const float ShakeTurns = 3f;
    private Quaternion rest;
    private Vector3 velocity;
    private float ground;
    private float shaking;
    private bool falling;

    private void Awake()
    {
        rest = shape.localRotation;
        enabled = false;
    }

    internal void Shake()
    {
        if (falling)
        {
            return;
        }
        shaking = shakeSeconds;
        enabled = true;
    }

    internal void Fall()
    {
        falling = true;
        shape.gameObject.SetActive(true);
        // 가지의 +X가 나무 바깥쪽이다
        Vector3 away = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        velocity = away * pushSpeed + Vector3.up * liftSpeed;
        // 옆에 놓인 소품의 충돌체 위에 얹히지 않도록 나무가 선 바닥을 쓴다
        ground = transform.parent.position.y;
        enabled = true;
    }

    private void Update()
    {
        if (falling)
        {
            Drop(Time.deltaTime);
            return;
        }
        shaking -= Time.deltaTime;
        float left = Mathf.Clamp01(shaking / shakeSeconds);
        shape.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Sin(left * ShakeTurns * 2f * Mathf.PI) * shakeAngle * left);
        enabled = shaking > 0f;
    }

    private void Drop(float _delta)
    {
        velocity += Physics.gravity * _delta;
        Vector3 position = shape.position + velocity * _delta;
        shape.Rotate(transform.forward, -spinSpeed * _delta, Space.World);
        if (position.y > ground + restHeight)
        {
            shape.position = position;
            return;
        }
        position.y = ground + restHeight;
        // 가지가 바닥에 눕도록 기울기를 없앤다
        shape.SetPositionAndRotation(position, Quaternion.Euler(0f, shape.eulerAngles.y, 0f));
        enabled = false;
    }
}
