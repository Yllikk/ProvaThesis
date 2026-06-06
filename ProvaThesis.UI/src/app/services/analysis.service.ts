import { Injectable } from '@angular/core';
import { getGenericAiResponse, getMovieAppAiResponse } from '../data/ai-sample-responses';
import {
  AiAnalysisResponse,
  parseAiAnalysisResponse,
  StoredProjectAnalysis,
} from '../models/analysis.model';
import { ProjectService } from './project.service';

@Injectable({
  providedIn: 'root',
})
export class AnalysisService {
  /** v2 — stores parsed AI API responses (projectName, overallScore, modules[]) */
  private readonly storageKey = 'thesis_analyses_v2';

  constructor(private projectService: ProjectService) {}

  /**
   * Replace this with HttpClient when backend is connected:
   * POST /api/projects/{id}/analyze → AiAnalysisResponse
   */
  private requestAiAnalysis(projectName: string): AiAnalysisResponse {
    if (projectName.toLowerCase().includes('movie')) {
      return getMovieAppAiResponse(projectName);
    }
    return getGenericAiResponse(projectName);
  }

  private toStored(projectId: string, apiResponse: AiAnalysisResponse): StoredProjectAnalysis {
    return {
      ...apiResponse,
      projectId,
      analyzedAt: new Date().toISOString(),
    };
  }

  private normalizeStored(raw: unknown): StoredProjectAnalysis | null {
    if (!raw || typeof raw !== 'object') {
      return null;
    }

    const record = raw as Record<string, unknown>;
    const parsed = parseAiAnalysisResponse(raw);
    if (!parsed) {
      return null;
    }

    return {
      ...parsed,
      projectId: String(record['projectId'] ?? ''),
      analyzedAt: String(record['analyzedAt'] ?? new Date().toISOString()),
    };
  }

  private getAnalysesFromStorage(): StoredProjectAnalysis[] {
    const data = localStorage.getItem(this.storageKey);
    if (!data) {
      return this.getDefaultAnalyses();
    }

    const items = JSON.parse(data) as unknown[];
    const normalized = items
      .map((item) => this.normalizeStored(item))
      .filter((item): item is StoredProjectAnalysis => item !== null && item.projectId.length > 0);

    if (normalized.length === 0) {
      return this.getDefaultAnalyses();
    }

    return normalized;
  }

  private saveAnalyses(analyses: StoredProjectAnalysis[]): void {
    localStorage.setItem(this.storageKey, JSON.stringify(analyses));
  }

  private getDefaultAnalyses(): StoredProjectAnalysis[] {
    const defaults: StoredProjectAnalysis[] = [
      this.toStored('1', getMovieAppAiResponse('MovieApp.API_4')),
      this.toStored('2', getGenericAiResponse('Task Manager App')),
    ];
    this.saveAnalyses(defaults);
    return defaults;
  }

  getAnalysisByProjectId(projectId: string): StoredProjectAnalysis | null {
    return this.getAnalysesFromStorage().find((item) => item.projectId === projectId) ?? null;
  }

  runAnalysis(projectId: string): StoredProjectAnalysis {
    const project = this.projectService.getProjectById(projectId);
    const projectName = project?.projectName ?? 'Project';

    const apiResponse = this.requestAiAnalysis(projectName);
    return this.saveApiResponse(projectId, apiResponse)!;
  }

  /** Call this when the real API returns JSON */
  saveApiResponse(projectId: string, apiResponse: unknown): StoredProjectAnalysis | null {
    const parsed = parseAiAnalysisResponse(apiResponse);
    if (!parsed) {
      return null;
    }

    const stored = this.toStored(projectId, parsed);
    const analyses = this.getAnalysesFromStorage().filter((item) => item.projectId !== projectId);
    analyses.push(stored);
    this.saveAnalyses(analyses);

    this.projectService.updateProject(projectId, {
      status: 'Analyzed',
      lastAnalyzedAt: stored.analyzedAt,
    });

    return stored;
  }

  getAnalyticsSummary() {
    const projects = this.projectService.getAllProjects();
    const analyses = this.getAnalysesFromStorage();

    let totalScore = 0;
    for (const analysis of analyses) {
      totalScore += analysis.overallScore;
    }

    const averageScore = analyses.length > 0 ? Math.round(totalScore / analyses.length) : 0;
    const analyzedProjects = projects.filter((p) => p.status === 'Analyzed');

    return {
      totalProjects: projects.length,
      analysesCompleted: analyzedProjects.length,
      averageScore,
      recentActivity: projects.slice(0, 4).map((p) => ({
        action: p.status === 'Analyzed' ? 'Analysis completed' : 'Project uploaded',
        project: p.projectName,
        date: (p.lastAnalyzedAt ?? p.createdAt).split('T')[0],
      })),
    };
  }
}
