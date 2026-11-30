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

        var distances = MockData.BuildDistances();
        var edges = MockData.BuildEdges(distances);
        var horizontals = MockData.BuildHorizontals();

        var processor = new Processor(horizontals, distances, edges);
        processor.Run();

        var generator = new ReportGenerator(processor);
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
