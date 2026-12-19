using System.Text.RegularExpressions;

class Robots(List<(bool Allow, string Path)> rules)
{
    public static Robots Parse(string text, string agent)
    {
        var groups = new List<(List<string> Agents, List<(bool, string)> Rules)>();
        bool inAgents = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Split('#')[0];
            int i = line.IndexOf(':');
            if (i < 0) continue;
            var (key, value) = (line[..i].Trim().ToLowerInvariant(), line[(i + 1)..].Trim());
            if (key == "user-agent")
            {
                if (!inAgents) groups.Add(([], []));
                groups[^1].Agents.Add(value.ToLowerInvariant());
                inAgents = true;
            }
            else if (key is "allow" or "disallow")
            {
                inAgents = false;
                if (groups.Count > 0 && value != "") groups[^1].Rules.Add((key == "allow", value));
            }
        }
        var own = groups.Where(g => g.Agents.Contains(agent.ToLowerInvariant())).ToList();
        if (own.Count == 0) own = groups.Where(g => g.Agents.Contains("*")).ToList();
        return new Robots(own.SelectMany(g => g.Rules).ToList());
    }

    // Wygrywa najdłuższa pasująca reguła; przy remisie Allow.
    public bool Allowed(string path) => rules
        .Where(r => Regex.IsMatch(path, "^" + Regex.Escape(r.Path).Replace(@"\*", ".*").Replace(@"\$", "$")))
        .OrderByDescending(r => r.Path.Length).ThenByDescending(r => r.Allow)
        .Select(r => (bool?)r.Allow).FirstOrDefault() ?? true;
}
