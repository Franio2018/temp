using System.Diagnostics;
using WindowsInput;

// Collects posts from LinkedIn pages using the browser and simulated key presses.
internal static class LinkedInRunner
{
    private static readonly Dictionary<string, Post> posts = new(); // key: hash of the text

    private static readonly string LinksPath = Path.Combine(AppContext.BaseDirectory, "LinkedIn", "links.txt");

    public static void Run()
    {
        PostDatabase.Initialize();

        var links = File.ReadAllLines(LinksPath)
            .Select(l => l.Trim())
            .Where(l => l != "")
            .Shuffle()
            .ToList();

        foreach (string link in links)
        {
            Console.WriteLine($"Processing link: {link}");
            Process.Start(new ProcessStartInfo { FileName = link, UseShellExecute = true });
            SmoothScroller.Run(TimeSpan.FromMinutes(0.5));

            if (SavePage())
            {
                ProcessLatestHtml(link);
                BrowserWindow.Activate();
                CloseTab();
                Thread.Sleep(1000);
            }
            else
            {
                Console.WriteLine($"No new file for: {link}");
                if (link == links[0])
                {
                    Console.WriteLine("Stopped, because the first page was not saved. Check that the extension is loaded in Firefox: about:debugging#/runtime/this-firefox");
                    return;
                }
            }
        }
    }

    private static bool SavePage()
    {
        DateTime since = DateTime.Now;
        BrowserWindow.Activate();
        PressSaveShortcut();
        return WaitForNewHtml(since, TimeSpan.FromSeconds(20));
    }

    private static void CloseTab() =>
        new InputSimulator().Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_W);

    private static void ProcessLatestHtml(string source)
    {
        posts.Clear();

        FileInfo? file = FindLatestHtml();
        if (file == null)
        {
            Console.WriteLine("No HTML file found.");
            return;
        }

        Console.WriteLine($"Processing file: {file.FullName}");

        string html = File.ReadAllText(file.FullName);
        foreach (Post post in PostParser.Parse(html, file.LastWriteTime))
        {
            post.Source = source;
            posts[post.Hash] = post; // same post again = updated, not duplicated
        }

        Console.WriteLine($"Holding {posts.Count} posts");
        foreach (Post post in posts.Values)
            Console.WriteLine(post);

        PostDatabase.Save(posts.Values);
        Console.WriteLine("Saved to database.");

        // A page without posts is kept, because it shows what went wrong
        if (posts.Count > 0) DeleteHtml(file);
    }

    private static void DeleteHtml(FileInfo file)
    {
        try
        {
            file.Delete();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Could not delete {file.Name}: {error.Message}");
        }
    }

    // Only files saved by the extension, because they are deleted afterwards
    private static FileInfo? FindLatestHtml()
    {
        string downloads = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        return new DirectoryInfo(downloads)
            .GetFiles("www.linkedin.com-*.html")
            .OrderByDescending(f => f.LastWriteTime)
            .FirstOrDefault();
    }

    private static bool WaitForNewHtml(DateTime since, TimeSpan timeout)
    {
        var timer = Stopwatch.StartNew();
        while (timer.Elapsed < timeout)
        {
            FileInfo? file = FindLatestHtml();
            if (file != null && file.LastWriteTime > since && file.Length > 0)
            {
                Thread.Sleep(500); // let the browser finish writing
                return true;
            }
            Thread.Sleep(250);
        }
        return false;
    }

    private static void PressSaveShortcut()
    {
        new InputSimulator().Keyboard.ModifiedKeyStroke(
            new[] { VirtualKeyCode.CONTROL, VirtualKeyCode.SHIFT },
            VirtualKeyCode.VK_U);
    }
}