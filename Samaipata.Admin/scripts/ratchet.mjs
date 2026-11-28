// Shared error-count ratchet: fails when the current count exceeds the
// committed baseline, and asks for the baseline to be lowered when it drops.
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';

export function runCommand(command, args) {
  const result = spawnSync(command, args, {
    encoding: 'utf8',
    shell: process.platform === 'win32',
    maxBuffer: 64 * 1024 * 1024,
  });
  if (result.error) {
    throw result.error;
  }
  const stdout = result.stdout ?? '';
  const stderr = result.stderr ?? '';
  return { status: result.status, stdout, stderr, output: `${stdout}${stderr}` };
}

export function ratchet({ name, baselineFile, current }) {
  const baselineUrl = new URL(`../${baselineFile}`, import.meta.url);
  const baseline = JSON.parse(readFileSync(baselineUrl, 'utf8')).errors;

  if (!Number.isInteger(baseline) || baseline < 0) {
    console.error(`${name}: ${baselineFile} must contain { "errors": <non-negative integer> }.`);
    process.exit(1);
  }

  console.log(`${name}: ${current} error(s), baseline ${baseline}.`);

  if (current > baseline) {
    console.error(`${name}: error count increased by ${current - baseline}. Fix the new errors before merging.`);
    process.exit(1);
  }

  if (current < baseline) {
    console.log(`${name}: error count dropped. Lower "errors" in ${baselineFile} to ${current} to lock in the progress.`);
  }
}
