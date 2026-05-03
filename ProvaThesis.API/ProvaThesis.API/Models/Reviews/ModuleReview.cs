using System.Text.Json.Serialization;

namespace ProvaThesis.API.Models.Reviews;

public sealed class ModuleReview
{
    [JsonPropertyName("moduleName")]
    public string ModuleName { get; set; } = "";

    // If false, module is DTO-only/empty/non-analyzable. 0 scores allowed only in this case.
    [JsonPropertyName("isAnalyzable")]
    public bool IsAnalyzable { get; set; } = true;

    [JsonPropertyName("notAnalyzableReason")]
    public string NotAnalyzableReason { get; set; } = "";

    // DEDUCTION-BASED scoring (deterministic):
    // Start each category at 25 and deduct 5 points per triggered rule (unique).
    [JsonPropertyName("architectureDeductions")]
    public List<string> ArchitectureDeductions { get; set; } = [];

    [JsonPropertyName("securityDeductions")]
    public List<string> SecurityDeductions { get; set; } = [];

    [JsonPropertyName("codeQualityDeductions")]
    public List<string> CodeQualityDeductions { get; set; } = [];

    [JsonPropertyName("bestPracticesDeductions")]
    public List<string> BestPracticesDeductions { get; set; } = [];

    // Fixed rubric scores (0–25 each). overallRating must be their sum (0–100).
    [JsonPropertyName("architectureScore")]
    public int? ArchitectureScore { get; set; }

    [JsonPropertyName("securityScore")]
    public int? SecurityScore { get; set; }

    [JsonPropertyName("codeQualityScore")]
    public int? CodeQualityScore { get; set; }

    [JsonPropertyName("bestPracticesScore")]
    public int? BestPracticesScore { get; set; }

    [JsonPropertyName("goodPractices")]
    public List<string> GoodPractices { get; set; } = [];

    [JsonPropertyName("badPractices")]
    public List<string> BadPractices { get; set; } = [];

    [JsonPropertyName("recommendations")]
    public List<string> Recommendations { get; set; } = [];

    [JsonPropertyName("architectureAnalysis")]
    public ArchitectureAnalysis ArchitectureAnalysis { get; set; } = new();

    [JsonPropertyName("securityIssues")]
    public List<string> SecurityIssues { get; set; } = [];

    [JsonPropertyName("performanceIssues")]
    public List<string> PerformanceIssues { get; set; } = [];

    [JsonPropertyName("structureRating")]
    public int StructureRating { get; set; }

    [JsonPropertyName("overallRating")]
    public int OverallRating { get; set; }

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = "";
}

public sealed class ArchitectureAnalysis
{
    [JsonPropertyName("layering")]
    public string Layering { get; set; } = "";

    [JsonPropertyName("separationOfConcerns")]
    public string SeparationOfConcerns { get; set; } = "";

    [JsonPropertyName("coupling")]
    public string Coupling { get; set; } = "";
}

