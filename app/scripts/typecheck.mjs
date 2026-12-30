// `npm run typecheck`: all TypeScript and all C#. The React demo and the tests read the built
// declarations of the packages, so those are built first.
import { buildComponent, buildComponentTypes, buildDemos, buildReact } from './build-web.mjs';
import { run } from './run.mjs';

await buildComponent();
buildComponentTypes();
await buildReact();
await buildDemos();
run(process.execPath, ['node_modules/typescript/bin/tsc', '-p', 'tsconfig.json']);
run(process.execPath, ['data/generate.mjs']);
run('dotnet', ['build', 'DataTable.slnx', '-v', 'quiet']);
