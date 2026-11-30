namespace TraverseCheck;

public class CheckItem
{
    public string Name { get; }
    public string Computed { get; }
    public string Limit { get; }
    public bool Pass { get; }

    public CheckItem(string name, string computed, string limit, bool pass)
    {
        Name = name;
        Computed = computed;
        Limit = limit;
        Pass = pass;
    }
}
