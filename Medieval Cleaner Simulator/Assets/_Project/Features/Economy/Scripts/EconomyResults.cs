using System.Collections.Generic;

// StoreManager와 UserManager가 돌려주는 결과와 기록. 다른 기능은 읽기만 한다.

public sealed class ActionResult
{
    public bool Ok => Errors.Count == 0;
    public List<string> Errors { get; } = new List<string>();
    // 수락에 성공했을 때의 수락 번호
    public int RunId { get; internal set; }
}

public sealed class PurchaseResult
{
    public bool Ok => Reason == EPurchaseFailReason.None;
    public EPurchaseFailReason Reason { get; internal set; }
    public string Message { get; internal set; }
    public int Price { get; internal set; }
    public int SilverPrice { get; internal set; }
    public int Shortfall { get; internal set; }
}

public sealed class UnlockCondition
{
    public string Label { get; internal set; }
    public string Current { get; internal set; }
    public string Required { get; internal set; }
    public bool Met { get; internal set; }
}

public sealed class LedgerRow
{
    // 같은 거래에서 생긴 행은 Key가 같고 Seq로 순서를 구분한다
    public string Key { get; internal set; }
    public int Seq { get; internal set; }
    public int Day { get; internal set; }
    public string Item { get; internal set; }
    // Before, Delta, After의 단위
    public ECurrency Currency { get; internal set; }
    public int Before { get; internal set; }
    public int Delta { get; internal set; }
    public int After { get; internal set; }
    public int RepDelta { get; internal set; }
    public int Arrears { get; internal set; }
    public string Note { get; internal set; }
}

public sealed class ContractRun
{
    private readonly Dictionary<string, int> progress = new Dictionary<string, int>();

    public int RunId { get; }
    public ContractDef Contract { get; }
    public IReadOnlyList<string> Equipment { get; }
    public int CleanerTaken { get; }
    public int CleanerUsed { get; internal set; }

    internal ContractRun(int _runId, ContractDef _contract, IEnumerable<string> _equipment, int _cleaner)
    {
        RunId = _runId;
        Contract = _contract;
        Equipment = new List<string>(_equipment);
        CleanerTaken = _cleaner;
    }

    public int ProgressOf(string _targetId)
    {
        return progress.TryGetValue(_targetId, out int amount) ? amount : 0;
    }

    internal void SetProgress(string _targetId, int _amount)
    {
        progress[_targetId] = _amount;
    }
}

public sealed class SettleResult
{
    public int RunId { get; internal set; }
    public ContractDef Contract { get; internal set; }
    public int Day { get; internal set; }
    public int StartGold { get; internal set; }
    public int BonusGold { get; internal set; }
    public int Repaid { get; internal set; }
    // 부과가 없던 날은 TaxAssessed와 RentPaid가 0이다
    public int TaxAssessed { get; internal set; }
    public int TaxPaid { get; internal set; }
    public int RentPaid { get; internal set; }
    public int EndGold { get; internal set; }
    public int Arrears { get; internal set; }
    public int StartReputation { get; internal set; }
    public int EndReputation { get; internal set; }
    public IReadOnlyList<string> NewlyUnlocked { get; internal set; }
}

public sealed class UpcomingCosts
{
    public int NextTaxDay { get; internal set; }
    public int TaxAmount { get; internal set; }
    public int NextRentDay { get; internal set; }
    public int RentPercent { get; internal set; }
}
