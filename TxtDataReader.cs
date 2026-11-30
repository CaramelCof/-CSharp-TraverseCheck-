using System.Globalization;

namespace TraverseCheck;

public static class TxtDataReader
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static TraverseDataset Read(string path)
    {
        return Parse(File.ReadAllLines(path), path);
    }

    public static TraverseDataset Parse(IReadOnlyList<string> lines, string sourceName)
    {
        var horizontals = new List<HorizontalObs>();
        var edges = new List<Edge>();

        for (int i = 0; i < lines.Count; i++)
        {
            string raw = lines[i];
            int hash = raw.IndexOf('#');
            if (hash >= 0) raw = raw.Substring(0, hash);
            string line = raw.Trim();
            if (line.Length == 0) continue;

            string[] tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            int lineNo = i + 1;

            try
            {
                switch (tokens[0].ToUpperInvariant())
                {
                    case "H":
                        ParseHorizontal(tokens, horizontals);
                        break;
                    case "E":
                        ParseEdge(tokens, edges);
                        break;
                    default:
                        throw new FormatException("未知关键字 " + tokens[0]);
                }
            }
            catch (FormatException ex) when (!ex.Message.StartsWith("第 ", StringComparison.Ordinal))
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

    private static void ParseHorizontal(string[] tokens, List<HorizontalObs> horizontals)
    {
        int count = tokens.Length - 1;
        if (count != 5)
        {
            throw new FormatException("H 记录需要 5 个参数（实际 " + count + "）");
        }

        string station = tokens[1];
        int round = int.Parse(tokens[2], NumberStyles.Integer, Inv);
        string target = tokens[3];
        string left = tokens[4];
        string right = tokens[5];

        horizontals.Add(new HorizontalObs(station, target, round, left, right));
    }

    private static void ParseEdge(string[] tokens, List<Edge> edges)
    {
        int count = tokens.Length - 1;
        if (count != 14)
        {
            throw new FormatException("E 记录需要 14 个参数（实际 " + count + "）");
        }

        string from = tokens[1];
        string to = tokens[2];
        double d1 = ParseNumber(tokens[3]);
        double d2 = ParseNumber(tokens[4]);
        double d3 = ParseNumber(tokens[5]);
        double d4 = ParseNumber(tokens[6]);
        string forwardLeft = tokens[7];
        string forwardRight = tokens[8];
        double forwardI = ParseNumber(tokens[9]);
        double forwardV = ParseNumber(tokens[10]);
        string backLeft = tokens[11];
        string backRight = tokens[12];
        double backI = ParseNumber(tokens[13]);
        double backV = ParseNumber(tokens[14]);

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
