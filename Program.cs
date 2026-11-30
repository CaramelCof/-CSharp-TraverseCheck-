using System.Globalization;
using System.Text;

namespace TraverseCheck;

internal static class Program
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Any(a => string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase)))
        {
            return RunSelfTest();
        }

        string? dataPath = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal));

        TraverseDataset data;
        try
        {
            data = dataPath is null ? MockData.BuildDataset() : TxtDataReader.Read(dataPath);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("读取数据失败：" + ex.Message);
            return 2;
        }

        var processor = new Processor(data.Horizontals, data.Distances, data.Edges);
        processor.Run();

        var generator = new ReportGenerator(processor, data.SourceName);
        Console.Write(generator.Build());
        string path = generator.WriteToFile(Directory.GetCurrentDirectory());
        Console.WriteLine();
        Console.WriteLine("TXT 报告已保存：" + path);

        return 0;
    }

    private static int RunSelfTest()
    {
        var failures = new List<string>();
        int total = 0;

        void Check(string name, bool ok, string detail)
        {
            total++;
            if (!ok) failures.Add(name + " [" + detail + "]");
        }

        static bool Close(double a, double b, double eps) => Math.Abs(a - b) <= eps;

        double neg = DmsUtil.Parse("-0°44′54″");
        Check("Parse 负角度保留符号", neg < 0.0, neg.ToString(Inv));
        Check("Parse 负角度数值", Close(neg, -0.748333333333, 1e-9), neg.ToString(Inv));
        Check("Parse 100°00′00″", DmsUtil.Parse("100°00′00″") == 100.0, "100");
        Check("Parse 空白分隔", Close(DmsUtil.Parse("-0 44 54"), -0.748333333333, 1e-9), "-0 44 54");
        Check("Format -0.748333", DmsUtil.Format(-0.748333, 0) == "-0°44′54″", DmsUtil.Format(-0.748333, 0));
        Check("Format 秒进位", DmsUtil.Format(100.999999, 0) == "101°00′00″", DmsUtil.Format(100.999999, 0));
        Check("Normalize180(180)", DmsUtil.Normalize180(180.0) == 180.0, "180");
        Check("Normalize360(-10)", Close(DmsUtil.Normalize360(-10.0), 350.0, 1e-12), "350");

        var hLow = new HorizontalObs("S", "T", 1, "210°00′00″", "30°00′00″");
        Check("R<180 方向值", Close(hLow.MeanReadingDeg, 210.0, 1e-12), hLow.MeanReadingDeg.ToString(Inv));
        Check("R<180 2C", Close(hLow.TwoCSec, 0.0, 1e-9), hLow.TwoCSec.ToString(Inv));

        var hOne = new HorizontalObs("S", "T", 1, "100°00′00″", "279°59′59″");
        Check("2C = +1″", Close(hOne.TwoCSec, 1.0, 1e-9), hOne.TwoCSec.ToString(Inv));
        Check("方向值 100", Close(hOne.MeanReadingDeg, 100.0 - 0.5 / 3600.0, 1e-12), hOne.MeanReadingDeg.ToString(Inv));

        var vf = new VerticalObs("A", "B", "90°00′10″", "270°00′14″");
        Check("往测指标差 12″", Close(vf.IndexDiffSec, 12.0, 1e-9), vf.IndexDiffSec.ToString(Inv));
        Check("往测垂直角 +2″", Close(vf.VerticalAngleDeg * 3600.0, 2.0, 1e-9), (vf.VerticalAngleDeg * 3600.0).ToString(Inv));

        var vb = new VerticalObs("B", "A", "90°00′10″", "270°00′06″");
        Check("返测指标差 8″", Close(vb.IndexDiffSec, 8.0, 1e-9), vb.IndexDiffSec.ToString(Inv));
        Check("返测垂直角 -2″", Close(vb.VerticalAngleDeg * 3600.0, -2.0, 1e-9), (vb.VerticalAngleDeg * 3600.0).ToString(Inv));

        var d = new DistanceObs("A", "B", 100.0180, 100.0190, 100.0200, 100.0210);
        Check("距离平均值", Close(d.Mean, 100.0195, 1e-12), d.Mean.ToString(Inv));
        Check("距离极差 3 mm", Close(d.Max - d.Min, 0.003, 1e-12), (d.Max - d.Min).ToString(Inv));
        Check("相对中误差", Close(d.RelError, 0.003 / 100.0195, 1e-15), d.RelError.ToString(Inv));

        var edge = new Edge("A", "B", d, vf, vb);
        Check("往测高差", Close(edge.ForwardHeightM, 0.00097, 1e-6), edge.ForwardHeightM.ToString(Inv));
        Check("返测高差", Close(edge.BackHeightM, -0.00097, 1e-6), edge.BackHeightM.ToString(Inv));
        Check("对向较差", Close(edge.DiffMm, 0.0, 1e-6), edge.DiffMm.ToString(Inv));
        Check("对向较差限差", Close(edge.LimitMm, 12.65, 0.01), edge.LimitMm.ToString(Inv));

        var memoryLines = new[]
        {
            "# 注释行",
            "H A 1 B 0°00′00″ 180°00′00″",
            "",
            "H A 1 C 90°00′00″ 270°00′00″",
            "E A B 100.0180 100.0190 100.0200 100.0210 90°00′10″ 270°00′14″ 1.5 1.5 90°00′10″ 270°00′06″ 1.5 1.5"
        };
        var parsed = TxtDataReader.Parse(memoryLines, "自检");
        Check("文件解析 H 数量", parsed.Horizontals.Count == 2, parsed.Horizontals.Count.ToString(Inv));
        Check("文件解析 E 数量", parsed.Edges.Count == 1, parsed.Edges.Count.ToString(Inv));
        Check("文件 E 平均距离", Close(parsed.Edges[0].Distance.Mean, 100.0195, 1e-12), parsed.Edges[0].Distance.Mean.ToString(Inv));
        Check("文件 E 往测高差", Close(parsed.Edges[0].ForwardHeightM, 0.00097, 1e-6), parsed.Edges[0].ForwardHeightM.ToString(Inv));
        Check("文件 E 对向较差", Close(parsed.Edges[0].DiffMm, 0.0, 1e-6), parsed.Edges[0].DiffMm.ToString(Inv));

        bool badThrown = false;
        bool badHasLine = false;
        try
        {
            TxtDataReader.Parse(new[] { "H A 1 B 0°00′00″" }, "自检");
        }
        catch (FormatException ex)
        {
            badThrown = true;
            badHasLine = ex.Message.Contains("第 1 行", StringComparison.Ordinal);
        }
        Check("参数不足抛 FormatException", badThrown, "未抛出");
        Check("参数不足消息含行号", badHasLine, "缺少 第 1 行");

        var inlineLines = new[]
        {
            "H A 1 B 0°00′00″ 180°00′00″ # 行内注释",
            "E A B 100.0180 100.0190 100.0200 100.0210 90°00′10″ 270°00′14″ 1.5 1.5 90°00′10″ 270°00′06″ 1.5 1.5"
        };
        var inline = TxtDataReader.Parse(inlineLines, "自检");
        Check("行内注释 H 可解析", inline.Horizontals.Count == 1, inline.Horizontals.Count.ToString(Inv));

        if (failures.Count == 0)
        {
            Console.WriteLine("SELFTEST PASSED " + total + "/" + total);
            return 0;
        }

        Console.WriteLine("SELFTEST FAILED " + (total - failures.Count) + "/" + total);
        foreach (var f in failures) Console.WriteLine("  - " + f);
        return 1;
    }
}
