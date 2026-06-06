import { Component, Input } from '@angular/core';
import {
  AnalysisModule,
  cleanTextList,
  formatDeduction as formatDeductionCode,
  getModuleAverageScore,
} from '../../models/analysis.model';

@Component({
  selector: 'app-module-card',
  imports: [],
  templateUrl: './module-card.html',
  styleUrl: './module-card.css',
})
export class ModuleCard {
  @Input({ required: true }) module!: AnalysisModule;

  expanded = false;

  toggle(): void {
    this.expanded = !this.expanded;
  }

  averageScore(): number {
    return getModuleAverageScore(this.module);
  }

  cleanList(items: string[]): string[] {
    return cleanTextList(items);
  }

  formatDeduction(code: string): string {
    return formatDeductionCode(code);
  }

  hasArchitectureDetails(): boolean {
    const a = this.module.architectureAnalysis;
    return !!(a.layering?.trim() || a.separationOfConcerns?.trim() || a.coupling?.trim());
  }
}
