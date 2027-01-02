using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Something that happened in the industry and may get into the newspaper
public class PressStory
{
    public string Kind;
    public string Title;
    public string Text;
    public Newspaper.Section Section;
    public double Weight;
}

// The game's own newspaper also writes about who builds on whom, who copies whom and what only runs on one maker's systems.
// Once a month the biggest stories are printed, at most one of each kind. The game keeps them for five years, also without this mod.
public class Press
{
    private const int Most = 3;            // a month
    private const double Known = 0.25;     // how much more a story weighs when the player is in it

    private List<PressStory> _heard = new List<PressStory>();
    private int _printed, _dropped;
    public bool Tell;                      // also write every story to the game's log: only for tests, it fills the log

    public void Clear()
    {
        _heard.Clear();
        _printed = _dropped = 0;
    }

    private static string Plain(string text)
    {
        return text.Replace('|', '/').Replace('\n', ' ');
    }

    // What was heard this month and is not printed yet
    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCNEWS1");
        for (int i = 0; i < _heard.Count; i++)
        {
            PressStory s = _heard[i];
            text.Append('\n').Append(s.Kind).Append('|').Append((int)s.Section).Append('|').Append(s.Weight.ToString("R", c)).Append('|').Append(Plain(s.Title))
                .Append('|').Append(Plain(s.Text));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        string[] lines = text.Split('\n');
        if (lines[0] != "SCNEWS1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f.Length != 5) { continue; }
            PressStory story = new PressStory();
            story.Kind = f[0];
            story.Section = (Newspaper.Section)Num.I(f[1]);
            story.Weight = Num.D(f[2]);
            story.Title = f[3];
            story.Text = f[4];
            _heard.Add(story);
        }
    }

    public string Summary()
    {
        return "news printed " + _printed + ", left out " + _dropped;
    }

    // From 0 for a million or less to 1 for a billion
    public static double Size(double money)
    {
        return PartChoice.Clamp((Math.Log10(Math.Max(1.0, money)) - 6.0) / 3.0);
    }

    // The same story in one of two wordings. Never with the game's own random numbers, which would change the match.
    public static string Either(uint id, string one, string other)
    {
        return PartChoice.Trait(id, 23u) < 0.5 ? one : other;
    }

    public static string Type(string name)
    {
        return Localization.LocTry(name);
    }

    // Many types have a single category called Default, and some categories say little without their type
    public static string Market(string type, string category)
    {
        return string.IsNullOrEmpty(category) || category == "Default" ? Type(type) : Localization.LocTry(category);
    }

    // one, other: the companies in the story, or null
    public void Hear(string kind, Newspaper.Section section, double weight, Company one, Company other, string title, string text)
    {
        // Nobody reads the years before the start
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running) { return; }
        PressStory story = new PressStory();
        story.Kind = kind;
        story.Section = section;
        story.Weight = weight + (IsPlayer(one) || IsPlayer(other) ? Known : 0.0);
        story.Title = title;
        // Some companies have a name that ends in a dot
        story.Text = text.Replace("..", ".");
        _heard.Add(story);
    }

    private static bool IsPlayer(Company company)
    {
        return company != null && CompanyPrices.InGroup(company);
    }

    public void OnMonth(SDateTime now)
    {
        if (_heard.Count == 0) { return; }
        // The biggest first, and of two equal ones the one that happened first
        for (int i = 1; i < _heard.Count; i++)
        {
            PressStory story = _heard[i];
            int at = i;
            while (at > 0 && _heard[at - 1].Weight < story.Weight)
            {
                _heard[at] = _heard[at - 1];
                at--;
            }
            _heard[at] = story;
        }
        HashSet<string> kinds = new HashSet<string>();
        int printed = 0;
        for (int i = 0; i < _heard.Count && printed < Most && Newspaper.Instance != null; i++)
        {
            PressStory story = _heard[i];
            if (!kinds.Add(story.Kind)) { continue; }
            // Without a reminder: nobody has to read this
            Newspaper.Instance.AddNewStory(now, new Newspaper.Story(story.Title, story.Text, story.Section, null, (float)story.Weight), false);
            if (Tell) { Debug.Log("Supply Chain Contracts: news " + story.Kind + ": " + story.Title + " / " + story.Text); }
            printed++;
        }
        _printed += printed;
        _dropped += _heard.Count - printed;
        _heard.Clear();
    }
}
