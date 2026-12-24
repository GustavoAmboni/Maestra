import { execSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { expect, it } from 'vitest';

it('packs every entry point and the licence', () => {
  const output = execSync('npm pack --dry-run --json', { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
  const [pack] = JSON.parse(output) as { files: { path: string }[] }[];

  expect(pack!.files.map((file) => file.path)).toEqual(
    expect.arrayContaining(['dist/index.js', 'dist/index.d.ts', 'dist/node.js', 'dist/node.d.ts', 'LICENSE']),
  );
}, 30_000);

it('ships the licence of the repository', () => {
  expect(readFileSync('LICENSE', 'utf8')).toBe(readFileSync('../../LICENSE', 'utf8'));
});
