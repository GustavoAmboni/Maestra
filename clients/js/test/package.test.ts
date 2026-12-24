import { execSync } from 'node:child_process';
import { expect, it } from 'vitest';

it('packs every entry point', () => {
  const output = execSync('npm pack --dry-run --json', { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] });
  const [pack] = JSON.parse(output) as { files: { path: string }[] }[];

  expect(pack!.files.map((file) => file.path)).toEqual(
    expect.arrayContaining(['dist/index.js', 'dist/index.d.ts', 'dist/node.js', 'dist/node.d.ts']),
  );
}, 30_000);
