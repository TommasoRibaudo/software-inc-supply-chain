using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// The game's publishers only get their part of what shops sell. With a new deal they also get it from companies and businesses that pay to use the product.
// And the player can let the publisher's group use the product for free, for a smaller cut.
// Both are conditions in the game's own list for each deal, so the game saves them and shows them.
public class Publishers
{
    public static bool On = true;
    public const string FreeUse = "FreeUseForPublisher";
    // Deals from before this rule do not have it, and stay as they were agreed
    public const string Licences = "ShareOfLicences";

    // How much smaller the cut gets: a little, and more for something that many products are built on
    private const double Smallest = 0.02;
    private const double PerUse = 0.3;
    private const double Largest = 0.12;
    private const int Years = 5;

    private HashSet<PublisherDeal> _old = new HashSet<PublisherDeal>();
    // What other companies had paid in all, the last time each product was looked at
    private Dictionary<uint, double> _seen = new Dictionary<uint, double>();
    // What businesses paid today. The publisher's part of the shop sales they replace is given back before.
    public Dictionary<uint, double> FromBusinesses = new Dictionary<uint, double>();
    // What the components of parts cost that went to other companies since the last share-out. Saved, because a delivery can come right before a save.
    private Dictionary<uint, double> _components = new Dictionary<uint, double>();
    private double _paid = 0.0;
    private double _givenBack = 0.0;
    private Toggle _toggle = null;
    private SoftwareType _shown = null;
    private bool _open = false;
    private float _wait = 0f;
    // For the type in the design window: how many recent products of each group are built on such a product
    private Dictionary<string, int> _users = new Dictionary<string, int>();

    // The game makes one tick box for each condition that raises the cut. Once it is there, the condition lowers the cut.
    public static void AddCondition()
    {
        if (Localization.CurrentTranslation != null)
        {
            Localization.CurrentTranslation.GetAllValues()[FreeUse] = new string[] { "Free use for publisher" };
            Localization.CurrentTranslation.GetAllValues()[Licences] = new string[] { "Share of licences" };
        }
        if (On) { PublisherDeal.DealRoyalty[FreeUse] = (float)Smallest; }
    }

    public static void RemoveCondition()
    {
        PublisherDeal.DealRoyalty.Remove(FreeUse);
    }

    public void Clear()
    {
        _old.Clear();
        _seen.Clear();
        FromBusinesses.Clear();
        _components.Clear();
        _paid = _givenBack = 0.0;
        _toggle = null;
        _shown = null;
        _open = false;
        if (On) { AddCondition(); }
    }

    // Every deal that is there now and is not marked was agreed under the old rules
    public void Begin()
    {
        _old.Clear();
        if (!On) { return; }
        Company player = GameSettings.Instance.MyCompany;
        foreach (WorkItem item in player.WorkItems)
        {
            SoftwareWorkItem work = item as SoftwareWorkItem;
            if (work != null && work.Publishing != null && !work.Publishing.Deals.Contains(Licences)) { _old.Add(work.Publishing); }
        }
        for (int i = 0; i < player.Products.Count; i++)
        {
            PublisherDeal deal = player.Products[i].Publishing;
            if (deal != null && !deal.Deals.Contains(Licences)) { _old.Add(deal); }
        }
    }

    // What came in while the mod was not looking is not shared
    public void StartCounting()
    {
        List<SoftwareProduct> own = GameSettings.Instance.MyCompany.Products;
        for (int i = 0; i < own.Count; i++) { if (own[i].Publishing != null) { _seen[own[i].ID] = own[i].LicenseSum; } }
    }

    private void Mark(PublisherDeal deal, SoftwareProduct product)
    {
        if (deal == null || deal.Deals == null || deal.Deals.Contains(Licences) || _old.Contains(deal)) { return; }
        // Agreed after the release: what came in before is not shared
        if (product != null) { _seen[product.ID] = product.LicenseSum; }
        deal.Deals.Add(Licences);
        Debug.Log("Supply Chain Contracts: new deal with " + deal.Publisher.Name + (deal.Deals.Contains(FreeUse) ? ", with free use" : ""));
    }

    // Also right before saving, so that no new deal can be taken for an old one
    public void MarkNew()
    {
        if (!On || GameSettings.Instance == null || GameSettings.Instance.MyCompany == null) { return; }
        Company player = GameSettings.Instance.MyCompany;
        foreach (WorkItem item in player.WorkItems)
        {
            SoftwareWorkItem work = item as SoftwareWorkItem;
            if (work != null) { Mark(work.Publishing, null); }
        }
        for (int i = 0; i < player.Products.Count; i++) { Mark(player.Products[i].Publishing, player.Products[i]); }
    }

    private static Company Head(Company company)
    {
        return company != null && company.OwnerCompany != null ? company.OwnerCompany : company;
    }

    // Does this company use the product for free, because of what the player agreed with its publisher?
    public static bool Free(SoftwareProduct part, Company user)
    {
        if (!On || part == null || user == null || part.Publishing == null || part.Publishing.Publisher == null || user.Player) { return false; }
        return part.Publishing.Deals != null && part.Publishing.Deals.Contains(FreeUse) && Head(user) == Head(part.Publishing.Publisher);
    }

    // The game's own rule for who pays, and free use on top
    public static bool Pays(SoftwareProduct part, Company user)
    {
        return part.HasToPay(user) && !Free(part, user);
    }

    // Components are paid before anybody earns something, so the publisher only shares in what is left of a computer part
    public void Used(SoftwareProduct part, double components)
    {
        double before;
        _components.TryGetValue(part.ID, out before);
        _components[part.ID] = before + components;
    }

    // After everybody paid for the day
    public void OnDay(SDateTime now)
    {
        if (!On) { return; }
        MarkNew();
        Company player = GameSettings.Instance.MyCompany;
        for (int i = 0; i < player.Products.Count; i++)
        {
            SoftwareProduct product = player.Products[i];
            PublisherDeal deal = product.Publishing;
            if (deal == null || deal.Publisher == null || deal.Deals == null || !deal.Deals.Contains(Licences) || product.Archived) { continue; }
            double before;
            _seen.TryGetValue(product.ID, out before);
            _seen[product.ID] = product.LicenseSum;
            double earned = product.LicenseSum - before;
            double more;
            if (FromBusinesses.TryGetValue(product.ID, out more)) { earned += more; }
            double components;
            if (earned > 0.0 && _components.TryGetValue(product.ID, out components)) { earned = Math.Max(0.0, earned - components); }
            if (earned == 0.0) { continue; }
            double cut = earned * deal.GetApplicableRoyalty();
            player.MakeTransaction(-cut, Company.TransactionCategory.Royalties, true, product.Name, false);
            deal.Publisher.MakeTransaction(cut, Company.TransactionCategory.Royalties, true, product.Name, false);
            product.AddLoss((float)cut, SoftwareProduct.LossType.Publisher, true, false);
            // Less profit, the same sales
            product.AddToCashflow(0, 0, 0, 0f, (float)-cut, 0f, now);
            deal.AddCut(cut);
            _paid += cut;
        }
        FromBusinesses.Clear();
        _components.Clear();
    }

    // The game takes the monthly licence fee from everybody outside the group. Who has free use gets it back.
    public void OnMonth(SDateTime now)
    {
        if (!On) { return; }
        Company player = GameSettings.Instance.MyCompany;
        for (int i = 0; i < player.Products.Count; i++)
        {
            SoftwareProduct product = player.Products[i];
            if (product.Publishing == null || product.Publishing.Deals == null || !product.Publishing.Deals.Contains(FreeUse)) { continue; }
            List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
            for (int j = 0; j < running.Count; j++)
            {
                SimulatedCompany.ProductPrototype project = running[j];
                SimulatedCompany company = project.DevCompany;
                if (!project.DevStarted || !Free(product, company) || !product.HasToPay(company) || company.LicenseCount(product) == 0) { continue; }
                if (project.Needs == null || !project.Needs.ContainsValue(product)) { continue; }
                float fee = project.GetLicenseAmount() * product.GetLicenseCost(company.Player);
                if (fee <= 0f) { continue; }
                project.AddLoss(-fee, SoftwareProduct.LossType.Licenses, true, false);
                company.MakeTransaction(fee, Company.TransactionCategory.Licenses, true, product.Name, false);
                player.MakeTransaction(-fee, Company.TransactionCategory.Licenses, true, product.Name, false);
                product.AddToCashflow(0, 0, 0, 0f, -fee, now);
                _givenBack += fee;
            }
        }
    }

    // How many products of the last years are built on something of this type, for each group
    private double Count(SoftwareType type, SDateTime now)
    {
        _users.Clear();
        int recent = 0;
        foreach (SoftwareProduct product in GameSettings.Instance.simulation.GetAllProducts(false))
        {
            if (!product.IsMock && !product.InHouse && (now - product.Release).Year < Years) { recent++; }
        }
        HashSet<uint> done = new HashSet<uint>();
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i].PartType != type.Name || !done.Add(links[i].BuyerID)) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            if (buyer == null || buyer.DevCompany == null || (now - buyer.Release).Year >= Years) { done.Remove(links[i].BuyerID); continue; }
            string head = Head(buyer.DevCompany).Name;
            int n;
            _users.TryGetValue(head, out n);
            _users[head] = n + 1;
        }
        return recent == 0 ? 0.0 : (double)done.Count / recent;
    }

    // The game makes the window with the condition as something that raises the cut. From here on it lowers it.
    public void OnFrame()
    {
        if (!On || HUD.Instance == null || HUD.Instance.docWindow == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait <= 0f)
        {
            _wait = 0.5f;
            MarkNew();
        }
        DesignDocumentWindow design = HUD.Instance.docWindow;
        PublisherDealWindow window = design.PubDealWindow;
        if (window == null) { return; }
        if (_toggle == null)
        {
            Transform found = window.TogglePanel.Find(FreeUse);
            if (found == null) { return; }
            _toggle = found.GetComponent<Toggle>();
            PublisherDeal.DealRoyalty[FreeUse] = (float)-Smallest;
            _toggle.gameObject.SetActive(false);
            _shown = null;
        }
        if (!window.Window.Shown)
        {
            _open = false;
            return;
        }
        // A deal for a product that is out already is made from another window, and has no free use
        SoftwareType type = design.Window.Shown ? design.SelectedType : null;
        if (!_open || type != _shown)
        {
            _open = true;
            _shown = type;
            double cut = 0.0;
            SoftwareCategory category = type == null ? null : design.GetCategory(type);
            if (type != null && !Platforms.IsPlatform(type) && type.Licensable() && category != null && !category.Hardware)
            {
                double use = Count(type, SDateTime.Now());
                if (use > 0.0) { cut = Math.Round(Math.Min(Largest, Smallest + PerUse * use), 2); }
            }
            PublisherDeal.DealRoyalty[FreeUse] = (float)-cut;
            // A tick left from the last design would count, even while nobody can see it
            if (cut <= 0.0) { _toggle.isOn = false; }
            _toggle.gameObject.SetActive(cut > 0.0);
            Text label = _toggle.GetComponentInChildren<Text>(true);
            if (label != null) { label.text = "Free use for publisher (cut " + (cut * 100.0).ToString("0") + "% smaller)"; }
            GUIToolTipper tip = _toggle.gameObject.GetComponent<GUIToolTipper>();
            if (tip == null) { tip = _toggle.gameObject.AddComponent<GUIToolTipper>(); }
            tip.ToolTipValue = "Free use for publisher";
            tip.TooltipDescription = "The publisher and its companies may use this product in their own products without paying you. Only publishers that build on such products offer this.";
            if (_toggle.isOn) { window.RefreshDeals(); }
        }
        if (_toggle.isOn) { Filter(window); }
    }

    // Only a publisher that builds on such products wants this, and only next to something it does for the player
    private void Filter(PublisherDealWindow window)
    {
        bool more = false;
        for (int i = 0; i < window.TogglePanel.childCount; i++)
        {
            Toggle other = window.TogglePanel.GetChild(i).GetComponent<Toggle>();
            if (other == null || other == _toggle || !other.isOn) { continue; }
            // Since 2.0 there is also a tick box that costs nothing
            float cut;
            if (PublisherDeal.DealRoyalty.TryGetValue(other.name, out cut) && cut > 0f) { more = true; }
        }
        for (int i = 0; i < window.DealPanel.childCount; i++)
        {
            PublisherDealUI offer = window.DealPanel.GetChild(i).GetComponent<PublisherDealUI>();
            if (offer == null || !offer.gameObject.activeSelf || offer.InfoLabel.text.Contains("Free use: built")) { continue; }
            int n;
            _users.TryGetValue(offer.CompanyName.text, out n);
            if (!more || n == 0) { offer.gameObject.SetActive(false); }
            else { offer.InfoLabel.text += "\nFree use: built " + n + (n == 1 ? " product" : " products") + " on " + _shown.Name + " in " + Years + " years"; }
        }
    }

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "publishers got " + _paid.ToString("0", c) + " of licences and contracts, " + _givenBack.ToString("0", c) + " given back for free use";
    }

    public string Save()
    {
        MarkNew();
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCPUB1");
        text.Append("\nT|").Append(_paid.ToString("R", c)).Append('|').Append(_givenBack.ToString("R", c));
        foreach (KeyValuePair<uint, double> s in _seen) { text.Append("\nS|").Append(s.Key).Append('|').Append(s.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> s in _components) { text.Append("\nC|").Append(s.Key).Append('|').Append(s.Value.ToString("R", c)); }
        return text.ToString();
    }

    public void Load(string text)
    {
        if (string.IsNullOrEmpty(text)) { return; }
        string[] lines = text.Split('\n');
        if (lines[0] != "SCPUB1") { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "T" && f.Length == 3)
            {
                _paid = Num.D(f[1]);
                _givenBack = Num.D(f[2]);
            }
            if (f[0] == "S" && f.Length == 3) { _seen[Num.U(f[1])] = Num.D(f[2]); }
            if (f[0] == "C" && f.Length == 3) { _components[Num.U(f[1])] = Num.D(f[2]); }
        }
    }
}
