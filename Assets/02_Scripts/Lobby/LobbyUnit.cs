using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>로비 캐릭터의 역할과 프리팹을 연결하고 한 플레이 세션 동안 같은 캐릭터 정의를 공유한다.</summary>
internal sealed class LobbyUnit
{
    private const string CatalogAddress = "LobbyUnitCatalog";
    internal readonly string Name;
    internal readonly string NameTag;
    internal readonly LobbyDefenseBoard.Piece Role;
    internal readonly string PrefabPath;
    internal readonly int BaseAttack;
    internal readonly int BaseDefense;
    internal readonly int BaseHealth;
    internal readonly int AttackRange;
    internal string Key
    {
        get
        {
            if (PrefabPath != null)
            {
                return PrefabPath;
            }
            return Role == LobbyDefenseBoard.Piece.Archer ? "Rabbit" : "Trap";
        }
    }

    internal static readonly LobbyUnit Rabbit = new LobbyUnit("토끼 사수", LobbyDefenseBoard.Piece.Archer, null,
        baseAttack: 10, baseDefense: 5, baseHealth: 5, attackRange: 3);
    internal static readonly LobbyUnit Turtle = new LobbyUnit("새싹거북", LobbyDefenseBoard.Piece.Wall, "Prefab/LobbyTurtle",
        baseHealth: 36, attackRange: 1);
    internal static readonly LobbyUnit Trap = new LobbyUnit("마비 트랩", LobbyDefenseBoard.Piece.Trap, null, baseHealth: 12);
    private static readonly IReadOnlyList<LobbyUnit> _basicCatalog = Array.AsReadOnly(new LobbyUnit[] { Rabbit, Turtle, Trap });

    internal static LobbyUnit Ghost { get; private set; }
    internal static GrowthRules Growth { get; private set; } = new GrowthRules();
    internal static IReadOnlyList<LobbyUnit> Catalog { get; private set; } = _basicCatalog;

    /// <summary>등급 한 단계당 모래 지급량과 능력치별 추가 상한, 한 번 강화하는 비용을 정의한다.</summary>
    [Serializable]
    internal sealed class GrowthRules
    {
        public int SandPerGrade = 1;
        public int UpgradeCost = 2;
        public int CapPerGrade = 3;
    }

    /// <summary>JSON에 기록된 순서대로 신규 유닛 행을 읽는다.</summary>
    [Serializable]
    private sealed class CatalogFile
    {
        public UnitRow[] units = null;
        public GrowthRules growth = null;
    }

    /// <summary>프리팹 파일 이름인 식별자와 화면 표시 이름, 전투 역할을 보관한다.</summary>
    [Serializable]
    private sealed class UnitRow
    {
        public string id = string.Empty;
        public string name = string.Empty;
        public string role = string.Empty;
    }

    /// <summary><paramref name="name"/>·<paramref name="role"/>·<paramref name="prefabPath"/>에 종류별 기본 능력치
    /// <paramref name="baseAttack"/>·<paramref name="baseDefense"/>·<paramref name="baseHealth"/>와 칸 단위 <paramref name="attackRange"/>를 연결한다.</summary>
    private LobbyUnit(string name, LobbyDefenseBoard.Piece role, string prefabPath,
        int baseAttack = 0, int baseDefense = 0, int baseHealth = 0, int attackRange = 0)
    {
        Name = name;
        NameTag = name.Replace(" ", string.Empty);
        Role = role;
        PrefabPath = prefabPath;
        BaseAttack = baseAttack;
        BaseDefense = baseDefense;
        BaseHealth = baseHealth;
        AttackRange = attackRange;
    }

    /// <summary>새 플레이를 시작할 때 데이터로 추가한 정의만 비우고 기본 세 유닛을 준비한다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCatalog()
    {
        Catalog = _basicCatalog;
        Growth = new GrowthRules();
        Ghost = null;
    }

    /// <summary>처음 성공한 카탈로그를 씬 전환 뒤에도 공유하며, 읽기 실패 후에는 다음 로비 진입에서 다시 시도한다.</summary>
    internal static bool InitializeCatalog()
    {
        if (Ghost != null)
        {
            return true;
        }
        TextAsset asset = AssetManager.Instance.LoadAsset<TextAsset>(CatalogAddress);
        if (asset == null)
        {
            Debug.LogError($"[LobbyUnit] {CatalogAddress} 데이터를 불러올 수 없습니다.");
            return false;
        }
        try
        {
            CatalogFile data = JsonUtility.FromJson<CatalogFile>(asset.text);
            string error = RegisterCatalog(data);
            if (error == null)
            {
                return true;
            }
            Debug.LogError($"[LobbyUnit] {CatalogAddress} 데이터 오류: {error}");
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"[LobbyUnit] {CatalogAddress} JSON을 읽을 수 없습니다. {exception.Message}");
        }
        return false;
    }

    /// <summary><paramref name="data"/>의 모든 행이 유효하면 목록과 유령을 함께 등록하고, 실패하면 그 이유를 반환한다.</summary>
    private static string RegisterCatalog(CatalogFile data)
    {
        if (data == null || data.units == null || data.units.Length == 0)
        {
            return "units 목록이 비어 있습니다.";
        }
        GrowthRules growth = data.growth;
        if (growth == null)
        {
            growth = new GrowthRules();
        }
        if (growth.SandPerGrade <= 0 || growth.SandPerGrade > int.MaxValue / 4 ||
            growth.UpgradeCost <= 0 || growth.CapPerGrade <= 0 || growth.CapPerGrade > (int.MaxValue - 100) / 4)
        {
            return "카드 성장 수치를 확인하세요.";
        }
        List<LobbyUnit> units = new List<LobbyUnit>(_basicCatalog);
        HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        LobbyUnit ghost = null;
        bool hasArcher = false;
        bool hasWall = false;
        for (int i = 0; i < data.units.Length; i++)
        {
            UnitRow row = data.units[i];
            if (row == null || string.IsNullOrWhiteSpace(row.id) || string.IsNullOrWhiteSpace(row.name))
            {
                return $"{i + 1}번째 유닛에 id 또는 name이 없습니다.";
            }
            if (row.id != row.id.Trim() || row.id.Contains("/") || row.id.Contains("\\") || row.id == "." || row.id == "..")
            {
                return $"{i + 1}번째 id '{row.id}'는 프리팹 파일 이름이어야 합니다.";
            }
            if (!ids.Add(row.id))
            {
                return $"id '{row.id}'가 중복됐습니다.";
            }
            string path = "Prefab/LobbyRoster/" + row.id;
            switch (row.role)
            {
                case "Archer":
                    units.Add(new LobbyUnit(row.name, LobbyDefenseBoard.Piece.Archer, path,
                        baseAttack: 4, baseHealth: 12, attackRange: LobbyDefenseBoard.Range));
                    hasArcher = true;
                    break;
                case "Wall":
                    units.Add(new LobbyUnit(row.name, LobbyDefenseBoard.Piece.Wall, path, baseHealth: 36, attackRange: 1));
                    hasWall = true;
                    break;
                case "Ghost":
                    if (ghost != null)
                    {
                        return "Ghost 역할은 한 종만 등록할 수 있습니다.";
                    }
                    ghost = new LobbyUnit(row.name, LobbyDefenseBoard.Piece.Empty, path);
                    break;
                default:
                    return $"'{row.id}'의 role '{row.role}'을 인식할 수 없습니다.";
            }
        }
        if (!hasArcher || !hasWall || ghost == null)
        {
            return "Archer, Wall, Ghost 역할이 모두 필요합니다.";
        }
        Catalog = units.AsReadOnly();
        Growth = growth;
        Ghost = ghost;
        return null;
    }

}

/// <summary>인벤토리의 카드 한 장에 뽑기 결과와 전장 배치 상태를 보관한다.</summary>
[Serializable]
internal sealed class LobbyCard
{
    // 과거 저장본의 종류 번호도 읽고, 이후에는 카탈로그 순서와 무관한 키를 보관한다.
    public int Kind;
    public string UnitKey;
    // 별 등급은 뽑기 보너스로만 계산하고 모래로 올린 점수는 별도로 보관한다.
    public int Attack;
    public int Defense;
    public int Health;
    public int AttackGrowth;
    public int DefenseGrowth;
    public int HealthGrowth;
    public int Cell = -1;
    public int RemainingHealth;
    public int ReadyAt;

    /// <summary>저장된 식별자로 카탈로그 번호를 복원하고 예전 번호형 저장본에 식별자를 채운다.</summary>
    internal bool ResolveUnit()
    {
        if (string.IsNullOrEmpty(UnitKey))
        {
            if (Kind < 0 || Kind >= LobbyUnit.Catalog.Count)
            {
                return false;
            }
            UnitKey = Unit.Key;
            return true;
        }
        for (int index = 0; index < LobbyUnit.Catalog.Count; index++)
        {
            if (LobbyUnit.Catalog[index].Key == UnitKey)
            {
                Kind = index;
                return true;
            }
        }
        return false;
    }

    internal LobbyUnit Unit => LobbyUnit.Catalog[Kind];
    internal int TotalAttack => Unit.BaseAttack + Attack + AttackGrowth;
    internal int TotalDefense => Unit.BaseDefense + Defense + DefenseGrowth;
    internal int TotalHealth => Unit.BaseHealth + Health + HealthGrowth;
    internal int BonusTotal => Attack + Defense + Health;
    internal string Stats => $"공 {TotalAttack} · 방 {TotalDefense} · 체 {TotalHealth}";
    private static readonly string[] GradeNames = { "1성", "2성", "3성", "금별 3성" };
    private static readonly string[] GradeBands = { "0~9점", "10~19점", "20~29점", "30점" };
    private int GradeIndex => Math.Max(0, Math.Min(3, BonusTotal / 10));
    internal int StarCount => Math.Min(3, GradeIndex + 1);
    internal bool HasGoldStars => GradeIndex == 3;
    internal string Grade => GradeNames[GradeIndex];
    internal string GradeBand => GradeBands[GradeIndex];
    internal int GrowthLimit => (GradeIndex + 1) * LobbyUnit.Growth.CapPerGrade;
    internal int SalvageSand => (GradeIndex + 1) * LobbyUnit.Growth.SandPerGrade;

    /// <summary>한 번에 강화할 수 있는 카드 능력치를 구분한다.</summary>
    internal enum Stat { Attack, Defense, Health }

    /// <summary><paramref name="stat"/>에 투자한 강화 점수를 반환한다.</summary>
    internal int GrowthPoints(Stat stat)
    {
        switch (stat)
        {
            case Stat.Attack: return AttackGrowth;
            case Stat.Defense: return DefenseGrowth;
            case Stat.Health: return HealthGrowth;
            default: throw new ArgumentOutOfRangeException(nameof(stat));
        }
    }

    /// <summary><paramref name="stat"/>의 뽑기·강화를 포함한 현재 전투 값을 반환한다.</summary>
    internal int TotalStat(Stat stat)
    {
        switch (stat)
        {
            case Stat.Attack: return TotalAttack;
            case Stat.Defense: return TotalDefense;
            case Stat.Health: return TotalHealth;
            default: throw new ArgumentOutOfRangeException(nameof(stat));
        }
    }

    /// <summary><paramref name="tags"/>에 현재 카드의 종류·분류·전투 거리·등급·배치 상태를 표시 순서로 채운다.</summary>
    internal void GetTags(List<string> tags)
    {
        tags.Clear();
        tags.Add(Unit.NameTag);
        if (Unit.Role == LobbyDefenseBoard.Piece.Trap)
        {
            tags.Add("시설");
        }
        else
        {
            tags.Add("유닛");
            if (Unit.Role == LobbyDefenseBoard.Piece.Wall)
            {
                tags.Add("근접");
            }
            else
            {
                tags.Add(Unit.AttackRange >= LobbyUnit.Rabbit.AttackRange ? "장거리" : "원거리");
            }
        }
        tags.Add(HasGoldStars ? "금별3성" : Grade);
        tags.Add(Cell < 0 ? "미배치" : "배치중");
    }
}
