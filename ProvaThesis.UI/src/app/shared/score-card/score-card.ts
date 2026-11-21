import { Component, Input } from '@angular/core';

@Component({
  selector: 'app-score-card',
  imports: [],
  templateUrl: './score-card.html',
  styleUrl: './score-card.css',
})
export class ScoreCard {
  @Input({ required: true }) label!: string;
  @Input({ required: true }) score!: number;
  @Input() icon = '★';
  @Input() color: 'blue' | 'green' | 'orange' | 'purple' = 'blue';
}
