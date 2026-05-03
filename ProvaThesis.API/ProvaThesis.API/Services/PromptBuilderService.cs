using System.Text;
using ProvaThesis.API.Services.Abstractions;

namespace ProvaThesis.API.Services;

public sealed class PromptBuilderService : IPromptBuilderService
{
    private const string StructureRelativePath = "Structure/ProjectStructure.txt";

    private const string PromptTemplate =
"""
Role: senior software architect reviewer.

You MUST behave as a deterministic RULE-BASED engine.
You are NOT allowed to guess, generalize, or be subjective.

Your task is to analyze the provided module strictly based on visible code patterns.

----------------------------------------
PROJECT STRUCTURE:
{ProjectStructureContent}

MODULE NAME: {ModuleName}

--- CODE FILES ---
{CodeFiles}
----------------------------------------

STRICT EVALUATION RULES (MANDATORY):

1. SCORING SYSTEM (DETERMINISTIC)
- Start ALL scores at 25:
  architectureScore = 25
  securityScore = 25
  codeQualityScore = 25
  bestPracticesScore = 25

- For EACH UNIQUE deduction code found:
  subtract EXACTLY 5 points from its category

- DO NOT subtract twice for same code
- DO NOT invent new deduction codes

- Clamp each score between 0 and 25

2. FINAL CALCULATIONS (MANDATORY)
- overallRating = architectureScore + securityScore + codeQualityScore + bestPracticesScore
- structureRating = 2 * (architectureScore + codeQualityScore)

3. DEDUCTION CODES (ONLY THESE ARE ALLOWED)

Architecture:
- MISSING_SEPARATION_OF_CONCERNS
- TIGHT_COUPLING
- MISSING_DEPENDENCY_INJECTION
- UNCLEAR_LAYERING

Security:
- MISSING_INPUT_VALIDATION
- INSECURE_STORAGE
- MISSING_AUTHZ_AUTHN
- HARDCODED_SECRETS

Code Quality:
- LONG_METHODS_OR_GOD_CLASSES
- MAGIC_STRINGS_OR_NUMBERS
- DUPLICATED_LOGIC
- POOR_NAMING

Best Practices:
- MISSING_LOGGING
- MISSING_CONFIGURATION_USAGE
- MISSING_ERROR_HANDLING
- MISSING_VALIDATION_PATTERNS

4. STRICT DETECTION RULE
ONLY add a deduction if there is CLEAR EVIDENCE in the code.

If not clearly visible → DO NOT add it.

5. NO AI CREATIVITY
- DO NOT guess
- DO NOT assume
- DO NOT infer missing parts
- If unsure → DO NOTHING

----------------------------------------

OUTPUT RULES (VERY STRICT):

- Return ONLY valid JSON
- NO markdown
- NO explanations
- NO comments
- NO extra text

- ALL arrays MUST be present
- NEVER use null
- NEVER use placeholder text like "None" or " "

✔ If empty → return []

✔ If text field empty → return ""

----------------------------------------

SELF-VALIDATION BEFORE RETURN (MANDATORY):

1. Verify:
   score = 25 - (deductions_count * 5)

2. Verify:
   overallRating = sum of all 4 scores

3. Verify:
   structureRating = 2 * (architectureScore + codeQualityScore)

4. Verify:
   NO null values exist anywhere

5. If ANY rule is violated → REBUILD JSON

----------------------------------------

EDGE CASE:

If module is not analyzable:
- set "isAnalyzable": false
- provide reason
- all arrays = []
- all scores = 0

----------------------------------------

RETURN EXACT JSON STRUCTURE:

{
  "moduleName": "{ModuleName}",
  "isAnalyzable": true,
  "notAnalyzableReason": "",
  "architectureDeductions": [],
  "securityDeductions": [],
  "codeQualityDeductions": [],
  "bestPracticesDeductions": [],
  "architectureScore": 0,
  "securityScore": 0,
  "codeQualityScore": 0,
  "bestPracticesScore": 0,
  "goodPractices": [],
  "badPractices": [],
  "recommendations": [],
  "architectureAnalysis": {
    "layering": "",
    "separationOfConcerns": "",
    "coupling": ""
  },
  "securityIssues": [],
  "performanceIssues": [],
  "structureRating": 0,
  "overallRating": 0,
  "summary": ""
}
""";

    public string BuildModulePrompt(string projectPath, string moduleName)
    {
        if (string.IsNullOrWhiteSpace(projectPath))
        {
            throw new ArgumentException("Project path is required.", nameof(projectPath));
        }

        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new ArgumentException("Module name is required.", nameof(moduleName));
        }

        var structurePath = Path.Combine(projectPath, StructureRelativePath);
        var projectStructure = File.Exists(structurePath)
            ? File.ReadAllText(structurePath)
            : string.Empty;

        var moduleDir = Path.Combine(projectPath, moduleName);
        if (!Directory.Exists(moduleDir))
        {
            throw new DirectoryNotFoundException($"Module directory not found: {moduleDir}");
        }

        var codeFiles = BuildCodeFilesBlock(moduleDir);

        return PromptTemplate
            .Replace("{ProjectStructureContent}", projectStructure)
            .Replace("{ModuleName}", moduleName)
            .Replace("{CodeFiles}", codeFiles);
    }

    private static string BuildCodeFilesBlock(string moduleDir)
    {
        var sb = new StringBuilder(64 * 1024);
        var files = Directory.EnumerateFiles(moduleDir, "*.txt", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var path in files)
        {
            var name = Path.GetFileName(path);
            sb.AppendLine($"--- {name} ---");
            sb.AppendLine(File.ReadAllText(path));
            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }
}

