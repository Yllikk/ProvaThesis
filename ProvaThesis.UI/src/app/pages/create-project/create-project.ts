import { Component, ElementRef, OnInit, ViewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { ProjectService } from '../../services/project.service';
import { ProjectFile } from '../../models/project.model';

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
  language = 'TypeScript';
  errorMessage = '';

  selectedFiles: ProjectFile[] = [];
  isDragging = false;

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;
  @ViewChild('folderInput') folderInput!: ElementRef<HTMLInputElement>;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private projectService: ProjectService,
    private authService: AuthService,
  ) {}

  ngOnInit(): void {
    this.projectId = this.route.snapshot.paramMap.get('id') ?? '';
    this.isEditMode = !!this.projectId;

    if (this.isEditMode) {
      const project = this.projectService.getProjectById(this.projectId);
      if (project) {
        this.name = project.projectName;
        this.description = project.description ?? '';
        this.language = project.language ?? 'TypeScript';
        this.selectedFiles = [...project.files];
      }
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
    if (event.dataTransfer?.files) {
      this.addFiles(event.dataTransfer.files);
    }
  }

  openFilePicker(event: Event): void {
    event.stopPropagation();
    this.fileInput?.nativeElement.click();
  }

  openFolderPicker(event: Event): void {
    event.stopPropagation();
    this.folderInput?.nativeElement.click();
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files) {
      this.addFiles(input.files);
      input.value = '';
    }
  }

  onFolderSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files) {
      this.addFiles(input.files);
      input.value = '';
    }
  }

  addFiles(fileList: FileList): void {
    const newFiles: ProjectFile[] = [];

    for (let i = 0; i < fileList.length; i++) {
      const file = fileList[i];
      newFiles.push({
        name: file.webkitRelativePath || file.name,
        size: file.size,
        type: file.type || 'application/octet-stream',
      });
    }

    this.selectedFiles = [...this.selectedFiles, ...newFiles];
    this.guessLanguage();
  }

  removeFile(index: number): void {
    this.selectedFiles = this.selectedFiles.filter((_, i) => i !== index);
  }

  clearFiles(): void {
    this.selectedFiles = [];
  }

  formatSize(bytes: number): string {
    if (bytes < 1024) return bytes + ' B';
    if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
    return (bytes / (1024 * 1024)).toFixed(1) + ' MB';
  }

  totalSize(): string {
    const total = this.selectedFiles.reduce((sum, f) => sum + f.size, 0);
    return this.formatSize(total);
  }

  guessLanguage(): void {
    const extensions: Record<string, string> = {
      ts: 'TypeScript',
      tsx: 'TypeScript',
      js: 'JavaScript',
      jsx: 'JavaScript',
      cs: 'C#',
      py: 'Python',
      java: 'Java',
    };

    for (const file of this.selectedFiles) {
      const ext = file.name.split('.').pop()?.toLowerCase() ?? '';
      if (extensions[ext]) {
        this.language = extensions[ext];
        return;
      }
    }
  }

  onSubmit(event: Event): void {
    event.preventDefault();
    this.errorMessage = '';

    if (!this.name.trim() || !this.description.trim()) {
      this.errorMessage = 'Please enter a project name and description.';
      return;
    }

    if (!this.isEditMode && this.selectedFiles.length === 0) {
      this.errorMessage = 'Please upload at least one file or folder from your computer.';
      return;
    }

    if (this.isEditMode) {
      this.projectService.updateProject(this.projectId, {
        projectName: this.name.trim(),
        description: this.description.trim(),
        language: this.language,
        files: this.selectedFiles,
      });
      this.router.navigate(['/projects', this.projectId]);
    } else {
      const user = this.authService.getCurrentUser();
      const newProject = this.projectService.createProject({
        projectName: this.name.trim(),
        description: this.description.trim(),
        language: this.language,
        userId: user?.id ?? '1',
        files: this.selectedFiles,
      });
      this.router.navigate(['/projects', newProject.id]);
    }
  }
}
