import { Component, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AnalysisService, AnalyticsSummary } from '../../services/analysis.service';
import { AuthService } from '../../services/auth.service';
import { ProjectService } from '../../services/project.service';
import { Project } from '../../models/project.model';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  userName = 'there';
  greeting = 'morning';
  pendingCount = 0;
  isLoading = true;
  errorMessage = '';

  analytics: AnalyticsSummary = {
    totalProjects: 0,
    analysesCompleted: 0,
    averageScore: 0,
    recentActivity: [],
    scoreTrend: [],
  };

  recentProjects: Project[] = [];

  constructor(
    private projectService: ProjectService,
    private analysisService: AnalysisService,
    private authService: AuthService,
  ) {}

  ngOnInit(): void {
    const user = this.authService.getCurrentUser();
    if (user) {
      this.userName = user.fullName.split(' ')[0] || 'there';
    }

    const hour = new Date().getHours();
    if (hour >= 12 && hour < 17) {
      this.greeting = 'afternoon';
    } else if (hour >= 17) {
      this.greeting = 'evening';
    }

    this.projectService.getAllProjects().subscribe({
      next: (projects) => {
        this.recentProjects = projects.slice(0, 3);
        this.pendingCount = projects.filter((p) => p.status !== 'Analyzed').length;
        this.analysisService.getAnalyticsSummary().subscribe({
          next: (summary) => {
            this.analytics = summary;
            this.isLoading = false;
          },
          error: (err: Error) => {
            this.errorMessage = err.message;
            this.isLoading = false;
          },
        });
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
        this.isLoading = false;
      },
    });
  }
}
