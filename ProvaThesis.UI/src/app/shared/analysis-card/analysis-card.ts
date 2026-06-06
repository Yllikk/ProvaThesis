import { Component, Input, OnInit } from '@angular/core';
import {
  aggregateDimensionScores,
  collectAllRecommendations,
  StoredProjectAnalysis,
} from '../../models/analysis.model';
import { ModuleCard } from '../module-card/module-card';
import { ScoreCard } from '../score-card/score-card';

@Component({
  selector: 'app-analysis-card',
  imports: [ModuleCard, ScoreCard],
  templateUrl: './analysis-card.html',
  styleUrl: './analysis-card.css',
})
export class AnalysisCard implements OnInit {
  @Input({ required: true }) analysis!: StoredProjectAnalysis;

  dimensionScores = { architecture: 0, security: 0, codeQuality: 0, bestPractices: 0 };
  allRecommendations: string[] = [];

  ngOnInit(): void {
    this.dimensionScores = aggregateDimensionScores(this.analysis.modules);
    this.allRecommendations = collectAllRecommendations(this.analysis.modules);
  }

  formatDate(iso: string): string {
    return iso.split('T')[0];
  }
}
