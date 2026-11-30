namespace TraverseCheck;

public class VerticalObs
{
    public string Station { get; }
    public string Target { get; }
    public string LeftText { get; }
    public string RightText { get; }
    public double LeftDeg { get; }
    public double RightDeg { get; }
    public double InstrumentHeight { get; }
    public double TargetHeight { get; }

    public VerticalObs(string station, string target, string leftText, string rightText,
        double instrumentHeight = 1.5, double targetHeight = 1.5)
    {
        Station = station;
        Target = target;
        LeftText = leftText;
        RightText = rightText;
        LeftDeg = DmsUtil.Parse(leftText);
        RightDeg = DmsUtil.Parse(rightText);
        InstrumentHeight = instrumentHeight;
        TargetHeight = targetHeight;
    }

    public double IndexDiffSec => ((LeftDeg + RightDeg - 360.0) / 2.0) * 3600.0;

    public double VerticalAngleDeg => 90.0 - LeftDeg + IndexDiffSec / 3600.0;
}
