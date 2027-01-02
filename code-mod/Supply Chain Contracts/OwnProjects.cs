using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public class PartsQuality
{
    // 0.08 for 8% better
    public double Shift;
    public uint Best;
    public uint Weakest;
}

// The same rule for the player's own products: good parts make them better, poor parts make them worse.
// The design window shows it, and what the parts cost, while choosing. It is applied once, when a project goes into beta and its quality is final.
public class OwnProjects : ModBehaviour
{
    public static OwnProjects Instance;

    // Projects that already got their change, by product number
    public HashSet<uint> Done = new HashSet<uint>();
    // What the parts did to the quality of each product, and the best and the weakest of them
    private Dictionary<uint, PartsQuality> _quality = new Dictionary<uint, PartsQuality>();
    // False for a save from before this rule: projects already in beta are then left alone
    public bool Loaded = false;

    private const double TypicalWork = 0.8;    // team quality used for the forecast

    private string _shownFor = "";
    private Text _heading = null;
    private string _header = "";
    private float _wait = 0f;
    // Prices of today, so they are only worked out once
    private Dictionary<uint, PartTerms> _terms = new Dictionary<uint, PartTerms>();
    private string _termsFor = "";
    private int _parts = 1;
    private ProductWindow _picker = null;
    private DesignCosts _costs = new DesignCosts();
    private DesignMarket _market = new DesignMarket();

    public override void OnActivate()
    {
        Instance = this;
    }

    public override void OnDeactivate()
    {
        if (_heading != null) { _heading.text = _header; }
        Clear();
    }

    public void Clear()
    {
        Done.Clear();
        _quality.Clear();
        Loaded = false;
        _shownFor = "";
        _terms.Clear();
        _termsFor = "";
    }

    public void Begin(Company player)
    {
        if (!Loaded)
        {
            foreach (WorkItem work in player.WorkItems)
            {
                SoftwareAlpha project = work as SoftwareAlpha;
                if (project != null && project.InBeta && project.SWID.HasValue) { Done.Add(project.SWID.Value); }
            }
        }
        Loaded = true;
    }

    private void Update()
    {
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || GameSettings.Instance == null || GameSettings.Instance.MyCompany == null) { return; }
        Company player = GameSettings.Instance.MyCompany;
        // Every frame, because a project can be released right after it goes into beta
        foreach (WorkItem work in player.WorkItems)
        {
            SoftwareAlpha project = work as SoftwareAlpha;
            if (project != null && project.InBeta && !project.Released) { Finish(ledger.Choice, player, project); }
        }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f || HUD.Instance == null) { return; }
        _wait = 0.3f;
        ShowInDesign(ledger.Choice, HUD.Instance.docWindow);
    }

    private void Finish(PartChoice choice, Company player, SoftwareAlpha project)
    {
        // Work for others and add-ons are left alone
        if (project.AddOn || project.contract != null || project.ActiveDeal != null || !project.SWID.HasValue || project.Needs == null || project.Needs.Count == 0) { return; }
        if (Done.Contains(project.SWID.Value)) { return; }
        Dictionary<string, SoftwareProduct> parts = new Dictionary<string, SoftwareProduct>();
        foreach (KeyValuePair<string, SoftwareProduct> need in project.Needs)
        {
            SoftwareProduct part = need.Value;
            if (part != null && part.IsMock) { part = part.MockSucceeded; }
            // One of your own parts is not finished yet, so its quality is not known
            if (part == null) { return; }
            parts[need.Key] = part;
        }
        Done.Add(project.SWID.Value);
        // Compared with what was on sale when the project began, as the design window showed it
        double change = choice.Change(parts, player, project.DevStart);
        double before = project.GetQuality();
        for (int i = 0; i < project.Features.Length; i++)
        {
            SoftwareWorkItem.FeatureProgress feature = project.Features[i];
            if (feature.CDevTime > 0.0) { feature.Qual = PartChoice.Clamp(feature.Qual + change); }
            if (feature.ADevTime > 0.0) { feature.Qual2 = PartChoice.Clamp(feature.Qual2 + change); }
        }
        double after = project.GetQuality();
        double shift = before <= 0.0 ? 0.0 : after / before - 1.0;
        CultureInfo c = CultureInfo.InvariantCulture;
        Debug.Log("Supply Chain Contracts: own project " + project.SWID.Value + " change " + change.ToString("0.0000", c) + ", quality " + before.ToString("0.0000",
            c) + " to " + after.ToString("0.0000", c));
        if (Math.Abs(shift) < 0.005) { return; }
        PartsQuality quality = Extremes(parts);
        quality.Shift = shift;
        _quality[project.SWID.Value] = quality;
    }

    // Empty when the parts made no difference, or when the product is from before this was kept
    public string QualityText(uint product)
    {
        PartsQuality quality;
        if (!_quality.TryGetValue(product, out quality)) { return ""; }
        string text = "Its parts changed its quality by " + Percent(quality.Shift);
        SoftwareProduct best = SupplyLedger.Find(quality.Best);
        SoftwareProduct weakest = SupplyLedger.Find(quality.Weakest);
        if (best == null || weakest == null || best == weakest) { return text; }
        return text + ". Best: " + Named(best) + ". Weakest: " + Named(weakest);
    }

    public string SaveQuality()
    {
        StringBuilder text = new StringBuilder("SC1");
        foreach (KeyValuePair<uint, PartsQuality> q in _quality) { text.Append('|').Append(q.Key).Append(':').Append(q.Value.Shift.ToString("R",
            CultureInfo.InvariantCulture)).Append(':').Append(q.Value.Best).Append(':').Append(q.Value.Weakest); }
        return text.ToString();
    }

    public void LoadQuality(string text)
    {
        _quality.Clear();
        if (!text.StartsWith("SC1")) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] all = text.Split('|');
        for (int i = 1; i < all.Length; i++)
        {
            string[] f = all[i].Split(':');
            if (f.Length != 4) { continue; }
            PartsQuality quality = new PartsQuality();
            quality.Shift = Num.D(f[1]);
            quality.Best = Num.U(f[2]);
            quality.Weakest = Num.U(f[3]);
            _quality[Num.U(f[0])] = quality;
        }
    }

    private static string Percent(double x)
    {
        int whole = (int)Math.Round(x * 100.0);
        return (whole > 0 ? "+" : "") + whole + "%";
    }

    private static PartsQuality Extremes(Dictionary<string, SoftwareProduct> parts)
    {
        SoftwareProduct best = null;
        SoftwareProduct worst = null;
        foreach (SoftwareProduct part in parts.Values)
        {
            if (best == null || part.RealQuality > best.RealQuality) { best = part; }
            if (worst == null || part.RealQuality < worst.RealQuality) { worst = part; }
        }
        PartsQuality quality = new PartsQuality();
        quality.Best = best.ID;
        quality.Weakest = worst.ID;
        return quality;
    }

    private static string Named(SoftwareProduct part)
    {
        return part.Name + " (" + SoftwareType.GetQualityLabel(part.RealQuality) + ")";
    }

    private static SoftwareCategory Category(DesignDocumentWindow window)
    {
        SoftwareType type = window.SelectedType;
        return type == null ? null : window.GetCategory(type);
    }

    // null when the ledger does not run
    private PartTerms Today(SoftwareProduct part, float standard)
    {
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || part.IsMock || part.Type == null) { return null; }
        PartTerms terms;
        if (!_terms.TryGetValue(part.ID, out terms))
        {
            Company player = GameSettings.Instance.MyCompany;
            if (part.HasToPay(player)) { terms = ledger.Choice.Terms(part, part.Type.Name, player, SDateTime.Now(), standard, _parts); }
            else
            {
                terms = new PartTerms();
                if (standard > 0f) { terms.Price = PartTerms.MakingCost; }
            }
            _terms[part.ID] = terms;
        }
        return terms;
    }

    private static string Cost(PartTerms terms, float standard)
    {
        if (terms == null) { return ""; }
        if (standard > 0f) { return Utilities.Currency(terms.Price * standard, true, false); }
        return terms.Share < 0.0005 ? "free" : (terms.Share * 100.0).ToString("0.0") + "%";
    }

    // A column in the list where a part is picked. The game shows every column whose name starts with "Product".
    private void AddToPicker()
    {
        if (_picker != null) { return; }
        _picker = HUD.Instance.GetProductWindow("DesignDoc");
        if (_picker == null || _picker.ProductList == null) { return; }
        _picker.ProductList.AddColumn("ProductTerms", PickerLabel, PickerOrder, false, 170f, null);
        GUIColumn added = _picker.ProductList["ProductTerms"];
        GUIColumn review = _picker.ProductList["ProductReview"];
        if (added == null) { return; }
        added.Header.text = "Quality and price";
        // Next to the stars: that is the choice
        if (review != null) { added.transform.SetSiblingIndex(review.transform.GetSiblingIndex() + 1); }
    }

    private float PickerStandard(SoftwareProduct part)
    {
        if (HUD.Instance == null || HUD.Instance.docWindow == null || !HUD.Instance.docWindow.Window.Shown || part.Type == null) { return -1f; }
        return SupplyLedger.PartPrice(Category(HUD.Instance.docWindow), part.Type.Name);
    }

    private object PickerLabel(object x)
    {
        SoftwareProduct part = x as SoftwareProduct;
        if (part == null) { return ""; }
        float standard = PickerStandard(part);
        // The same list is used to pick operating systems and sequels, which cost nothing here
        if (standard < 0f || !IsNeeded(part.Type.Name)) { return "-"; }
        string cost = Cost(Today(part, standard), standard);
        if (cost == "") { return "-"; }
        // The stars are reviews and often differ from the quality that counts here
        return SoftwareType.GetQualityLabel(part.RealQuality) + ", " + (standard > 0f ? cost + " a unit" : (cost == "free" ? cost : cost
            + (Platforms.IsPlatform(HUD.Instance.docWindow.SelectedType) ? " of commission" : " of sales")));
    }

    private int PickerOrder(object a, object b)
    {
        return PickerValue(a).CompareTo(PickerValue(b));
    }

    private double PickerValue(object x)
    {
        SoftwareProduct part = x as SoftwareProduct;
        if (part == null) { return 0.0; }
        float standard = PickerStandard(part);
        PartTerms terms = standard < 0f ? null : Today(part, standard);
        return terms == null ? 0.0 : terms.Price + terms.Share;
    }

    private bool IsNeeded(string type)
    {
        foreach (KeyValuePair<Button, KeyValuePair<string, SoftwareProduct>> need in HUD.Instance.docWindow.NeedsList)
        {
            if (need.Key != null && need.Key.gameObject.activeSelf && need.Value.Key == type) { return true; }
        }
        return false;
    }

    // Quality and price behind the name of each chosen tool, and what they do together in the heading
    private void ShowInDesign(PartChoice choice, DesignDocumentWindow window)
    {
        if (window == null || window.Window == null || !window.Window.Shown || window.NeedsList == null)
        {
            _shownFor = "";
            return;
        }
        AddToPicker();
        SoftwareCategory category = Category(window);
        int count = 0;
        foreach (Button button in window.NeedsList.Keys) { if (button != null && button.gameObject.activeSelf) { count++; } }
        SDateTime today = SDateTime.Now();
        string termsFor = today.Year + " " + today.Month + " " + today.Day + " " + count + " " + (category == null ? "" : category.Name);
        if (termsFor != _termsFor)
        {
            _termsFor = termsFor;
            _parts = count;
            _terms.Clear();
        }
        StringBuilder now = new StringBuilder();
        double perUnit = 0.0;
        bool hasParts = false;
        double ofSales = 0.0;
        Dictionary<string, SoftwareProduct> parts = new Dictionary<string, SoftwareProduct>();
        bool known = true;
        foreach (KeyValuePair<Button, KeyValuePair<string, SoftwareProduct>> need in window.NeedsList)
        {
            if (need.Key == null || !need.Key.gameObject.activeSelf) { continue; }
            SoftwareProduct part = need.Value.Value;
            if (part == null) { continue; }
            float standard = SupplyLedger.PartPrice(category, need.Value.Key);
            PartTerms terms = Today(part, standard);
            if (terms != null)
            {
                perUnit += (terms.Price - 1.0) * standard;
                if (standard > 0f) { hasParts = true; }
                ofSales += terms.Share;
            }
            string label = part.Name + " (" + (part.IsMock ? "unfinished" : SoftwareType.GetQualityLabel(part.RealQuality) + ", " + Cost(terms, standard)) + ")";
            Text text = need.Key.GetComponentInChildren<Text>();
            if (text != null && text.text != label)
            {
                // The button is narrow
                if (!text.resizeTextForBestFit)
                {
                    text.resizeTextMaxSize = text.fontSize;
                    text.resizeTextMinSize = 6;
                    text.resizeTextForBestFit = true;
                }
                text.text = label;
            }
            if (part.IsMock) { known = false; }
            else { parts[need.Value.Key] = part; }
            now.Append(need.Value.Key).Append(part.ID).Append(' ');
        }
        // New rows first: the other one remembers which row is which
        _market.Show(window, category);
        _costs.Show(window, category, ofSales);
        Text heading = window.NeedsLabel == null ? null : window.NeedsLabel.GetComponentInChildren<Text>();
        // The game writes the heading when the page opens, so wait for that
        if (heading == null || !heading.gameObject.activeInHierarchy) { return; }
        if (heading != _heading)
        {
            _heading = heading;
            _header = heading.text;
            // It would look for the changed text in the language files and mark it as missing
            TextLoc translate = heading.GetComponent<TextLoc>();
            if (translate != null) { translate.enabled = false; }
        }
        // Next to the manufacturing cost, which the game works out with standard parts
        string cost = hasParts ? (perUnit < 0.0 ? "-" : "+") + Utilities.Currency(Math.Abs(perUnit), true, false) + " a unit" : "";
        if (ofSales > 0.0 || !hasParts) { cost += (hasParts ? ", " : "") + (ofSales * 100.0).ToString("0.0") + "%"; }
        now.Append(cost).Append(_termsFor);
        if (now.ToString() == _shownFor) { return; }
        _shownFor = now.ToString();
        if (parts.Count == 0 || !known)
        {
            heading.text = _header;
            return;
        }
        double q = PartChoice.Clamp(TypicalWork + choice.Change(parts, GameSettings.Instance.MyCompany, SDateTime.Now()));
        double shift = q * (1.0 + q) / (TypicalWork * (1.0 + TypicalWork)) - 1.0;
        heading.text = _header + " (quality " + Percent(shift) + ", cost " + cost + ")";
    }
}
