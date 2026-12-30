// Runs a program for the build and the tests, in the root of the repository.
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

export const root = fileURLToPath(new URL('..', import.meta.url));

export function run(command, args, platform = process.platform) {
  // On Windows npm is a .cmd file, which only a shell starts. A shell cuts a path at its spaces,
  // so nothing else gets one.
  execFileSync(command, args, { cwd: root, stdio: 'inherit', shell: platform === 'win32' && command === 'npm' });
}
