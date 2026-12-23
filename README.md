# Maestro

**Maestro is a framework for building multi-platform applications using the familiar and trusted .NET as the back-end.**

Write your front-end with the web frameworks you already know — Svelte, React, Vue, Next.js — and let .NET power everything behind it. Maestro provides the bridge between the two, so your front-end can talk directly to your C# back-end code.

Inspired by [Tauri](https://tauri.app/), Maestro brings the same idea to the .NET ecosystem.

## Why Maestro?

There is a huge gap in the .NET world: **a multi-platform desktop app with no sacrifices.**

The official answer, [.NET MAUI](https://learn.microsoft.com/dotnet/maui/what-is-maui), does not compile for Linux (see the [supported platforms](https://learn.microsoft.com/dotnet/maui/supported-platforms)). Developers who want to reach Windows, macOS *and* Linux with .NET are forced to give something up.

Maestro closes that gap:

- **Any web front-end** — Svelte, React, Vue, Next.js, or whatever you prefer.
- **.NET back-end** — your business logic stays in C#.
- **Front-end ↔ back-end bridge** — call into .NET directly from your UI code.
- **Truly multi-platform** — including Linux.

## Status

🚧 Early stage — the bridge works end to end; APIs may still change.

## Quick start

Back-end (C#):

```csharp
[Maestro]
public class UsersSection
{
    [Cue("fetch/user/{id}")]
    public User GetById(int id) => new(id, $"User {id}", $"user{id}@example.com");
}

[JsonSerializable(typeof(User))]
public partial class AppJson : JsonSerializerContext;

new PhotinoWindow()
    .UseMaestro(new Orchestrator(MaestroRoutes.Create(AppJson.Default)))
    .Load("app://localhost/index.html")
    .WaitForClose();
```

Front-end (any framework):

```typescript
import { maestro } from '@maestro/client';

const user = await maestro.play('fetch/user/42');
```

See `samples/Maestro.Sample` for a complete app.

## AI-assisted development

This project is developed with the assistance of AI tools (such as [Claude Code](https://claude.com/claude-code)).
## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Licensed under the [Apache License, Version 2.0](LICENSE).
