using System;
using System.Collections.Generic;
using System.Text;
using Tyd;
using UnityEngine;

// Lets computers be built from parts that companies sell. Hardware Expansion has one product type for all parts, and a computer can only
// ask for a whole type. So that type is taken apart: every kind of part becomes a type of its own, and computers need six of them.
// Everything is made from what the expansion has loaded, when a new match begins. No file is changed or copied.
public class ComputerParts
{
    public bool On = true;

    private const string Whole = "Computer Part";
    private const string Computer = "Personal Computer";

    // Group of the computer, parts it needs from now on. Mandatory: there is no computer without them.
    private static string[][] Needs = new string[][]
    {
        new string[] { "Hardware", "Memory", "Drive", "Case", "Power Supply" },
        new string[] { "Firmware", "Processor", "Motherboard" }
    };

    // Company, new ones a year, fewest, most, what it makes. The first one is always on sale when the match begins.
    // A kind of part that is not here goes to the last company.
    private static string[][] Makers = new string[][]
    {
        new string[] { "Processor Makers", "0.2", "2", "3", "Processor" },
        new string[] { "Drive and Case Makers", "0.1", "2", "4", "Drive", "Case", "Power Supply", "Cooler" },
        new string[] { "Board Makers", "0.1", "3", "4", "Motherboard", "Memory", "Graphics Card", "Expansion Card" }
    };

    // What was changed, to put everything back
    private ModPackage _place = null;
    private List<string> _parts = new List<string>();
    private List<string> _makers = new List<string>();
    private bool _changed = false;
    private List<KeyValuePair<ModPackage, SoftwareType>> _wholes = new List<KeyValuePair<ModPackage, SoftwareType>>();
    private List<KeyValuePair<ModPackage, CompanyType>> _gone = new List<KeyValuePair<ModPackage, CompanyType>>();

    public bool IsIn()
    {
        return _place != null || _wholes.Count > 0 || _gone.Count > 0;
    }

    public void TakeOut()
    {
        if (_place != null)
        {
            for (int i = 0; i < _parts.Count; i++) { _place.SoftwareTypes.Remove(_parts[i]); }
            for (int i = 0; i < _makers.Count; i++) { _place.CompanyTypes.Remove(_makers[i]); }
            if (_changed) { _place.SoftwareTypeOverrides.Remove(Computer); }
        }
        for (int i = 0; i < _wholes.Count; i++) { _wholes[i].Key.SoftwareTypes[Whole] = _wholes[i].Value; }
        for (int i = 0; i < _gone.Count; i++) { _gone[i].Key.CompanyTypes[_gone[i].Value.Name] = _gone[i].Value; }
        _place = null;
        _changed = false;
        _parts.Clear();
        _makers.Clear();
        _wholes.Clear();
        _gone.Clear();
    }

    public void PutIn(List<ModPackage> packs)
    {
        // Everything as this match would have it, with the changes of all packs. These are copies.
        Dictionary<string, SoftwareType> all = new Dictionary<string, SoftwareType>();
        foreach (SoftwareType type in GameData.AllSoftwareTypes()) { all[type.Name] = type; }
        SoftwareType whole;
        SoftwareType computer;
        // Not there without the expansion, or when the data pack with the same parts is switched on
        if (!all.TryGetValue(Whole, out whole) || !all.TryGetValue(Computer, out computer)) { return; }
        string problem = Problem(all, whole, computer);
        ModPackage place = ProductLinks.PlaceFor(packs, Computer);
        if (problem == null && place == null) { problem = "another mod changes " + Computer; }
        if (problem != null)
        {
            Debug.Log("Supply Chain Contracts: no computer parts: " + problem);
            return;
        }

        List<SoftwareType> parts = new List<SoftwareType>();
        foreach (SoftwareCategory kind in whole.Categories.Values) { parts.Add(Part(whole, kind)); }
        List<FeatureBase> features = new List<FeatureBase>(computer.Features.Values);
        for (int i = 0; i < Needs.Length; i++)
        {
            SpecFeature group = (SpecFeature)computer.Features[Needs[i][0]];
            features[features.IndexOf(group)] = ProductLinks.WithTools(group, Computer, After(Needs[i], 1));
        }
        SoftwareTypeOverride change = ProductLinks.Changes(Computer, features);

        // From here on the packs change, and TakeOut puts them back
        _place = place;
        for (int i = 0; i < packs.Count; i++)
        {
            SoftwareType old;
            if (packs[i].SoftwareTypes.TryGetValue(Whole, out old))
            {
                _wholes.Add(new KeyValuePair<ModPackage, SoftwareType>(packs[i], old));
                packs[i].SoftwareTypes.Remove(Whole);
            }
            // Companies cannot make a type that does not exist
            foreach (CompanyType company in new List<CompanyType>(packs[i].CompanyTypes.Values))
            {
                if (!Makes(company, Whole)) { continue; }
                _gone.Add(new KeyValuePair<ModPackage, CompanyType>(packs[i], company));
                packs[i].CompanyTypes.Remove(company.Name);
            }
        }
        for (int i = 0; i < parts.Count; i++)
        {
            _place.SoftwareTypes[parts[i].Name] = parts[i];
            _parts.Add(parts[i].Name);
        }
        _place.SoftwareTypeOverrides[Computer] = change;
        _changed = true;
        AddMakers();

        // The game's own check of companies and their products
        List<SoftwareType> types = new List<SoftwareType>(GameData.AllSoftwareTypes());
        List<CompanyType> companies = new List<CompanyType>(GameData.AllCompanyTypes());
        string wrong = ModPackage.OtherErrors(types.ToArray(), companies.ToArray(), GameData.GetRandomNameGenerators());
        if (wrong != null) { throw new Exception(wrong); }
        Debug.Log("Supply Chain Contracts: computers need parts, " + _parts.Count + " kinds from " + _makers.Count + " kinds of companies");
    }

    // Why the parts cannot be taken apart in this match, or null
    private static string Problem(Dictionary<string, SoftwareType> all, SoftwareType whole, SoftwareType computer)
    {
        for (int i = 0; i < Needs.Length; i++)
        {
            FeatureBase group;
            if (!computer.Features.TryGetValue(Needs[i][0], out group) || !(group is SpecFeature)) { return Computer + " has no " + Needs[i][0]; }
            for (int j = 1; j < Needs[i].Length; j++) { if (!whole.Categories.ContainsKey(Needs[i][j])) { return "there is no " + Needs[i][j]; } }
        }
        foreach (string kind in whole.Categories.Keys) { if (all.ContainsKey(kind)) { return "there already is a " + kind; } }
        foreach (SoftwareType type in all.Values)
        {
            foreach (FeatureBase feature in type.Features.Values)
            {
                SpecFeature group = feature as SpecFeature;
                if (group != null && Array.IndexOf(group.Dependencies, Whole) >= 0) { return type.Name + " needs a " + Whole; }
            }
        }
        return null;
    }

    // One kind of part as a type of its own, with only the features that belong to it
    private static SoftwareType Part(SoftwareType whole, SoftwareCategory kind)
    {
        // Read with an empty category and feature, which are then replaced by the real ones
        StringBuilder text = new StringBuilder();
        text.Append("SoftwareType\n{\nName ").Append(ProductLinks.Quote(kind.Name)).Append('\n');
        if (kind.Description != null) { text.Append("Description ").Append(ProductLinks.Quote(kind.Description)).Append('\n'); }
        text.Append("Random ").Append(ProductLinks.Write(whole.RandomFactor)).Append("\nOptimalDevTime ").Append(ProductLinks.Write(whole.OptimalDevTime)).Append('\n');
        text.Append("SubmarketNames ").Append(ProductLinks.ListOf(new List<string>(whole.SubMarkets))).Append("\nNameGenerator ").Append(ProductLinks.Quote(kind.GetNameGenName()));
        // Coolers, for example, are not there from the first year
        int from = Math.Max(whole.Unlock.HasValue ? whole.Unlock.Value : 0, kind.Unlock.HasValue ? kind.Unlock.Value : 0);
        if (from > 0) { text.Append("\nUnlock ").Append(from); }
        text.Append("\nPopularity 1\nRetention 1\nIterative 1\nIdealPrice 1\nFeatures\n[\n{\nName \"Empty\"\nSpec \"System\"\nDevTime 1\nCodeArt 1\nSubmarkets [ 1; 1; 1 ]\n}\n]\n}\n");
        SoftwareType part = new SoftwareType(TydFromText.ParseOne(text.ToString()) as TydCollection, "Supply Chain Contracts", null);
        part.Categories.Clear();
        part.Categories[kind.Name] = GameVersions.CopyCategory(part, kind);
        part.Features.Clear();
        SpecFeature group = null;
        // Groups come before their own features
        foreach (FeatureBase feature in whole.Features.Values)
        {
            SpecFeature start = feature as SpecFeature;
            if (start != null)
            {
                group = Belongs(start, kind.Name) ? new SpecFeature(Node(start, kind.Name), whole.Name) : null;
                if (group != null) { part.Features[group.Name] = group; }
                continue;
            }
            SubFeature sub = feature as SubFeature;
            if (sub == null || group == null || !Belongs(sub, kind.Name)) { continue; }
            // Scripts cannot be read from here, so features with a script stay as they are
            part.Features[sub.Name] = sub.Level == 3 ? new SubFeature(sub) : new SubFeature(Node(sub, kind.Name), group, whole.Name, null);
        }
        return part;
    }

    private static bool Belongs(FeatureBase feature, string kind)
    {
        return feature.SoftwareCategories == null || feature.SoftwareCategories.ContainsKey(kind);
    }

    // The feature for one kind of part. The name of the whole type is kept with it, because the translations are stored under that name.
    private static TydCollection Node(FeatureBase feature, string kind)
    {
        StringBuilder text = new StringBuilder();
        text.Append("Feature\n{\nName ").Append(ProductLinks.Quote(feature.Name)).Append('\n');
        if (feature.Description != null) { text.Append("Description ").Append(ProductLinks.Quote(feature.Description)).Append('\n'); }
        int from = feature.Unlock.HasValue ? feature.Unlock.Value : 0;
        int here;
        if (feature.SoftwareCategories != null && feature.SoftwareCategories.TryGetValue(kind, out here) && here > from) { from = here; }
        if (from > 0) { text.Append("Unlock ").Append(from).Append('\n'); }
        SpecFeature group = feature as SpecFeature;
        if (group == null) { text.Append("Level ").Append(feature.Level).Append('\n'); }
        else
        {
            text.Append("Spec ").Append(ProductLinks.Quote(group.Spec)).Append("\nOptional ").Append(group.IsForced(kind) ? "False" : "True").Append('\n');
            if (group.Dependencies.Length > 0) { text.Append("Dependencies ").Append(ProductLinks.ListOf(new List<string>(group.Dependencies))).Append('\n'); }
        }
        if (feature.HardwareFactor.HasValue) { text.Append("HardwareFactor ").Append(ProductLinks.Write(feature.HardwareFactor.Value)).Append('\n'); }
        if (feature.RelativeServer >= 0f) { text.Append("RelativeServer ").Append(ProductLinks.Write(feature.RelativeServer)).Append('\n'); }
        text.Append("Server ").Append(ProductLinks.Write(feature.ServerRequirement)).Append("\nDevTime ").Append(ProductLinks.Write(feature.DevTime));
        text.Append("\nCodeArt ").Append(ProductLinks.Write(feature.CodeArtRatio)).Append("\nSubmarkets [ ").Append(ProductLinks.Write(feature.Submarkets[0])).Append("; ");
        text.Append(ProductLinks.Write(feature.Submarkets[1])).Append("; ").Append(ProductLinks.Write(feature.Submarkets[2])).Append(" ]\n}\n");
        return TydFromText.ParseOne(text.ToString()) as TydCollection;
    }

    private static bool Makes(CompanyType company, string type)
    {
        foreach (KeyValuePair<string, string> one in company.Types.Keys) { if (one.Key == type) { return true; } }
        return false;
    }

    private void AddMakers()
    {
        List<string> left = new List<string>(_parts);
        for (int i = 0; i < Makers.Length; i++) { for (int j = 4; j < Makers[i].Length; j++) { left.Remove(Makers[i][j]); } }
        // The old companies also made accessories for computers, such as mice
        StringBuilder extras = new StringBuilder();
        List<string> known = new List<string>();
        for (int i = 0; i < _gone.Count; i++)
        {
            if (_gone[i].Value.Addons == null) { continue; }
            foreach (KeyValuePair<KeyValuePair<string, string>, float> one in _gone[i].Value.Addons)
            {
                string key = one.Key.Key + "|" + one.Key.Value;
                if (known.Contains(key)) { continue; }
                known.Add(key);
                extras.Append("{ Software ").Append(ProductLinks.Quote(one.Key.Key)).Append("; Addon ").Append(ProductLinks.Quote(one.Key.Value)).Append("; Chance ")
                    .Append(ProductLinks.Write(one.Value)).Append(" }\n");
            }
        }
        for (int i = 0; i < Makers.Length; i++)
        {
            string[] row = Makers[i];
            List<string> makes = new List<string>();
            for (int j = 4; j < row.Length; j++) { if (_parts.Contains(row[j])) { makes.Add(row[j]); } }
            if (i == Makers.Length - 1) { makes.AddRange(left); }
            StringBuilder text = new StringBuilder();
            text.Append("CompanyType\n{\nSpecialization ").Append(ProductLinks.Quote(row[0])).Append("\nPerYear ").Append(row[1]).Append("\nMin ").Append(row[2])
                .Append("\nMax ").Append(row[3]).Append("\nFrameworks False\nTypes\n[\n");
            for (int j = 0; j < makes.Count; j++) { text.Append("{ Software ").Append(ProductLinks.Quote(makes[j])).Append("; Chance 1").Append(j == 0
                ? "; Force True" : "").Append(" }\n"); }
            text.Append("]\n");
            if (extras.Length > 0) { text.Append("Addons\n[\n").Append(extras.ToString()).Append("]\n"); }
            text.Append("}\n");
            _place.CompanyTypes[row[0]] = new CompanyType(TydFromText.ParseOne(text.ToString()) as TydCollection);
            _makers.Add(row[0]);
        }
    }

    private static List<string> After(string[] row, int first)
    {
        List<string> rest = new List<string>();
        for (int i = first; i < row.Length; i++) { rest.Add(row[i]); }
        return rest;
    }
}
