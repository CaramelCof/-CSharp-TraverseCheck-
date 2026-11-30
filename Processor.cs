using System.Globalization;

namespace TraverseCheck;

public class Processor
{
    public const double TwoCLimitSec = 18.0;
    public const double RelErrorLimit = 1.0 / 7000.0;
    public const double TotalLengthLimitM = 1200.0;
    public const double AverageSideNominalM = 100.0;
    public const double AverageSideToleranceM = 20.0;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public List<HorizontalObs> Horizontals { get; }
    public List<DistanceObs> Distances { get; }
    public List<Edge> Edges { get; }

    public List<HorizontalResult> HorizontalResults { get; } = new List<HorizontalResult>();
    public List<DistanceResult> DistanceResults { get; } = new List<DistanceResult>();
    public List<CheckItem> Summary { get; } = new List<CheckItem>();

    public double TotalLengthM { get; private set; }
    public double AverageSideM { get; private set; }
    public double MaxTwoCDiffSec { get; private set; }
    public double MaxRelError { get; private set; }
    public double MaxHeightDiffMm { get; private set; }
    public double MinHeightLimitMm { get; private set; }
    public bool AllPass { get; private set; }

    public Processor(List<HorizontalObs> horizontals, List<DistanceObs> distances, List<Edge> edges)
    {
        Horizontals = horizontals;
        Distances = distances;
        Edges = edges;
    }

    public void Run()
    {
        CheckHorizontal();
        CheckDistance();
        CheckVertical();
        BuildSummary();
    }

    private void CheckHorizontal()
    {
        foreach (var group in Horizontals.GroupBy(x => new { x.Station, x.Round }))
        {
            var list = group.ToList();
            var zero = list.OrderBy(x => x.MeanReadingDeg).First();
            foreach (var obs in list)
            {
                obs.ReducedDeg = DmsUtil.Normalize360(obs.MeanReadingDeg - zero.MeanReadingDeg);
            }

            if (list.Count < 2)
            {
                HorizontalResults.Add(new HorizontalResult
                {
                    Station = group.Key.Station,
                    Round = group.Key.Round,
                    MaxTwoCDiffSec = double.NaN,
                    LimitSec = TwoCLimitSec,
                    Pass = true,
                    Skipped = true,
                    Note = "单方向不检核"
                });
                continue;
            }

            double diff = list.Max(x => x.TwoCSec) - list.Min(x => x.TwoCSec);
            HorizontalResults.Add(new HorizontalResult
            {
                Station = group.Key.Station,
                Round = group.Key.Round,
                MaxTwoCDiffSec = diff,
                LimitSec = TwoCLimitSec,
                Pass = diff <= TwoCLimitSec,
                Skipped = false,
                Note = string.Empty
            });

            if (diff > MaxTwoCDiffSec) MaxTwoCDiffSec = diff;
        }
    }

    private void CheckDistance()
    {
        foreach (var d in Distances)
        {
            int n = d.RelError > 0.0
                ? (int)Math.Round(1.0 / d.RelError, MidpointRounding.AwayFromZero)
                : 0;

            DistanceResults.Add(new DistanceResult
            {
                EdgeName = d.Name,
                MeanM = d.Mean,
                RelError = d.RelError,
                OneOverN = n,
                LimitText = "1/7000",
                Pass = d.RelError <= RelErrorLimit
            });

            if (d.RelError > MaxRelError) MaxRelError = d.RelError;
        }

        TotalLengthM = Distances.Sum(d => d.Mean);
        AverageSideM = Distances.Count > 0 ? TotalLengthM / Distances.Count : 0.0;
    }

    private void CheckVertical()
    {
        MinHeightLimitMm = double.MaxValue;
        foreach (var e in Edges)
        {
            if (e.DiffMm > MaxHeightDiffMm) MaxHeightDiffMm = e.DiffMm;
            if (e.LimitMm < MinHeightLimitMm) MinHeightLimitMm = e.LimitMm;
        }
        if (Edges.Count == 0) MinHeightLimitMm = 0.0;
    }

    private void BuildSummary()
    {
        bool totalPass = TotalLengthM <= TotalLengthLimitM;
        bool averagePass = Math.Abs(AverageSideM - AverageSideNominalM) <= AverageSideToleranceM;
        bool twoCPass = MaxTwoCDiffSec <= TwoCLimitSec;
        bool relPass = MaxRelError <= RelErrorLimit;
        bool heightPass = MaxHeightDiffMm <= MinHeightLimitMm;
        bool horizontalPass = HorizontalResults.Where(r => !r.Skipped).All(r => r.Pass);
        bool distancePass = DistanceResults.All(r => r.Pass);
        bool verticalPass = Edges.All(e => e.Pass);

        AllPass = totalPass && averagePass && twoCPass && relPass && heightPass
                  && horizontalPass && distancePass && verticalPass;

        Summary.Add(new CheckItem("导线总长度",
            TotalLengthM.ToString("F4", Inv) + " m", "≤1200 m", totalPass));
        Summary.Add(new CheckItem("平均边长",
            AverageSideM.ToString("F4", Inv) + " m", "≈100 m（±20%）", averagePass));
        Summary.Add(new CheckItem("最大一测回内2C互差",
            MaxTwoCDiffSec.ToString("F1", Inv) + "″", "≤18″", twoCPass));
        Summary.Add(new CheckItem("最大测距相对中误差",
            FormatRelative(MaxRelError), "≤1/7000", relPass));
        Summary.Add(new CheckItem("最大对向高差较差",
            MaxHeightDiffMm.ToString("F1", Inv) + " mm",
            "≤" + MinHeightLimitMm.ToString("F1", Inv) + " mm", heightPass));
        Summary.Add(new CheckItem("综合结论", "—", "—", AllPass));
    }

    public static string FormatRelative(double relError)
    {
        if (relError <= 0.0) return "—";
        int n = (int)Math.Round(1.0 / relError, MidpointRounding.AwayFromZero);
        return "1/" + n.ToString(Inv);
    }

    public class HorizontalResult
    {
        public string Station { get; init; } = string.Empty;
        public int Round { get; init; }
        public double MaxTwoCDiffSec { get; init; }
        public double LimitSec { get; init; }
        public bool Pass { get; init; }
        public bool Skipped { get; init; }
        public string Note { get; init; } = string.Empty;
    }

    public class DistanceResult
    {
        public string EdgeName { get; init; } = string.Empty;
        public double MeanM { get; init; }
        public double RelError { get; init; }
        public int OneOverN { get; init; }
        public string LimitText { get; init; } = string.Empty;
        public bool Pass { get; init; }
    }
}
