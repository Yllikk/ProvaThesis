import { Component, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AnalysisService } from '../../services/analysis.service';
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

  analytics = {
    totalProjects: 0,
    analysesCompleted: 0,
    averageScore: 0,
    recentActivity: [] as { action: string; project: string; date: string }[],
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
      this.userName = user.fullName.split(' ')[0];
    }

    const hour = new Date().getHours();
    if (hour >= 12 && hour < 17) {
      this.greeting = 'afternoon';
    } else if (hour >= 17) {
      this.greeting = 'evening';
    }

    this.analytics = this.analysisService.getAnalyticsSummary();
    const allProjects = this.projectService.getAllProjects();
    this.recentProjects = allProjects.slice(0, 3);
    this.pendingCount = allProjects.filter((p) => p.status !== 'Analyzed').length;
  }
}
