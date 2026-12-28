using System;
using System.Collections.Generic;

// QuestLetters.csv의 글을 의뢰서 목록으로 바꾼다. 열 구성은 docs/features/quest-letters.md를 따른다.
public static class QuestLetterReader
{
    private const int FirstObjectiveColumn = 9;
    private const int RewardXpColumn = 19;
    private const int LicenseColumn = RewardXpColumn + 1;
    private const int ColumnCount = LicenseColumn + 1;

    public static List<QuestLetter> Read(string _csv)
    {
        List<string[]> rows = CsvRows.Read(_csv.TrimStart('\uFEFF'));
        List<QuestLetter> letters = new List<QuestLetter>();
        // 첫 행은 열 이름이다
        for (int i = 1; i < rows.Count; i++)
        {
            letters.Add(ToLetter(rows[i], i + 1));
        }
        return letters;
    }

    private static QuestLetter ToLetter(string[] _row, int _rowNumber)
    {
        if (_row.Length != ColumnCount)
        {
            throw new FormatException("의뢰서 " + _rowNumber + "행의 열이 " + _row.Length + "개입니다 (필요 " + ColumnCount + "개)");
        }
        List<QuestObjective> objectives = new List<QuestObjective>();
        for (int column = FirstObjectiveColumn; column < RewardXpColumn; column += 2)
        {
            if (_row[column].Length > 0)
            {
                objectives.Add(new QuestObjective { Description = _row[column], Tools = _row[column + 1].Split('+') });
            }
        }
        return new QuestLetter
        {
            Id = _row[0],
            Title = _row[1],
            Level = int.Parse(_row[2]),
            Place = _row[3],
            Client = _row[4],
            Story = _row[5].Replace("\\n", "\n"),
            RewardSilver = int.Parse(_row[6]),
            RewardXp = int.Parse(_row[RewardXpColumn]),
            Warning = _row[7],
            Ending = _row[8],
            Objectives = objectives,
            Licenses = _row[LicenseColumn].Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries),
        };
    }
}
