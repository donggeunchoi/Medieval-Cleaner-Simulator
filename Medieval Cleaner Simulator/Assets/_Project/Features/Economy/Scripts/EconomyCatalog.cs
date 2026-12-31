using System;
using System.Linq;
using System.Collections.Generic;

// ECO-01 경제 정의 데이터. 원본은 features/systems.md의 P1 계약 원장·상점과 보관·DEMO-DATA이며,
// 웹 시제품 web/economy/data.js와 같은 값이다. 판매 상품은 ShopData.csv에서 읽는다.
public static class EconomyConfig
{
    public const int MonthDays = 28;
    // 월세는 정수 백분율로 계산해 부동소수 반올림 차이를 막는다(웹: Math.floor(잔액 × 0.10)).
    public const int RentPercent = 10;
    public const int CarrySlots = 3;
    public const int CartSlots = 3;
    public const int CleanerStack = 5;
    public const string CleanerId = "CL-01";
    public const string CartId = "CART";
    public const string DepotId = "DEPOT";
    public const string HomeId = "HOME";

    public static readonly int[] DepotSlots = { 6, 12 };
    public static readonly int[] HomeCells = { 4, 8 };
    public static readonly string[] TierNames = { "초기 작은 집", "확장된 집" };
}

public sealed class ItemDef
{
    public string Id { get; }
    public string Name { get; }
    public int Price { get; }
    public int SilverPrice { get; }
    public EItemKind Kind { get; }
    public bool Starter { get; }
    public string Effect { get; }
    // 구매에 필요한 라이선스 번호. 비어 있으면 누구나 살 수 있다
    public string License { get; }

    public ItemDef(string _id, string _name, int _price, EItemKind _kind, string _effect, bool _starter = false, int _silverPrice = 0, string _license = "")
    {
        Id = _id;
        Name = _name;
        Price = _price;
        SilverPrice = _silverPrice;
        Kind = _kind;
        Effect = _effect;
        Starter = _starter;
        License = _license;
    }
}

public sealed class LicenseDef
{
    public string Id { get; }
    public string Name { get; }
    public int Level { get; }
    public int SilverPrice { get; }
    public string Grade { get; }
    public int Minutes { get; }
    public string Work { get; }
    public string Tools { get; }
    public IReadOnlyList<string> Steps { get; }
    public string Quests { get; }
    // 실습이 게임에 준비된 라이선스만 살 수 있다
    public bool Ready { get; }

    public LicenseDef(string _id, string _name, int _level, int _silverPrice, string _grade, int _minutes, string _work, string _tools, string[] _steps, string _quests, bool _ready)
    {
        Id = _id;
        Name = _name;
        Level = _level;
        SilverPrice = _silverPrice;
        Grade = _grade;
        Minutes = _minutes;
        Work = _work;
        Tools = _tools;
        Steps = _steps;
        Quests = _quests;
        Ready = _ready;
    }
}

public sealed class RegionDef
{
    public string Name { get; }
    public int MinRep { get; }
    public bool NeedsDepot { get; }

    public RegionDef(string _name, int _minRep, bool _needsDepot)
    {
        Name = _name;
        MinRep = _minRep;
        NeedsDepot = _needsDepot;
    }
}

public sealed class TargetDef
{
    public string Id { get; }
    public string Label { get; }
    public string Kind { get; }
    public int Amount { get; }
    public bool Required { get; }
    public int BonusGold { get; }
    public int BonusRep { get; }

    public TargetDef(string _id, string _label, string _kind, int _amount, int _bonusGold = 0, int _bonusRep = 0, bool _required = true)
    {
        Id = _id;
        Label = _label;
        Kind = _kind;
        Amount = _amount;
        Required = _required;
        BonusGold = _bonusGold;
        BonusRep = _bonusRep;
    }
}

public sealed class ContractDef
{
    public string Id { get; }
    public string Title { get; }
    public string Client { get; }
    public string Region { get; }
    public int Grade { get; }
    public int MinRep { get; }
    public int Gold { get; }
    public int Rep { get; }
    // 그룹 간 모두 충족, 그룹 안 하나 이상 충족
    public string[][] Tools { get; }
    public TargetDef[] Targets { get; }

    public ContractDef(string _id, string _title, string _client, string _region, int _grade, int _minRep, int _gold, int _rep, string[][] _tools, TargetDef[] _targets)
    {
        Id = _id;
        Title = _title;
        Client = _client;
        Region = _region;
        Grade = _grade;
        MinRep = _minRep;
        Gold = _gold;
        Rep = _rep;
        Tools = _tools;
        Targets = _targets;
    }
}

public static class EconomyCatalog
{
    public static readonly Dictionary<string, RegionDef> Regions = new Dictionary<string, RegionDef>
    {
        { "village", new RegionDef("작은 마을", 0, false) },
        { "city", new RegionDef("대도시", 5, false) },
        { "manor", new RegionDef("귀족 저택", 25, true) },
        { "battlefield", new RegionDef("전쟁 후 현장", 35, false) },
        { "palace", new RegionDef("왕궁", 50, true) },
    };

    // 등급 조건은 지역 조건과 별도로 관리한다. IV 등급은 왕궁 조건과 같다.
    public static readonly Dictionary<int, RegionDef> Grades = new Dictionary<int, RegionDef>
    {
        { 1, new RegionDef("I", 0, false) },
        { 2, new RegionDef("II", 0, false) },
        { 3, new RegionDef("III", 0, false) },
        { 4, new RegionDef("IV", 50, true) },
    };

    public static ItemDef[] ItemList { get; private set; } = Array.Empty<ItemDef>();
    public static Dictionary<string, ItemDef> Items { get; private set; } = new Dictionary<string, ItemDef>();

    // 상점에서 팔지 않으므로 ItemList에는 넣지 않는다
    public static ItemDef[] Valuables { get; private set; } = Array.Empty<ItemDef>();

    public static LicenseDef[] LicenseList { get; private set; } = Array.Empty<LicenseDef>();
    public static Dictionary<string, LicenseDef> Licenses { get; private set; } = new Dictionary<string, LicenseDef>();

    // 상품이 라이선스 번호를 참조하므로 LoadShop보다 먼저 읽는다
    internal static void LoadLicenses(string _csv)
    {
        List<string[]> rows = CsvRows.Read(_csv.TrimStart('\uFEFF'));
        string[] header = { "id", "name", "level", "priceSilver", "grade", "minutes", "work", "tools", "steps", "quests", "ready" };
        if (rows.Count < 2 || !rows[0].SequenceEqual(header))
        {
            throw new FormatException("LicenseData.csv 열 이름 또는 라이선스 목록 오류");
        }

        List<LicenseDef> licenses = new List<LicenseDef>();
        HashSet<string> ids = new HashSet<string>();
        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            if (row.Length != header.Length || string.IsNullOrWhiteSpace(row[0]) || string.IsNullOrWhiteSpace(row[1]) || !ids.Add(row[0]) ||
                !int.TryParse(row[2], out int level) || level < 1 || !int.TryParse(row[3], out int silver) || silver < 0 ||
                !int.TryParse(row[5], out int minutes) || minutes < 1 || string.IsNullOrWhiteSpace(row[8]) || !bool.TryParse(row[10], out bool ready))
            {
                throw new FormatException($"LicenseData.csv {i + 1}행의 번호, 이름, 레벨, 가격 또는 실습 오류");
            }
            licenses.Add(new LicenseDef(row[0], row[1], level, silver, row[4], minutes, row[6], row[7], row[8].Split('|'), row[9], ready));
        }

        LicenseList = licenses.ToArray();
        Licenses = LicenseList.ToDictionary(_license => _license.Id);
    }

    // 살 수 없고 팔 수만 있는 귀중품. 가격 열은 판매가다. LoadShop이 Items에 함께 넣으므로 먼저 읽는다.
    internal static void LoadValuables(string _csv)
    {
        List<string[]> rows = CsvRows.Read(_csv.TrimStart('\uFEFF'));
        string[] header = { "id", "name", "priceGold", "priceSilver", "effect" };
        if (rows.Count < 2 || !rows[0].SequenceEqual(header))
        {
            throw new FormatException("ValuableData.csv 열 이름 또는 귀중품 목록 오류");
        }

        List<ItemDef> items = new List<ItemDef>();
        HashSet<string> ids = new HashSet<string>();
        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            if (row.Length != header.Length || string.IsNullOrWhiteSpace(row[0]) || string.IsNullOrWhiteSpace(row[1]) || !ids.Add(row[0]) ||
                !int.TryParse(row[2], out int gold) || gold < 0 || !int.TryParse(row[3], out int silver) || silver < 0)
            {
                throw new FormatException($"ValuableData.csv {i + 1}행의 번호, 이름 또는 판매가 오류");
            }
            items.Add(new ItemDef(row[0], row[1], gold, EItemKind.Valuable, row[4], false, silver));
        }
        Valuables = items.ToArray();
    }

    internal static void LoadShop(string _csv)
    {
        List<string[]> rows = CsvRows.Read(_csv.TrimStart('\uFEFF'));
        string[] header = { "id", "name", "kind", "priceGold", "priceSilver", "effect", "license" };
        if (rows.Count < 2 || !rows[0].SequenceEqual(header))
        {
            throw new FormatException("ShopData.csv 열 이름 또는 상품 목록 오류");
        }

        List<ItemDef> items = new List<ItemDef>
        {
            new ItemDef("BR-01", "기본 빗자루", 0, EItemKind.Equipment, "좁은 통로·작은 면적 접근, 유효 폭 0.5m", true),
            new ItemDef("CT-01", "천", 0, EItemKind.Equipment, "가구·창틀·금속 장식 닦기", true),
        };
        HashSet<string> ids = new HashSet<string>(items.Select(_item => _item.Id));
        for (int i = 1; i < rows.Count; i++)
        {
            string[] row = rows[i];
            if (row.Length != header.Length || string.IsNullOrWhiteSpace(row[0]) || string.IsNullOrWhiteSpace(row[1]) ||
                !ids.Add(row[0]) || !Enum.TryParse(row[2], out EItemKind kind) || kind.ToString() != row[2] || !Enum.IsDefined(typeof(EItemKind), kind) || kind == EItemKind.Valuable ||
                !int.TryParse(row[3], out int gold) || gold < 0 || !int.TryParse(row[4], out int silver) || silver < 0)
            {
                throw new FormatException($"ShopData.csv {i + 1}행의 상품 번호, 이름, 분류 또는 가격 오류");
            }
            if (row[6] != "" && !Licenses.ContainsKey(row[6]))
            {
                throw new FormatException($"ShopData.csv {i + 1}행의 라이선스 번호 오류");
            }
            items.Add(new ItemDef(row[0], row[1], gold, kind, row[5], false, silver, row[6]));
        }

        ItemList = items.ToArray();
        Items = BuildItemMap();
    }

    public static readonly ContractDef[] Contracts =
    {
        new ContractDef("HM-01", "가정집 생활 청소", "마을 주민", "village", 1, 0, 100, 5, Groups(new[] { "BR-01" }, new[] { "CT-01" }), new[]
        {
            new TargetDef("soil", "바닥 흙", "SurfaceDirt", 10),
            new TargetDef("desk", "가구 먼지", "SurfaceDirt", 5),
            new TargetDef("trash", "쓰레기", "Waste", 2),
            new TargetDef("sill", "창틀 먼지", "SurfaceDirt", 2, 10, 1, false),
        }),
        new ContractDef("ST-01", "마구간 통로 정리", "마구간지기", "village", 1, 0, 100, 5, Groups(new[] { "BR-01" }), new[]
        {
            new TargetDef("soil", "흙", "SurfaceDirt", 10),
            new TargetDef("straw", "짚", "Waste", 1),
        }),
        new ContractDef("WS-01", "목공방 개점 준비", "목공 장인", "city", 2, 5, 150, 8, Groups(new[] { "BR-01", "BR-02" }), new[]
        {
            new TargetDef("dust", "톱밥", "SurfaceDirt", 20),
            new TargetDef("scrap", "목재 조각", "Waste", 2),
        }),
        new ContractDef("YD-01", "상인 마당 정리", "상인", "village", 1, 5, 130, 6, Groups(new[] { "RK-01" }, new[] { "BR-01" }), new[]
        {
            new TargetDef("leaf", "낙엽", "Waste", 3),
            new TargetDef("weed", "잡초", "Weeding", 4),
            new TargetDef("soil", "흙", "SurfaceDirt", 10),
        }),
        new ContractDef("HR-01", "말 털 관리", "마구간지기", "village", 1, 5, 120, 6, Groups(new[] { "HB-01" }), new[]
        {
            new TargetDef("body", "말 몸통", "Grooming", 10),
            new TargetDef("leg", "다리", "Grooming", 5),
            new TargetDef("mane", "갈기", "Grooming", 5),
        }),
        new ContractDef("GD-01", "정원 화분 관리", "정원사", "village", 2, 10, 140, 7, Groups(new[] { "SB-01" }), new[]
        {
            new TargetDef("pot", "화분 외벽", "SurfaceDirt", 6),
            new TargetDef("dry", "마른 잎", "Weeding", 3),
            new TargetDef("planter", "화분 정렬", "Arrangement", 2),
        }),
        new ContractDef("PB-01", "마을 광장 미화", "집사", "village", 2, 15, 190, 9, Groups(new[] { "SB-01" }), new[]
        {
            new TargetDef("stain", "석재 얼룩", "SurfaceDirt", 20),
            new TargetDef("trash", "쓰레기", "Waste", 5),
            new TargetDef("planter", "화분 정렬", "Arrangement", 3),
        }),
        new ContractDef("LS-01", "귀족 정원 조경", "귀족", "manor", 3, 25, 300, 12, Groups(new[] { "GR-01" }, new[] { "SH-01" }), new[]
        {
            new TargetDef("lawn", "잔디 구획", "GrassTrimming", 10),
            new TargetDef("edge", "가장자리", "GrassTrimming", 4),
            new TargetDef("hedge", "울타리 전정", "Pruning", 8),
            new TargetDef("globe", "구형 관목", "Pruning", 6),
            new TargetDef("tree", "나무 외곽 잎", "Pruning", 4),
            new TargetDef("flower", "꽃 배치", "Arrangement", 4),
            new TargetDef("stone", "경계석 배치", "Arrangement", 6),
        }),
        new ContractDef("LS-02", "저택 안뜰 자유 조경", "정원사", "manor", 3, 30, 240, 10, Groups(new[] { "SH-01" }), new[]
        {
            new TargetDef("flower", "꽃 자유 배치", "Arrangement", 4),
            new TargetDef("stone", "경계석 자유 배치", "Arrangement", 6),
            new TargetDef("globe", "선택 수형 전정", "Pruning", 6),
        }),
        new ContractDef("BF-01", "전쟁 후 수습", "집사", "battlefield", 3, 35, 280, 12, Groups(new[] { "LT-01" }, new[] { "BR-01" }), new[]
        {
            new TargetDef("fallen", "전사자 인계", "Recovery", 2),
            new TargetDef("rubble", "잔해", "Waste", 6),
            new TargetDef("soil", "통로 흙", "SurfaceDirt", 20),
        }),
        new ContractDef("PL-01", "왕궁 대연회장", "귀족", "palace", 4, 50, 350, 15, Groups(new[] { "BR-01" }, new[] { "SB-01" }, new[] { "CT-01" }), new[]
        {
            new TargetDef("soil", "연회장 흙", "SurfaceDirt", 20),
            new TargetDef("stain", "석재 얼룩", "SurfaceDirt", 20),
            new TargetDef("brass", "금속 장식", "SurfaceDirt", 5),
        }),
    };

    public static readonly Dictionary<string, ContractDef> ContractById = BuildContractMap();

    private static string[][] Groups(params string[][] _groups)
    {
        return _groups;
    }

    private static Dictionary<string, ItemDef> BuildItemMap()
    {
        Dictionary<string, ItemDef> map = new Dictionary<string, ItemDef>();
        foreach (ItemDef item in ItemList.Concat(Valuables))
        {
            map.Add(item.Id, item);
        }
        return map;
    }

    private static Dictionary<string, ContractDef> BuildContractMap()
    {
        Dictionary<string, ContractDef> map = new Dictionary<string, ContractDef>();
        foreach (ContractDef contract in Contracts)
        {
            map[contract.Id] = contract;
        }
        return map;
    }
}
