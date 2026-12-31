using System;
using UnityEngine;

// 가까이 붙어서 조립하는 자리. 부품 하나를 고르면 시점이 여기로 옮겨 오고, 할 일이 남지 않으면 돌아간다.
public sealed class AssemblyBench : MonoBehaviour
{
    [SerializeField] private Transform viewPoint;
    // 긴 부품을 작업할 때 시점이 좌우로 따라가는 거리
    [SerializeField, Min(0f)] private float slide;
    // 켜면 다가올 때 누른 단추로 바로 작업한다. 고를 부품이 하나뿐인 자리에 쓴다
    [SerializeField] private bool startsAtOnce;
    // 켜면 마우스로 둘러보지 않고 자리에 고정한 채 손에 든 도구를 움직인다
    [SerializeField] private bool still;
    // 0보다 크면 작업하는 자리가 아니라, 완성품을 이 시간만큼 비춰 주는 자리다
    [SerializeField, Min(0f)] private float showSeconds;
    // 조립하는 순서대로 둔다
    [SerializeField] private PracticeTarget[] parts = Array.Empty<PracticeTarget>();

    internal Transform ViewPoint => viewPoint;
    internal bool StartsAtOnce => startsAtOnce;
    internal bool Still => still;
    internal float ShowSeconds => showSeconds;
    internal bool Shows => showSeconds > 0f;
    // 지금 할 수 있는 첫 작업. 없으면 null
    internal PracticeTarget Next => Array.Find(parts, _part => _part.IsReady);

    private void Awake()
    {
        foreach (PracticeTarget part in parts)
        {
            part.Bench = this;
        }
    }

    internal Vector3 ViewFrom(Vector3 _focus)
    {
        float side = Vector3.Dot(_focus - viewPoint.position, viewPoint.right);
        return viewPoint.position + viewPoint.right * Mathf.Clamp(side, -slide, slide);
    }
}
