using System.Text.Json.Serialization;

namespace Maestro.Sample;

public record User(int Id, string Name, string Email);

[Maestro]
public class UsersSection
{
    [Cue("fetch/user/{id}")]
    public User GetById(int id) => new(id, $"User {id}", $"user{id}@example.com");
}

[JsonSerializable(typeof(User))]
public partial class AppJson : JsonSerializerContext;
