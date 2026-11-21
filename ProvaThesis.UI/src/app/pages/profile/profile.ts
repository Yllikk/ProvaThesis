import { Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { AnalysisService } from '../../services/analysis.service';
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
  errorMessage = '';

  constructor(
    private authService: AuthService,
    private analysisService: AnalysisService,
    private router: Router,
  ) {}

  ngOnInit(): void {
    this.user = this.authService.getCurrentUser();
    if (this.user) {
      this.userInitial = this.user.fullName.charAt(0).toUpperCase() || 'U';
    }

    this.analysisService.getAnalyticsSummary().subscribe({
      next: (analytics) => {
        this.projectCount = analytics.totalProjects;
        this.analyticsCount = analytics.analysesCompleted;
        this.averageScore = analytics.averageScore;
      },
      error: (err: Error) => {
        this.errorMessage = err.message;
      },
    });
  }

  logout(): void {
    this.authService.logout();
    this.router.navigate(['/login']);
  }
}
