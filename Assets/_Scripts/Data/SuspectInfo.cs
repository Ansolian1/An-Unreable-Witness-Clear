public readonly struct SuspectInfo
{
    public readonly int Id;
    public readonly string Name;
    public readonly bool HasGrounds;
    public SuspectInfo(int id, string name, bool hasGrounds)
    { Id = id; Name = name; HasGrounds = hasGrounds; }
}