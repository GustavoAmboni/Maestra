using System.Text;
using System.Text.Json;

namespace Maestra.Benchmarks;

public static class Requests
{
    public static readonly byte[] User = Encoding.UTF8.GetBytes("""{"id":1,"route":"bench/user/42"}""");
    public static readonly byte[] Slow = Encoding.UTF8.GetBytes("""{"id":1,"route":"bench/slow"}""");
    public static readonly byte[] SmallEcho = Echo(80);
    public static readonly byte[] LargeEcho = Echo(64 * 1024);

    static byte[] Echo(int textLength)
    {
        var payload = JsonSerializer.Serialize(new BenchPayload(new string('x', textLength), [1, 2, 3, 4, 5]), BenchJson.Default.BenchPayload);
        return Encoding.UTF8.GetBytes($$"""{"id":1,"route":"bench/echo","payload":{{payload}}}""");
    }
}
