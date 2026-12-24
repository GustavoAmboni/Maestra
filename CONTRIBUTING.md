# Contributing to Maestra

Thanks for your interest in Maestra! Anyone can open issues and pull requests. The maintainer reviews and merges every pull request.

The rules below are checked automatically on every pull request. If the **PR policy** check fails, its message tells you what to fix.

## Branch model

| Branch    | Produces                  | Accepts pull requests from |
|-----------|---------------------------|----------------------------|
| `develop` | alphas                    | work branches (see below), `release` (back-merge) |
| `release` | betas (release candidates) | `develop` (promotion), `spicyfix/*`, `main` (back-merge) |
| `main`    | stable releases (LTS)     | `release` (promotion), `hotfix/*` |

Nobody pushes to these branches directly; every change goes through a pull request. Most pull requests go to `develop`. `main` is the repository's default branch, so pick `develop` as the base when you open one.

## Workflow

1. Open an issue describing the bug or feature, or pick an existing one.
2. Create a branch from the right base, named after the issue (see below).
3. Make your change, with Conventional Commit messages and a changelog entry when needed. `dotnet test` needs the .NET 11 SDK and the .NET 10 runtime.
4. Open a pull request whose description contains `Closes #<issue>`.
5. The maintainer reviews it and merges it.

## Branch naming

`<type>/<issue-number>-<short-description>`, e.g. `feat/42-bridge-ipc`.

Use lowercase letters, digits and single hyphens. The number is the GitHub issue the branch works on.

| Type       | Base / target | Use it for |
|------------|---------------|------------|
| `feat`     | `develop`     | new functionality |
| `fix`      | `develop`     | bug fixes |
| `docs`     | `develop`     | documentation only |
| `chore`    | `develop`     | tooling, dependencies, housekeeping |
| `ci`       | `develop`     | workflows |
| `refactor` | `develop`     | code changes with no behaviour change |
| `test`     | `develop`     | tests only |
| `spicyfix` | `release`     | fixes for the current release candidate |
| `hotfix`   | `main`        | urgent fixes to the stable release |

## Linked issues

Every pull request from a work, `spicyfix` or `hotfix` branch must link the issue from its branch name. Put `Closes #42`, `Fixes #42` or `Resolves #42` in the description.

Merge commits use the pull request's title and description, so every merge commit carries the issue it fixes. The issue closes when that commit reaches `main`, so an issue stays open while its fix is only in an alpha or a beta.

Promotion and back-merge pull requests, from one main branch into another, don't need an issue.

## Commit messages

Follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/) in commit messages and pull request titles. The PR title becomes the merge commit's title. For example:

```
feat: add IPC bridge for window events
fix: handle null payload in invoke
docs: explain release tags
```

## Changelog

[`CHANGELOG.md`](CHANGELOG.md) follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and is written by hand.

Pull requests from `feat`, `fix`, `spicyfix` and `hotfix` branches must add an entry under `## [Unreleased]`, in the matching section: Added, Changed, Deprecated, Removed, Fixed or Security. Write it for users: say what changed, not how.

## Spicyfixes and hotfixes

- **Spicyfix:** branch from `release`, open the pull request into `release`. After it merges, open a back-merge pull request from `release` into `develop`.
- **Hotfix:** branch from `main`, open the pull request into `main`. After it merges, open back-merge pull requests from `main` into `release`, then from `release` into `develop`.

Back-merges keep a fix from coming back as a regression in the next release.

## Releases and tags

Versions follow [Semantic Versioning](https://semver.org/). The maintainer creates tags by hand:

| Channel | Branch    | Tag example      |
|---------|-----------|------------------|
| alpha   | `develop` | `v1.2.0-alpha.3` |
| beta    | `release` | `v1.2.0-beta.1`  |
| stable  | `main`    | `v1.2.0`         |

Changelog sections exist only for stable versions. On the `release` → `main` promotion pull request, rename `## [Unreleased]` to `## [X.Y.Z] - YYYY-MM-DD` and start a fresh `## [Unreleased]` above it. Only the latest stable release is supported.

## Merging

Pull requests are merged with merge commits; squash and rebase merges are disabled. Only the maintainer merges.

## AI-assisted contributions

AI-assisted contributions are welcome. Say in the pull request template whether you used AI tools, and which ones. You're responsible for the change either way.

## Code of Conduct and security

By taking part you agree to follow our [Code of Conduct](CODE_OF_CONDUCT.md). Report security vulnerabilities privately as described in [SECURITY.md](SECURITY.md), never in a public issue.
