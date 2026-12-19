const { test } = require('node:test');
const assert = require('node:assert/strict');
const { checkPolicy } = require('./pr-policy.js');

const pr = (overrides) => ({ base: 'develop', head: 'feat/42-bridge-ipc', sameRepo: true, body: 'Closes #42', changedFiles: ['CHANGELOG.md', 'src/a.cs'], ...overrides });

const passes = (input) => assert.deepEqual(checkPolicy(pr(input)), []);

const failsWith = (input, text) => {
  const errors = checkPolicy(pr(input));
  assert.ok(errors.length > 0, 'expected a failure');
  assert.ok(errors.some((e) => e.includes(text)), `expected "${text}" in: ${errors.join(' | ')}`);
};

test('feat into develop with issue and changelog passes', () => passes({}));

test('docs into develop needs no changelog', () => passes({ head: 'docs/7-readme', body: 'fixes #7', changedFiles: ['README.md'] }));

test('promotions pass from the same repo', () => {
  passes({ base: 'release', head: 'develop', body: '', changedFiles: [] });
  passes({ base: 'main', head: 'release', body: '', changedFiles: [] });
});

test('back-merges pass from the same repo', () => {
  passes({ base: 'develop', head: 'release', body: '', changedFiles: [] });
  passes({ base: 'release', head: 'main', body: '', changedFiles: [] });
});

test('spicyfix into release passes', () => passes({ base: 'release', head: 'spicyfix/9-rc-crash', body: 'Resolves #9', changedFiles: ['CHANGELOG.md'] }));

test('hotfix into main passes', () => passes({ base: 'main', head: 'hotfix/3-null-ref', body: 'Closes #3', changedFiles: ['CHANGELOG.md'] }));

test('disallowed sources fail', () => {
  failsWith({ base: 'main', head: 'develop', body: '' }, 'not allowed');
  failsWith({ base: 'develop', head: 'hotfix/3-x', body: 'Closes #3' }, 'not allowed');
  failsWith({ base: 'release', head: 'feat/1-x', body: 'Closes #1' }, 'not allowed');
});

test('branch-to-branch PR from a fork fails', () => failsWith({ base: 'release', head: 'develop', sameRepo: false, body: '' }, 'not allowed'));

test('fork message lists allowed sources', () => failsWith({ base: 'release', head: 'develop', sameRepo: false, body: '' }, 'spicyfix/<issue>-<description>'));

test('disallowed source message lists allowed sources', () => failsWith({ head: 'bad-name' }, 'release'));

test('malformed branch names fail with the expected format', () => {
  for (const head of ['feat/42-Bridge', 'feat/bridge', 'feat/42-x-', 'feature/42-x']) {
    failsWith({ head }, 'format');
  }
});

test('issue reference must match the branch number exactly', () => {
  failsWith({ body: 'Closes #420' }, '#42');
  failsWith({ body: 'Closes #43' }, '#42');
  failsWith({ body: '' }, '#42');
});

test('closing keyword is case-insensitive', () => passes({ body: 'CLOSES #42' }));

test('fix without changelog fails', () => failsWith({ head: 'fix/5-typo', body: 'Closes #5', changedFiles: ['src/a.cs'] }, 'CHANGELOG.md'));

test('unknown base branch fails', () => failsWith({ base: 'feature-x' }, 'not allowed'));
