import { test } from 'node:test';
import assert from 'node:assert/strict';
import { run } from '../../scripts/run.mjs';

// The build starts Node by its full path, which on Windows is in `C:\Program Files`.
test('on Windows too, a path with a space in it stays one piece', () => {
  const exitUnlessWhole = 'process.exit(process.argv[1] === "Program Files" ? 0 : 1)';
  assert.doesNotThrow(() => run(process.execPath, ['-e', exitUnlessWhole, 'Program Files'], 'win32'));
});
