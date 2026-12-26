using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Tyd;
using UnityEngine;

// Distribution platforms are built on tools too: a database for the store itself and a 2D editor for what customers see.
// The game keeps this type apart from all others, so data packs cannot change it.
// A platform earns a commission on what others sell, so the makers of its tools get a share of that.
public class Platforms
{
    public bool On = true;

    // Which group of the type needs which tool
    private static string[] Groups = new string[] { "Platform", "Interface" };
    private static string[] Tools = new string[] { "Database Software", "2D Editor" };

    // One per platform and tool. BuyerID is the platform's software, which keeps its number in every new version. Agreed: in use now. What older versions used stays, but no longer pays.
    public List<SupplyLink> Links = new List<SupplyLink>();
    // What each platform earned from others while the mod was watching
    private Dictionary<uint, double> _earned = new Dictionary<uint, double>();
    private Dictionary<uint, double> _sold = new Dictionary<uint, double>();
    // The month in which the version came out that the tools were picked for
    private Dictionary<uint, int> _version = new Dictionary<uint, int>();
    private SpecFeature[] _with = null;
    private SpecFeature[] _without = null;
    private SoftwareType _changed = null;
    private bool _failed = false;

    public void Clear()
    {
        Links.Clear();
        _earned.Clear();
        _sold.Clear();
        _version.Clear();
    }

    // The type stays in memory between games, so it has to go back to how it was
    public void Stop()
    {
        if (_changed == null || _without == null) { return; }
        for (int i = 0; i < Groups.Length; i++) { _changed.Features[Groups[i]] = _without[i]; }
        _changed = null;
        _without = null;
    }

    public void Begin(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        if (!On) { return; }
        _sold.Clear();
        Require(sim, now, choice);
        Watch(sim, now, choice, false);
        // Only what is sold from now on counts
        Count(sim, now, false);
    }

    public void OnDay(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        if (!On) { return; }
        Require(sim, now, choice);
        Watch(sim, now, choice, true);
        Pay(sim, now);
    }

    public void OnMonth()
    {
        for (int i = 0; i < Links.Count; i++)
        {
            Links[i].PaidLastMonth = Links[i].PaidThisMonth;
            Links[i].PaidThisMonth = 0.0;
        }
    }

    public static bool IsPlatform(SoftwareType type)
    {
        return type != null && GameSettings.Instance != null && GameSettings.Instance.simulation != null && type == GameSettings.Instance.simulation.DigitalDistSoft;
    }

    // The platform that runs on this software now, or null for an older version
    private static DistributionPlatform Of(MarketSimulation sim, uint software)
    {
        for (int i = 0; i < sim.DistributionPlatforms.Count; i++)
        {
            DistributionPlatform p = sim.DistributionPlatforms[i];
            if (p.Software != null && p.Software.ID == software) { return p; }
        }
        return null;
    }

    public static SoftwareProduct SoftwareOf(uint id)
    {
        DistributionPlatform p = Of(GameSettings.Instance.simulation, id);
        return p == null ? null : p.Software;
    }

    // A tool is only required once somebody sells it. Before that nobody could build a platform at all.
    private void Require(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        SoftwareType type = sim.DigitalDistSoft;
        if (type == null || _failed) { return; }
        if (_with == null) { ReadGroups(); }
        if (_failed) { return; }
        if (_changed != type)
        {
            Stop();
            SpecFeature[] before = new SpecFeature[Groups.Length];
            for (int i = 0; i < Groups.Length; i++)
            {
                FeatureBase found;
                before[i] = type.Features.TryGetValue(Groups[i], out found) ? found as SpecFeature : null;
                if (before[i] == null)
                {
                    Fail("the platform has no group " + Groups[i]);
                    return;
                }
                _with[i].ID = before[i].ID;
            }
            _without = before;
            _changed = type;
        }
        for (int i = 0; i < Groups.Length; i++)
        {
            SpecFeature wanted = choice.AnyOnSale(Tools[i], GameSettings.Instance.MyCompany, now) ? _with[i] : _without[i];
            if (type.Features[Groups[i]] != wanted) { type.Features[Groups[i]] = wanted; }
        }
    }

    // The game does not let a mod change what a group needs, so the same groups are read again from the game's own text with the tools added
    private void ReadGroups()
    {
        try
        {
            string text = GameData.LoadFullTextAsset("DistributionPlatform");
            for (int i = 0; i < Groups.Length; i++) { text = Require(text, Groups[i], Tools[i]); }
            SoftwareType read = new SoftwareType(TydFromText.ParseOne(text) as TydCollection, null, null);
            SpecFeature[] with = new SpecFeature[Groups.Length];
            for (int i = 0; i < Groups.Length; i++)
            {
                FeatureBase found;
                with[i] = read.Features.TryGetValue(Groups[i], out found) ? found as SpecFeature : null;
                if (with[i] == null || with[i].Dependencies == null || Array.IndexOf(with[i].Dependencies, Tools[i]) < 0)
                {
                    Fail("group " + Groups[i] + " could not be read");
                    return;
                }
            }
            _with = with;
        }
        catch (Exception problem) { Fail(problem.ToString()); }
    }

    // Adds a line under the name of a group. Only groups have a Spec after their name.
    private static string Require(string text, string group, string tool)
    {
        int at = text.IndexOf("Name");
        while (at >= 0)
        {
            int end = text.IndexOf('\n', at);
            if (end < 0) { break; }
            string name = text.Substring(at + 4, end - at - 4).Trim().Trim('"');
            string rest = text.Substring(end + 1);
            if (name == group && rest.TrimStart().StartsWith("Spec")) { return text.Substring(0, end + 1) + "Dependencies\t[ \"" + tool + "\" ]\n" + rest; }
            at = text.IndexOf("Name", end);
        }
        return text;
    }

    private void Fail(string why)
    {
        _failed = true;
        Debug.Log("Supply Chain Contracts: platforms keep the game's own rules: " + why);
    }

    private bool Has(uint software, string tool)
    {
        for (int i = 0; i < Links.Count; i++) { if (Links[i].Agreed && Links[i].BuyerID == software && Links[i].PartType == tool) { return true; } }
        return false;
    }

    // New platforms and new versions of them
    private void Watch(MarketSimulation sim, SDateTime now, PartChoice choice, bool news)
    {
        for (int i = 0; i < sim.DistributionPlatforms.Count; i++)
        {
            DistributionPlatform platform = sim.DistributionPlatforms[i];
            SoftwareProduct software = platform.Software;
            Company owner = platform.Owner;
            if (software == null || owner == null || owner.Bankrupt) { continue; }
            // A new version is built from scratch, so its tools are chosen again
            int version = software.Release.Year * 12 + software.Release.Month;
            int before;
            if (!_version.TryGetValue(software.ID, out before) || before != version)
            {
                _version[software.ID] = version;
                for (int j = 0; j < Links.Count; j++) { if (Links[j].BuyerID == software.ID) { Links[j].Agreed = false; } }
            }
            if (owner.Player)
            {
                AddOwn(choice, software, owner);
                continue;
            }
            SimulatedCompany ai = owner as SimulatedCompany;
            if (ai == null) { continue; }
            // The game makes the platforms of other companies from nothing. A tool nobody sells yet is picked later.
            for (int t = 0; t < Tools.Length; t++)
            {
                if (Has(software.ID, Tools[t])) { continue; }
                SoftwareProduct part = choice.PickForPlatform(ai, Tools[t], now, Tools.Length);
                if (part == null) { continue; }
                if (!software.HasTool(part)) { software.AddTool(part, 0f); }
                Add(software, part, choice.LateTerms(part, ai, now, 0.0, Tools.Length).Share);
                if (news && part.DevCompany == GameSettings.Instance.MyCompany && part.HasToPay(ai))
                {
                    NotificationManager.AddNotification(new ProductDetailNotification(part, ai.Name + " runs its store " + software.Name + " on your " + part.Name, Icons.Name, NotificationManager.NotificationType.Good, null));
                }
            }
        }
    }

    // The player picked the tools in the design window, and the price was agreed when development began
    private void AddOwn(PartChoice choice, SoftwareProduct software, Company owner)
    {
        List<SoftwareProduct> tools = new List<SoftwareProduct>();
        foreach (ValueTuple<SoftwareProduct, float> tool in software.GetTools())
        {
            SoftwareProduct part = tool.Item1;
            if (part != null && part.IsMock && part.MockSucceeded != null) { part = part.MockSucceeded; }
            if (part != null && part.Type != null && Array.IndexOf(Tools, part.Type.Name) >= 0) { tools.Add(part); }
        }
        for (int i = 0; i < tools.Count; i++)
        {
            if (Has(software.ID, tools[i].Type.Name)) { continue; }
            PartAgreement deal = SupplyLedger.Instance.Agreements.Find(software.ID, tools[i].ID);
            Add(software, tools[i], deal != null ? deal.Share : choice.LateTerms(tools[i], owner, software.DevStart, 0.0, tools.Count).Share);
        }
    }

    private void Add(SoftwareProduct software, SoftwareProduct part, double share)
    {
        // The same tool as in an older version, at the price of today
        for (int i = 0; i < Links.Count; i++)
        {
            if (Links[i].BuyerID != software.ID || Links[i].PartID != part.ID) { continue; }
            Links[i].Share = share;
            Links[i].Agreed = true;
            return;
        }
        SupplyLink link = new SupplyLink();
        link.BuyerID = software.ID;
        link.PartID = part.ID;
        link.PartType = part.Type.Name;
        link.Share = share;
        link.Agreed = true;
        Links.Add(link);
    }

    // What every platform earned from other companies since the last time. The game does not keep this anywhere, so it is worked out the same way:
    // the digital part of each product's sales, divided over the platforms it is sold on by their number of users.
    private Dictionary<uint, double> Count(MarketSimulation sim, SDateTime now, bool counting)
    {
        Dictionary<uint, double> commission = new Dictionary<uint, double>();
        double digital = 1.0 - MarketSimulation.GetPhysicalVsDigital(now);
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.DevCompany == null || product.IsMock || product.InHouse || product.Category == null || product.Category.Hardware) { continue; }
            double sales = product.Sum - product.LicenseSum;
            double before;
            bool known = _sold.TryGetValue(product.ID, out before);
            _sold[product.ID] = sales;
            // Seen for the first time while watching: it came out since the last time
            double earned = known ? sales - before : (counting ? sales : 0.0);
            if (earned <= 0.0) { continue; }
            List<DistributionPlatform> on = product.DevCompany.GetPlatforms();
            if (on == null) { continue; }
            double users = 0.0;
            for (int i = 0; i < on.Count; i++) { users += on[i].ActualUsers; }
            if (users <= 0.0) { continue; }
            for (int i = 0; i < on.Count; i++)
            {
                if (on[i].Software == null || !on[i].HasToPay(product.DevCompany)) { continue; }
                double sum;
                commission.TryGetValue(on[i].Software.ID, out sum);
                commission[on[i].Software.ID] = sum + earned * digital * on[i].ActualUsers / users * on[i].GetCut();
            }
        }
        return commission;
    }

    private void Pay(MarketSimulation sim, SDateTime now)
    {
        Dictionary<uint, double> commission = Count(sim, now, true);
        foreach (KeyValuePair<uint, double> c in commission)
        {
            double sum;
            _earned.TryGetValue(c.Key, out sum);
            _earned[c.Key] = sum + c.Value;
        }
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            double earned;
            if (!link.Agreed || link.Share <= 0.0 || !commission.TryGetValue(link.BuyerID, out earned) || earned <= 0.0) { continue; }
            DistributionPlatform platform = Of(sim, link.BuyerID);
            SoftwareProduct part = SupplyLedger.Find(link.PartID);
            if (platform == null || platform.Owner == null) { continue; }
            if (SupplyLedger.NoMaker(part) || !part.HasToPay(platform.Owner))
            {
                link.FreeUnits += 1.0;
                continue;
            }
            double amount = earned * link.Share;
            platform.Owner.MakeTransaction(-amount, Company.TransactionCategory.Licenses, true, part.Name, true);
            part.DevCompany.MakeTransaction(amount, Company.TransactionCategory.Licenses, true, part.Name, true);
            part.AddToCashflow(0, 0, 0, 0f, (float)amount, now);
            link.PaidTotal += amount;
            link.PaidThisMonth += amount;
            link.Spent += amount;
        }
    }

    public string Summary()
    {
        double paid = 0.0;
        for (int i = 0; i < Links.Count; i++) { paid += Links[i].PaidTotal; }
        double earned = 0.0;
        foreach (double e in _earned.Values) { earned += e; }
        CultureInfo c = CultureInfo.InvariantCulture;
        return "platforms " + (_changed == null ? "as in the game" : "need tools") + ", tools picked " + Links.Count + ", commission " + earned.ToString("0", c) + ", paid to tools " + paid.ToString("0", c);
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCPLAT1");
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink l = Links[i];
            text.Append("\nL|").Append(l.BuyerID).Append('|').Append(l.PartID).Append('|').Append(l.PartType).Append('|').Append(l.Share.ToString("R", c));
            text.Append('|').Append(l.PaidTotal.ToString("R", c)).Append('|').Append(l.PaidThisMonth.ToString("R", c)).Append('|').Append(l.PaidLastMonth.ToString("R", c)).Append('|').Append(l.FreeUnits.ToString("R", c)).Append('|').Append(l.Agreed ? 1 : 0);
        }
        foreach (KeyValuePair<uint, int> v in _version) { text.Append("\nV|").Append(v.Key).Append('|').Append(v.Value); }
        foreach (KeyValuePair<uint, double> e in _earned) { text.Append("\nE|").Append(e.Key).Append('|').Append(e.Value.ToString("R", c)); }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCPLAT1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "E" && f.Length == 3) { _earned[uint.Parse(f[1], c)] = double.Parse(f[2], c); }
            if (f[0] == "V" && f.Length == 3) { _version[uint.Parse(f[1], c)] = int.Parse(f[2], c); }
            if (f[0] != "L" || f.Length != 10) { continue; }
            SupplyLink l = new SupplyLink();
            l.BuyerID = uint.Parse(f[1], c);
            l.PartID = uint.Parse(f[2], c);
            l.PartType = f[3];
            l.Share = double.Parse(f[4], c);
            l.PaidTotal = double.Parse(f[5], c);
            l.Spent = l.PaidTotal;
            l.PaidThisMonth = double.Parse(f[6], c);
            l.PaidLastMonth = double.Parse(f[7], c);
            l.FreeUnits = double.Parse(f[8], c);
            l.Agreed = f[9] == "1";
            Links.Add(l);
        }
    }
}
