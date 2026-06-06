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
  if (typeof m['moduleName'] !== 'string') return null;

  return {
    moduleName: m['moduleName'],
    isAnalyzable: m['isAnalyzable'] !== false,
    notAnalyzableReason: String(m['notAnalyzableReason'] ?? ''),
    architectureDeductions: asStringArray(m['architectureDeductions']),
    securityDeductions: asStringArray(m['securityDeductions']),
    codeQualityDeductions: asStringArray(m['codeQualityDeductions']),
    bestPracticesDeductions: asStringArray(m['bestPracticesDeductions']),
    architectureScore: asNumber(m['architectureScore']),
    securityScore: asNumber(m['securityScore']),
    codeQualityScore: asNumber(m['codeQualityScore']),
    bestPracticesScore: asNumber(m['bestPracticesScore']),
    goodPractices: asStringArray(m['goodPractices']),
    badPractices: asStringArray(m['badPractices']),
    recommendations: asStringArray(m['recommendations']),
    architectureAnalysis: normalizeArchitectureAnalysis(m['architectureAnalysis']),
    securityIssues: asStringArray(m['securityIssues']),
    performanceIssues: asStringArray(m['performanceIssues']),
    structureRating: asNumber(m['structureRating']),
    overallRating: asNumber(m['overallRating']),
    summary: String(m['summary'] ?? ''),
  };
}

/** Parse raw API JSON (or stored object) into the expected AI response shape */
export function parseAiAnalysisResponse(raw: unknown): AiAnalysisResponse | null {
  if (!raw || typeof raw !== 'object') return null;
  const data = raw as Record<string, unknown>;

  if (typeof data['projectName'] !== 'string') return null;
  if (typeof data['overallScore'] !== 'number') return null;
  if (!Array.isArray(data['modules'])) return null;

  const modules = data['modules']
    .map((item) => normalizeAnalysisModule(item))
    .filter((item): item is AnalysisModule => item !== null);

  if (modules.length === 0) return null;

  return {
    projectName: data['projectName'],
    overallScore: data['overallScore'],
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
