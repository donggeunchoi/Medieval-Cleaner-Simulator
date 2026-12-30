using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class EconomyLedgerView : MonoBehaviour
{
    [SerializeField] private StoreManager store;
    [SerializeField] private UserManager user;
    [SerializeField] private Text day;
    [SerializeField] private Text gold;
    [SerializeField] private Text reputation;
    [SerializeField] private Text silver;

    private void Start()
    {
        UIManager.BindReward(user, () => reputation.text = user.GetReputation().ToString()).AddTo(this);
        store.Changed.Subscribe(_ => Refresh()).AddTo(this);
        Refresh();
    }

    private void Refresh()
    {
        day.text = $"{store.Day}일";
        gold.text = $"{user.Gold:N0} 금화";
        silver.text = $"{user.Silver:N0} 은화";
    }
}
