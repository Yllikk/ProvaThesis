import { Component, OnDestroy, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { ProjectService } from '../../services/project.service';
import { Project } from '../../models/project.model';

@Component({
  selector: 'app-projects',
  imports: [RouterLink],
  templateUrl: './projects.html',
  styleUrl: './projects.css',
})
export class Projects implements OnInit, OnDestroy {
  projects: Project[] = [];
  errorMessage = '';
  private readonly destroy$ = new Subject<void>();

  constructor(private projectService: ProjectService) {}

  ngOnInit(): void {
    this.projectService.projects$.pipe(takeUntil(this.destroy$)).subscribe((projects) => {
      if (projects) {
        this.projects = projects;
      }
    });
    this.loadProjects();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadProjects(): void {
    this.errorMessage = '';
    this.projectService.getAllProjects().subscribe({
      next: (projects) => {
        this.projects = projects;
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
      },
    });
  }

  onDelete(projectId: string): void {
    if (!confirm('Delete this project and all uploaded files?')) {
      return;
    }

    this.projectService.deleteProject(projectId).subscribe({
      next: () => this.loadProjects(),
      error: (err: Error) => {
        this.errorMessage = err.message;
      },
    });
  }
}
