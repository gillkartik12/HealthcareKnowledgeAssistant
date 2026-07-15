namespace HealthcareKnowledgeAssistant.Models;

public class AskRequest
{
    public string Question { get; set; } = "";
    public int TopK { get; set; } = 5;
    public double MinScore { get; set; } = 0.5;
    public bool IncludeContext { get; set; } = true;
    public string? Source { get; set; }
    public string? Department { get; set; }
    public string? DocumentType { get; set; }
    public List<ChatMessage> ChatHistory { get; set; } = new();
    public class ChatMessage
    {
        public string Question { get; set; } = "";
        public string Answer { get; set; } = "";
    }

}