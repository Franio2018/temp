public class PostTests
{
    [Theory]
    [InlineData("2 tyg. • ", "2 tyg.", "2026-12-16")]
    [InlineData("wspólnie z użytkownikiem Jan Kowalski • 3 tygodnie • ", "3 tygodnie", "2026-12-09")]
    [InlineData("wspólnie z użytkownikiem Shivam M. • 1 mies. • ", "1 mies.", "2026-11-30")]
    [InlineData("1234 obserwujących", "", null)]
    public void Parse_ReadsAge(string header, string age, string? date)
    {
        string html = $"<div data-lazy-mount-id='1'><p>{header}</p><span data-testid='expandable-text-box'>Text</span></div>";

        Post post = Assert.Single(PostParser.Parse(html, new DateTime(2026, 12, 30)));

        Assert.Equal(age, post.Age);
        Assert.Equal(date == null ? null : DateTime.Parse(date), post.ApproxDate);
    }
}
