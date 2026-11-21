import { Component, OnInit } from '@angular/core';
import { AnalysisService, AnalyticsSummary } from '../../services/analysis.service';

@Component({
  selector: 'app-analytics',
  imports: [],
  templateUrl: './analytics.html',
  styleUrl: './analytics.css',
})
export class Analytics implements OnInit {
  analytics: AnalyticsSummary = {
    totalProjects: 0,
    analysesCompleted: 0,
    averageScore: 0,
    recentActivity: [],
    scoreTrend: [],
  };

  completionRate = 0;
  isLoading = true;
  errorMessage = '';

  constructor(private analysisService: AnalysisService) {}

  ngOnInit(): void {
    this.analysisService.getAnalyticsSummary().subscribe({
      next: (summary) => {
        this.analytics = summary;
        this.completionRate =
          summary.totalProjects > 0
            ? Math.round((summary.analysesCompleted / summary.totalProjects) * 100)
            : 0;
        this.isLoading = false;
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
        this.isLoading = false;
      },
    });
  }
}
