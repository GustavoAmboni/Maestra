namespace Maestro.Tests.Sections;

public record User(int Id, string Name, string Email);

public record UpdateUser(string Name, string Email);

public enum Tone
{
    Calm,
    Loud,
}

[Maestro]
public class UsersSection
{
    [Cue("fetch/users")]
    public IEnumerable<User> GetAll() => [new(1, "Ana", "ana@example.com")];

    [Cue("fetch/user/{id}")]
    public User? GetById(int id) => id == 404 ? null : new(id, $"User {id}", $"user{id}@example.com");

    [Cue("fetch/user/me")]
    public User Me() => new(0, "me", "me@example.com");

    [Cue("update/user/{id}")]
    public User Update(int id, UpdateUser changes) => new(id, changes.Name, changes.Email);

    [Cue("async/user/{id}")]
    public async Task<User> GetAsync(int id)
    {
        await Task.Yield();
        return new(id, "async", "a@example.com");
    }

    [Cue("ping")]
    public void Ping()
    {
    }

    [Cue("boom")]
    public User Boom() => throw new InvalidOperationException("kaboom");

    [Cue("echo/{text}/{tone}/{key}")]
    public string Echo(string text, Tone tone, Guid key) => $"{text}|{tone}|{key}";
}
