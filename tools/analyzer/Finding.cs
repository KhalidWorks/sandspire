namespace Sandspire.Analyzer;

public record Finding((string Path, int Line) Location, string Declaration, string Metric, int Limit, int Actual)
{
    public string Path => Location.Path;
    public int Line => Location.Line;
    public string Key => $"{Path}|{Declaration}|{Metric}";
    public override string ToString() => $"{Path}:{Line}: {Declaration}: {Metric} limit {Limit}, actual {Actual}";
}

