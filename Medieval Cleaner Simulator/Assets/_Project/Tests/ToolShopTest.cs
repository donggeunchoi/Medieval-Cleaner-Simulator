using UnityEngine;

// ToolShopInterior_Test 씬 전용. 새 게임은 0은화이므로 의뢰 보상을 받은 상태로 시작해 바로 살 수 있게 한다.
public sealed class ToolShopTest : MonoBehaviour
{
    private const int Reward = 100;

    private void Start()
    {
        EconomyTest.GrantSilver(UserManager.Instance, Reward);
    }
}
