# Scroll

A C# console app that collects information about companies and stores it in SQL Server, and a small web app that shows it. The collector has two parts:

- **LTR:** changes in the Polish company register (KRS) and articles from RSS feeds.
- **LinkedIn:** posts from company pages, so you can compare engagement between pages.

## How it works

Each run starts with LTR and then moves on to LinkedIn, which takes over the keyboard and mouse. LTR can also run alone.

### LTR

1. Downloads the current KRS extract of each company and compares it with the previous one. The first run only saves a starting point.
2. Reads the RSS feeds and keeps articles that mention a company by name (also inflected), KRS or NIP.
3. Assigns an event type, such as `upadłość` or `kontrakt`, and marks critical ones.
4. Saves new items to the database. An error in one source doesn't stop the others.

### LinkedIn

1. Opens each page from `links.txt` in the default browser.
2. Scrolls down smoothly for about 30 seconds.
3. Triggers a browser extension that saves the page as HTML.
4. Parses the HTML: text, age, reactions, comments and reposts. The HTML file is deleted once its posts are in the database.
5. Saves the posts to the database. Each post is identified by a hash of its text, so known posts are updated instead of duplicated.

## Installation

You need Windows and a LinkedIn account with the interface set to Polish.

1. Install the .NET 10 SDK and Firefox, then set Firefox as the default browser:

   ```
   winget install Microsoft.DotNet.SDK.10
   winget install Mozilla.Firefox.pl
   ```

2. Install SQL Server LocalDB: download [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads), choose **Download Media** in the installer and then **LocalDB**.

3. Create the database server and start it:

   ```
   sqllocaldb create Scroll -s
   ```

4. Download the project:

   ```
   git clone https://github.com/Franio2018/temp.git Scroll
   cd Scroll
   ```

5. Set Firefox to save files to Downloads without asking, and log in to LinkedIn.

6. Open `about:debugging#/runtime/this-firefox` in Firefox, click **Load Temporary Add-on** and select `Scroll/LinkedIn/Plugin/manifest.json`. Repeat this after every browser restart.

7. Check the installation. This collects only KRS and RSS, and creates the database:

   ```
   cd Scroll
   dotnet run -- news
   ```

### What to collect

These files are in the `Scroll` project folder:

- `LinkedIn/links.txt`: LinkedIn pages, one address per line, such as `https://www.linkedin.com/company/example/posts/`.
- `LTR/feeds.txt`: RSS feeds, one address per line.
- `LTR/firmy.json`: companies to follow. `aliases` are the names searched for in articles, and `linkedin` is the page name from the LinkedIn address:

  ```json
  { "name": "Budimex", "linkedin": "budimex", "krs": "0000001764", "nip": "5261003187", "aliases": ["Budimex"] }
  ```

## Database

The database stays on the same computer as the program, in SQL Server LocalDB. It is not part of the repository, so every computer has its own data.

| | |
|---|---|
| Server | `(localdb)\Scroll` |
| Database | `ScrollPosts` |
| Login | your Windows account, no password |
| Tables | `News`, `KrsSnapshots` (LTR), `Posts` (LinkedIn) |
| Files | `ScrollPosts.mdf` and `ScrollPosts_log.ldf` in your user folder (`C:\Users\<name>`) |

The first run creates the database and tables. LocalDB starts by itself when a program connects to it.

LocalDB works only for one user on one computer. To share the data, use a full SQL Server and change the server name in two places: `Scroll/Database.cs` and `Monitor/NewsReader.cs`.

To look at the data, connect to the server in SSMS:

```sql
-- LTR: KRS changes and articles
SELECT * FROM ScrollPosts.dbo.News ORDER BY IsCritical DESC, Published DESC;

-- LinkedIn posts
SELECT * FROM ScrollPosts.dbo.Posts ORDER BY ApproxDate DESC;
```

## Collecting data

1. Check that the extension is loaded in Firefox. It disappears after every browser restart.
2. In the `Scroll` project folder (the one with `Scroll.csproj`), run:

   ```
   dotnet run           # everything: LTR, then LinkedIn
   dotnet run -- news   # only LTR: KRS and RSS
   ```

3. LTR works in the background. When `Processing link` appears in the console, put the cursor over the Firefox window and don't use the computer until the program ends, because it controls the keyboard and mouse. Each page takes about 40 seconds.

The program collects data once and ends. Run it again whenever you want newer data: known items are not duplicated.

If a page shows `No new file for: ...`, it was not saved. The program stops if this happens on the first page. Check that the extension is loaded and that you are logged in to LinkedIn.

## Viewing the results

In the `Monitor` folder, run:

```
dotnet run
```

The page opens at http://localhost:5240. Collect data at least once first, because that creates the tables. Monitor only reads the database, so it works independently of the collector.

The first page shows up to 10 news items from the last week or month, critical ones first. The "Dane" page shows everything: a radar of companies, event types, a timeline, common words, sources, LinkedIn posts and reactions, and a table. Clicking a circle or a word filters the page.

## Tests

Run `dotnet test` in the main folder. The tests don't need the internet or the database.

## Project structure

| File | Purpose |
|---|---|
| `Program.cs` | Chooses the part to run |
| `Database.cs` | Database shared by both parts |
| **`LinkedIn/`** | **Original Scroll: posts from LinkedIn** |
| `LinkedInRunner.cs` | Main flow |
| `SmoothScroller.cs` | Smooth page scrolling |
| `BrowserWindow.cs` | Makes the Firefox window active before key presses |
| `PostParser.cs` | Reads posts from HTML |
| `Post.cs` | Post data and hash |
| `PostDatabase.cs` | Saves posts to SQL Server |
| `links.txt` | LinkedIn page addresses |
| `Plugin/` | Browser extension that saves the page |
| **`LTR/`** | **Simplified from the LTRmanagement project: news from KRS and RSS** |
| `NewsRunner.cs` | Main flow |
| `KrsCollector.cs` | Detects changes in KRS extracts |
| `RssCollector.cs` | Reads RSS and Atom feeds |
| `CompanyMatcher.cs` | Finds companies mentioned in a text |
| `EventRules.cs` | Event types and their patterns |
| `NewsDatabase.cs` | Saves news and KRS snapshots |
| `Company.cs`, `NewsItem.cs` | News data |
| `firmy.json`, `feeds.txt` | Companies and RSS feeds |
| **`Scroll.Tests/`** | **Tests of the LTR part** |
| **`Monitor/`** | **Web app (Blazor) that shows the news** |
| `NewsReader.cs` | Reads news from the database |
| `Components/Pages/Home.razor` | Top 10 |
| `Components/Pages/Explore.razor` | "Dane": filters and the table |
| `Components/Panels/` | Charts on the "Dane" page |
| `wwwroot/app.css` | Look of the whole app, light and dark |

## Libraries

AngleSharp, Dapper, H.InputSimulator, Microsoft.Data.SqlClient

## Limitations

LTR:

- The KRS API masks surnames, so you can see that a board changed, but not who joined it.
- Company names that are common words or appear in other names can give false matches.
- The event type is a first guess based on words. It ignores context and the role of the company, so a bank warning about fraud is marked as critical.

LinkedIn:

- Dates are estimates based on labels such as "2 tyg.", and some posts have no date.
- Shortened numbers such as "1,2 tys." are not read correctly.
- Only posts loaded while scrolling are collected.
- For shared posts, the original author is not recorded.
- Changes to LinkedIn's page layout can break the parser.

## Note on data

This is a university project. LinkedIn's terms prohibit automated data collection, so use it at your own risk. Collected posts may contain personal data and should not be published.