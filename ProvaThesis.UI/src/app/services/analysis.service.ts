import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, throwError, timeout } from 'rxjs';
import { environment } from '../../environments/environment';
import { StoredProjectAnalysis, parseAiAnalysisResponse } from '../models/analysis.model';
import { Project } from '../models/project.model';
import { apiErrorMessage } from './api-error';
import { ProjectService } from './project.service';

export interface AnalyticsSummary {
  totalProjects: number;
  analysesCompleted: number;
  averageScore: number;
  recentActivity: { action: string; project: string; date: string }[];
  scoreTrend: { label: string; height: number; score: number }[];
}

@Injectable({
  providedIn: 'root',
})
export class AnalysisService {
  private readonly http = inject(HttpClient);
  private readonly projectService = inject(ProjectService);
  private readonly apiUrl = `${environment.apiBaseUrl}/projects`;

  getAnalysisByProjectId(projectId: string): Observable<StoredProjectAnalysis | null> {
    return this.http.get<unknown>(`${this.apiUrl}/${projectId}/analysis`).pipe(
      timeout(30_000),
      map((raw) => this.toStored(projectId, raw)),
      catchError((error) => {
        if (error instanceof HttpErrorResponse && error.status === 404) {
          return of(null);
        }
        return throwError(() => apiErrorMessage(error, 'Unable to load analysis.'));
      }),
    );
  }

  runAnalysis(projectId: string): Observable<StoredProjectAnalysis> {
    return this.http.post<unknown>(`${this.apiUrl}/${projectId}/review`, {}).pipe(
      timeout(300_000),
      map((raw) => {
        const stored = this.toStored(projectId, raw);
        if (!stored) {
          throw new Error('Analysis response was invalid.');
        }
        return stored;
      }),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to run analysis.'))),
    );
  }

  getAnalyticsSummary(): Observable<AnalyticsSummary> {
    return this.projectService.getAllProjects().pipe(
      map((projects) => {
        const analyzed = projects.filter((p) => p.status === 'Analyzed');
        return this.buildSummary(
          projects,
          analyzed.map((p) => ({
            projectId: p.id,
            projectName: p.projectName,
            overallScore: p.latestOverallScore ?? 0,
            analyzedAt: p.lastAnalyzedAt ?? p.createdAt,
          })),
        );
      }),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to load analytics.'))),
    );
  }

  private toStored(projectId: string, raw: unknown): StoredProjectAnalysis | null {
    const parsed = parseAiAnalysisResponse(raw);
    if (!parsed) {
      return null;
    }

    return {
      ...parsed,
      projectId,
      analyzedAt: new Date().toISOString(),
    };
  }

  private buildSummary(
    projects: Project[],
    analyses: { projectId: string; projectName: string; overallScore: number; analyzedAt: string }[],
  ): AnalyticsSummary {
    const totalScore = analyses.reduce((sum, item) => sum + item.overallScore, 0);
    const averageScore = analyses.length > 0 ? Math.round(totalScore / analyses.length) : 0;
    const analyzedProjects = projects.filter((p) => p.status === 'Analyzed');

    const recentActivity = [...projects]
      .sort((a, b) => Date.parse(b.lastAnalyzedAt ?? b.createdAt) - Date.parse(a.lastAnalyzedAt ?? a.createdAt))
      .slice(0, 6)
      .map((p) => ({
        action: p.status === 'Analyzed' ? 'Analysis completed' : 'Project uploaded',
        project: p.projectName,
        date: (p.lastAnalyzedAt ?? p.createdAt).split('T')[0],
      }));

    const scoreTrend = [...analyses]
      .sort((a, b) => Date.parse(a.analyzedAt) - Date.parse(b.analyzedAt))
      .slice(-6)
      .map((item) => ({
        label: item.projectName.length > 8 ? item.projectName.slice(0, 8) + '…' : item.projectName,
        score: item.overallScore,
        height: Math.max(12, Math.round((item.overallScore / 100) * 160)),
      }));

    return {
      totalProjects: projects.length,
      analysesCompleted: analyzedProjects.length,
      averageScore,
      recentActivity,
      scoreTrend,
    };
  }
}
