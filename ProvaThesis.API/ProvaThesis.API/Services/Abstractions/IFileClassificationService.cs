using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Services.Abstractions;

public interface IFileClassificationService
{
    /// <summary>Classifies a code file and derives a module name from its file name.</summary>
    (CodeFileCategory Category, string FileTypeLabel, string ModuleName) Classify(string relativePath);
}
