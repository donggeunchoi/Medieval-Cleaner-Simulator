using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIManager : MonoBehaviour
{
    [SerializeField] private Text reputation;
    [SerializeField] private Text experience;

    private UserManager user;

    private void Start()
    {
        user = UserManager.Instance;
        BindReward(user, RefreshReward).AddTo(this);
    }

    internal static IDisposable BindReward(UserManager _user, Action _refresh)
    {
        _refresh();
        return _user.RewardCompleted
            .Where(_done => _done)
            .AsUnitObservable()
            .Merge(_user.GameReset)
            .ObserveOn(Scheduler.MainThread)
            .Subscribe(_ => _refresh());
    }

    internal static string RewardLabel(QuestLetter _letter)
    {
        return $"은화 {_letter.RewardSilver}닢 · {_letter.RewardXp} XP";
    }

    private void RefreshReward()
    {
        reputation.text = "평판  " + user.GetReputation();
        experience.text = "경험치  " + user.GetEXP();
    }
}
