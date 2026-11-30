namespace TraverseCheck;

public class Edge
{
    public string From { get; }
    public string To { get; }
    public DistanceObs Distance { get; }
    public VerticalObs Forward { get; }
    public VerticalObs Back { get; }

    public Edge(string from, string to, DistanceObs distance, VerticalObs forward, VerticalObs back)
    {
        From = from;
        To = to;
        Distance = distance;
        Forward = forward;
        Back = back;
    }

    public string Name => From + "→" + To;

    public double ForwardHeightM =>
        Distance.Mean * Math.Tan(Forward.VerticalAngleDeg * Math.PI / 180.0)
        + Forward.InstrumentHeight - Forward.TargetHeight;

    public double BackHeightM =>
        Distance.Mean * Math.Tan(Back.VerticalAngleDeg * Math.PI / 180.0)
        + Back.InstrumentHeight - Back.TargetHeight;

    public double DiffMm => Math.Abs(ForwardHeightM + BackHeightM) * 1000.0;

    public double LimitMm => Math.Min(60.0, 40.0 * Math.Sqrt(Distance.Mean / 1000.0));

    public bool Pass => DiffMm <= LimitMm;
}
