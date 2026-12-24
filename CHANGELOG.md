# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Contribution guidelines, community files and PR policy check.
- Project structure and shared contracts for the Maestra bridge.
- Compile-time routing for [Maestra] sections and [Cue] methods, with build errors for invalid routes.
- Orchestrator that routes front-end calls to C# cues, with concurrency and message-size limits.
- ipc:// transport over named pipes (Unix domain sockets on Linux and macOS) for hosts without a native web channel.
- Maestra.Photino: run a Maestra app in a cross-platform Photino window.
- @maestra/client: maestra.play(route, payload) over Photino or ipc://.
- Benchmarks for dispatch, transports and concurrency stress, with an allocation budget checked in tests.
- NuGet packages `Maestra` and `Maestra.Photino` (0.0.1-beta), with symbols, a README and source link, built locally with `dotnet pack`.
- `OrchestratorOptions.ErrorCode` turns your exceptions into your own error codes.
- Failed calls, unknown routes and calls that take 250 ms or more are logged when your services include logging. A failure that keeps repeating is logged once a second.
- Events: `MessageBridge.Emit(name, data)` in C# and `maestra.on(event, handler)` in `@maestra/client`.
- .NET 10 support in `Maestra` and `Maestra.Photino`.
- `@maestra/client` is attached to each GitHub release, with its licence file.

### Changed

- ipc:// answers many calls in flight on one connection over 10 times faster.
- **Breaking:** payloads follow your JSON context's settings. Numbers sent as strings are rejected. Names in the wrong case no longer match, which leaves the value null **without an error** unless your context uses the strict settings in the README. To keep the old behaviour, add `[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]`.
