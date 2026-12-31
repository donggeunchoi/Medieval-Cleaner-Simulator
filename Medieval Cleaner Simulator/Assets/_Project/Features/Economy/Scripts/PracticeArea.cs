using System;
using UnityEngine;

// 화로처럼 큰 설비의 조준 영역. 어디를 보아도 지금 차례인 작업을 고른 것으로 친다.
[RequireComponent(typeof(Collider))]
public sealed class PracticeArea : MonoBehaviour
{
    [SerializeField] private PracticeTarget[] targets = Array.Empty<PracticeTarget>();

    // 지금 할 작업이 없으면 null
    internal PracticeTarget Ready => Array.Find(targets, _target => _target.IsReady);
}
