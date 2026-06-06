import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { AnalysisService } from '../../services/analysis.service';
import { ProjectService } from '../../services/project.service';
import { User } from '../../models/user.model';

@Component({
  selector: 'app-profile',
  imports: [],
  templateUrl: './profile.html',
  styleUrl: './profile.css',
})
export class Profile implements OnInit {
  user: User | null = null;
  userInitial = 'U';
  projectCount = 0;
  analyticsCount = 0;
  averageScore = 0;

  constructor(
    private authService: AuthService,
    private projectService: ProjectService,
    private analysisService: AnalysisService,
    private router: Router,
  ) {}

  ngOnInit(): void {
    this.user = this.authService.getCurrentUser();
    if (this.user) {
      this.userInitial = this.user.fullName.charAt(0).toUpperCase();
    }

    const analytics = this.analysisService.getAnalyticsSummary();
    this.projectCount = analytics.totalProjects;
    this.analyticsCount = analytics.analysesCompleted;
    this.averageScore = analytics.averageScore;
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
