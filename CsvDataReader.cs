using System.Globalization;

namespace TraverseCheck;

public static class CsvDataReader
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static TraverseDataset Read(string path)
    {
        return Parse(File.ReadAllLines(path), path);
    }

    public static TraverseDataset Parse(IReadOnlyList<string> lines, string sourceName)
    {
        foreach (string line in lines)
        {
            if (line.IndexOf('\uFFFD') >= 0)
            {
                throw new FormatException("文件编码不是 UTF-8，请在 Excel 中另存为“CSV UTF-8（逗号分隔）”");
            }
        }

        char delimiter = DetectDelimiter(lines);
        var horizontals = new List<HorizontalObs>();
        var edges = new List<Edge>();
        string? section = null;

        for (int i = 0; i < lines.Count; i++)
        {
            int lineNo = i + 1;
            string line = lines[i];
            if (i == 0 && line.Length > 0 && line[0] == '\uFEFF') line = line.Substring(1);
            line = line.Trim();
            if (line.Length == 0) continue;
            if (line[0] == '#') continue;

            if (TrySection(line, out string found))
            {
                section = found;
                continue;
            }

            if (line[0] == '[' && line[line.Length - 1] == ']')
            {
                throw new FormatException("第 " + lineNo + " 行: 未知段标记 " + line);
            }

            try
            {
                if (section is null)
                {
                    throw new FormatException("数据行出现在段标记之前");
                }

                string[] fields = SplitFields(line, delimiter);
                if (IsHeader(fields[0])) continue;

                if (section == "H") ParseHorizontal(fields, horizontals);
                else ParseEdge(fields, edges);
            }
            catch (FormatException ex) when (!ex.Message.StartsWith("第 ", StringComparison.Ordinal))
            {
                throw new FormatException("第 " + lineNo + " 行: " + ex.Message);
            }
            catch (OverflowException ex)
            {
                throw new FormatException("第 " + lineNo + " 行: " + ex.Message);
            }
        }

        if (edges.Count == 0)
        {
            throw new FormatException("未找到 E 记录（导线边）");
        }

        return new TraverseDataset(sourceName, horizontals, edges);
    }

    private static bool TrySection(string line, out string section)
    {
        string candidate = line;
        if (candidate.Length >= 2 && candidate[0] == '"' && candidate[candidate.Length - 1] == '"')
        {
            candidate = candidate.Substring(1, candidate.Length - 2).Trim();
        }

        if (candidate.Equals("[H]", StringComparison.OrdinalIgnoreCase))
        {
            section = "H";
            return true;
        }
        if (candidate.Equals("[E]", StringComparison.OrdinalIgnoreCase))
        {
            section = "E";
            return true;
        }
        section = string.Empty;
        return false;
    }

    private static char DetectDelimiter(IReadOnlyList<string> lines)
    {
        int comma = 0;
        int semicolon = 0;
        int tab = 0;

        foreach (string raw in lines)
        {
            string line = raw;
            if (line.Length > 0 && line[0] == '\uFEFF') line = line.Substring(1);
            line = line.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            if (TrySection(line, out _)) continue;

            bool inQuotes = false;
            foreach (char c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                    continue;
                }
                if (inQuotes) continue;
                if (c == ',') comma++;
                else if (c == ';') semicolon++;
                else if (c == '\t') tab++;
            }
        }

        if (semicolon > comma && semicolon > tab) return ';';
        if (tab > comma && tab > semicolon) return '\t';
        return ',';
    }

    private static string[] SplitFields(string line, char delimiter)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                        continue;
                    }
                    inQuotes = false;
                    continue;
                }
                current.Append(c);
                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
                continue;
            }
            if (c == delimiter)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
                continue;
            }
            current.Append(c);
        }

        fields.Add(current.ToString().Trim());
        return fields.ToArray();
    }

    private static bool IsHeader(string field)
    {
        string key = new string(field.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
        return key == "测站" || key == "起点" || key == "station" || key == "from";
    }

    private static void ParseHorizontal(string[] fields, List<HorizontalObs> horizontals)
    {
        if (fields.Length != 5)
        {
            throw new FormatException("H 记录需要 5 个字段（实际 " + fields.Length + "）");
        }

        string station = fields[0];
        int round = int.Parse(fields[1], NumberStyles.Integer, Inv);
        string target = fields[2];
        string left = fields[3];
        string right = fields[4];

        horizontals.Add(new HorizontalObs(station, target, round, left, right));
    }

    private static void ParseEdge(string[] fields, List<Edge> edges)
    {
        if (fields.Length != 14)
        {
            throw new FormatException("E 记录需要 14 个字段（实际 " + fields.Length + "）");
        }

        string from = fields[0];
        string to = fields[1];
        double d1 = ParseNumber(fields[2]);
        double d2 = ParseNumber(fields[3]);
        double d3 = ParseNumber(fields[4]);
        double d4 = ParseNumber(fields[5]);
        string forwardLeft = fields[6];
        string forwardRight = fields[7];
        double forwardI = ParseNumber(fields[8]);
        double forwardV = ParseNumber(fields[9]);
        string backLeft = fields[10];
        string backRight = fields[11];
        double backI = ParseNumber(fields[12]);
        double backV = ParseNumber(fields[13]);

        var distance = new DistanceObs(from, to, d1, d2, d3, d4);
        var forward = new VerticalObs(from, to, forwardLeft, forwardRight, forwardI, forwardV);
        var back = new VerticalObs(to, from, backLeft, backRight, backI, backV);
        edges.Add(new Edge(from, to, distance, forward, back));
    }

    private static double ParseNumber(string text)
    {
        return double.Parse(text, NumberStyles.Float, Inv);
    }
}
