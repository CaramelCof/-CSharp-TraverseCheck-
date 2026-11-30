using System.Globalization;
using System.Text;

namespace TraverseCheck;

public class ReportGenerator
{
    public const string FileName = "InfraredTraverseReport.txt";

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly Processor _processor;
    private readonly string? _sourceName;
    private string? _cached;

    public ReportGenerator(Processor processor, string? sourceName = null)
    {
        _processor = processor;
        _sourceName = sourceName;
    }

    public string Build()
    {
        if (_cached is not null) return _cached;

        var sb = new StringBuilder();
        sb.AppendLine("导线红外三角高程记录数据处理与检核报告");
        if (!string.IsNullOrEmpty(_sourceName))
        {
            sb.AppendLine("数据源：" + _sourceName);
        }
        sb.AppendLine("生成时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Inv));
        sb.AppendLine();

        AppendHorizontal(sb);
        AppendDistance(sb);
        AppendVertical(sb);
        AppendSummary(sb);

        _cached = sb.ToString();
        return _cached;
    }

    public string WriteToFile(string directory)
    {
        string path = Path.Combine(directory, FileName);
        File.WriteAllText(path, Build(), new UTF8Encoding(true));
        return Path.GetFullPath(path);
    }

    private void AppendHorizontal(StringBuilder sb)
    {
        var table = new Table(
            new[] { "测站", "测回", "最大2C互差(″)", "限差(″)", "判定" },
            new[] { false, true, true, true, false });

        foreach (var r in _processor.HorizontalResults.Where(x => !x.Skipped))
        {
            table.Add(new[]
            {
                r.Station,
                r.Round.ToString(Inv),
                r.MaxTwoCDiffSec.ToString("F1", Inv),
                r.LimitSec.ToString("F1", Inv),
                r.Pass ? "合格" : "超限"
            });
        }

        sb.AppendLine("一、水平方向 2C 互差检核");
        table.AppendTo(sb);

        var skipped = _processor.HorizontalResults
            .Where(x => x.Skipped)
            .Select(x => x.Station)
            .Distinct()
            .ToList();
        if (skipped.Count > 0)
        {
            sb.AppendLine("注：" + string.Join("、", skipped) + " 站为单方向记录，不参与 2C 互差检核（单方向不检核）。");
        }
        sb.AppendLine();
    }

    private void AppendDistance(StringBuilder sb)
    {
        var table = new Table(
            new[] { "边", "平均距离(m)", "相对中误差", "限差", "判定" },
            new[] { false, true, true, true, false });

        foreach (var r in _processor.DistanceResults)
        {
            table.Add(new[]
            {
                r.EdgeName,
                r.MeanM.ToString("F4", Inv),
                "1/" + r.OneOverN.ToString(Inv),
                r.LimitText,
                r.Pass ? "合格" : "超限"
            });
        }

        sb.AppendLine("二、距离观测检核");
        table.AppendTo(sb);
        sb.AppendLine("注：相对中误差 = (Dmax − Dmin) / Dmean，限差 1/7000。");
        sb.AppendLine();
    }

    private void AppendVertical(StringBuilder sb)
    {
        var table = new Table(
            new[]
            {
                "边", "往测指标差(″)", "返测指标差(″)", "往测垂直角(″)", "返测垂直角(″)",
                "往测高差(m)", "返测高差(m)", "较差(mm)", "限差(mm)", "判定"
            },
            new[] { false, true, true, true, true, true, true, true, true, false });

        foreach (var e in _processor.Edges)
        {
            table.Add(new[]
            {
                e.Name,
                e.Forward.IndexDiffSec.ToString("F1", Inv),
                e.Back.IndexDiffSec.ToString("F1", Inv),
                (e.Forward.VerticalAngleDeg * 3600.0).ToString("+0.0;-0.0;0.0", Inv),
                (e.Back.VerticalAngleDeg * 3600.0).ToString("+0.0;-0.0;0.0", Inv),
                e.ForwardHeightM.ToString("+0.0000;-0.0000;0.0000", Inv),
                e.BackHeightM.ToString("+0.0000;-0.0000;0.0000", Inv),
                e.DiffMm.ToString("F1", Inv),
                e.LimitMm.ToString("F1", Inv),
                e.Pass ? "合格" : "超限"
            });
        }

        sb.AppendLine("三、垂直角与对向高差检核");
        table.AppendTo(sb);
        sb.AppendLine("注：较差限差 = min(60 mm, 40√D_km mm)；指标差仅输出数值，不作限差判定。");
        sb.AppendLine();
    }

    private void AppendSummary(StringBuilder sb)
    {
        var table = new Table(
            new[] { "检核项目", "计算结果", "限差", "判定" },
            new[] { false, true, true, false });

        foreach (var item in _processor.Summary)
        {
            table.Add(new[]
            {
                item.Name,
                item.Computed,
                item.Limit,
                item.Pass ? "合格" : "超限"
            });
        }

        sb.AppendLine("四、限差汇总");
        table.AppendTo(sb);
    }

    private static int Width(string text)
    {
        int width = 0;
        foreach (char c in text) width += IsWide(c) ? 2 : 1;
        return width;
    }

    private static bool IsWide(char c)
    {
        return (c >= 0x1100 && c <= 0x115F)
            || (c >= 0x2E80 && c <= 0xA4CF)
            || (c >= 0xAC00 && c <= 0xD7A3)
            || (c >= 0xF900 && c <= 0xFAFF)
            || (c >= 0xFE30 && c <= 0xFE4F)
            || (c >= 0xFF00 && c <= 0xFF60)
            || (c >= 0xFFE0 && c <= 0xFFE6);
    }

    private static string Pad(string text, int width, bool right)
    {
        int gap = width - Width(text);
        if (gap < 0) gap = 0;
        return right ? new string(' ', gap) + text : text + new string(' ', gap);
    }

    private sealed class Table
    {
        private readonly string[] _headers;
        private readonly bool[] _right;
        private readonly List<string[]> _rows = new List<string[]>();

        public Table(string[] headers, bool[] right)
        {
            _headers = headers;
            _right = right;
        }

        public void Add(string[] cells)
        {
            _rows.Add(cells);
        }

        public void AppendTo(StringBuilder sb)
        {
            var widths = new int[_headers.Length];
            for (int i = 0; i < _headers.Length; i++) widths[i] = Width(_headers[i]);
            foreach (var row in _rows)
            {
                for (int i = 0; i < _headers.Length; i++)
                {
                    widths[i] = Math.Max(widths[i], Width(row[i]));
                }
            }

            sb.AppendLine(Border(widths));
            sb.AppendLine(Render(_headers, widths));
            sb.AppendLine(Border(widths));
            foreach (var row in _rows) sb.AppendLine(Render(row, widths));
            sb.AppendLine(Border(widths));
        }

        private string Render(string[] cells, int[] widths)
        {
            var sb = new StringBuilder("|");
            for (int i = 0; i < cells.Length; i++)
            {
                sb.Append(' ');
                sb.Append(Pad(cells[i], widths[i], _right[i]));
                sb.Append(" |");
            }
            return sb.ToString();
        }

        private static string Border(int[] widths)
        {
            var sb = new StringBuilder("+");
            foreach (int w in widths)
            {
                sb.Append(new string('-', w + 2));
                sb.Append('+');
            }
            return sb.ToString();
        }
    }
}
