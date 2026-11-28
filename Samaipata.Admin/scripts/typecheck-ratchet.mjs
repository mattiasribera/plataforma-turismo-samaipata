// Runs `tsc -b --noEmit` and compares the error count with typecheck-baseline.json.
import { ratchet, runCommand } from './ratchet.mjs';

const { status, output } = runCommand('npx', ['--no-install', 'tsc', '-b', '--noEmit']);
const current = (output.match(/error TS\d+:/g) ?? []).length;

if (status !== 0 && current === 0) {
  console.error(output);
  console.error('typecheck: tsc failed without reporting TS errors.');
  process.exit(1);
}

ratchet({ name: 'typecheck', baselineFile: 'typecheck-baseline.json', current });
