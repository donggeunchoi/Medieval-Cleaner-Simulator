using UnityEngine;

// 플레이어가 치워야 하는 것. 조준하면 빨간 테두리로 표시한다.
internal interface IMess
{
    bool NeedsCleaning { get; }
    // 모양을 메시가 아니라 텍스처의 투명도가 정하는지 여부
    bool IsPainted { get; }
    Renderer[] Parts { get; }
    // 안쪽으로 보고 선을 긋지 않을 빈틈의 폭(m)
    float Gap { get; }
}
