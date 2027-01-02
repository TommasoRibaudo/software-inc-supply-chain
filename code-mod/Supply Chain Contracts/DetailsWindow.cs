using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A product that others are built on
public class DetailsPart
{
    public SoftwareProduct Part;
    public int Products;
    public int Building;
    public double LastMonth;
    public double Total;
}

// An app that only runs on its maker's own systems
public class DetailsApp
{
    public SoftwareProduct App;
    // People a month who buy such a system because of it
    public double Drawn;
}

// "Supply chain" in the game's window about a company: what it builds on, what it pays for that, and which apps it keeps to its own systems.
// The same for one product of the player, from the actions on its page.
public class DetailsWindow : ModBehaviour
{
    private const string ButtonName = "SupplyChainDetails";
    private const string Action = "Supply chain";
    // Years. Older products only count while they still pay for their parts.
    private const int New = 2;

    private GUIWindow _window;
    private Text _hint;
    private GUIListView _parts;
    private Text _about;
    private GUIListView _apps;
    // One of the two
    private Company _company;
    private SoftwareProduct _product;
    private float _wait = 0f;
    private float _refresh = 0f;

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        if (_window != null) { UnityEngine.Object.Destroy(_window.gameObject); }
        _window = null;
        List<CompanyDetailWindow> windows = WindowManager.FindWindowType<CompanyDetailWindow>();
        for (int i = 0; i < windows.Count; i++)
        {
            Button button = Find(windows[i], ButtonName);
            if (button != null) { UnityEngine.Object.Destroy(button.gameObject); }
        }
    }

    private void Update()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait <= 0f)
        {
            _wait = 0.3f;
            List<CompanyDetailWindow> companies = WindowManager.FindWindowType<CompanyDetailWindow>();
            for (int i = 0; i < companies.Count; i++) { AddButton(companies[i]); }
            List<ProductDetailWindow> products = WindowManager.FindWindowType<ProductDetailWindow>();
            for (int i = 0; i < products.Count; i++) { AddAction(products[i]); }
        }
        if (_window == null || !_window.Shown) { return; }
        _refresh -= Time.unscaledDeltaTime;
        if (_refresh > 0f) { return; }
        // Another game was loaded
        if (_company != null && GameSettings.Instance.simulation.GetCompany(_company.ID) != _company) { _window.Close(); }
        else if (_product != null && SupplyLedger.Find(_product.ID) != _product) { _window.Close(); }
        else { Refresh(); }
    }

    private static Button Find(CompanyDetailWindow window, string name)
    {
        if (window == null) { return null; }
        Button[] all = window.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++) { if (all[i].name == name) { return all[i]; } }
        return null;
    }

    // A copy of the game's own button for the history of a company, right behind it
    private void AddButton(CompanyDetailWindow window)
    {
        // The player's own company has the whole Supply chain window
        if (window == null || window.company == null || window.company == GameSettings.Instance.MyCompany || Find(window, ButtonName) != null) { return; }
        Button original = null;
        Button[] all = window.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            for (int j = 0; j < all[i].onClick.GetPersistentEventCount(); j++) { if (all[i].onClick.GetPersistentMethodName(j) == "ShowTimeLine") { original = all[i]; } }
        }
        if (original == null) { return; }
        GameObject copy = UnityEngine.Object.Instantiate<GameObject>(original.gameObject);
        copy.name = ButtonName;
        copy.transform.SetParent(original.transform.parent, false);
        copy.transform.SetSiblingIndex(original.transform.GetSiblingIndex() + 1);
        TextLoc[] translate = copy.GetComponentsInChildren<TextLoc>(true);
        for (int i = 0; i < translate.Length; i++) { translate[i].enabled = false; }
        Text label = copy.GetComponentInChildren<Text>(true);
        if (label != null) { label.text = Action; }
        GUIToolTipper tip = copy.GetComponent<GUIToolTipper>();
        if (tip != null)
        {
            tip.Localize = false;
            tip.ToolTipValue = Action;
            tip.TooltipDescription = "What this company builds on, what it pays you, and which apps it keeps to its own systems";
        }
        Company company = window.company;
        Button button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(delegate { Open(company, null); });
    }

    private void AddAction(ProductDetailWindow window)
    {
        if (window == null || window.product == null || window.ActionCombo == null || window.IsAddon || window.product.IsMock
            || !CompanyPrices.InGroup(window.product.DevCompany)) { return; }
        List<object> items = window.ActionCombo.Items;
        for (int i = 0; i < items.Count; i++) { if (items[i].ToString() == Action) { return; } }
        SoftwareProduct product = window.product;
        items.Add(new GUICombobox.ComboAction(Action, delegate { Open(null, product); }));
        // The game hides the list when a product has no actions
        window.ActionCombo.gameObject.SetActive(true);
    }

    public void Open(Company company, SoftwareProduct product)
    {
        _company = company;
        _product = product;
        if (_window == null) { Build(); }
        _window.NonLocTitle = Title();
        _window.Show();
        Refresh();
    }

    private string Title()
    {
        return Action + ": " + (_company == null ? _product.Name : _company.Name);
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.InitialTitle = Title();
        _window.NonLocTitle = Title();
        _window.MinSize = new Vector2(860f, 460f);
        _window.WindowSizeID = "SupplyChainDetails";
        _hint = Line(new Rect(8f, 4f, -16f, 44f), 0f);
        _parts = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_parts.gameObject, _window, new Rect(8f, 50f, -16f, -54f), new Rect(0f, 0f, 1f, 0.6f));
        _parts.MultiSelect = false;
        UsedInWindow.Words(_parts, "Builds on", PartName, 170f);
        UsedInWindow.Column(_parts, "Type", PartType, 150f);
        UsedInWindow.Column(_parts, "Made by", PartMaker, 150f);
        UsedInWindow.Number(_parts, "Products", PartProducts, false, 90f);
        UsedInWindow.Number(_parts, "Being built", PartBuilding, false, 100f);
        UsedInWindow.Number(_parts, "Paid last month", PartLastMonth, true, 130f);
        UsedInWindow.Number(_parts, "Paid in total", PartTotal, true, 120f);
        _parts.OnDoubleClick = OpenPart;
        _about = Line(new Rect(8f, 2f, -16f, 44f), 0.6f);
        _apps = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_apps.gameObject, _window, new Rect(8f, 48f, -16f, -56f), new Rect(0f, 0.6f, 1f, 0.4f));
        _apps.MultiSelect = false;
        UsedInWindow.Words(_apps, "Only on its own systems", AppName, 220f);
        UsedInWindow.Column(_apps, "Type", AppType, 170f);
        UsedInWindow.Number(_apps, "People it wins a month", AppDrawn, false, 180f);
        UsedInWindow.Number(_apps, "Users", AppUsers, false, 110f);
        _apps.OnDoubleClick = OpenApp;
    }

    private Text Line(Rect place, float top)
    {
        Text text = WindowManager.SpawnLabel();
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(text.gameObject, _window, place, new Rect(0f, top, 1f, 0f));
        return text;
    }

    private bool Shows(SoftwareProduct buyer)
    {
        return buyer != null && (_product != null ? buyer == _product : buyer.DevCompany == _company);
    }

    private static DetailsPart Row(Dictionary<uint, DetailsPart> rows, SoftwareProduct part)
    {
        DetailsPart row;
        if (rows.TryGetValue(part.ID, out row)) { return row; }
        row = new DetailsPart();
        row.Part = part;
        rows[part.ID] = row;
        return row;
    }

    private static bool IsOurs(SoftwareProduct product)
    {
        return CompanyPrices.InGroup(product.DevCompany);
    }

    private void Refresh()
    {
        _refresh = 2f;
        SupplyLedger ledger = SupplyLedger.Instance;
        SDateTime now = SDateTime.Now();
        Dictionary<uint, DetailsPart> rows = new Dictionary<uint, DetailsPart>();
        for (int i = 0; i < ledger.Links.Count; i++)
        {
            SoftwareProduct buyer = SupplyLedger.Find(ledger.Links[i].BuyerID);
            SoftwareProduct part = Shows(buyer) ? SupplyLedger.Find(ledger.Links[i].PartID) : null;
            // Old products do not say what a company builds on now. For one product they are all there is.
            if (part == null || (_product == null && ledger.Links[i].PaidLastMonth < 1f && (buyer.Archived || (now - buyer.Release).Year >= New))) { continue; }
            DetailsPart row = Row(rows, part);
            row.Products++;
            row.LastMonth += ledger.Links[i].PaidLastMonth;
            row.Total += ledger.Links[i].PaidTotal;
        }
        for (int i = 0; i < ledger.Stores.Links.Count; i++)
        {
            SupplyLink link = ledger.Stores.Links[i];
            SoftwareProduct store = link.Agreed ? Platforms.SoftwareOf(link.BuyerID) : null;
            SoftwareProduct part = Shows(store) ? SupplyLedger.Find(link.PartID) : null;
            if (part == null) { continue; }
            DetailsPart row = Row(rows, part);
            row.Products++;
            row.LastMonth += link.PaidLastMonth;
            row.Total += link.PaidTotal;
        }
        if (_company != null)
        {
            List<SimulatedCompany.ProductPrototype> running = ledger.Choice.Running();
            for (int i = 0; i < running.Count; i++)
            {
                if (running[i].DevCompany != _company) { continue; }
                foreach (KeyValuePair<string, SoftwareProduct> need in running[i].Needs)
                {
                    if (need.Value != null && !need.Value.IsMock && SupplyLedger.Requires(running[i].Features, need.Key)) { Row(rows, need.Value).Building++; }
                }
            }
        }
        List<DetailsPart> parts = new List<DetailsPart>(rows.Values);
        // What the player sells comes first
        parts.Sort(delegate(DetailsPart a, DetailsPart b) { return IsOurs(a.Part) != IsOurs(b.Part) ? (IsOurs(a.Part) ? -1 : 1) : a.LastMonth != b.LastMonth
            ? b.LastMonth.CompareTo(a.LastMonth) : (b.Products + b.Building).CompareTo(a.Products + a.Building); });
        int ours = 0;
        double month = 0.0;
        double total = 0.0;
        List<object> items = new List<object>();
        for (int i = 0; i < parts.Count; i++)
        {
            items.Add(parts[i]);
            if (!IsOurs(parts[i].Part)) { continue; }
            ours++;
            month += parts[i].LastMonth;
            total += parts[i].Total;
        }
        Fill(_parts, items);

        List<object> apps = new List<object>();
        double drawn = 0.0;
        foreach (KeyValuePair<uint, double> app in ledger.Apps.Drawn)
        {
            SoftwareProduct product = SupplyLedger.Find(app.Key);
            if (!Shows(product)) { continue; }
            DetailsApp row = new DetailsApp();
            row.App = product;
            row.Drawn = app.Value;
            drawn += app.Value;
            apps.Add(row);
        }
        Fill(_apps, apps);
        if (_product != null)
        {
            string quality = OwnProjects.Instance == null ? "" : OwnProjects.Instance.QualityText(_product.ID);
            _hint.text = parts.Count == 0 ? _product.Name + " is not built on other products" : _product.Name + " is built on " + (parts.Count == 1
                ? "one other product" : parts.Count + " other products") + (quality == "" ? "" : ". " + quality);
            _about.text = apps.Count == 0 ? _product.Name + " does not depend on one maker's systems" : "Only your systems run " + _product.Name + ". About "
                + drawn.ToString("N0") + " people a month buy one because of it";
            return;
        }
        if (parts.Count == 0) { _hint.text = _company.Name + " does not build on products of others now"; }
        else if (ours == 0) { _hint.text = _company.Name + " uses none of your products"; }
        else { _hint.text = _company.Name + " uses " + (ours == 1 ? "one of your products" : ours + " of your products") + (total < 1.0
            ? " and has not paid you for that yet" : " and paid you " + Utilities.Currency(month, true, false) + " for that last month, "
            + Utilities.Currency(total, true, false) + " in total"); }
        _about.text = apps.Count == 0 ? _company.Name + " keeps no apps to its own systems" : "People need a system of " + _company.Name + " for "
            + (apps.Count == 1 ? "this app" : "these apps") + ". About " + drawn.ToString("N0") + " a month buy one because of that";
    }

    private static void Fill(GUIListView list, List<object> items)
    {
        list.Items.Clear();
        list.Items.AddRange(items);
    }

    private void OpenPart()
    {
        DetailsPart row = _parts.GetFirstSelected<DetailsPart>();
        if (row != null) { UsedInWindow.ShowDetails(row.Part, null); }
    }

    private void OpenApp()
    {
        DetailsApp row = _apps.GetFirstSelected<DetailsApp>();
        if (row != null) { UsedInWindow.ShowDetails(row.App, null); }
    }

    private static object PartName(object x) { return ((DetailsPart)x).Part.Name; }
    private static object PartType(object x) { return Localization.LocTry(((DetailsPart)x).Part.Type.Name); }
    private static object PartMaker(object x)
    {
        SoftwareProduct part = ((DetailsPart)x).Part;
        return part.DevCompany == null ? "" : SupplyLedger.IsFree(part) ? "Public domain" : part.DevCompany.Name;
    }
    private static double PartProducts(object x) { return ((DetailsPart)x).Products; }
    private static double PartBuilding(object x) { return ((DetailsPart)x).Building; }
    private static double PartLastMonth(object x) { return ((DetailsPart)x).LastMonth; }
    private static double PartTotal(object x) { return ((DetailsPart)x).Total; }
    private static object AppName(object x) { return ((DetailsApp)x).App.Name; }
    private static object AppType(object x) { return Localization.LocTry(((DetailsApp)x).App.Type.Name); }
    private static double AppDrawn(object x) { return ((DetailsApp)x).Drawn; }
    private static double AppUsers(object x) { return ((DetailsApp)x).App.Userbase; }
}
