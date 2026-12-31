using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 발바닥에 낀 흙과 돌. 갈고리가 지나간 자리의 돌은 떨어지고, 바닥의 흙은 긁은 만큼 얇아진다.
public sealed class HoofDirt : MonoBehaviour
{
    [SerializeField] private Transform mud;
    [SerializeField] private Transform[] stones = Array.Empty<Transform>();

    // 갈고리가 이 거리 안을 지나면 돌에 닿는다
    private const float StoneReach = 0.02f;
    // 돌 하나를 빼고 흙을 다 긁어내는 데 필요한 거리
    private const float StoneWork = 0.03f;
    private const float MudWork = 0.35f;
    private const float ThinnestMud = 0.4f;
    private const float FallSeconds = 0.45f;
    private const float PopSpeed = 0.35f;
    private const float TumbleSpeed = 500f;

    private sealed class Falling
    {
        internal Transform stone;
        internal Vector3 position;
        internal Vector3 velocity;
        internal float time;
    }

    private readonly List<Falling> falling = new List<Falling>();
    private float[] worked;
    private float mudWorked;
    private Vector3 mudScale;

    // 말굽을 든 동안 발바닥이 바라보는 쪽
    internal Vector3 Normal => -transform.up;
    internal float Share => (worked.Sum(_work => Mathf.Clamp01(_work / StoneWork)) + Mathf.Clamp01(mudWorked / MudWork)) / (stones.Length + 1f);
    // 마지막 돌이 떨어지는 모습까지 보여 준다
    internal bool IsClean => falling.Count == 0 && mudWorked >= MudWork && worked.All(_work => _work >= StoneWork);

    private void Awake()
    {
        worked = new float[stones.Length];
        mudScale = mud.localScale;
    }

    // 갈고리 끝을 옮긴 만큼 긁는다. 떨어진 돌이 있으면 참
    internal bool Scrape(Vector3 _from, Vector3 _to)
    {
        float moved = Vector3.Distance(_from, _to);
        mudWorked = Mathf.Min(mudWorked + moved, MudWork);
        mud.localScale = mudScale * Mathf.Lerp(1f, ThinnestMud, mudWorked / MudWork);
        mud.gameObject.SetActive(mudWorked < MudWork);
        bool dropped = false;
        for (int i = 0; i < stones.Length; i++)
        {
            if (worked[i] >= StoneWork || Gap(stones[i].position, _from, _to) > StoneReach)
            {
                continue;
            }
            worked[i] += moved;
            if (worked[i] >= StoneWork)
            {
                Vector3 along = (_to - _from).normalized;
                falling.Add(new Falling { stone = stones[i], position = stones[i].position, velocity = (Normal + along) * PopSpeed });
                dropped = true;
            }
        }
        return dropped;
    }

    private float Gap(Vector3 _stone, Vector3 _from, Vector3 _to)
    {
        Vector3 way = _to - _from;
        float share = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(_stone - _from, way) / way.sqrMagnitude) : 0f;
        return Vector3.ProjectOnPlane(_stone - _from - way * share, Normal).magnitude;
    }

    // 뼈가 자세를 잡은 뒤에 옮겨야 떨어지는 돌이 발을 따라가지 않는다
    private void LateUpdate()
    {
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            Falling drop = falling[i];
            drop.time += Time.deltaTime;
            drop.velocity += Physics.gravity * Time.deltaTime;
            drop.position += drop.velocity * Time.deltaTime;
            drop.stone.position = drop.position;
            drop.stone.Rotate(Vector3.right, TumbleSpeed * Time.deltaTime);
            if (drop.time >= FallSeconds)
            {
                drop.stone.gameObject.SetActive(false);
                falling.RemoveAt(i);
            }
        }
    }
}
