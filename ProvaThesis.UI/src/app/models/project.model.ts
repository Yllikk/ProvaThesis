export type ProjectStatus = 'Uploaded' | 'Analyzed' | 'Processing';

export interface ProjectSnippetSummary {
  id: number;
  moduleName: string;
  fileGroupName: string;
  createdAt: string;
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
  snippetCount: number;
  latestOverallScore?: number | null;
  snippets?: ProjectSnippetSummary[];
}

export interface ProjectListApiItem {
  id: number;
  userId: number;
  projectName: string;
  description: string | null;
  language: string | null;
  status: string;
  createdAt: string;
  lastAnalyzedAt: string | null;
  snippetCount: number;
  latestOverallScore: number | null;
}

export interface ProjectDetailApiItem extends ProjectListApiItem {
  snippets: ProjectSnippetSummary[];
}

export interface ProjectUploadApiResponse {
  id: number;
  projectName: string;
  createdAt: string;
  language: string | null;
  status: string;
  snippetCount: number;
}
