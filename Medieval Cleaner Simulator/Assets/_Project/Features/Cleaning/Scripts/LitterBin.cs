using System;
using UnityEngine;

// 보자기에 담은 쓰레기를 넣는 지정 수거함. PlayerHands가 조준과 입력을 처리한다.
[RequireComponent(typeof(Collider))]
public sealed class LitterBin : MonoBehaviour
{
    internal int Count { get; private set; }
    internal event Action Received;

    internal void Receive(int _count)
    {
        Count += _count;
        Received?.Invoke();
    }
}
