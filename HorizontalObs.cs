namespace TraverseCheck;

public class HorizontalObs
{
    public string Station { get; }
    public string Target { get; }
    public int Round { get; }
    public string LeftText { get; }
    public string RightText { get; }
    public double LeftDeg { get; }
    public double RightDeg { get; }
    public double ReducedDeg { get; set; }

    public HorizontalObs(string station, string target, int round, string leftText, string rightText)
    {
        Station = station;
        Target = target;
        Round = round;
        LeftText = leftText;
        RightText = rightText;
        LeftDeg = DmsUtil.Parse(leftText);
        RightDeg = DmsUtil.Parse(rightText);
    }

    public double RightNormalizedDeg => RightDeg >= 180.0 ? RightDeg - 180.0 : RightDeg + 180.0;

    public double TwoCSec => DmsUtil.Normalize180(LeftDeg - RightNormalizedDeg) * 3600.0;

    public double MeanReadingDeg => DmsUtil.Normalize360((LeftDeg + RightNormalizedDeg) / 2.0);
}
