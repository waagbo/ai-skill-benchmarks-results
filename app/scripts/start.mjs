// `npm start`: the demo site that `npm run build` published, on http://localhost:5090.
import { spawn } from 'node:child_process';
import { existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const site = fileURLToPath(new URL('../artifacts/site/', import.meta.url));
if (!existsSync(`${site}DataTable.Demo.dll`)) {
  console.error('The demo site is not built. Run `npm run build` first.');
  process.exit(1);
}

const server = spawn('dotnet', ['DataTable.Demo.dll', '--urls', 'http://localhost:5090'], { cwd: site, stdio: 'inherit' });
for (const signal of ['SIGINT', 'SIGTERM']) process.on(signal, () => server.kill(signal));
server.on('exit', code => process.exit(code ?? 0));
