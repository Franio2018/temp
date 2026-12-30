using System.Text;

internal class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Database.Initialize();

        await NewsRunner.RunAsync();

        // LinkedIn takes over the keyboard and mouse, so "news" skips it
        if (!args.Contains("news"))
            LinkedInRunner.Run();
    }
}
