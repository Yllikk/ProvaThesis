import { Injectable } from '@angular/core';
import { Project, ProjectFile, ProjectStatus } from '../models/project.model';

@Injectable({
  providedIn: 'root',
})
export class ProjectService {
  private readonly storageKey = 'thesis_projects_v2';

  private normalizeProject(raw: Record<string, unknown>): Project {
    const files = (raw['files'] as ProjectFile[]) ?? [];
    const status = this.resolveStatus(raw);

    return {
      id: String(raw['id'] ?? ''),
      userId: String(raw['userId'] ?? '1'),
      projectName: String(raw['projectName'] ?? raw['name'] ?? 'Untitled'),
      description: (raw['description'] as string) ?? null,
      language: (raw['language'] as string) ?? null,
      status,
      createdAt: String(raw['createdAt'] ?? new Date().toISOString()),
      lastAnalyzedAt: (raw['lastAnalyzedAt'] as string) ?? (raw['updatedAt'] as string) ?? null,
      files,
    };
  }

  private resolveStatus(raw: Record<string, unknown>): ProjectStatus {
    if (raw['status']) {
      return raw['status'] as ProjectStatus;
    }
    if (raw['hasAnalysis'] === true) {
      return 'Analyzed';
    }
    return 'Uploaded';
  }

  private getProjectsFromStorage(): Project[] {
    const data = localStorage.getItem(this.storageKey);
    if (!data) {
      return this.getDefaultProjects();
    }
    const projects = JSON.parse(data) as Record<string, unknown>[];
    return projects.map((p) => this.normalizeProject(p));
  }

  private saveProjects(projects: Project[]): void {
    localStorage.setItem(this.storageKey, JSON.stringify(projects));
  }

  private getDefaultProjects(): Project[] {
    const defaults: Project[] = [
      {
        id: '1',
        userId: '1',
        projectName: 'MovieApp.API_4',
        description: 'Movie recommendation REST API — sample with full AI analysis (17 modules).',
        language: 'C#',
        status: 'Analyzed',
        createdAt: '2026-01-10T10:00:00',
        lastAnalyzedAt: '2026-01-12T14:30:00',
        files: this.sampleFiles(24, 'cs'),
      },
      {
        id: '2',
        userId: '1',
        projectName: 'Task Manager App',
        description: 'Desktop task management application with SQLite.',
        language: 'C#',
        status: 'Analyzed',
        createdAt: '2026-01-15T09:00:00',
        lastAnalyzedAt: '2026-01-18T11:00:00',
        files: this.sampleFiles(15, 'cs'),
      },
      {
        id: '3',
        userId: '1',
        projectName: 'Weather Dashboard',
        description: 'Frontend dashboard using OpenWeather API.',
        language: 'JavaScript',
        status: 'Uploaded',
        createdAt: '2026-02-01T08:00:00',
        lastAnalyzedAt: null,
        files: this.sampleFiles(8, 'js'),
      },
    ];
    this.saveProjects(defaults);
    return defaults;
  }

  private sampleFiles(count: number, ext: string): ProjectFile[] {
    const names = ['Program', 'Controller', 'Service', 'Repository', 'Model', 'Dto', 'Config'];
    const files: ProjectFile[] = [];
    for (let i = 0; i < count; i++) {
      files.push({
        name: `${names[i % names.length]}${i > 6 ? i : ''}.${ext}`,
        size: 1200 + i * 340,
        type: 'text/plain',
      });
    }
    return files;
  }

  getAllProjects(): Project[] {
    return this.getProjectsFromStorage();
  }

  getProjectById(id: string): Project | undefined {
    return this.getProjectsFromStorage().find((project) => project.id === id);
  }

  createProject(
    project: Omit<Project, 'id' | 'createdAt' | 'lastAnalyzedAt' | 'status'> & { status?: ProjectStatus },
  ): Project {
    const projects = this.getProjectsFromStorage();
    const now = new Date().toISOString();
    const newProject: Project = {
      ...project,
      status: project.status ?? 'Uploaded',
      id: Date.now().toString(),
      createdAt: now,
      lastAnalyzedAt: null,
    };
    projects.push(newProject);
    this.saveProjects(projects);
    return newProject;
  }

  updateProject(id: string, updates: Partial<Project>): Project | null {
    const projects = this.getProjectsFromStorage();
    const index = projects.findIndex((project) => project.id === id);
    if (index === -1) {
      return null;
    }

    projects[index] = { ...projects[index], ...updates };
    this.saveProjects(projects);
    return projects[index];
  }

  deleteProject(id: string): boolean {
    const projects = this.getProjectsFromStorage().filter((project) => project.id !== id);
    this.saveProjects(projects);
    return true;
  }

  isAnalyzed(project: Project): boolean {
    return project.status === 'Analyzed';
  }
}
