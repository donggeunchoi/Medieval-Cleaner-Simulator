using System;
using System.Collections.Generic;
using System.Text;

// QuestLetters.csv의 글을 의뢰서 목록으로 바꾼다. 열 구성은 docs/features/quest-letters.md를 따른다.
public static class QuestLetterReader
{
    private const int FirstObjectiveColumn = 9;
    private const int ColumnCount = 19;

    public static List<QuestLetter> Read(string _csv)
    {
        List<string[]> rows = ReadRows(_csv.TrimStart('\uFEFF'));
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
        for (int column = FirstObjectiveColumn; column < ColumnCount; column += 2)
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
            Warning = _row[7],
            Ending = _row[8],
            Objectives = objectives,
        };
    }

    // 인용부호 안의 쉼표와 줄바꿈은 내용으로 읽는다
    private static List<string[]> ReadRows(string _csv)
    {
        List<string[]> rows = new List<string[]>();
        List<string> cells = new List<string>();
        StringBuilder cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < _csv.Length; i++)
        {
            char letter = _csv[i];
            if (quoted)
            {
                if (letter != '"')
                {
                    cell.Append(letter);
                }
                else if (i + 1 < _csv.Length && _csv[i + 1] == '"')
                {
                    cell.Append('"');
                    i++;
                }
                else
                {
                    quoted = false;
                }
            }
            else if (letter == '"')
            {
                quoted = true;
            }
            else if (letter == ',')
            {
                EndCell(cells, cell);
            }
            else if (letter == '\n')
            {
                EndCell(cells, cell);
                rows.Add(cells.ToArray());
                cells.Clear();
            }
            else if (letter != '\r')
            {
                cell.Append(letter);
            }
        }
        if (cell.Length > 0 || cells.Count > 0)
        {
            EndCell(cells, cell);
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    private static void EndCell(List<string> _cells, StringBuilder _cell)
    {
        _cells.Add(_cell.ToString());
        _cell.Clear();
    }
}
