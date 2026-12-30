// `npm test`: builds everything, then runs every test.
import { run } from './run.mjs';

const npm = (...args) => run('npm', args);

npm('run', 'build');
npm('run', 'test:unit');
npm('run', 'test:dotnet');
npm('run', 'test:e2e');
