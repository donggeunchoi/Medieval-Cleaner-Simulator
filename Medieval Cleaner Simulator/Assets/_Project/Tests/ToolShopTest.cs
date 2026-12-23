using UnityEngine;

// ToolShopInterior_Test 씬 전용. 새 게임은 0금화이므로 마구간 의뢰를 완료한 상태로 시작해 바로 살 수 있게 한다.
public sealed class ToolShopTest : MonoBehaviour
{
    private void Start()
    {
        EconomyTest.Complete(StoreManager.Instance, UserManager.Instance, "ST-01");
    }
}
