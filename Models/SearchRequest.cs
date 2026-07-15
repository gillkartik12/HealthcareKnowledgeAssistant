namespace HealthcareKnowledgeAssistant.Models;

public class SearchRequest
{
    public string Question { get; set; } = "";
    public int TopK { get; set; } = 5;
    public double MinScore { get; set; } = 0.70;
    public string? Source { get; set; }

    public string? Department { get; set; }

    public string? DocumentType { get; set; }
}