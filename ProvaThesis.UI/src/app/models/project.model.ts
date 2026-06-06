export type ProjectStatus = 'Uploaded' | 'Analyzed' | 'Processing';

export interface ProjectFile {
  name: string;
  size: number;
  type: string;
}

export interface Project {
  id: string;
  userId: string;
  projectName: string;
  description: string | null;
  language: string | null;
  status: ProjectStatus;
  createdAt: string;
  lastAnalyzedAt: string | null;
  files: ProjectFile[];
}
