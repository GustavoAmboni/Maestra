# Maestra

**Maestra is a framework for building multi-platform applications using the familiar and trusted .NET as the back-end.**

Write your front-end with the web frameworks you already know — Svelte, React, Vue, Next.js — and let .NET power everything behind it. Maestra provides the bridge between the two, so your front-end can talk directly to your C# back-end code.

Inspired by [Tauri](https://tauri.app/), Maestra brings the same idea to the .NET ecosystem.

## Why Maestra?

There is a huge gap in the .NET world: **a multi-platform desktop app with no sacrifices.**

The official answer, [.NET MAUI](https://learn.microsoft.com/dotnet/maui/what-is-maui), does not compile for Linux (see the [supported platforms](https://learn.microsoft.com/dotnet/maui/supported-platforms)). Developers who want to reach Windows, macOS *and* Linux with .NET are forced to give something up.

Maestra closes that gap:

- **Any web front-end** — Svelte, React, Vue, Next.js, or whatever you prefer.
- **.NET back-end** — your business logic stays in C#.
- **Front-end ↔ back-end bridge** — call into .NET directly from your UI code.
- **Truly multi-platform** — including Linux.

## Status

🚧 Early stage — the bridge works end to end; APIs may still change.

## Quick start

Maestra isn't on NuGet or npm yet. Each [release](https://github.com/GustavoAmboni/Maestra/releases) has the packages:

```bash
gh release download v0.0.3-beta -R GustavoAmboni/Maestra -p "*.nupkg" -D ./packages
dotnet new nugetconfig
dotnet nuget add source ./packages --name maestra --configfile nuget.config
dotnet add package Maestra.Photino --version 0.0.3-beta
npm install https://github.com/GustavoAmboni/Maestra/releases/download/v0.0.3-beta/maestra-client-0.0.3-beta.tgz
```

`Maestra.Photino` brings `Maestra` and its compile-time route generator with it. Your app can target .NET 10 or .NET 11.

Building this repository needs the .NET 11 SDK and Node.js; its tests also need the .NET 10 runtime.

To try the sample, clone the repository and run it:

```bash
npm ci --prefix clients/js
npm run build --prefix clients/js
dotnet run --project samples/Maestra.Sample
```

Back-end (C#), with the front-end served by its own dev server:

```csharp
using System.Text.Json.Serialization;
using Maestra;
using Maestra.Generated;
using Maestra.Photino;
using Photino.NET;

namespace MyApp;

public record User(int Id, string Name, string Email);

[Maestra]
public class UsersSection
{
    [Cue("fetch/user/{id}")]
    public User GetById(int id) => new(id, $"User {id}", $"user{id}@example.com");
}

[JsonSerializable(typeof(User))]
public partial class AppJson : JsonSerializerContext;

static class Program
{
    [STAThread]
    static void Main() =>
        new PhotinoWindow()
            .UseMaestra(new Orchestrator(MaestraRoutes.Create(AppJson.Default)))
            .Load(new Uri("http://localhost:5173"))
            .WaitForClose();
}
```

Front-end (any framework):

```typescript
import { maestra } from '@maestra/client';

type User = { id: number; name: string; email: string };

const user = await maestra.play<User>('fetch/user/42');
```

Good to know:

- Encode text you put in a route, as you would in a URL: `` `fetch/file/${encodeURIComponent(name)}` ``.
- Return a `Task` from cues that wait for files, databases or the network. A cue that blocks its thread slows down the others.
- Calls sent without waiting can run in any order. When order matters, `await` each `maestra.play` before the next. For input such as dragging or drawing, call `Orchestrator.HandleAsync` from your own message handler, one message at a time: cues start in the order you call it.
- To inject services, pass your `IServiceProvider` to the `Orchestrator`. Each call gets its own section and its own service scope.
- Register logging in that same `IServiceProvider` and Maestra logs failed calls and calls that take 250 ms or more. A failure that keeps repeating is logged once a second, with how many repeats were left out. Payloads are never logged. Routes are, with the values in them, and so are the exceptions your cues throw.
- Maestra uses your JSON context's settings. To reject payloads with missing or unknown names, add `[JsonSourceGenerationOptions(UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, RespectRequiredConstructorParameters = true)]` to it.
- To send your own error codes, throw `MaestraException`, or map exceptions in one place: `new OrchestratorOptions { ErrorCode = e => e is FileNotFoundException ? "file_missing" : null }`. The front-end reads it as `error.code`.

[`samples/Maestra.Sample`](samples/Maestra.Sample) shows how to serve built front-end files without a dev server.

### Events

The back-end can push events to the page through the `MessageBridge`:

```csharp
var bridge = new MessageBridge(orchestrator, channel, AppJson.Default);
bridge.Emit("export.progress", new Progress(40));
```

```typescript
const stop = maestra.on<{ percent: number }>('export.progress', ({ percent }) => show(percent));
```

Register the data's type in your JSON context, as you do for cues. `channel` is your `IMaestraChannel`. In a Photino window, use `new PhotinoChannel(window)` and this bridge instead of `UseMaestra`; events then wait until the page has made its first `maestra.play` call. Events don't travel over `ipc://` yet.

## AI-assisted development

This project is developed with the assistance of AI tools (such as [Claude Code](https://claude.com/claude-code)).
## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Licensed under the [Apache License, Version 2.0](LICENSE).
