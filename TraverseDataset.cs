namespace TraverseCheck;

public sealed class TraverseDataset
{
    public string SourceName { get; }
    public List<HorizontalObs> Horizontals { get; }
    public List<Edge> Edges { get; }
    public List<DistanceObs> Distances { get; }

    public TraverseDataset(string sourceName, List<HorizontalObs> horizontals, List<Edge> edges)
    {
        SourceName = sourceName;
        Horizontals = horizontals;
        Edges = edges;
        Distances = edges.Select(e => e.Distance).ToList();
    }
}
