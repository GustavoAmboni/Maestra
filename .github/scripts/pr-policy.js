const BRANCH_FORMAT = /^(feat|fix|docs|chore|ci|refactor|test|spicyfix|hotfix)\/[0-9]+-[a-z0-9]+(-[a-z0-9]+)*$/;

const BRANCH_SOURCES = {
  develop: ['release'],
  release: ['develop', 'main'],
  main: ['release'],
};

const WORK_TYPES = {
  develop: ['feat', 'fix', 'docs', 'chore', 'ci', 'refactor', 'test'],
  release: ['spicyfix'],
  main: ['hotfix'],
};

const CHANGELOG_TYPES = ['feat', 'fix', 'spicyfix', 'hotfix'];

const allowedSources = (base) => [...WORK_TYPES[base].map((t) => `${t}/<issue>-<description>`), ...BRANCH_SOURCES[base]].join(', ');

function checkPolicy({ base, head, sameRepo, body, changedFiles }) {
  if (!WORK_TYPES[base]) {
    return [`PRs into "${base}" are not allowed. Target develop, release or main.`];
  }

  if (BRANCH_SOURCES[base].includes(head)) {
    return sameRepo ? [] : [`"${head}" from a fork is not allowed into "${base}". Only this repository's own ${head} branch may be merged here. Open it from a <type>/<issue>-<description> branch instead. Allowed sources: ${allowedSources(base)}.`];
  }

  if (!head.includes('/')) {
    return [`Branch "${head}" is not allowed into "${base}". Allowed sources: ${allowedSources(base)}.`];
  }

  if (!BRANCH_FORMAT.test(head)) {
    return [`Branch "${head}" does not match the format <type>/<issue>-<description>, e.g. feat/42-bridge-ipc (lowercase letters, digits and single hyphens; type is one of feat, fix, docs, chore, ci, refactor, test, spicyfix, hotfix).`];
  }

  const [type, rest] = head.split('/');
  if (!WORK_TYPES[base].includes(type)) {
    return [`Branch "${head}" is not allowed into "${base}". Allowed sources: ${allowedSources(base)}.`];
  }

  const errors = [];
  const issue = rest.split('-')[0];
  const keyword = new RegExp(`\\b(close[sd]?|fix(e[sd])?|resolve[sd]?)\\s+#${issue}\\b`, 'i');
  if (!keyword.test(body || '')) {
    errors.push(`The PR description must link issue #${issue} from the branch name, e.g. "Closes #${issue}".`);
  }

  if (CHANGELOG_TYPES.includes(type) && !changedFiles.includes('CHANGELOG.md')) {
    errors.push(`${type} PRs must add an entry under [Unreleased] in CHANGELOG.md.`);
  }

  return errors;
}

module.exports = { checkPolicy };
