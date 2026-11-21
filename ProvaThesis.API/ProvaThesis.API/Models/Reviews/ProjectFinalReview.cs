using System.Text.Json.Serialization;

namespace ProvaThesis.API.Models.Reviews;

public sealed class ProjectFinalReview
{
    [JsonPropertyName("projectName")]
    public string ProjectName { get; set; } = "";

    [JsonPropertyName("overallScore")]
    public int OverallScore { get; set; }

    [JsonPropertyName("modules")]
    public List<ModuleReview> Modules { get; set; } = [];
}

