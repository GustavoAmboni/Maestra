using Maestro.Generated;
using Maestro.Photino;
using Photino.NET;

namespace Maestro.Sample;

static class Program
{
    [STAThread]
    static void Main()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        new PhotinoWindow()
            .SetTitle("Maestro sample")
            .SetSize(800, 600)
            .Center()
            .RegisterCustomSchemeHandler("app", (object sender, string scheme, string url, out string contentType) => Serve(root, url, out contentType))
            .UseMaestro(new Orchestrator(MaestroRoutes.Create(AppJson.Default)))
            .Load("app://localhost/index.html")
            .WaitForClose();
    }

    static Stream Serve(string root, string url, out string contentType)
    {
        var file = Path.GetFullPath(Path.Combine(root, new Uri(url).AbsolutePath.TrimStart('/')));
        if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
        {
            contentType = "text/plain";
            return new MemoryStream("Not found"u8.ToArray());
        }
        contentType = Path.GetExtension(file) switch
        {
            ".html" => "text/html",
            ".js" => "text/javascript",
            _ => "application/octet-stream",
        };
        return File.OpenRead(file);
    }
}
