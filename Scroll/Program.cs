using System.Text;

internal class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Database.Create();

        if (args.Contains("linkedin"))
            LinkedInRunner.Run(); // takes over the keyboard and mouse, so only on request
        else
            await NewsRunner.RunAsync();
    }
}
