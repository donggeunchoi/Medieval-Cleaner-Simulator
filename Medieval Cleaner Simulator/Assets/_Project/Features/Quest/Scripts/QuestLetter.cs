using System.Collections.Generic;

// 게시판 의뢰서 한 장. 내용은 QuestLetters.csv가 원본이며 게임 중에 바뀌지 않는다.
public sealed class QuestLetter
{
    // 앞자리 0을 보존하는 원본 번호
    public string Id { get; internal set; }
    public string Title { get; internal set; }
    public int Level { get; internal set; }
    public string Place { get; internal set; }
    public string Client { get; internal set; }
    public string Story { get; internal set; }
    public int RewardSilver { get; internal set; }
    public int RewardXp { get; internal set; }
    public string Warning { get; internal set; }
    public string Ending { get; internal set; }
    public IReadOnlyList<QuestObjective> Objectives { get; internal set; }
    // 수락에 필요한 라이선스 번호. 비어 있으면 누구나 맡고, 여럿이면 모두 필요하다
    public IReadOnlyList<string> Licenses { get; internal set; } = System.Array.Empty<string>();

    // 목표가 여럿이어도 한 줄로 표시한다
    public string ObjectiveSummary => Objectives[0].Description + (Objectives.Count > 1 ? $" 외 {Objectives.Count - 1}건" : "");
}

public sealed class QuestObjective
{
    public string Description { get; internal set; }
    // 함께 필요한 도구 이름
    public IReadOnlyList<string> Tools { get; internal set; }
}
