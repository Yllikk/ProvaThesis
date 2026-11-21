/**
 * Exact JSON shape returned by the backend AI analysis endpoint.
 * { projectName, overallScore, modules[] } — nothing else at the root.
 */
export interface AiAnalysisResponse {
  projectName: string;
  overallScore: number;
  modules: AnalysisModule[];
}

/** Client-side record linking API response to a project */
export interface StoredProjectAnalysis extends AiAnalysisResponse {
  projectId: string;
  analyzedAt: string;
}

export interface ArchitectureAnalysis {
  layering: string;
  separationOfConcerns: string;
  coupling: string;
}

export interface AnalysisModule {
  moduleName: string;
  isAnalyzable: boolean;
  notAnalyzableReason: string;
  architectureDeductions: string[];
  securityDeductions: string[];
  codeQualityDeductions: string[];
  bestPracticesDeductions: string[];
  architectureScore: number;
  securityScore: number;
  codeQualityScore: number;
  bestPracticesScore: number;
  goodPractices: string[];
  badPractices: string[];
  recommendations: string[];
  architectureAnalysis: ArchitectureAnalysis;
  securityIssues: string[];
  performanceIssues: string[];
  structureRating: number;
  overallRating: number;
  summary: string;
}

export interface DimensionScores {
  architecture: number;
  security: number;
  codeQuality: number;
  bestPractices: number;
}

export function cleanTextList(items: string[] | undefined): string[] {
  if (!items) return [];
  return items.filter((item) => item && item.trim() && item.trim() !== ' ');
}

export function getModuleAverageScore(module: AnalysisModule): number {
  return Math.round(
    (module.architectureScore +
      module.securityScore +
      module.codeQualityScore +
      module.bestPracticesScore) /
      4,
  );
}

export function formatDeduction(code: string): string {
  return code
    .toLowerCase()
    .split('_')
    .map((word) => word.charAt(0).toUpperCase() + word.slice(1))
    .join(' ');
}

function asStringArray(value: unknown): string[] {
  if (!Array.isArray(value)) return [];
  return value.map((item) => String(item));
}

function asNumber(value: unknown, fallback = 0): number {
  return typeof value === 'number' && !Number.isNaN(value) ? value : fallback;
}

function normalizeArchitectureAnalysis(value: unknown): ArchitectureAnalysis {
  if (!value || typeof value !== 'object') {
    return { layering: '', separationOfConcerns: '', coupling: '' };
  }
  const raw = value as Record<string, unknown>;
  return {
    layering: String(raw['layering'] ?? ''),
    separationOfConcerns: String(raw['separationOfConcerns'] ?? ''),
    coupling: String(raw['coupling'] ?? ''),
  };
}

export function normalizeAnalysisModule(raw: unknown): AnalysisModule | null {
  if (!raw || typeof raw !== 'object') return null;
  const m = raw as Record<string, unknown>;
  const moduleName = m['moduleName'] ?? m['ModuleName'];
  if (typeof moduleName !== 'string') return null;

  return {
    moduleName,
    isAnalyzable: (m['isAnalyzable'] ?? m['IsAnalyzable']) !== false,
    notAnalyzableReason: String(m['notAnalyzableReason'] ?? m['NotAnalyzableReason'] ?? ''),
    architectureDeductions: asStringArray(m['architectureDeductions'] ?? m['ArchitectureDeductions']),
    securityDeductions: asStringArray(m['securityDeductions'] ?? m['SecurityDeductions']),
    codeQualityDeductions: asStringArray(m['codeQualityDeductions'] ?? m['CodeQualityDeductions']),
    bestPracticesDeductions: asStringArray(m['bestPracticesDeductions'] ?? m['BestPracticesDeductions']),
    architectureScore: asNumber(m['architectureScore'] ?? m['ArchitectureScore']),
    securityScore: asNumber(m['securityScore'] ?? m['SecurityScore']),
    codeQualityScore: asNumber(m['codeQualityScore'] ?? m['CodeQualityScore']),
    bestPracticesScore: asNumber(m['bestPracticesScore'] ?? m['BestPracticesScore']),
    goodPractices: asStringArray(m['goodPractices'] ?? m['GoodPractices']),
    badPractices: asStringArray(m['badPractices'] ?? m['BadPractices']),
    recommendations: asStringArray(m['recommendations'] ?? m['Recommendations']),
    architectureAnalysis: normalizeArchitectureAnalysis(m['architectureAnalysis'] ?? m['ArchitectureAnalysis']),
    securityIssues: asStringArray(m['securityIssues'] ?? m['SecurityIssues']),
    performanceIssues: asStringArray(m['performanceIssues'] ?? m['PerformanceIssues']),
    structureRating: asNumber(m['structureRating'] ?? m['StructureRating']),
    overallRating: asNumber(m['overallRating'] ?? m['OverallRating']),
    summary: String(m['summary'] ?? m['Summary'] ?? ''),
  };
}

/** Parse raw API JSON (or stored object) into the expected AI response shape */
export function parseAiAnalysisResponse(raw: unknown): AiAnalysisResponse | null {
  if (!raw || typeof raw !== 'object') return null;
  const data = raw as Record<string, unknown>;

  const projectName = data['projectName'] ?? data['ProjectName'];
  const overallScore = data['overallScore'] ?? data['OverallScore'];
  const modulesRaw = data['modules'] ?? data['Modules'];

  if (typeof projectName !== 'string') return null;
  if (typeof overallScore !== 'number') return null;
  if (!Array.isArray(modulesRaw)) return null;

  const modules = modulesRaw
    .map((item) => normalizeAnalysisModule(item))
    .filter((item): item is AnalysisModule => item !== null);

  if (modules.length === 0) return null;

  return {
    projectName,
    overallScore,
    modules,
  };
}

export function aggregateDimensionScores(modules: AnalysisModule[]): DimensionScores {
  if (modules.length === 0) {
    return { architecture: 0, security: 0, codeQuality: 0, bestPractices: 0 };
  }

  const total = modules.reduce(
    (acc, mod) => ({
      architecture: acc.architecture + mod.architectureScore,
      security: acc.security + mod.securityScore,
      codeQuality: acc.codeQuality + mod.codeQualityScore,
      bestPractices: acc.bestPractices + mod.bestPracticesScore,
    }),
    { architecture: 0, security: 0, codeQuality: 0, bestPractices: 0 },
  );

  const count = modules.length;
  return {
    architecture: Math.round(total.architecture / count),
    security: Math.round(total.security / count),
    codeQuality: Math.round(total.codeQuality / count),
    bestPractices: Math.round(total.bestPractices / count),
  };
}

export function collectAllRecommendations(modules: AnalysisModule[]): string[] {
  const seen = new Set<string>();
  const results: string[] = [];
  for (const mod of modules) {
    for (const item of cleanTextList(mod.recommendations)) {
      if (!seen.has(item)) {
        seen.add(item);
        results.push(item);
      }
    }
  }
  return results;
}
