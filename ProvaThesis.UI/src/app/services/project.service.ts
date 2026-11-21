import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { BehaviorSubject, Observable, catchError, map, tap, throwError, timeout } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  Project,
  ProjectDetailApiItem,
  ProjectListApiItem,
  ProjectStatus,
  ProjectUploadApiResponse,
} from '../models/project.model';
import { apiErrorMessage } from './api-error';

@Injectable({
  providedIn: 'root',
})
export class ProjectService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.apiBaseUrl}/projects`;
  private readonly requestTimeoutMs = 120_000;
  private readonly projectsSubject = new BehaviorSubject<Project[] | null>(null);

  readonly projects$ = this.projectsSubject.asObservable();

  get cachedProjects(): Project[] {
    return this.projectsSubject.value ?? [];
  }

  getAllProjects(force = false): Observable<Project[]> {
    const cached = this.projectsSubject.value;
    if (!force && cached) {
      return new Observable((subscriber) => {
        subscriber.next(cached);
        subscriber.complete();
      });
    }

    return this.http.get<ProjectListApiItem[]>(this.apiUrl).pipe(
      timeout(30_000),
      map((items) => items.map((item) => this.mapListItem(item))),
      tap((projects) => this.projectsSubject.next(projects)),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to load projects.'))),
    );
  }

  refreshProjects(): Observable<Project[]> {
    return this.getAllProjects(true);
  }

  getProjectById(id: string): Observable<Project> {
    return this.http.get<ProjectDetailApiItem>(`${this.apiUrl}/${id}`).pipe(
      timeout(30_000),
      map((item) => this.mapDetailItem(item)),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to load project.'))),
    );
  }

  uploadProject(params: {
    file: File;
    projectName?: string;
    description?: string;
    language?: string;
  }): Observable<Project> {
    const form = new FormData();
    form.append('file', params.file, params.file.name);
    if (params.projectName?.trim()) {
      form.append('projectName', params.projectName.trim());
    }
    if (params.description?.trim()) {
      form.append('description', params.description.trim());
    }
    if (params.language?.trim()) {
      form.append('language', params.language.trim());
    }

    return this.http.post<ProjectUploadApiResponse>(`${this.apiUrl}/upload`, form).pipe(
      timeout(this.requestTimeoutMs),
      map((response) => ({
        id: String(response.id),
        userId: '',
        projectName: response.projectName,
        description: params.description?.trim() || null,
        language: response.language ?? params.language ?? null,
        status: this.asStatus(response.status),
        createdAt: response.createdAt,
        lastAnalyzedAt: null,
        snippetCount: response.snippetCount,
      })),
      tap((project) => this.prependProject(project)),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to upload project.'))),
    );
  }

  updateProject(
    id: string,
    updates: { projectName?: string; description?: string; language?: string },
  ): Observable<Project> {
    return this.http
      .put<ProjectDetailApiItem>(`${this.apiUrl}/${id}`, {
        projectName: updates.projectName ?? null,
        description: updates.description ?? null,
        language: updates.language ?? null,
      })
      .pipe(
        timeout(30_000),
        map((item) => this.mapDetailItem(item)),
        tap((project) => this.replaceProject(project)),
        catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to update project.'))),
      );
  }

  deleteProject(id: string): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`).pipe(
      timeout(30_000),
      tap(() => this.removeProject(id)),
      catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to delete project.'))),
    );
  }

  clearCache(): void {
    this.projectsSubject.next(null);
  }

  isAnalyzed(project: Project): boolean {
    return project.status === 'Analyzed';
  }

  private prependProject(project: Project): void {
    const current = this.projectsSubject.value ?? [];
    this.projectsSubject.next([project, ...current.filter((p) => p.id !== project.id)]);
  }

  private replaceProject(project: Project): void {
    const current = this.projectsSubject.value;
    if (!current) {
      this.projectsSubject.next([project]);
      return;
    }
    this.projectsSubject.next(current.map((p) => (p.id === project.id ? { ...p, ...project } : p)));
  }

  private removeProject(id: string): void {
    const current = this.projectsSubject.value;
    if (!current) {
      return;
    }
    this.projectsSubject.next(current.filter((p) => p.id !== id));
  }

  private mapListItem(item: ProjectListApiItem): Project {
    return {
      id: String(item.id),
      userId: String(item.userId),
      projectName: item.projectName,
      description: item.description,
      language: item.language,
      status: this.asStatus(item.status),
      createdAt: item.createdAt,
      lastAnalyzedAt: item.lastAnalyzedAt,
      snippetCount: item.snippetCount,
      latestOverallScore: item.latestOverallScore,
    };
  }

  private mapDetailItem(item: ProjectDetailApiItem): Project {
    return {
      ...this.mapListItem(item),
      snippets: item.snippets ?? [],
    };
  }

  private asStatus(value: string): ProjectStatus {
    if (value === 'Analyzed' || value === 'Processing' || value === 'Uploaded') {
      return value;
    }
    return 'Uploaded';
  }
}
