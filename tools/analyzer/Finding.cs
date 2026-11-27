namespace Sandspire.Analyzer;

public record Finding(string Path, int Line, string Declaration, string Metric, int Limit, int Actual)
{
    public string Key => $"{Path}|{Declaration}|{Metric}";
    public override string ToString() => $"{Path}:{Line}: {Declaration}: {Metric} limit {Limit}, actual {Actual}";
}

