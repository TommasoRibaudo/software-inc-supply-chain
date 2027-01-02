using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// The job "toggle": the contracts mod is switched off and on during a match, and a save is loaded without it. The log says what it would charge for the time it was off.
// With the mod: plays the days, switches it off, plays the days again, switches it on. Then it plays on until a company waits to start a copy, and the match is saved.
// What it knows is read from what it hands over for a save.
// Without the mod (run.py --mod off, with such a save as start): writes down what companies make, switches the mod on, plays a day and switches it off again.
public class ToggleLook
{
    private static ModController.DLLMod Mod()
    {
        foreach (ModController.DLLMod mod in ModController.Instance.Mods) { if (mod.Meta != null && mod.Meta.Name == "Supply Chain Contracts") { return mod; } }
        throw new Exception("the contracts mod is not there");
    }

    private static string[] Part(string name)
    {
        WriteDictionary all = new WriteDictionary("ModData");
        Mod().Serialize(all, GameReader.LoadMode.Full);
        WriteDictionary data = all.Get<WriteDictionary>("Supply Chain Contracts", null);
        return data == null ? new string[] { "" } : data.Get<string>(name, "").Split('\n');
    }

    private static int Lines(string[] all, string kind)
    {
        int n = 0;
        for (int i = 0; i < all.Length; i++) { if (all[i].StartsWith(kind + "|")) { n++; } }
        return n;
    }

    // Companies whose list is set to a copy
    private static string Waiting(string[] copies)
    {
        string text = "";
        for (int i = 0; i < copies.Length; i++) { if (copies[i].StartsWith("P|") && copies[i].IndexOf("|=") > 0) { text += " " + copies[i].Split('|')[1]; } }
        return text;
    }

    private static void Report(string when)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        Dictionary<uint, SoftwareProduct> products = new Dictionary<uint, SoftwareProduct>();
        foreach (SoftwareProduct p in GameSettings.Instance.simulation.GetAllProducts(true)) { products[p.ID] = p; }
        string[] links = Part("Links");
        int wrong = 0;
        double units = 0.0;
        for (int i = 1; i < links.Length; i++)
        {
            string[] f = links[i].Split('|');
            uint buyer = uint.Parse(f[0], c);
            uint part = uint.Parse(f[1], c);
            if (!products.ContainsKey(buyer) || !products.ContainsKey(part) || products[part].Type.Name != f[2]) { wrong++; continue; }
            units += Math.Max(0.0, (double)products[buyer].UnitSum - double.Parse(f[4], c));
        }
        string[] business = Part("Business");
        double shop = 0.0;
        for (int i = 0; i < business.Length; i++)
        {
            string[] f = business[i].Split('|');
            if (f[0] != "P" || !products.ContainsKey(uint.Parse(f[1], c))) { continue; }
            SoftwareProduct p = products[uint.Parse(f[1], c)];
            shop += Math.Max(0.0, p.Sum - p.LicenseSum - double.Parse(f[2], c));
        }
        string[] copies = Part("Copies");
        string[] apps = Part("Apps");
        Debug.Log("RUNNER toggle " + when + " " + SDateTime.Now().ToString() + ": links " + (links.Length - 1) + ", not of this match " + wrong + ", units still to charge " + units.ToString("0", c) + ", shop sales still to settle " + shop.ToString("0", c)
            + ", earnings known " + Lines(copies, "B") + ", prices thought about " + (Part("Thoughts")[0].Split('|').Length - 1) + ", news waiting " + (Part("News").Length - 1)
            + ", projects seen " + Lines(apps, "S") + ", chosen " + Lines(apps, "C") + ", waiting to copy" + Waiting(copies));
    }

    private static void Lists(string when)
    {
        string all = "";
        foreach (SimulatedCompany c in GameSettings.Instance.simulation.Companies.Values) { if (!c.Bankrupt) { all += " " + c.ID + ":" + c.Categories.Count; } }
        Debug.Log("RUNNER toggle lists " + when + all);
    }

    // The job "broken": the save data of the contracts mod comes back damaged in three places. The game must go on, and the other parts must be read.
    public static void Broken(int days)
    {
        ModController.DLLMod mod = Mod();
        Example.SkipDay(days);
        WriteDictionary all = new WriteDictionary("ModData");
        mod.Serialize(all, GameReader.LoadMode.Full);
        WriteDictionary data = all.Get<WriteDictionary>("Supply Chain Contracts", null);
        int links = data.Get<string>("Links", "").Split('\n').Length - 1;
        int customers = Lines(data.Get<string>("Business", "").Split('\n'), "C");
        // A number that is not one, in the first record of each
        foreach (string name in new string[] { "Agreements", "Orders", "Copies" })
        {
            string[] lines = data.Get<string>(name, "").Split('\n');
            if (lines.Length > 1) { lines[1] = "x" + lines[1].Replace("|", "|x"); }
            else { lines = new string[] { lines[0], "x|x|x|x|x|x|x|x" }; }
            data[name] = string.Join("\n", lines);
        }
        // And a list of links that stops in the middle of a line
        string text = data.Get<string>("Links", "");
        data["Links"] = text.Substring(0, text.Length - Math.Min(text.Length, 25)) + "|oops";
        // The same way as when the game loads a save: the mod reads it, and starts when the game is ready
        mod.Deserialize(all, GameReader.LoadMode.Full);
        mod.Activate(false);
        if (GameSettings.Instance.ModData == null) { GameSettings.Instance.ModData = all; }
        else { GameSettings.Instance.ModData["Supply Chain Contracts"] = data; }
        mod.Activate(true);
        if (!mod.Active) { throw new Exception("the game switched the contracts mod off"); }
        string[] after = Part("Links");
        Debug.Log("RUNNER broken: links " + links + " before, " + (after.Length - 1) + " read back, business customers " + customers + " before, " + Lines(Part("Business"), "C") + " read back");
        Example.SkipDay(days);
        Report("after a damaged save");
    }

    public static void Run(int days)
    {
        ModController.DLLMod mod = Mod();
        if (!mod.Active)
        {
            Lists("without the mod");
            mod.Activate(true);
            Report("switched on after loading");
            Example.SkipDay(1);
            Report("a day later");
            mod.Activate(false);
            Example.SkipDay(1);
            return;
        }
        Report("loaded");
        Example.SkipDay(days);
        Report("before");
        mod.Activate(false);
        Example.SkipDay(days);
        mod.Activate(true);
        Report("on again");
        for (int i = 0; i < 90; i++)
        {
            Example.SkipDay(1);
            if (i > 2 && Waiting(Part("Copies")) != "")
            {
                // Asking put the usual lists back, as saving does
                Example.SkipDay(1);
                break;
            }
        }
        Lists("in play");
        Report("saving");
    }
}
