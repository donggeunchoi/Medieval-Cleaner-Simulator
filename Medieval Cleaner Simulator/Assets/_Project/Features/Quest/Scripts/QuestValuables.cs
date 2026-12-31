using System;
using System.Collections.Generic;
using System.Linq;

// 정산 전까지는 장부나 소지품을 바꾸지 않는다. 같은 의뢰의 정산 횟수가 늘어야 다음 추첨이 열린다.
internal sealed class QuestValuables
{
    // 이름과 판매가는 가방에서도 쓰므로 ValuableData.csv에서 읽는다. 일반부터 전설 순서다.
    private static readonly (string id, int reputation, int weight)[] items =
    {
        ("VA-01", 1, 50),
        ("VA-02", 2, 25),
        ("VA-03", 4, 15),
        ("VA-04", 7, 7),
        ("VA-05", 10, 3)
    };

    // 1~5성 의뢰에서 귀중품을 발견할 확률(%). 한 의뢰에 최대 하나다.
    private static readonly int[] findChances = { 5, 10, 15, 20, 25 };

    private readonly int[] tiers;
    private readonly int[] slots;
    private readonly bool[] found;
    private readonly int positionSeed;
    internal int Count => tiers.Length;
    internal int Found { get; private set; }
    internal int Reputation { get; private set; }
    internal string Names { get; private set; } = "";
    internal string Choice => $"[{GameControls.Label(GameAction.Interact)}] 가방에 담기   [{GameControls.Label(GameAction.ReturnGoods)}] 반환 평판 +{Reputation}";
    internal EFindSettlement Settlement { get; set; }
    private readonly List<string> foundIds = new List<string>();
    internal IReadOnlyCollection<string> FoundIds => foundIds;
    internal string Receipt => Settlement == EFindSettlement.Return ? $"반환 · 평판 +{Reputation}" : "가방에 보관";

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
        int level = Math.Clamp(_level, 1, findChances.Length);
        var random = new Random(_seed);
        int count = random.Next(100) < findChances[level - 1] ? 1 : 0;
        tiers = new int[count];
        found = new bool[count];
        slots = new int[count];
        positionSeed = random.Next();
        for (int i = 0; i < count; i++)
        {
            tiers[i] = PickTier(random);
        }
    }

    // 어떤 물건인지는 의뢰 난이도와 관계없이 가중치로만 정한다
    private static int PickTier(Random _random)
    {
        int pick = _random.Next(items.Sum(_item => _item.weight));
        int tier = 0;
        while (pick >= items[tier].weight)
        {
            pick -= items[tier++].weight;
        }
        return tier;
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
            ItemDef goods = EconomyCatalog.Items[item.id];
            Names += (Found == 0 ? "" : ", ") + goods.Name;
            Found++;
            foundIds.Add(item.id);
            Reputation += item.reputation;
            latest = goods.Name;
        }
        return latest;
    }
}
