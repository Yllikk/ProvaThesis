import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AnalysisCard } from '../../shared/analysis-card/analysis-card';
import { AnalysisService } from '../../services/analysis.service';
import { ProjectService } from '../../services/project.service';
import { Project } from '../../models/project.model';
import { StoredProjectAnalysis } from '../../models/analysis.model';

@Component({
  selector: 'app-project-details',
  imports: [RouterLink, AnalysisCard],
  templateUrl: './project-details.html',
  styleUrl: './project-details.css',
})
export class ProjectDetails implements OnInit {
  project: Project | undefined;
  analysis: StoredProjectAnalysis | null = null;
  isLoading = true;
  isAnalyzing = false;
  errorMessage = '';

  constructor(
    private route: ActivatedRoute,
    private projectService: ProjectService,
    private analysisService: AnalysisService,
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    if (!id) {
      this.isLoading = false;
      return;
    }

    forkJoin({
      project: this.projectService.getProjectById(id),
      analysis: this.analysisService.getAnalysisByProjectId(id).pipe(catchError(() => of(null))),
    }).subscribe({
      next: ({ project, analysis }) => {
        this.project = project;
        this.analysis = analysis;
        this.isLoading = false;
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
        this.isLoading = false;
      },
    });
  }

  isAnalyzed(): boolean {
    return this.project ? this.projectService.isAnalyzed(this.project) : false;
  }

  formatDate(iso: string | null): string {
    if (!iso) return '—';
    return iso.split('T')[0];
  }

  runAnalysis(): void {
    if (!this.project || this.isAnalyzing) {
      return;
    }

    if ((this.project.snippetCount ?? 0) === 0) {
      this.errorMessage = 'This project has no indexed snippets to analyze.';
      return;
    }

    this.isAnalyzing = true;
    this.errorMessage = '';
    this.project = { ...this.project, status: 'Processing' };

    this.analysisService.runAnalysis(this.project.id).subscribe({
      next: (analysis) => {
        this.analysis = analysis;
        this.project = {
          ...this.project!,
          status: 'Analyzed',
          lastAnalyzedAt: analysis.analyzedAt,
          latestOverallScore: analysis.overallScore,
        };
        this.isAnalyzing = false;
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
        this.project = { ...this.project!, status: 'Uploaded' };
        this.isAnalyzing = false;
      },
    });
  }
}
