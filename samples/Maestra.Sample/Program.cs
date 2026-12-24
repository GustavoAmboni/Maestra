using Maestra.Generated;
using Maestra.Photino;
using Photino.NET;

namespace Maestra.Sample;

static class Program
{
    [STAThread]
    static void Main()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        if (!File.Exists(Path.Combine(root, "maestra", "index.js")))
        {
            Console.Error.WriteLine("Build the JS client first: npm ci --prefix clients/js && npm run build --prefix clients/js");
            Environment.Exit(1);
        }
        new PhotinoWindow()
            .SetTitle("Maestra sample")
            .SetSize(800, 600)
            .Center()
            .RegisterCustomSchemeHandler("app", (object sender, string scheme, string url, out string contentType) => Serve(root, url, out contentType))
            .UseMaestra(new Orchestrator(MaestraRoutes.Create(AppJson.Default)))
            .Load(new Uri("app://localhost/index.html"))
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
            ".css" => "text/css",
            ".svg" => "image/svg+xml",
            _ => "application/octet-stream",
        };
        return File.OpenRead(file);
    }
}
