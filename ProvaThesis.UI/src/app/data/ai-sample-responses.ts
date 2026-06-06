import { AiAnalysisResponse, parseAiAnalysisResponse } from '../models/analysis.model';
import movieAppRaw from './movie-app-api-response.json';

const parsed = parseAiAnalysisResponse(movieAppRaw);
if (!parsed) {
  throw new Error('movie-app-api-response.json does not match AiAnalysisResponse');
}

/** Real AI API sample — MovieApp.API_4 with all 17 modules */
export const MOVIE_APP_AI_RESPONSE: AiAnalysisResponse = parsed;

export function getMovieAppAiResponse(projectName: string): AiAnalysisResponse {
  return {
    ...MOVIE_APP_AI_RESPONSE,
    projectName,
  };
}

export function getGenericAiResponse(projectName: string): AiAnalysisResponse {
  const core = MOVIE_APP_AI_RESPONSE.modules[3];
  return {
    projectName,
    overallScore: 55 + Math.floor(Math.random() * 30),
    modules: [
      {
        ...core,
        moduleName: 'Main',
        summary: `Analysis completed for ${projectName}. Review module scores and recommendations below.`,
      },
    ],
  };
}
