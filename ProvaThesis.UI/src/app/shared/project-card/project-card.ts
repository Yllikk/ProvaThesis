import { Component, EventEmitter, Input, Output } from '@angular/core';
import { Router } from '@angular/router';
import { Project } from '../../models/project.model';

@Component({
  selector: 'app-project-card',
  imports: [],
  templateUrl: './project-card.html',
  styleUrl: './project-card.css',
})
export class ProjectCard {
  @Input({ required: true }) project!: Project;
  @Input() showActions = true;
  @Output() deleted = new EventEmitter<string>();

  constructor(private router: Router) {}

  viewProject(): void {
    this.router.navigate(['/projects', this.project.id]);
  }

  editProject(): void {
    this.router.navigate(['/projects', this.project.id, 'edit']);
  }

  deleteProject(): void {
    if (confirm('Are you sure you want to delete this project?')) {
      this.deleted.emit(this.project.id);
    }
  }
}
