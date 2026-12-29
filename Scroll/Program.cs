using System.Text;

internal class Program
{
    private static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        PostDatabase.Initialize(); // creates the database shared by both parts

        await NewsRunner.RunAsync(); 
        LinkedInRunner.Run();        
    }
}
