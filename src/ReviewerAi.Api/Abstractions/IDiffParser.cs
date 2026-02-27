namespace ReviewerAi.Api;

public interface IDiffParser
{
    ParsedDiff Parse(string rawDiff);
}
