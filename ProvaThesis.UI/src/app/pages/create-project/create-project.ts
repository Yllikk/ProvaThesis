import { Component, ElementRef, OnInit, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { ProjectService } from '../../services/project.service';

@Component({
  selector: 'app-create-project',
  imports: [FormsModule, RouterLink],
  templateUrl: './create-project.html',
  styleUrl: './create-project.css',
})
export class CreateProject implements OnInit {
  isEditMode = false;
  projectId = '';

  name = '';
  description = '';
  language = 'C#';
  errorMessage = '';
  isSubmitting = false;
  isLoading = false;

  selectedArchive: File | null = null;
  isDragging = false;

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private projectService: ProjectService,
  ) {}

  ngOnInit(): void {
    this.projectId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isEditMode = !!this.projectId;

    if (this.isEditMode) {
      this.isLoading = true;
      this.projectService.getProjectById(this.projectId).subscribe({
        next: (project) => {
          this.name = project.projectName;
          this.description = project.description ?? '';
          this.language = project.language ?? 'C#';
          this.isLoading = false;
        },
        error: (err: Error) => {
          this.errorMessage = err.message;
          this.isLoading = false;
        },
      });
    }
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = true;
  }

  onDragLeave(): void {
    this.isDragging = false;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    this.isDragging = false;
    const file = event.dataTransfer?.files?.[0];
    if (file) {
      this.setArchive(file);
    }
  }

  openFilePicker(event: Event): void {
    event.stopPropagation();
    this.fileInput?.nativeElement.click();
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (file) {
      this.setArchive(file);
    }
    input.value = '';
  }

  clearArchive(): void {
    this.selectedArchive = null;
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }

  private setArchive(file: File): void {
    const lower = file.name.toLowerCase();
    if (!lower.endsWith('.zip') && !lower.endsWith('.rar')) {
      this.errorMessage = 'Only .zip or .rar archives are supported.';
      this.selectedArchive = null;
      return;
    }
    this.errorMessage = '';
    this.selectedArchive = file;
    if (!this.name.trim()) {
      this.name = file.name.replace(/\.(zip|rar)$/i, '');
    }
  }

  onSubmit(event: Event): void {
    event.preventDefault();
    this.errorMessage = '';

    if (!this.name.trim()) {
      this.errorMessage = 'Please enter a project name.';
      return;
    }

    if (this.isEditMode) {
      this.isSubmitting = true;
      this.projectService
        .updateProject(this.projectId, {
          projectName: this.name.trim(),
          description: this.description.trim(),
          language: this.language,
        })
        .pipe(finalize(() => (this.isSubmitting = false)))
        .subscribe({
          next: (project) => void this.router.navigate(['/projects', project.id]),
          error: (err: Error) => {
            this.errorMessage = err.message;
          },
        });
      return;
    }

    if (!this.selectedArchive) {
      this.errorMessage = 'Please upload a .zip or .rar archive of your project.';
      return;
    }

    this.isSubmitting = true;
    this.projectService
      .uploadProject({
        file: this.selectedArchive,
        projectName: this.name.trim(),
        description: this.description.trim(),
        language: this.language,
      })
      .pipe(finalize(() => (this.isSubmitting = false)))
      .subscribe({
        next: (project) => void this.router.navigate(['/projects', project.id]),
        error: (err: Error) => {
          this.errorMessage = err.message;
        },
      });
  }
}
