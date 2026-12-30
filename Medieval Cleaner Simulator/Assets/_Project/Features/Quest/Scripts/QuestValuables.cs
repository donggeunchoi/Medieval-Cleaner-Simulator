using System;
using System.Collections.Generic;
using System.Linq;

// 정산 전까지는 장부나 소지품을 바꾸지 않는다. 같은 의뢰의 정산 횟수가 늘어야 다음 추첨이 열린다.
internal sealed class QuestValuables
{
    private static readonly (string name, int silver, int reputation, int weight)[] items =
    {
        ("왕실 문장 금화", 10, 1, 50),
        ("비밀 금고 열쇠", 60, 2, 25),
        ("사파이어 브로치", 180, 4, 15),
        ("에메랄드 펜던트", 300, 7, 7),
        ("귀족의 루비 반지", 500, 10, 3)
    };

    // 0, 1, 2개까지의 누적 백분율. 나머지는 3개.
    private static readonly (int none, int one, int two)[] limits =
    {
        (90, 100, 100), (80, 100, 100), (70, 95, 100), (60, 90, 100), (50, 85, 98)
    };

    private readonly int[] tiers;
    private readonly int[] slots;
    private readonly bool[] found;
    private readonly int positionSeed;
    internal int Count => tiers.Length;
    internal int Found { get; private set; }
    internal int Silver { get; private set; }
    internal int Reputation { get; private set; }
    internal string Names { get; private set; } = "";
    internal string Choice => $"[E] 판매 +{Silver}은화   [G] 반환 평판 +{Reputation}";
    internal bool Returning { get; set; }
    internal string Receipt => Returning ? $"반환 · 평판 +{Reputation}" : $"판매 · {Silver}은화";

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
        var random = new Random(_seed);
        var limit = limits[level - 1];
        int roll = random.Next(100);
        int count = roll < limit.none ? 0 : roll < limit.one ? 1 : roll < limit.two ? 2 : 3;
        tiers = new int[count];
        found = new bool[count];
        slots = new int[count];
        positionSeed = random.Next();
        if (count == 0)
        {
            return;
        }

        // 현재 등급에서 가능한 가중치만 합산한다. 일반만 중복되며 영웅과 전설은 한 자리를 공유한다.
        int[] weights = items.Select(_item => _item.weight).ToArray();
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
        var random = new Random(positionSeed);
        int[] pool = Enumerable.Range(0, _capacity).ToArray();
        for (int i = 0; i < Count; i++)
        {
            int pick = random.Next(i, _capacity);
            slots[i] = pool[pick];
            pool[pick] = pool[i];
        }
    }

    internal string Reveal(ValuableSpot[] _spots)
    {
        string latest = null;
        for (int i = 0; i < Count; i++)
        {
            if (found[i] || !_spots[slots[i]].Reveal(tiers[i]))
            {
                continue;
            }
            found[i] = true;
            var item = items[tiers[i]];
            Names += (Found == 0 ? "" : ", ") + item.name;
            Found++;
            Silver += item.silver;
            Reputation += item.reputation;
            latest = item.name;
        }
        return latest;
    }
}
