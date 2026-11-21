import fs from 'fs';
import path from 'path';
import { fileURLToPath } from 'url';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const transcript = fs.readFileSync(
  path.join(
    process.env.USERPROFILE ?? '',
    '.cursor/projects/c-Users-yll-Desktop-SocialMediaDesign-ProvaThesis-ProvaThesis-UI/agent-transcripts/95f5b62e-aeec-4397-b56e-a7e77ef7ee69/95f5b62e-aeec-4397-b56e-a7e77ef7ee69.jsonl',
  ),
  'utf8',
);

const line = transcript.split('\n').find((l) => l.includes('MovieApp.API_4'));
if (!line) {
  console.error('Transcript line not found');
  process.exit(1);
}

const parsed = JSON.parse(line);
const text = parsed.message.content.find((c) => c.type === 'text')?.text ?? '';
const marker = 'returned like this "';
const startIdx = text.indexOf(marker);
if (startIdx === -1) {
  console.error('Marker not found');
  process.exit(1);
}

let jsonStart = text.indexOf('{', startIdx + marker.length);
let depth = 0;
let jsonEnd = -1;
for (let i = jsonStart; i < text.length; i++) {
  if (text[i] === '{') depth++;
  if (text[i] === '}') {
    depth--;
    if (depth === 0) {
      jsonEnd = i + 1;
      break;
    }
  }
}

const rawJson = text.slice(jsonStart, jsonEnd).replace(/\\"/g, '"').replace(/\\n/g, '\n');
const data = JSON.parse(rawJson);
const outPath = path.join(__dirname, '../src/app/data/movie-app-api-response.json');
fs.writeFileSync(outPath, JSON.stringify(data, null, 2));
console.log('Wrote', outPath, '- modules:', data.modules.length, 'score:', data.overallScore);
