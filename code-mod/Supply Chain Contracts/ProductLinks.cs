using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Tyd;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lets the products of the expansions need each other: a 2D editor with a shared asset library needs a database, and so on.
// Only optional groups are touched, so a missing tool never blocks a product. A link is skipped when one of its products is not in the game.
// The game collects all products once, when a new match begins, and keeps them in the save. So the links are only handed over at that moment:
// they are placed in a pack that is switched on, and taken out again as soon as the game has read them. No file is changed or copied.
public class ProductLinks
{
    public bool On = true;

    // Product, group, tools it needs from now on
    private static string[][] Existing = new string[][]
    {
        new string[] { "GE Server Hosting", "Hosted Server Infrastructure", "Database Software", "IT Service Management", "Web Development Software" },
        new string[] { "Enterprise Management", "ERP Integration", "Accounting Software", "Customer Relationship Management" },
        new string[] { "Customer Relationship Management", "Customer Connectivity", "Groupware" },
        new string[] { "IT Service Management", "Service Integration", "Groupware", "System Utilities" },
        new string[] { "Accounting Software", "Finance Exchange", "Database Software" },
        new string[] { "Project Management", "Project Collaboration", "Database Software", "Groupware" },
        new string[] { "Office Software", "Network", "Groupware" }
    };

    // Product, group, description, tools, submarkets
    private static string[][] NewGroups = new string[][]
    {
        new string[] { "Video Game Engine", "Team Projects",
            "Lets a whole studio build one game together. Needs developer tools, testing tools and project management.",
            "Developer Tools|Software Testing|Project Management", "2;1;2" },
        new string[] { "2D Editor", "Asset Library", "One shared home for the team's artwork. Needs a database.", "Database Software", "1;2;1" },
        new string[] { "3D Editor", "Render Pipeline", "Moves scenes and models through a studio. Needs a database.", "Database Software", "1;2;1" },
        new string[] { "Audio Tool", "Sound Library", "Share recordings across the studio. Needs a database.", "Database Software", "1;1;1" }
    };

    // Group, feature, description, year or 0, level, work, submarkets
    private static string[][] NewFeatures = new string[][]
    {
        new string[] { "Team Projects", "Shared project history", "See who changed the level, and put it back the way it was.", "0", "1", "3", "2;1;1" },
        new string[] { "Team Projects", "Shared test runs", "Every change is tried out before the rest of the team gets it.", "0", "1", "3", "1;2;1" },
        new string[] { "Team Projects", "Simultaneous level editing", "Two designers in the same level, without overwriting each other.", "1998", "2", "5", "2;1;3" },
        new string[] { "Asset Library", "Shared asset library", "Everyone works from the same searchable collection of images.", "0", "1", "3", "1;2;1" },
        new string[] { "Asset Library", "Version history", "Go back to last week's version when this week's was a mistake.", "0", "1", "2", "1;1;1" },
        new string[] { "Asset Library", "Team review", "Comments and approvals right on the artwork.", "1992", "2", "4", "0;3;1" },
        new string[] { "Render Pipeline", "Asset database", "Models, textures and materials in one searchable place.", "0", "1", "3", "2;1;1" },
        new string[] { "Render Pipeline", "Network rendering", "Let every computer in the office work on the same picture overnight.", "0", "2", "5", "0;4;1" },
        new string[] { "Render Pipeline", "Scene versioning", "Several artists can work on one scene without overwriting each other.", "1992", "2", "4", "2;1;2" },
        new string[] { "Sound Library", "Sample catalogue", "Find that one door slam among ten thousand others.", "0", "1", "3", "2;1;1" },
        new string[] { "Sound Library", "Shared projects", "Hand a session to a colleague with every recording attached.", "0", "1", "3", "1;2;1" },
        new string[] { "Sound Library", "Remote recording takes", "Collect takes from several studios in one project.", "1995", "2", "4", "1;1;3" }
    };

    // A kind of company that makes the tools the links ask for, so there is somebody to buy them from
    private const string Makers = "Infrastructure Vendors";
    private static string[] Made = new string[] { "Groupware", "Developer Tools", "Software Testing", "Database Software" };

    // Computers built from parts, put in and taken out at the same moments
    public ComputerParts Parts = new ComputerParts();

    private bool _hooked = false;
    // What was placed in which pack, to take it out again
    private List<ModPackage> _packs = new List<ModPackage>();
    private List<string> _types = new List<string>();
    private ModPackage _makersIn = null;

    public void Start()
    {
        if (_hooked) { return; }
        _hooked = true;
        SceneManager.sceneLoaded += OnScene;
    }

    public void Stop()
    {
        if (_hooked) { SceneManager.sceneLoaded -= OnScene; }
        _hooked = false;
        TakeOut();
    }

    // Every frame. The game has read its products by the first frame of a match.
    public void OnFrame()
    {
        if (_packs.Count > 0 || _makersIn != null || Parts.IsIn()) { TakeOut(); }
    }

    // Comes after the scene is there, and before the game starts working in it
    private void OnScene(Scene scene, LoadSceneMode mode)
    {
        TakeOut();
        if (scene.name != "MainScene" || GameData.LoadCompanyOnLoad || GameData.EditMode || GameData.MultiplayerMode) { return; }
        List<ModPackage> packs = new List<ModPackage>();
        for (int i = 0; i < GameData.ModPackages.Count; i++) { if (GameData.ModPackages[i].Enabled) { packs.Add(GameData.ModPackages[i]); } }
        if (packs.Count == 0) { return; }
        // A mistake here must not keep the player from starting a game
        try { if (On) { PutIn(packs); } }
        catch (Exception problem)
        {
            TakeOut();
            Debug.Log("Supply Chain Contracts: no links between products: " + problem);
        }
        try { if (Parts.On) { Parts.PutIn(packs); } }
        catch (Exception problem)
        {
            Parts.TakeOut();
            Debug.Log("Supply Chain Contracts: no computer parts: " + problem);
        }
    }

    private void TakeOut()
    {
        Parts.TakeOut();
        for (int i = 0; i < _packs.Count; i++) { _packs[i].SoftwareTypeOverrides.Remove(_types[i]); }
        _packs.Clear();
        _types.Clear();
        if (_makersIn != null) { _makersIn.CompanyTypes.Remove(Makers); }
        _makersIn = null;
    }

    private void PutIn(List<ModPackage> packs)
    {
        // Everything as this match would have it, with the changes of all packs. These are copies.
        Dictionary<string, SoftwareType> all = new Dictionary<string, SoftwareType>();
        foreach (SoftwareType type in GameData.AllSoftwareTypes()) { all[type.Name] = type; }
        Dictionary<string, List<FeatureBase>> changed = new Dictionary<string, List<FeatureBase>>();
        int links = 0;
        for (int i = 0; i < Existing.Length; i++)
        {
            string[] row = Existing[i];
            List<string> tools = new List<string>();
            for (int j = 2; j < row.Length; j++) { tools.Add(row[j]); }
            SoftwareType type;
            if (!all.TryGetValue(row[0], out type) || !HasAll(all, tools)) { continue; }
            FeatureBase found;
            SpecFeature group = type.Features.TryGetValue(row[1], out found) ? found as SpecFeature : null;
            // Never on a group that every product of the type must have
            if (group == null || group.Forced) { continue; }
            List<FeatureBase> features = Of(changed, type);
            features[features.IndexOf(group)] = WithTools(group, type.Name, tools);
            links++;
        }
        for (int i = 0; i < NewGroups.Length; i++)
        {
            string[] row = NewGroups[i];
            List<string> tools = new List<string>(row[3].Split('|'));
            SoftwareType type;
            if (!all.TryGetValue(row[0], out type) || !HasAll(all, tools) || Clashes(type, row[1])) { continue; }
            AddGroup(Of(changed, type), type.Name, row, tools);
            links++;
        }
        foreach (KeyValuePair<string, List<FeatureBase>> one in changed)
        {
            ModPackage pack = PlaceFor(packs, one.Key);
            if (pack == null)
            {
                Debug.Log("Supply Chain Contracts: another mod changes " + one.Key + ", so it gets no links");
                continue;
            }
            pack.SoftwareTypeOverrides[one.Key] = Changes(one.Key, one.Value);
            _packs.Add(pack);
            _types.Add(one.Key);
        }
        if (_packs.Count == 0) { return; }
        if (HasAll(all, new List<string>(Made))) { AddMakers(packs); }
        Debug.Log("Supply Chain Contracts: " + links + " links between products" + (_makersIn == null ? "" : ", and companies that make the tools"));
    }

    private static bool HasAll(Dictionary<string, SoftwareType> all, List<string> tools)
    {
        for (int i = 0; i < tools.Count; i++) { if (!all.ContainsKey(tools[i])) { return false; } }
        return true;
    }

    // Names of features have to be different within a product. The data pack with the same links may be switched on as well.
    private static bool Clashes(SoftwareType type, string group)
    {
        if (type.Features.ContainsKey(group)) { return true; }
        for (int i = 0; i < NewFeatures.Length; i++) { if (NewFeatures[i][0] == group && type.Features.ContainsKey(NewFeatures[i][1])) { return true; } }
        return false;
    }

    private static List<FeatureBase> Of(Dictionary<string, List<FeatureBase>> changed, SoftwareType type)
    {
        List<FeatureBase> features;
        if (!changed.TryGetValue(type.Name, out features))
        {
            features = new List<FeatureBase>(type.Features.Values);
            changed[type.Name] = features;
        }
        return features;
    }

    // The last change to a product wins, and a pack can hold one change per product
    public static ModPackage PlaceFor(List<ModPackage> packs, string type)
    {
        ModPackage last = packs[packs.Count - 1];
        return last.SoftwareTypeOverrides.ContainsKey(type) ? null : last;
    }

    // The game only makes a list of changes from text. So it reads one with as many empty groups as needed, which are then replaced by the real ones.
    public static SoftwareTypeOverride Changes(string type, List<FeatureBase> features)
    {
        StringBuilder text = new StringBuilder();
        text.Append("SoftwareType\n{\nName ").Append(Quote(type)).Append("\nOverride True\nFeatures\n[\n");
        for (int i = 0; i < features.Count; i++) { text.Append("{\nName \"Empty ").Append(i).Append("\"\nSpec \"System\"\nDevTime 1\nCodeArt 1\nSubmarkets [ 1; 1; 1 ]\n}\n"); }
        text.Append("]\n}\n");
        SoftwareTypeOverride change = new SoftwareTypeOverride(TydFromText.ParseOne(text.ToString()) as TydCollection, null);
        if (change.Features.Length != features.Count) { throw new Exception(type + " has " + change.Features.Length + " groups instead of " + features.Count); }
        for (int i = 0; i < features.Count; i++) { change.Features[i] = features[i]; }
        change.ModName = "Supply Chain Contracts";
        return change;
    }

    // What a group needs cannot be changed either, so the same group is read again with the tools added
    public static SpecFeature WithTools(SpecFeature group, string type, List<string> tools)
    {
        List<string> needs = new List<string>(group.Dependencies);
        for (int i = 0; i < tools.Count; i++) { if (!needs.Contains(tools[i])) { needs.Add(tools[i]); } }
        StringBuilder text = new StringBuilder();
        text.Append("Feature\n{\nName ").Append(Quote(group.Name)).Append("\nSpec ").Append(Quote(group.Spec)).Append('\n');
        if (group.Description != null) { text.Append("Description ").Append(Quote(group.Description)).Append('\n'); }
        text.Append(group.Forced ? "" : "Optional True\n");
        if (group.ForceCats != null && group.ForceCats.Length > 0) { text.Append("Forced ").Append(ListOf(new List<string>(group.ForceCats))).Append('\n'); }
        text.Append("Dependencies ").Append(ListOf(needs)).Append('\n');
        if (group.Unlock.HasValue) { text.Append("Unlock ").Append(group.Unlock.Value).Append('\n'); }
        if (group.SoftwareCategories != null && group.SoftwareCategories.Count > 0)
        {
            text.Append("SoftwareCategories\n[\n");
            foreach (KeyValuePair<string, int> one in group.SoftwareCategories) { text.Append("{ Name ").Append(Quote(one.Key)).Append("; Unlock ").Append(one.Value)
                .Append(" }\n"); }
            text.Append("]\n");
        }
        if (group.HardwareFactor.HasValue) { text.Append("HardwareFactor ").Append(Write(group.HardwareFactor.Value)).Append('\n'); }
        if (group.RelativeServer >= 0f) { text.Append("RelativeServer ").Append(Write(group.RelativeServer)).Append('\n'); }
        text.Append("Server ").Append(Write(group.ServerRequirement)).Append('\n');
        text.Append("DevTime ").Append(Write(group.DevTime)).Append("\nCodeArt ").Append(Write(group.CodeArtRatio)).Append('\n');
        text.Append("Submarkets [ ").Append(Write(group.Submarkets[0])).Append("; ").Append(Write(group.Submarkets[1])).Append("; ")
            .Append(Write(group.Submarkets[2])).Append(" ]\n}\n");
        return new SpecFeature(TydFromText.ParseOne(text.ToString()) as TydCollection, type);
    }

    private static void AddGroup(List<FeatureBase> features, string type, string[] row, List<string> tools)
    {
        string text = "Feature\n{\nName " + Quote(row[1]) + "\nSpec \"Network\"\nDescription " + Quote(row[2]) + "\nOptional True\nDependencies " + ListOf(tools)
            + "\nDevTime 3\nCodeArt 1\nSubmarkets [ " + row[4] + " ]\n}\n";
        SpecFeature group = new SpecFeature(TydFromText.ParseOne(text) as TydCollection, type);
        features.Add(group);
        for (int i = 0; i < NewFeatures.Length; i++)
        {
            string[] f = NewFeatures[i];
            if (f[0] != row[1]) { continue; }
            text = "Feature\n{\nName " + Quote(f[1]) + "\nDescription " + Quote(f[2]) + "\n" + (f[3] == "0" ? "" : "Unlock " + f[3] + "\n") + "Level " + f[4]
                + "\nDevTime " + f[5] + "\nCodeArt 1\nSubmarkets [ " + f[6] + " ]\n}\n";
            features.Add(new SubFeature(TydFromText.ParseOne(text) as TydCollection, group, type, null));
        }
    }

    private void AddMakers(List<ModPackage> packs)
    {
        for (int i = 0; i < packs.Count; i++) { if (packs[i].CompanyTypes.ContainsKey(Makers)) { return; } }
        StringBuilder text = new StringBuilder();
        text.Append("CompanyType\n{\nSpecialization ").Append(Quote(Makers)).Append("\nPerYear 0.12\nMin 2\nMax 3\nFrameworks False\nTypes\n[\n");
        // Each match begins with a company that sells a database
        for (int i = 0; i < Made.Length; i++) { text.Append("{ Software ").Append(Quote(Made[i])).Append("; Chance 1").Append(Made[i] == "Database Software"
            ? "; Force True" : "").Append(" }\n"); }
        text.Append("]\n}\n");
        ModPackage last = packs[packs.Count - 1];
        last.CompanyTypes[Makers] = new CompanyType(TydFromText.ParseOne(text.ToString()) as TydCollection);
        _makersIn = last;
    }

    public static string ListOf(List<string> names)
    {
        StringBuilder text = new StringBuilder("[ ");
        for (int i = 0; i < names.Count; i++) { text.Append(i == 0 ? "" : "; ").Append(Quote(names[i])); }
        return text.Append(" ]").ToString();
    }

    public static string Quote(string text)
    {
        return "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n") + "\"";
    }

    public static string Write(double value)
    {
        return value.ToString("0.########", CultureInfo.InvariantCulture);
    }
}
