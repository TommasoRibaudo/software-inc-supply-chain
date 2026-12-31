using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// On which operating systems a leader brings out what they develop. Separate from the parts and tools a product is built with.
public static class LeaderSystems
{
    // The systems with the most and best served users, whoever makes them
    public const int Everywhere = 0;
    // Ours, and the best of the others in the places that are left
    public const int OursFirst = 1;
    public const int OnlyOurs = 2;

    public static readonly string[] Names = new string[] { "Everywhere it matters", "Our systems first", "Only our systems" };
    private static readonly string[] About = new string[]
    {
        "The biggest systems on the market, whoever makes them. Most customers, but your own system gets no help from it.",
        "Always on your own systems. The biggest others fill what is left of the three places.",
        "Everybody else has to buy your system or goes without. That helps your system and costs customers."
    };

    // As many as the game lets a leader pick
    private const int Most = 3;
    private const int Years = 5;

    public static string Explain(int mode)
    {
        return About[mode];
    }

    public static bool Ours(SoftwareProduct system)
    {
        return CompanyPrices.InGroup(system.DevCompany);
    }

    // The game's own order: users times what the system is worth
    private static double Rank(SoftwareProduct system, SDateTime now)
    {
        return system.Userbase * (double)system.PerceivedValue(now, true);
    }

    private static List<SoftwareProduct> Best(SoftwareType type, FeatureBase[] features, SDateTime now, bool ours, bool old, out SoftwareProduct unfit)
    {
        unfit = null;
        List<SoftwareProduct> found = new List<SoftwareProduct>();
        foreach (SoftwareProduct s in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (s.Type == null || s.Type.Name != "Operating System" || s.IsMock || s.InHouse || Ours(s) != ours || !type.SupportsOS(s.Category.Name)) { continue; }
            if (!old && (now - s.Release).Year >= Years) { continue; }
            if (!SoftwareType.OSDependenciesMet(s, features))
            {
                if (unfit == null || s.Release > unfit.Release) { unfit = s; }
                continue;
            }
            found.Add(s);
        }
        found.Sort(delegate(SoftwareProduct a, SoftwareProduct b) { return Rank(b, now).CompareTo(Rank(a, now)); });
        return found;
    }

    // Right after the leader came up with it. Returns what the player should know, or nothing.
    public static string Choose(AutoDevWorkItem task, DesignDocument design, int mode)
    {
        if (design.Type == null || !design.Type.OSSpecific || design.OSs == null || design.OSs.Length == 0) { return ""; }
        // This is what the game picked already
        if (mode == Everywhere && !task.UseOwnLicenses) { return ""; }
        SDateTime now = SDateTime.Now();
        FeatureBase[] features = design.GetFeatures();
        SoftwareProduct unfit;
        SoftwareProduct none;
        List<SoftwareProduct> ours = Best(design.Type, features, now, true, false, out unfit);
        List<SoftwareProduct> others = Best(design.Type, features, now, false, false, out none);
        List<SoftwareProduct> on = new List<SoftwareProduct>();
        if (mode == Everywhere)
        {
            on.AddRange(ours);
            on.AddRange(others);
            on.Sort(delegate(SoftwareProduct a, SoftwareProduct b) { return Rank(b, now).CompareTo(Rank(a, now)); });
        }
        else
        {
            on.AddRange(ours);
            // An old system of ours is still better than none
            if (on.Count == 0)
            {
                SoftwareProduct older;
                on.AddRange(Best(design.Type, features, now, true, true, out older));
                if (unfit == null) { unfit = older; }
            }
            if (on.Count > 0 && mode == OursFirst) { on.AddRange(others); }
        }
        if (on.Count == 0)
        {
            // Nothing of ours can run it, so the leader keeps what the game picked
            if (mode == Everywhere) { return ""; }
            return unfit == null ? ". You have no system it can run on, so it goes to others" : ". " + unfit.Name + " lacks what it needs, so it goes to other systems";
        }
        if (on.Count > Most) { on.RemoveRange(Most, on.Count - Most); }
        Set(task, design, on.ToArray());
        return "";
    }

    // Every system is extra work, so the project gets shorter or longer with them
    private static void Set(AutoDevWorkItem task, DesignDocument design, SoftwareProduct[] systems)
    {
        double before = 0.0;
        double after = 0.0;
        for (int i = 0; i < design.Features.Length; i++)
        {
            before += design.Features[i].DevTime;
            if (design.Features[i].OS && design.OSs.Length != systems.Length) { design.Features[i] = new SoftwareWorkItem.FeatureProgress(design.Type, systems.Length); }
            after += design.Features[i].DevTime;
        }
        design.OSs = systems;
        design.RefreshWorkDevTime(true);
        design.ReEvaluateMaxFollowers();
        if (before <= 0.0) { return; }
        foreach (AutoDevWorkItem.AutoDevItem item in task.Items) { if (item.Document == design) { item.MonthsToSpend *= (float)(after / before); } }
    }

    public static string List(DesignDocument design)
    {
        if (design.OSs == null) { return ""; }
        StringBuilder text = new StringBuilder();
        for (int i = 0; i < design.OSs.Length; i++) { text.Append(i == 0 ? "" : ", ").Append(design.OSs[i].Name); }
        return text.ToString();
    }

    // The game ports to every big system by itself. With "only ours" the leader leaves the others alone.
    public static void KeepPorts(AutoDevWorkItem task)
    {
        for (int i = task.PortingItems.Count - 1; i >= 0; i--)
        {
            SoftwarePort port = task.PortingItems[i];
            if (port == null || port.OSs == null) { continue; }
            int before = port.OSs.Count;
            port.OSs.RemoveAll(delegate(SoftwarePort.PortProgress p) { return !p.Finished && !Ours(p.Product); });
            if (port.OSs.Count == before) { continue; }
            if (port.OSs.Count == 0)
            {
                task.PortingItems.RemoveAt(i);
                port.Kill(false);
            }
            else { port.RefreshCurrent(); }
        }
    }
}
