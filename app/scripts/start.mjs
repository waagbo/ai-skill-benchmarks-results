// Starts the demo site that "npm run build" has built.
import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const site = fileURLToPath(new URL('../artifacts/site', import.meta.url));

if (!existsSync(`${site}/DemoSite.dll`)) {
  console.error('The demo site is not built. Run "npm run build" first.');
  process.exit(1);
}

const server = spawn('dotnet', [`${site}/DemoSite.dll`, '--contentRoot', site], { stdio: 'inherit' });

for (const signal of ['SIGINT', 'SIGTERM']) {
  process.on(signal, () => server.kill(signal));
}
server.on('exit', (code, signal) => process.exit(code ?? (signal ? 0 : 1)));
