# Scroll

A C# console app that collects posts from LinkedIn company pages, stores them in SQL Server and lets you compare engagement between pages.

## How it works

1. Opens each page from `links.txt` in the default browser.
2. Scrolls down smoothly for about 30 seconds.
3. Triggers a browser extension that saves the page as HTML.
4. Parses the HTML: text, age, reactions, comments and reposts.
5. Saves the posts to the database. Each post is identified by a hash of its text, so known posts are updated instead of duplicated.

## Requirements

- Windows
- .NET 10 SDK
- SQL Server LocalDB
- Firefox 121 or newer, set as the default browser
- A LinkedIn account with the interface set to Polish

## Setup

1. Create the database server:

   ```
   sqllocaldb create Scroll -s
   ```

   The database and table are created on the first run.

2. Open `about:debugging#/runtime/this-firefox` in Firefox, click **Load Temporary Add-on** and select `Plugin/manifest.json`. Repeat this after every browser restart.

3. Set Firefox to save files to Downloads without asking.

4. Add page addresses to `links.txt`, one per line:

   ```
   https://www.linkedin.com/company/example/posts/
   ```

## Usage

Run `dotnet run` in the folder with `Scroll.csproj`, or start the project from Visual Studio.

Keep Firefox in front and the cursor over the page. Don't use the computer while the program is running, because it sends key presses to the active window.

To view the results, connect to `(localdb)\Scroll` in SSMS:

```sql
SELECT * FROM ScrollPosts.dbo.Posts ORDER BY ApproxDate DESC;
```

## Project structure

| File | Purpose |
|---|---|
| `Program.cs` | Main flow |
| `SmoothScroller.cs` | Smooth page scrolling |
| `PostParser.cs` | Reads posts from HTML |
| `Post.cs` | Post data and hash |
| `PostDatabase.cs` | Saves posts to SQL Server |
| `Plugin/` | Browser extension that saves the page |

## Libraries

AngleSharp, Dapper, H.InputSimulator, Microsoft.Data.SqlClient

## Limitations

- Dates are estimates based on labels such as "2 tyg.", and some posts have no date.
- Shortened numbers such as "1,2 tys." are not read correctly.
- Only posts loaded while scrolling are collected.
- For shared posts, the original author is not recorded.
- Changes to LinkedIn's page layout can break the parser.

## Note on data

This is a university project. LinkedIn's terms prohibit automated data collection, so use it at your own risk. Collected posts may contain personal data and should not be published.