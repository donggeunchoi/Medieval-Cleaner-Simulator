using System;
using System.Collections.Generic;
using System.Text;

internal static class CsvRows
{
    // 인용부호 안의 쉼표와 줄바꿈은 내용으로 읽는다
    internal static List<string[]> Read(string _csv)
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
        if (quoted)
        {
            throw new FormatException("CSV 인용부호가 닫히지 않았습니다.");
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
