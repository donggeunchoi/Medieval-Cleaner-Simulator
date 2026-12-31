using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// 한 의뢰에 숨은 귀중품과 그 상태. 현장에 처음부터 놓여 있고 주우면 가방으로 간다.
// 몇 개가 숨어 있는지는 플레이어에게 알려 주지 않는다.
// 같은 의뢰의 정산 횟수가 늘어야 다음 추첨이 열린다.
internal sealed class QuestValuables
{
    // 이름과 판매가는 가방에서도 쓰므로 ValuableData.csv에서 읽는다. 난이도 순서다.
    private static readonly (string id, int reputation)[] items =
    {
        ("VA-01", 1),
        ("VA-02", 2),
        ("VA-03", 4),
        ("VA-04", 7),
        ("VA-05", 10)
    };

    // 난이도별로 각 등급이 뽑히는 백분율. 어려운 맵일수록 값진 것이 자주 나온다.
    private static readonly int[][] grades =
    {
        new[] { 100 },
        new[] { 60, 40 },
        new[] { 45, 35, 20 },
        new[] { 38, 30, 21, 11 },
        new[] { 30, 28, 22, 13, 7 }
    };

    // 0개, 1개까지의 누적 백분율. 나머지는 2개이며 한 맵에 그보다 많이 숨기지 않는다.
    private static readonly (int none, int one)[] limits =
    {
        (90, 100), (80, 100), (70, 95), (60, 90), (50, 85)
    };

    private readonly int[] tiers;
    private readonly int[] slots;
    private readonly EState[] states;
    private readonly int positionSeed;

    private enum EState
    {
        Waiting,
        Picked,
        // 이전에 같은 의뢰를 포기하거나 게임을 끄기 전에 주워 간 것
        Gone,
    }

    internal int Count => tiers.Length;
    internal int Waiting => states.Count(_state => _state == EState.Waiting);
    internal int Picked => PickedIds.Count();
    internal IEnumerable<string> PickedIds => Enumerable.Range(0, Count).Where(_index => states[_index] == EState.Picked).Select(IdOf);
    internal int Reputation => Enumerable.Range(0, Count).Where(_index => states[_index] == EState.Picked).Sum(_index => items[tiers[_index]].reputation);
    internal EFindSettlement Settlement { get; set; }
    internal string Choice => $"[{GameControls.Label(GameAction.Interact)}] 의뢰 완료\n[{GameControls.Label(GameAction.ReturnGoods)}] 주운 귀중품 반환 평판 +{Reputation}";
    internal string Receipt => string.Join(", ", PickedIds.Select(_id => EconomyCatalog.Items[_id].Name)) + (Settlement == EFindSettlement.Return ? $" · 반환 · 평판 +{Reputation}" : " · 가방에 보관");

    internal static QuestValuables ForLetter(QuestLetter _letter, IEnumerable<LedgerRow> _ledger, string _profile)
    {
        int runs = _ledger.Count(_row => _row.Item == _letter.Id && _row.Seq == 1 && _row.Key.StartsWith("quest-", StringComparison.Ordinal));
        // 런타임마다 달라질 수 있는 string.GetHashCode 대신 로컬 프로필 경로와 의뢰 ID를 고정 순서로 섞는다.
        int seed = 17;
        foreach (char ch in _profile + "/" + _letter.Id)
        {
            seed = unchecked(seed * 31 + ch);
        }
        return new QuestValuables(_letter.Level, unchecked(seed + runs * 1000003));
    }

    internal QuestValuables(int _level, int _seed)
    {
        int level = Math.Clamp(_level, 1, items.Length);
        var random = new System.Random(_seed);
        var limit = limits[level - 1];
        int roll = random.Next(100);
        int count = roll < limit.none ? 0 : roll < limit.one ? 1 : 2;
        tiers = new int[count];
        states = new EState[count];
        slots = new int[count];
        positionSeed = random.Next();
        if (count == 0)
        {
            return;
        }

        // 일반만 중복되며 영웅과 전설은 한 자리를 공유한다.
        int[] weights = (int[])grades[level - 1].Clone();
        int total = weights.Take(level).Sum();
        for (int i = 0; i < count; i++)
        {
            int pick = random.Next(total);
            int tier = 0;
            while (pick >= weights[tier])
            {
                pick -= weights[tier++];
            }
            tiers[i] = tier;
            if (tier >= 3)
            {
                level = 3;
            }
            else if (tier > 0)
            {
                weights[tier] = 0;
            }
            total = weights.Take(level).Sum();
        }
    }

    internal void Place(int _capacity)
    {
        var random = new System.Random(positionSeed);
        int[] pool = Enumerable.Range(0, _capacity).ToArray();
        for (int i = 0; i < Count; i++)
        {
            int pick = random.Next(i, _capacity);
            slots[i] = pool[pick];
            pool[pick] = pool[i];
        }
    }

    // 이미 주운 것은 다시 나타나지 않는다. 포기하고 다시 받아 여러 번 줍지 못하게 한다
    internal void Skip(IEnumerable<int> _picked)
    {
        foreach (int index in _picked.Where(_index => _index < Count))
        {
            states[index] = EState.Gone;
        }
    }

    internal void Show(ValuableSpot[] _spots)
    {
        for (int i = 0; i < Count; i++)
        {
            if (IsWaiting(i))
            {
                _spots[slots[i]].Show(tiers[i]);
            }
        }
    }

    // 조준한 귀중품의 번호. 없으면 -1
    internal int AimedAt(ValuableSpot[] _spots, Ray _ray, float _reach)
    {
        return Enumerable.Range(0, Count).Where(_index => IsWaiting(_index) && _spots[slots[_index]].IsAimed(_ray, _reach)).DefaultIfEmpty(-1).First();
    }

    internal bool IsWaiting(int _index)
    {
        return _index >= 0 && _index < Count && states[_index] == EState.Waiting;
    }

    internal string IdOf(int _index)
    {
        return items[tiers[_index]].id;
    }

    internal string NameOf(int _index)
    {
        return EconomyCatalog.Items[IdOf(_index)].Name;
    }

    internal void Pick(int _index)
    {
        states[_index] = EState.Picked;
    }

    internal Transform Take(ValuableSpot[] _spots, int _index)
    {
        return _spots[slots[_index]].Take();
    }
}
