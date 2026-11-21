using ProvaThesis.API.Models.Entities;

namespace ProvaThesis.API.Services.Abstractions;

public interface IPromptBuilderService
{
    string BuildModulePrompt(string projectStructure, string moduleName,
        IReadOnlyList<ProjectSnippet> moduleSnippets);
}
