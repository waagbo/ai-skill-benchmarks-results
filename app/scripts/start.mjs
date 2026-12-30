// Starts the demo site that `npm run build` published.
import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const site = fileURLToPath(new URL('../artifacts/site/', import.meta.url));
if (!existsSync(`${site}DemoSite.dll`)) {
  console.error('The demo site is not built yet. Run: npm run build');
  process.exit(1);
}

const server = spawn('dotnet', ['DemoSite.dll', '--urls', 'http://localhost:5090'], { cwd: site, stdio: 'inherit' });
for (const signal of ['SIGINT', 'SIGTERM', 'SIGHUP']) process.on(signal, () => server.kill(signal));
server.on('exit', (code, signal) => process.exit(code ?? (signal ? 0 : 1)));
