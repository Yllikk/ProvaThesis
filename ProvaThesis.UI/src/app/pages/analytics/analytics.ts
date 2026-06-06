import { Component, OnInit } from '@angular/core';
import { AnalysisService } from '../../services/analysis.service';

@Component({
  selector: 'app-analytics',
  imports: [],
  templateUrl: './analytics.html',
  styleUrl: './analytics.css',
})
export class Analytics implements OnInit {
  analytics = {
    totalProjects: 0,
    analysesCompleted: 0,
    averageScore: 0,
    recentActivity: [] as { action: string; project: string; date: string }[],
  };

  completionRate = 0;

  chartBars = [
    { label: 'Jan', height: 72 },
    { label: 'Feb', height: 95 },
    { label: 'Mar', height: 88 },
    { label: 'Apr', height: 110 },
    { label: 'May', height: 128 },
    { label: 'Jun', height: 140 },
  ];

  constructor(private analysisService: AnalysisService) {}

  ngOnInit(): void {
    this.analytics = this.analysisService.getAnalyticsSummary();
    if (this.analytics.totalProjects > 0) {
      this.completionRate = Math.round(
        (this.analytics.analysesCompleted / this.analytics.totalProjects) * 100,
      );
    }
  }
}
