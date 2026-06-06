import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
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
  isAnalyzing = false;

  constructor(
    private route: ActivatedRoute,
    private projectService: ProjectService,
    private analysisService: AnalysisService,
  ) {}

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id') ?? '';
    this.project = this.projectService.getProjectById(id);
    if (this.project) {
      this.analysis = this.analysisService.getAnalysisByProjectId(this.project.id);
    }
  }

  isAnalyzed(): boolean {
    return this.project ? this.projectService.isAnalyzed(this.project) : false;
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }

  formatDate(iso: string | null): string {
    if (!iso) return '—';
    return iso.split('T')[0];
  }

  runAnalysis(): void {
    if (!this.project || this.isAnalyzing) {
      return;
    }

    if (this.project.files.length === 0) {
      return;
    }

    this.isAnalyzing = true;
    this.projectService.updateProject(this.project.id, { status: 'Processing' });
    this.project = this.projectService.getProjectById(this.project.id);

    setTimeout(() => {
      this.analysis = this.analysisService.runAnalysis(this.project!.id);
      this.project = this.projectService.getProjectById(this.project!.id);
      this.isAnalyzing = false;
    }, 2000);
  }
}
