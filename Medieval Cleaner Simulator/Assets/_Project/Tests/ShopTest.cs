using UniRx;
using UnityEngine;
using UnityEngine.UI;

// Shop_Test 씬 전용. 새 게임은 0은화이므로 의뢰 보상으로 구매할 은화를 번다.
public sealed class ShopTest : MonoBehaviour
{
    private const int Reward = 100;
    [SerializeField] private ShopScreen shop;
    [SerializeField] private Button openButton;
    [SerializeField] private Button earnButton;

    private void Start()
    {
        openButton.OnClickAsObservable().Subscribe(_ => shop.Open()).AddTo(this);
        earnButton.OnClickAsObservable().Subscribe(_ => EconomyTest.GrantSilver(UserManager.Instance, Reward)).AddTo(this);
    }
}
