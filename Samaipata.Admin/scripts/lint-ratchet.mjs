// Runs ESLint and compares the error count with lint-baseline.json.
import { ratchet, runCommand } from './ratchet.mjs';

const { stdout, output } = runCommand('npx', ['--no-install', 'eslint', '.', '--format', 'json']);

let results;
try {
  results = JSON.parse(stdout);
} catch {
  console.error(output);
  console.error('lint: could not parse ESLint JSON output.');
  process.exit(1);
}

const current = results.reduce((sum, file) => sum + file.errorCount, 0);

ratchet({ name: 'lint', baselineFile: 'lint-baseline.json', current });
