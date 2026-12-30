// `npm run build`: everything, from the orders to the published demo site and both packages.
import { mkdirSync, rmSync } from 'node:fs';
import { buildComponent, buildComponentTypes, buildDemos, buildReact } from './build-web.mjs';
import { root, run } from './run.mjs';

rmSync(`${root}artifacts`, { recursive: true, force: true });
mkdirSync(`${root}artifacts`);
run(process.execPath, ['data/generate.mjs']);

await buildComponent();
buildComponentTypes();
await buildReact();
await buildDemos();

// The npm packages.
run('npm', ['pack', '--workspaces', '--pack-destination', 'artifacts', '--silent']);
// The NuGet package, then the demo site with its Blazor WebAssembly app.
run('dotnet', ['pack', 'blazor/DataTable.Blazor/DataTable.Blazor.csproj', '-c', 'Release', '-o', 'artifacts', '-v', 'quiet']);
run('dotnet', ['publish', 'demo/server/DataTable.Demo.csproj', '-c', 'Release', '-o', 'artifacts/site', '-v', 'quiet']);
// The tests are built here too, so that what does not compile shows now.
run('dotnet', ['build', 'DataTable.slnx', '-v', 'quiet']);
