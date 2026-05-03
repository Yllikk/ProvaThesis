namespace ProvaThesis.API.Services.Abstractions;

public interface IPromptBuilderService
{
    string BuildModulePrompt(string projectPath, string moduleName);
}

