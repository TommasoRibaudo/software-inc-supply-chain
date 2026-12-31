using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Tyd;
using UnityEngine;
using UnityEngine.UI;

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
    // Units sold without a box, for each product and add-on
    private Dictionary<ulong, double> _sold = new Dictionary<ulong, double>();
    // The month in which the version came out that the tools were picked for
    private Dictionary<uint, int> _version = new Dictionary<uint, int>();
    private SpecFeature[] _with = null;
    private SpecFeature[] _without = null;
    private SoftwareType _changed = null;
    private bool _failed = false;
    // Tools that somebody sells, one for each group
    private bool[] _wanted = new bool[2];
    // The buttons that open the design window of a platform, switched off while it is open
    private List<Button> _off = new List<Button>();
    // The game hides the list of tools for a platform, so it is moved to a visible place while that window is open
    private GameObject _place = null;
    private Transform _home = null;
    private Transform[] _moved = null;
    private int[] _order = null;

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
        for (int i = 0; i < _off.Count; i++) { if (_off[i] != null) { _off[i].interactable = true; } }
        _off.Clear();
        PutListBack();
        if (_changed == null || _without == null) { return; }
        for (int i = 0; i < Groups.Length; i++) { _changed.Features[Groups[i]] = _without[i]; }
        _changed = null;
        _without = null;
    }

    public void Begin(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        if (!On) { return; }
        _sold.Clear();
        Require(now, choice);
        Watch(sim, now, choice, false);
        // Only what is sold from now on counts
        Count(sim, now, false);
    }

    public void OnDay(MarketSimulation sim, SDateTime now, PartChoice choice)
    {
        if (!On) { return; }
        Require(now, choice);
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
    private void Require(SDateTime now, PartChoice choice)
    {
        for (int i = 0; i < Tools.Length; i++) { _wanted[i] = choice.AnyOnSale(Tools[i], GameSettings.Instance.MyCompany, now); }
    }

    // Every frame. The game opens the design window of a platform without its list of required software, and fails when there should be one.
    // So the tools are only required while that window is open, and the window is told to fill itself again.
    public void OnFrame()
    {
        if (!On || _failed || HUD.Instance == null || HUD.Instance.docWindow == null) { return; }
        DesignDocumentWindow window = HUD.Instance.docWindow;
        bool open = window.Window != null && window.Window.Shown && window.IsDistribution();
        if (!open)
        {
            Stop();
            return;
        }
        if (_changed != null) { return; }
        Change(window.SelectedType);
        if (_changed == null) { return; }
        // The game only picks tools by itself on its first page, and a platform has a page of its own
        int page = window.CurrentPage;
        window.CurrentPage = 0;
        try { window.UpdateTypeRelatedCombos(true); }
        finally { window.CurrentPage = page; }
        // Takes away the buttons of that first page again
        window.UpdatePageTitle();
        ShowList(window);
        // Opening it a second time would fail in the same way
        foreach (Button button in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!button.interactable || !Opens(button)) { continue; }
            button.interactable = false;
            _off.Add(button);
        }
    }

    // Into the empty space below the name
    private void ShowList(DesignDocumentWindow window)
    {
        if (_place != null || window.NeedsRect == null || window.NeedsLabel == null || window.ProductName == null) { return; }
        Transform home = window.NeedsRect.parent;
        VerticalLayoutGroup model = home == null ? null : home.GetComponent<VerticalLayoutGroup>();
        Transform rows = window.ProductName.transform.parent;
        if (model == null || window.NeedsLabel.transform.parent != home || rows == null || rows.parent == null) { return; }
        _place = new GameObject("SupplyChainTools");
        RectTransform rect = _place.AddComponent<RectTransform>();
        rect.SetParent(rows.parent, false);
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = new Vector2(2f, 2f);
        rect.offsetMax = new Vector2(-2f, -100f);
        VerticalLayoutGroup group = _place.AddComponent<VerticalLayoutGroup>();
        group.padding = model.padding;
        group.spacing = model.spacing;
        group.childAlignment = model.childAlignment;
        group.childControlWidth = model.childControlWidth;
        group.childControlHeight = model.childControlHeight;
        group.childForceExpandWidth = model.childForceExpandWidth;
        group.childForceExpandHeight = false;
        _home = home;
        _moved = new Transform[] { window.NeedsLabel.transform, window.NeedsRect };
        _order = new int[] { _moved[0].GetSiblingIndex(), _moved[1].GetSiblingIndex() };
        for (int i = 0; i < _moved.Length; i++) { _moved[i].SetParent(rect, false); }
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
    }

    private void PutListBack()
    {
        if (_moved != null && _home != null)
        {
            // Lowest place first, so each one ends where it was
            int first = _order[0] <= _order[1] ? 0 : 1;
            for (int i = 0; i < 2; i++)
            {
                int which = i == 0 ? first : 1 - first;
                if (_moved[which] == null) { continue; }
                _moved[which].SetParent(_home, false);
                _moved[which].SetSiblingIndex(_order[which]);
            }
        }
        if (_place != null) { UnityEngine.Object.Destroy(_place); }
        _place = null;
        _home = null;
        _moved = null;
        _order = null;
    }

    public static bool Opens(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++) { if (button.onClick.GetPersistentMethodName(i) == "OpenDistribution") { return true; } }
        return false;
    }

    private void Change(SoftwareType type)
    {
        if (type == null) { return; }
        if (_with == null) { ReadGroups(); }
        if (_failed) { return; }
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
        for (int i = 0; i < Groups.Length; i++)
        {
            if (_wanted[i]) { type.Features[Groups[i]] = _with[i]; }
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
                if (news && !SupplyLedger.NoMaker(part) && part.DevCompany != ai && !SupplyLedger.IsFree(part))
                {
                    SupplyLedger.Instance.News.Hear("store", Newspaper.Section.Business, 0.4 + 0.5 * Press.Size(ai.Money), ai, part.DevCompany, software.Name + " now runs on " + part.Name,
                        ai.Name + " has picked " + part.Name + " (" + Press.Type(part.Type.Name) + ") by " + part.DevCompany.Name + " for its store " + software.Name + ". " + part.DevCompany.Name + " gets a part of what the store earns.");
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

    // A player's platform only earns on what its servers could deliver. The game keeps both numbers from its last round of sales.
    private static double Delivered(DistributionPlatform platform)
    {
        if (!platform.Owner.Player) { return 1.0; }
        if (platform.ActualItemSales <= 0f) { return 0.0; }
        return Math.Max(0.0, Math.Min(1.0, (double)platform.ItemSales / platform.ActualItemSales));
    }

    // What every platform earned from other companies since the last time. The game does not keep this anywhere, so it is worked out the same way:
    // everything sold without a box, at the full price, divided over the platforms it is sold on by their number of users.
    // For a subscription the game counts every subscriber again each time they pay.
    private Dictionary<uint, double> Count(MarketSimulation sim, SDateTime now, bool counting)
    {
        Dictionary<uint, double> commission = new Dictionary<uint, double>();
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (product.DevCompany == null || product.IsMock || product.InHouse || product.Category == null || product.Category.Hardware) { continue; }
            double units = New((ulong)product.ID << 32, (double)product.UnitSum - product.TotalPhysical, counting);
            double paid = units * product.Price / (product.SubscriptionBased ? Math.Max(1, GameSettings.DaysPerMonth) : 1);
            Divide(commission, product.DevCompany, product.ExclusiveStore, paid);
            foreach (AddOnProduct addon in product.GetAllAddons())
            {
                if (addon.Owner == null) { continue; }
                double more = New(((ulong)product.ID << 32) + addon.ID + 1, (double)addon.Sales - addon.TotalPhysical, counting);
                Divide(commission, addon.Owner, null, more * addon.Price);
            }
        }
        return commission;
    }

    // How much a total has grown since the last time
    private double New(ulong what, double total, bool counting)
    {
        double before;
        bool known = _sold.TryGetValue(what, out before);
        _sold[what] = total;
        // Seen for the first time while watching: it came out since the last time
        return known ? total - before : (counting ? total : 0.0);
    }

    private static void Divide(Dictionary<uint, double> commission, Company seller, DistributionPlatform only, double paid)
    {
        if (paid <= 0.0) { return; }
        List<DistributionPlatform> on = seller.GetPlatforms();
        if (only == null && on == null) { return; }
        int count = only != null ? 1 : on.Count;
        double users = 0.0;
        for (int i = 0; i < count; i++) { users += (only ?? on[i]).ActualUsers; }
        if (users <= 0.0) { return; }
        for (int i = 0; i < count; i++)
        {
            DistributionPlatform platform = only ?? on[i];
            if (platform.Software == null || platform.Owner == null || !platform.HasToPay(seller)) { continue; }
            double sum;
            commission.TryGetValue(platform.Software.ID, out sum);
            commission[platform.Software.ID] = sum + paid * platform.ActualUsers / users * platform.GetCut() * Delivered(platform);
        }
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
            if (SupplyLedger.NoMaker(part) || !Publishers.Pays(part, platform.Owner))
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
        return "platforms " + (!On || _failed ? "as in the game" : "need " + (_wanted[0] ? "a" : "no") + " database and " + (_wanted[1] ? "a" : "no") + " 2D editor") + ", tools picked " + Links.Count + ", commission " + earned.ToString("0", c) + ", paid to tools " + paid.ToString("0", c);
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
