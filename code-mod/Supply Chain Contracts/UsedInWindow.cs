using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PartRow
{
    public SoftwareProduct Part;
    public int UsedIn;
    public int Building;
    public double UnitsInside;
    public double PaidLastMonth;
    public double PaidTotal;
}

public class BuyerRow
{
    // Not released yet: Project instead of Buyer and Link
    public SoftwareProduct Buyer;
    public SimulatedCompany.ProductPrototype Project;
    public SoftwareProduct Part;
    public SupplyLink Link;
    // Buyer is the software of a distribution platform
    public bool Store;
    // Uses the product instead of building on it. For small businesses this is all of them together.
    public BusinessMarket Market;
    public BusinessCustomer Customer;
    public int Firms;
    public double Yearly;
    public double LastMonth;
    public double Total;
}

public class UsedInWindow : ModBehaviour
{
    public const string Title = "Supply chain";

    private GUIWindow _window;
    private GUIListView _parts;
    private GUIListView _buyers;
    private Toggle _onlyMine;
    private GUICombobox _view;
    private GUIListView _costs;
    private GUIListView _lines;
    private Text _sum;
    private Text _hint;
    private Button _price;
    // Shows products that are no longer on the market
    private Toggle _archived;
    private MainBottomButton _button;
    private float _refresh = 0f;
    // Why nobody picks a product, worked out at most once a day
    private uint _whyFor = 0u;
    private int _whyDay = 0;
    private int _whyMode = 0;
    private string _why = "";

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        if (_window != null) { UnityEngine.Object.Destroy(_window.gameObject); }
        if (_button != null) { UnityEngine.Object.Destroy(_button.gameObject); }
        _window = null;
        _button = null;
    }

    private void Update()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        if (_button == null) { AddButton(); }
        Icons.Paint();
        if (_window == null || !_window.Shown) { return; }
        _refresh -= Time.unscaledDeltaTime;
        if (_refresh > 0f) { return; }
        Refresh();
    }

    private void AddButton()
    {
        // Next to the game's own Deals button
        string panel = null;
        foreach (KeyValuePair<string, RectTransform> p in HUD.Instance.BottomPanels)
        {
            if (panel == null) { panel = p.Key; }
            if (HUD.Instance.BottomDealButton != null && HUD.Instance.BottomDealButton.transform.IsChildOf(p.Value)) { panel = p.Key; }
        }
        _button = HUD.Instance.AddBottomButton(panel, Title, "Who uses your products, what your own products cost you in parts, licences and commission, and orders for your computer parts", Icons.Chain);
        GUIToolTipper tip = _button.GetComponent<GUIToolTipper>();
        // The texts are not in the game's language files
        if (tip != null) { tip.Localize = false; }
        Button click = _button.GetComponentInChildren<Button>();
        click.onClick.AddListener(Toggle);
    }

    private void Toggle()
    {
        // A new window is already open
        if (_window == null) { Build(); }
        else if (_window.Shown)
        {
            _window.Close();
            return;
        }
        _window.Show();
        Refresh();
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.InitialTitle = Title;
        _window.NonLocTitle = Title;
        _window.MinSize = new Vector2(1300f, 520f);
        _window.WindowSizeID = "SupplyChainUsedIn";

        _view = WindowManager.SpawnComboBox();
        // The texts are not in the game's language files
        _view.LocalizeContent = false;
        _view.UpdateContent<string>(new string[] { "Who uses my products", "What my products cost", "Part orders" });
        _view.Selected = 0;
        _view.OnSelectedChanged.AddListener(OnView);
        WindowManager.AddElementToWindow(_view.gameObject, _window, new Rect(8f, 4f, 220f, 24f), new Rect(0f, 0f, 0f, 0f));

        _onlyMine = WindowManager.SpawnCheckbox();
        _onlyMine.GetComponentInChildren<Text>().text = "Only my products";
        _onlyMine.isOn = true;
        _onlyMine.onValueChanged.AddListener(OnFilter);
        WindowManager.AddElementToWindow(_onlyMine.gameObject, _window, new Rect(240f, 4f, 220f, 24f), new Rect(0f, 0f, 0f, 0f));

        _parts = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_parts.gameObject, _window, new Rect(8f, 32f, -16f, -66f), new Rect(0f, 0f, 1f, 0.5f));
        _parts.MultiSelect = false;
        Words(_parts, "Product", PartName, 150f);
        Column(_parts, "Type", PartType, 150f);
        Column(_parts, "Company", PartCompany, 110f);
        Column(_parts, "Price", PartPrice, 115f);
        Number(_parts, "Used in", PartUsedIn, false, 85f);
        Number(_parts, "Being built", PartBuilding, false, 110f);
        Number(_parts, "Sold directly", PartDirect, false, 115f);
        Number(_parts, "Sold in other products", PartInside, false, 185f);
        Number(_parts, "Paid last month", PartLastMonth, true, 135f);
        Number(_parts, "Paid in total", PartTotal, true, 120f);
        _parts.OnSelectChange = OnSelect;
        _parts.OnDoubleClick = OpenPart;
        BuildActions();

        _hint = WindowManager.SpawnLabel();
        _hint.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(_hint.gameObject, _window, new Rect(8f, 0f, -16f, 44f), new Rect(0f, 0.5f, 1f, 0f));

        _buyers = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_buyers.gameObject, _window, new Rect(8f, 48f, -16f, -56f), new Rect(0f, 0.5f, 1f, 0.5f));
        Words(_buyers, "Product", BuyerName, 150f);
        Column(_buyers, "Type", BuyerType, 190f);
        Column(_buyers, "Company", BuyerCompany, 120f);
        _buyers.AddFilterColumn("Units sold", BuyerUnitsText, delegate(object a, object b) { return BuyerUnits(a).CompareTo(BuyerUnits(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return Math.Max(0.0, BuyerUnits(x)); }, 110f, null);
        PlainHeader(_buyers, "Units sold");
        Words(_buyers, "Terms", BuyerTerms, 265f);
        _buyers.AddFilterColumn("Network load", BuyerLoadText, delegate(object a, object b) { return BuyerLoad(a).CompareTo(BuyerLoad(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return BuyerLoad(x); }, 125f, null);
        PlainHeader(_buyers, "Network load");
        Number(_buyers, "Paid last month", BuyerLastMonth, true, 135f);
        Number(_buyers, "Paid in total", BuyerTotal, true, 120f);
        _buyers.OnDoubleClick = OpenBuyer;

        _sum = WindowManager.SpawnLabel();
        WindowManager.AddElementToWindow(_sum.gameObject, _window, new Rect(240f, 4f, -248f, 24f), new Rect(0f, 0f, 1f, 0f));

        _costs = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_costs.gameObject, _window, new Rect(8f, 32f, -16f, -66f), new Rect(0f, 0f, 1f, 0.5f));
        _costs.MultiSelect = false;
        Words(_costs, "Product", CostName, 150f);
        Column(_costs, "Company", CostCompany, 110f);
        _costs.AddFilterColumn("Units sold", delegate(object x) { return ((CostRow)x).Product == null ? "In development" : CostUnits(x).ToString("N0"); }, delegate(object a, object b) { return CostUnits(a).CompareTo(CostUnits(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return CostUnits(x); }, 115f, null);
        PlainHeader(_costs, "Units sold");
        Number(_costs, "Price", CostPrice, true, 80f);
        Percent(_costs, "Commission", CostRate, 115f);
        Number(_costs, "Cost per unit", CostPerUnit, true, 120f);
        Number(_costs, "Left per unit", CostLeft, true, 115f);
        Number(_costs, "Licences", CostLicence, true, 100f);
        Number(_costs, "Paid last month", CostLastMonth, true, 135f);
        Number(_costs, "Paid in total", CostTotal, true, 120f);
        Number(_costs, "Kept so far", CostKept, true, 115f);
        _costs.OnSelectChange = OnSelect;
        _costs.OnDoubleClick = OpenCost;

        _lines = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_lines.gameObject, _window, new Rect(8f, 48f, -16f, -56f), new Rect(0f, 0.5f, 1f, 0.5f));
        Words(_lines, "Paid for", LineName, 185f);
        Column(_lines, "Type", LineType, 130f);
        Column(_lines, "Made by", LineMaker, 130f);
        Column(_lines, "Terms", LineTerms, 235f);
        Percent(_lines, "Commission", LineRate, 115f);
        Number(_lines, "Cost per unit", LinePerUnit, true, 120f);
        Number(_lines, "Licence", LineLicence, true, 120f);
        Number(_lines, "Paid in total", LineTotal, true, 120f);
        _lines.OnDoubleClick = OpenLine;
        if (PartOrdersWindow.Instance != null) { PartOrdersWindow.Instance.Build(_window); }
        ShowView();
    }

    // What can be done with the product selected in the upper list. Copies of the game's own buttons below My Releases, so they look the same.
    private void BuildActions()
    {
        ProductWindow model = HUD.Instance.PlayerProductWindow;
        _price = CopyPriceButton(model);
        if (_price == null)
        {
            _price = WindowManager.SpawnButton();
            _price.GetComponentInChildren<Text>().text = PriceWindow.Label;
        }
        _price.onClick.AddListener(OpenPrice);
        WindowManager.AddElementToWindow(_price.gameObject, _window, new Rect(8f, -32f, -10f, 28f), new Rect(0f, 0.5f, 0.5f, 0f));

        if (model != null && model.ArchivedToggle != null)
        {
            GameObject copy = UnityEngine.Object.Instantiate<GameObject>(model.ArchivedToggle.gameObject);
            copy.SetActive(true);
            _archived = copy.GetComponent<Toggle>();
            _archived.onValueChanged = new Toggle.ToggleEvent();
        }
        else
        {
            _archived = WindowManager.SpawnCheckbox();
            _archived.GetComponentInChildren<Text>().text = "Archived";
        }
        _archived.group = null;
        _archived.isOn = false;
        _archived.interactable = true;
        _archived.onValueChanged.AddListener(OnFilter);
        WindowManager.AddElementToWindow(_archived.gameObject, _window, new Rect(2f, -32f, -10f, 28f), new Rect(0.5f, 0.5f, 0.5f, 0f));
    }

    private static Button CopyPriceButton(ProductWindow model)
    {
        if (model == null || model.ButtonPanel == null) { return null; }
        Button[] all = model.ButtonPanel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].onClick.GetPersistentEventCount() == 0 || all[i].onClick.GetPersistentMethodName(0) != "ChangePrice") { continue; }
            GameObject copy = UnityEngine.Object.Instantiate<GameObject>(all[i].gameObject);
            copy.SetActive(true);
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            TextLoc[] translate = copy.GetComponentsInChildren<TextLoc>(true);
            for (int j = 0; j < translate.Length; j++) { translate[j].enabled = false; }
            copy.GetComponent<ProductWindowButton>().Label.text = PriceWindow.Label;
            GUIToolTipper tip = copy.GetComponent<GUIToolTipper>();
            if (tip != null)
            {
                tip.Localize = false;
                tip.ToolTipValue = PriceWindow.Label;
                tip.TooltipDescription = "What other companies pay to use the selected product or build it into their own";
            }
            return button;
        }
        return null;
    }

    // By the game or by the player, as in My Releases
    private static bool IsArchived(SoftwareProduct product)
    {
        return product.Archived || product.PlayerArchived;
    }

    // Whether the upper list shows this product
    private bool Listed(SoftwareProduct product)
    {
        return (_archived.isOn || !IsArchived(product)) && (!_onlyMine.isOn || product.DevCompany == GameSettings.Instance.MyCompany);
    }

    // The game's own window about a product, or about its maker when it is not out yet
    public static void ShowDetails(SoftwareProduct product, Company maker)
    {
        if (product != null) { HUD.Instance.GetProductWindow(null).ShowProductDetails(product); }
        else if (maker != null) { HUD.Instance.companyWindow.ShowCompanyDetails(maker); }
    }

    private void OpenPart()
    {
        PartRow row = _parts.GetFirstSelected<PartRow>();
        if (row != null) { ShowDetails(row.Part, null); }
    }

    private void OpenBuyer()
    {
        BuyerRow row = _buyers.GetFirstSelected<BuyerRow>();
        // The game has no page about the software of a store, so that opens its owner
        if (row != null && row.Store) { ShowDetails(null, row.Buyer.DevCompany); }
        else if (row != null && row.Market == null) { ShowDetails(row.Buyer, row.Project == null ? (row.Market == null ? null : row.Part.DevCompany) : row.Project.DevCompany); }
    }

    private void OpenCost()
    {
        CostRow row = _costs.GetFirstSelected<CostRow>();
        if (row != null) { ShowDetails(row.Product, row.Maker); }
    }

    private void OpenLine()
    {
        CostLine row = _lines.GetFirstSelected<CostLine>();
        if (row != null) { ShowDetails(row.Part, null); }
    }

    private bool ShowsCosts()
    {
        return _view.Selected == 1;
    }

    private bool ShowsOrders()
    {
        return _view.Selected == 2;
    }

    private void OnView()
    {
        ShowView();
        Refresh();
    }

    private void ShowView()
    {
        bool costs = ShowsCosts();
        bool orders = ShowsOrders();
        _onlyMine.gameObject.SetActive(!costs && !orders);
        _price.gameObject.SetActive(!costs && !orders);
        _archived.gameObject.SetActive(!orders);
        // Alone in the view of costs, so it takes the whole row there
        RectTransform place = _archived.GetComponent<RectTransform>();
        place.anchorMin = new Vector2(costs ? 0f : 0.5f, place.anchorMin.y);
        place.offsetMin = new Vector2(costs ? 8f : 2f, place.offsetMin.y);
        _parts.gameObject.SetActive(!costs && !orders);
        _buyers.gameObject.SetActive(!costs && !orders);
        _sum.gameObject.SetActive(costs);
        _costs.gameObject.SetActive(costs);
        _lines.gameObject.SetActive(costs);
        _hint.gameObject.SetActive(!orders);
        if (PartOrdersWindow.Instance != null) { PartOrdersWindow.Instance.Show(orders); }
    }

    private void RefreshCosts()
    {
        CostRow old = _costs.GetFirstSelected<CostRow>();
        List<object> items = new List<object>();
        CostRow again = null;
        double month = 0.0;
        double total = 0.0;
        List<CostRow> rows = SupplyLedger.Instance.Costs.Rows(SupplyLedger.Instance.Links);
        // What loses money comes first, then what can still be changed, then what costs most now
        rows.Sort(delegate(CostRow a, CostRow b) { return ProductCosts.Loses(a) != ProductCosts.Loses(b) ? (ProductCosts.Loses(a) ? -1 : 1) : (a.Product == null) != (b.Product == null) ? (a.Product == null ? -1 : 1) : a.LastMonth != b.LastMonth ? b.LastMonth.CompareTo(a.LastMonth) : b.Total.CompareTo(a.Total); });
        for (int i = 0; i < rows.Count; i++)
        {
            // The sum is about all products, so archived ones count there
            month += rows[i].LastMonth;
            total += rows[i].Total;
            if (rows[i].Product != null && !_archived.isOn && IsArchived(rows[i].Product)) { continue; }
            items.Add(rows[i]);
            if (old != null && old.Product == rows[i].Product && old.Project == rows[i].Project) { again = rows[i]; }
        }
        _sum.text = "All products: " + Utilities.Currency(month, true, false) + " last month, " + Utilities.Currency(total, true, false) + " in total";
        Fill(_costs, items);
        if (again != null) { _costs.Select(again, false); }
        ShowLines();
        if (items.Count == 0 && rows.Count > 0) { _hint.text = "All your products are archived. Switch on Archived to see them"; }
    }

    private void ShowLines()
    {
        CostRow selected = _costs.GetFirstSelected<CostRow>();
        List<object> items = new List<object>();
        if (selected == null) { _hint.text = _costs.Items.Count > 0 ? "Select a product to see where the money goes" : "None of your products uses parts or pays commission yet"; }
        else
        {
            _hint.text = Verdict(selected);
            for (int i = 0; i < selected.Lines.Count; i++) { items.Add(selected.Lines[i]); }
        }
        Fill(_lines, items);
    }

    // What is left of the price, in words
    private static string Verdict(CostRow row)
    {
        string price = Utilities.Currency(row.Price, true, false);
        string left = Utilities.Currency(Math.Abs(ProductCosts.Left(row)), true, false);
        string rate = ProductCosts.Percent(row.Rate);
        bool project = row.Product == null;
        string sale = row.Subscription ? "monthly payment" : "sale";
        string text;
        if (row.Price <= 0.0) { text = row.Name + " has no price"; }
        else if (row.Product != null && row.Product.Archived) { text = row.Name + " is no longer sold"; }
        else if (ProductCosts.Loses(row)) { text = row.Name + (project ? " will lose " : " loses ") + left + " on every " + sale + " of " + price + ". Commission takes " + rate; }
        else { text = row.Name + (project ? " will keep " : " keeps ") + left + " of every " + sale + " of " + price + ". Commission takes " + rate; }
        text += project ? ", with the deals agreed so far. " : ". ";
        if (row.Subscription) { text += "Shops take " + (ProductCosts.Shops(true) * 100.0).ToString("0.#") + "% of the first payment, because it is a subscription. "; }
        if (row.ToolsTake < 1.0) { text += "The makers of its tools take less than they asked for, because you cannot pay more than " + ProductCosts.Percent(ProductCosts.Limit) + ". "; }
        text += "Printing, assembly, marketing and staff come on top.";
        if (row.Estimated) { text += " The game keeps no books for this product, so what it paid to stores and in royalties is worked out from all its sales."; }
        else if (row.Publisher >= 0.5) { text += " Your publisher took " + Utilities.Currency(row.Publisher, true, false) + " so far."; }
        return text;
    }

    private void OpenPrice()
    {
        PartRow selected = _parts.GetFirstSelected<PartRow>();
        if (selected != null && PriceWindow.Instance != null) { PriceWindow.Instance.Open(selected.Part); }
    }

    private void OnFilter(bool on)
    {
        Refresh();
    }

    private void OnSelect(bool direct)
    {
        if (ShowsCosts()) { ShowLines(); }
        else { ShowBuyers(); }
    }

    private void Refresh()
    {
        _refresh = 2f;
        if (ShowsOrders())
        {
            if (PartOrdersWindow.Instance != null) { PartOrdersWindow.Instance.Refresh(); }
            return;
        }
        if (ShowsCosts())
        {
            RefreshCosts();
            return;
        }
        PartRow old = _parts.GetFirstSelected<PartRow>();
        uint keep = old == null ? 0u : old.Part.ID;
        Dictionary<uint, PartRow> rows = new Dictionary<uint, PartRow>();
        List<object> items = new List<object>();
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        for (int i = 0; i < links.Count; i++)
        {
            PartRow row;
            if (!rows.TryGetValue(links[i].PartID, out row))
            {
                SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
                row = null;
                if (part != null && Listed(part))
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                }
                rows[links[i].PartID] = row;
            }
            if (row == null) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            row.UsedIn++;
            // Computers sold with a standard part instead of yours do not count
            if (buyer != null) { row.UnitsInside += SupplyLedger.Instance.Orders.Applies(links[i], buyer, row.Part) ? SupplyLedger.Instance.Orders.Delivered(buyer.ID, row.Part.ID) : buyer.UnitSum; }
            row.PaidLastMonth += links[i].PaidLastMonth;
            row.PaidTotal += links[i].PaidTotal;
        }
        // Distribution platforms that run on it
        links = SupplyLedger.Instance.Stores.Links;
        for (int i = 0; i < links.Count; i++)
        {
            PartRow row;
            if (!rows.TryGetValue(links[i].PartID, out row))
            {
                SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
                row = null;
                if (part != null && Listed(part))
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                }
                rows[links[i].PartID] = row;
            }
            if (row == null) { continue; }
            // A newer version of the platform may run on something else
            if (links[i].Agreed && Platforms.SoftwareOf(links[i].BuyerID) != null) { row.UsedIn++; }
            row.PaidLastMonth += links[i].PaidLastMonth;
            row.PaidTotal += links[i].PaidTotal;
        }
        // Projects that have picked it already show here, long before the product is released
        List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            foreach (SoftwareProduct part in running[i].Needs.Values)
            {
                if (part == null || part.IsMock || !CompanyPrices.InGroup(part.DevCompany) || !Listed(part)) { continue; }
                PartRow row;
                if (!rows.TryGetValue(part.ID, out row) || row == null)
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                    rows[part.ID] = row;
                }
                row.Building++;
            }
        }
        // Businesses that use it
        List<BusinessMarket> markets = SupplyLedger.Instance.Businesses.Markets;
        for (int i = 0; i < markets.Count; i++)
        {
            for (int j = 0; j < markets[i].Customers.Count; j++)
            {
                BusinessCustomer customer = markets[i].Customers[j];
                if (customer.Product == 0u) { continue; }
                PartRow row;
                if (!rows.TryGetValue(customer.Product, out row))
                {
                    SoftwareProduct part = SupplyLedger.Find(customer.Product);
                    if (part != null && Listed(part))
                    {
                        row = new PartRow();
                        row.Part = part;
                        items.Add(row);
                    }
                    rows[customer.Product] = row;
                }
                if (row == null) { continue; }
                if (customer.Large) { row.UsedIn++; }
                row.PaidLastMonth += customer.PaidLastMonth;
                row.PaidTotal += customer.PaidTotal;
            }
        }
        // What nobody uses yet is here too, to set its price and see why
        foreach (SoftwareProduct own in GameSettings.Instance.simulation.GetAllProducts(_archived.isOn))
        {
            PartRow row;
            if (!CompanyPrices.CanSet(own) || !Listed(own) || (rows.TryGetValue(own.ID, out row) && row != null)) { continue; }
            row = new PartRow();
            row.Part = own;
            items.Add(row);
            rows[own.ID] = row;
        }
        Fill(_parts, items);
        PartRow again;
        if (keep != 0u && rows.TryGetValue(keep, out again) && again != null) { _parts.Select(again, false); }
        ShowBuyers();
    }

    private void ShowBuyers()
    {
        PartRow selected = _parts.GetFirstSelected<PartRow>();
        _price.interactable = selected != null && CompanyPrices.CanSet(selected.Part);
        List<object> items = new List<object>();
        if (selected == null)
        {
            if (_parts.Items.Count > 0) { _hint.text = "Select a product to see what is built on it"; }
            else if (_onlyMine.isOn && !_archived.isOn && HasArchived()) { _hint.text = "All your products are archived. Switch on Archived to see them"; }
            else { _hint.text = _onlyMine.isOn ? "You have no products that other companies can build on. They need to be released, and of a type that others license" : "No product is built on another yet"; }
        }
        else
        {
            AddBusinesses(selected.Part, items);
            _hint.text = (items.Count > 0 ? "Uses or builds on " : "Built on ") + selected.Part.Name;
            int hidden = 0;
            List<SupplyLink> links = SupplyLedger.Instance.Links;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].PartID != selected.Part.ID) { continue; }
                SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
                if (buyer == null) { continue; }
                if (!_archived.isOn && IsArchived(buyer))
                {
                    hidden++;
                    continue;
                }
                BuyerRow row = new BuyerRow();
                row.Buyer = buyer;
                row.Part = selected.Part;
                row.Link = links[i];
                items.Add(row);
            }
            links = SupplyLedger.Instance.Stores.Links;
            for (int i = 0; i < links.Count; i++)
            {
                SoftwareProduct store = links[i].Agreed && links[i].PartID == selected.Part.ID ? Platforms.SoftwareOf(links[i].BuyerID) : null;
                if (store == null) { continue; }
                BuyerRow row = new BuyerRow();
                row.Buyer = store;
                row.Part = selected.Part;
                row.Link = links[i];
                row.Store = true;
                items.Add(row);
            }
            List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
            for (int i = 0; i < running.Count; i++)
            {
                if (!running[i].Needs.ContainsValue(selected.Part)) { continue; }
                BuyerRow row = new BuyerRow();
                row.Project = running[i];
                row.Part = selected.Part;
                items.Add(row);
            }
            if (hidden > 0) { _hint.text += ". " + hidden + (hidden == 1 ? " archived product is" : " archived products are") + " hidden"; }
            else if (items.Count == 0) { _hint.text = (BusinessCustomers.Buys(selected.Part) ? "Nobody uses " : "Nobody builds on ") + selected.Part.Name + ". " + Why(selected.Part); }
            string network = SupplyLedger.Instance.Network.Text(selected.Part);
            if (network != "") { _hint.text += ". " + network; }
        }
        Fill(_buyers, items);
    }

    private static bool HasArchived()
    {
        foreach (SoftwareProduct own in GameSettings.Instance.simulation.GetAllProducts(true)) { if (IsArchived(own) && own.DevCompany == GameSettings.Instance.MyCompany && CompanyPrices.CanSet(own)) { return true; } }
        return false;
    }

    // Large customers by name, then all small ones on one line
    private static void AddBusinesses(SoftwareProduct part, List<object> items)
    {
        BusinessCustomers all = SupplyLedger.Instance.Businesses;
        BusinessMarket market = all.MarketOf(part.Category);
        if (market == null) { return; }
        BuyerRow small = null;
        for (int i = 0; i < market.Customers.Count; i++)
        {
            BusinessCustomer customer = market.Customers[i];
            if (customer.Product != part.ID) { continue; }
            BuyerRow row = customer.Large ? null : small;
            if (row == null)
            {
                row = new BuyerRow();
                row.Part = part;
                row.Market = market;
                row.Customer = customer;
                items.Add(row);
                if (!customer.Large) { small = row; }
            }
            row.Firms += customer.Large ? 1 : all.Firms(market, part.Category);
            row.Yearly += all.YearlyOf(market, customer);
            row.LastMonth += customer.PaidLastMonth;
            row.Total += customer.PaidTotal;
        }
    }

    private string Why(SoftwareProduct part)
    {
        if (!CompanyPrices.CanSet(part)) { return ""; }
        CompanyPrices prices = SupplyLedger.Instance.Choice.Prices;
        int mode = prices.Mode(part);
        if (mode == CompanyPrices.NotForSale) { return "It is not for sale to other companies. Change that with " + PriceWindow.Label; }
        SDateTime now = SDateTime.Now();
        int day = (now.Year * 12 + now.Month) * 31 + now.Day;
        if (_whyFor == part.ID && _whyDay == day && _whyMode == mode) { return _why; }
        _whyFor = part.ID;
        _whyDay = day;
        _whyMode = mode;
        Forecast f = SupplyLedger.Instance.Choice.Ask(part);
        _why = PriceWindow.MarketText(part, f);
        if (f.Business != null && f.Projects == 0)
        {
            if (f.Business.Yearly > 0.0) { _why += " At today's price " + Math.Round(f.Business.Share[mode] * 100.0) + "% of businesses would choose it, when their contract ends"; }
            return _why;
        }
        if (f.Projects == 0) { return _why; }
        int cheap = (int)Math.Round(f.Picks[CompanyPrices.Cheap]);
        int today = (int)Math.Round(f.Picks[mode]);
        _why += " At today's price " + today + " of " + f.Projects + " projects would pick it" + (mode != CompanyPrices.Cheap && cheap > today ? ", when Cheap " + cheap : "") + ". Companies choose when they start a project";
        return _why;
    }

    private static void Fill(GUIListView list, List<object> items)
    {
        list.Items.Clear();
        list.Items.AddRange(items);
    }

    // Without a filter, for a list of a few choices
    public static void Plain(GUIListView list, string name, Func<object, object> value, float width)
    {
        list.AddColumn(name, value, delegate(object a, object b) { return string.Compare(value(a).ToString(), value(b).ToString()); }, false, width, null);
        PlainHeader(list, name);
    }

    // Filtered by ticking values
    public static void Column(GUIListView list, string name, Func<object, object> value, float width)
    {
        Column(list, name, value, width, GUIListView.FilterType.Name);
    }

    // Filtered by typing a part of the text, because nearly every row says something else
    public static void Words(GUIListView list, string name, Func<object, object> value, float width)
    {
        Column(list, name, value, width, GUIListView.FilterType.Query);
    }

    private static void Column(GUIListView list, string name, Func<object, object> value, float width, GUIListView.FilterType filter)
    {
        list.AddFilterColumn(name, value, delegate(object a, object b) { return string.Compare(value(a).ToString(), value(b).ToString()); }, false, filter, value, width, null);
        PlainHeader(list, name);
    }

    public static void Number(GUIListView list, string name, Func<object, double> value, bool money, float width)
    {
        Func<object, object> label = delegate(object x)
        {
            double v = value(x);
            return money ? Utilities.Currency(v, true, false) : v.ToString("N0");
        };
        list.AddFilterColumn(name, label, delegate(object a, object b) { return value(a).CompareTo(value(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return value(x); }, width, null);
        PlainHeader(list, name);
    }

    // value: 0.5 for 50%
    private static void Percent(GUIListView list, string name, Func<object, double> value, float width)
    {
        list.AddFilterColumn(name, delegate(object x) { return ProductCosts.Percent(value(x)); }, delegate(object a, object b) { return value(a).CompareTo(value(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return value(x) * 100.0; }, width, null);
        PlainHeader(list, name);
    }

    // The game marks texts that are not in its language files
    private static void PlainHeader(GUIListView list, string name)
    {
        GUIColumn[] columns = list.GetComponentsInChildren<GUIColumn>(true);
        for (int i = 0; i < columns.Length; i++)
        {
            if (columns[i].HeaderValue == name) { columns[i].Header.text = name; }
        }
    }

    private static string CompanyName(SoftwareProduct p)
    {
        return p.DevCompany == null ? "" : p.DevCompany.Name;
    }

    private static object PartName(object x) { return ((PartRow)x).Part.Name; }
    private static object PartType(object x) { return Localization.LocTry(((PartRow)x).Part.Type.Name); }
    private static object PartCompany(object x) { return CompanyName(((PartRow)x).Part); }
    private static object PartPrice(object x)
    {
        SoftwareProduct part = ((PartRow)x).Part;
        if (SupplyLedger.IsFree(part)) { return Licences.Of(part); }
        return !part.InHouse && !part.IsMock && part.DevCompany != null && (part.Type.Licensable() || BusinessCustomers.Buys(part)) ? CompanyPrices.Name(SupplyLedger.Instance.Choice.Prices.Mode(part)) : "-";
    }

    private static double PartBuilding(object x) { return ((PartRow)x).Building; }
    private static double PartUsedIn(object x) { return ((PartRow)x).UsedIn; }
    private static double PartDirect(object x) { return ((PartRow)x).Part.UnitSum; }
    private static double PartInside(object x) { return ((PartRow)x).UnitsInside; }
    private static double PartLastMonth(object x) { return ((PartRow)x).PaidLastMonth; }
    private static double PartTotal(object x) { return ((PartRow)x).PaidTotal; }

    private static object BuyerName(object x)
    {
        if (((BuyerRow)x).Market != null) { return "Uses it"; }
        return ((BuyerRow)x).Buyer == null ? ((BuyerRow)x).Project.Name : ((BuyerRow)x).Buyer.Name;
    }

    // The category only when it says something: many types have a single one, called Default
    private static object BuyerType(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return row.Customer.Large ? BusinessCustomers.KindOf(row.Market, row.Customer) : "Small businesses"; }
        SoftwareCategory category = row.Buyer == null ? row.Project.Category : row.Buyer.Category;
        string type = Localization.LocTry((row.Buyer == null ? row.Project.Type : row.Buyer.Type).Name);
        return category == null || category.Name == "Default" || category.Name == type ? type : type + " (" + Localization.LocTry(category.Name) + ")";
    }

    private static object BuyerCompany(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return row.Customer.Large ? BusinessCustomers.NameOf(row.Market, row.Customer) : row.Firms.ToString("N0") + " of them"; }
        return ((BuyerRow)x).Buyer == null ? ((BuyerRow)x).Project.DevCompany.Name : CompanyName(((BuyerRow)x).Buyer);
    }

    private static double BuyerUnits(object x) { return ((BuyerRow)x).Market != null ? 0.0 : ((BuyerRow)x).Buyer == null ? -1.0 : ((BuyerRow)x).Buyer.UnitSum; }
    private static object BuyerUnitsText(object x) { return ((BuyerRow)x).Market != null || ((BuyerRow)x).Store ? "-" : ((BuyerRow)x).Buyer == null ? "In development" : BuyerUnits(x).ToString("N0"); }
    // What it asks of the servers of the product's maker, when that is the player
    private static double BuyerLoad(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return SupplyLedger.Instance.Network.LoadOf(row.Part, row.Market, row.Customer); }
        return row.Buyer == null ? 0.0 : SupplyLedger.Instance.Network.LoadOf(row.Part, row.Buyer);
    }
    private static object BuyerLoadText(object x)
    {
        double load = BuyerLoad(x);
        return load > 0.0 ? Utilities.Bandwidth((float)load) : "-";
    }
    private static double BuyerLastMonth(object x) { return ((BuyerRow)x).Market != null ? ((BuyerRow)x).LastMonth : ((BuyerRow)x).Link == null ? 0.0 : ((BuyerRow)x).Link.PaidLastMonth; }
    private static double BuyerTotal(object x) { return ((BuyerRow)x).Market != null ? ((BuyerRow)x).Total : ((BuyerRow)x).Link == null ? 0.0 : ((BuyerRow)x).Link.PaidTotal; }

    private static object CostName(object x) { return ((CostRow)x).Name; }
    private static object CostCompany(object x) { return ((CostRow)x).Maker == null ? "" : ((CostRow)x).Maker.Name; }
    private static double CostUnits(object x) { return ((CostRow)x).Product == null ? 0.0 : ((CostRow)x).Product.UnitSum; }
    private static double CostPrice(object x) { return ((CostRow)x).Price; }
    private static double CostRate(object x) { return ((CostRow)x).Rate; }
    private static double CostPerUnit(object x) { return ((CostRow)x).PerUnit; }
    private static double CostLeft(object x) { return ProductCosts.Left((CostRow)x); }
    private static double CostLicence(object x) { return ((CostRow)x).Licence; }
    private static double CostLastMonth(object x) { return ((CostRow)x).LastMonth; }
    private static double CostTotal(object x) { return ((CostRow)x).Total; }
    // Everything it brought in, without everything in this list
    private static double CostKept(object x) { return ((CostRow)x).Product == null ? 0.0 : ((CostRow)x).Product.Sum - ((CostRow)x).Total; }

    private static object LineName(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.Name; }
        if (line.Part != null) { return line.Part.Name; }
        return line.Link == null ? "Other standard parts" : "No longer known";
    }

    private static object LineType(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return "Commission"; }
        if (line.Part != null) { return Localization.LocTry(line.Part.Type.Name); }
        return line.Link == null ? "" : Localization.LocTry(line.Link.PartType);
    }

    private static object LineMaker(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.By; }
        return line.Part == null ? "" : CompanyName(line.Part);
    }

    private static object LineTerms(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.Terms; }
        if (line.Link == null) { return line.Part == null ? "Standard price" : "Only needed in development"; }
        if (line.MakerGone) { return line.PerUnit > 0.0 ? "Maker gone, standard price" : "Maker gone, free"; }
        if (SupplyLedger.IsFree(line.Part)) { return line.PerUnit > 0.0 ? "Public domain, making cost" : "Public domain, free"; }
        if (line.Own) { return line.PerUnit > 0.0 ? (line.Link.BasePrice > 0f ? "Own group, making cost" : "Own group, standard price") : "Own group, free"; }
        if (line.Asked > 0.0) { return ProductCosts.Percent(line.Rate) + " of sales, asked for " + ProductCosts.Percent(line.Asked); }
        if (line.Link.Share > 0.0) { return (line.Link.Share * 100.0).ToString("0.0") + "% of sales"; }
        return line.Link.UnitPrice > 0f ? "Per unit" : "Free after release";
    }

    private static double LineRate(object x) { return ((CostLine)x).Rate; }
    private static double LinePerUnit(object x) { return ((CostLine)x).PerUnit; }
    private static double LineLicence(object x) { return ((CostLine)x).Licence; }
    private static double LineTotal(object x) { return ((CostLine)x).Total; }

    private static object BuyerTerms(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null)
        {
            string yearly = BusinessCustomers.Money(row.Yearly) + " a year";
            // The end of a contract, in the year the game shows
            return row.Customer.Large ? yearly + ", until " + (1900 + row.Customer.Until / 12) : yearly + " together";
        }
        if (row.Link == null)
        {
            SimulatedCompany.ProductPrototype p = row.Project;
            float standard = SupplyLedger.PartPrice(p.Category, row.Part.Type.Name);
            if (SupplyLedger.IsFree(row.Part)) { return "Public domain, " + (standard > 0f ? Utilities.Currency(standard * PartTerms.MakingCost, true, false) + " per unit" : "free"); }
            if (Publishers.Free(row.Part, p.DevCompany)) { return "Your publisher, free"; }
            if (!row.Part.HasToPay(p.DevCompany)) { return "Group or part owner, " + (standard > 0f ? Utilities.Currency(standard * PartTerms.MakingCost, true, false) + " per unit" : "free"); }
            PartAgreement terms = SupplyLedger.Instance.Agreements.Agree(SupplyLedger.Instance.Choice, p.ForceID(), row.Part, p.DevCompany, p.DevStart, p.Category, p.Needs.Count);
            if (standard <= 0f && terms.Share < 0.0005) { return "Free after release"; }
            return standard > 0f ? Utilities.Currency(terms.UnitPrice, true, false) + (SupplyLedger.Instance.Orders.Applies(row.Part, p.DevCompany, p.DevStart, standard) ? " per unit, by order" : " per unit") : (terms.Share * 100.0).ToString("0.0") + "% of sales";
        }
        string free = row.Link.BasePrice > 0f ? Utilities.Currency(row.Link.BasePrice * PartTerms.MakingCost, true, false) + " per unit" : "free";
        if (SupplyLedger.IsFree(row.Part)) { return "Public domain, " + free; }
        if (row.Buyer.DevCompany == row.Part.DevCompany) { return "Own, " + free; }
        if (Publishers.Free(row.Part, row.Buyer.DevCompany)) { return "Your publisher, free"; }
        if (row.Buyer.DevCompany != null && !row.Part.HasToPay(row.Buyer.DevCompany)) { return "Group or part owner, " + free; }
        if (row.Link.Share > 0.0) { return (row.Link.Share * 100.0).ToString("0.0") + (row.Store ? "% of commission" : "% of sales"); }
        if (row.Link.UnitPrice <= 0f) { return "Free after release"; }
        return Utilities.Currency(row.Link.UnitPrice, true, false) + (SupplyLedger.Instance.Orders.Applies(row.Link, row.Buyer, row.Part) ? " per unit, by order" : " per unit");
    }
}
