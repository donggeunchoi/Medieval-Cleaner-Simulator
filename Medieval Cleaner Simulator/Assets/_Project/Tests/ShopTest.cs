using UniRx;
using UnityEngine;
using UnityEngine.UI;

// Shop_Test 씬 전용. 새 게임은 0금화이므로 마구간 의뢰를 완료해 구매할 금화를 번다.
public sealed class ShopTest : MonoBehaviour
{
    [SerializeField] private ShopScreen shop;
    [SerializeField] private Button openButton;
    [SerializeField] private Button earnButton;

    private void Start()
    {
        openButton.OnClickAsObservable().Subscribe(_ => shop.Open()).AddTo(this);
        earnButton.OnClickAsObservable().Subscribe(_ => EconomyTest.Complete(StoreManager.Instance, UserManager.Instance, "ST-01")).AddTo(this);
    }
}
