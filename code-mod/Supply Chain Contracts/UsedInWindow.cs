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
    // People who use it every day in a product that it is built into
    public double UsersInside;
    public double PaidLastMonth;
    public double PaidTotal;
    // One of the player's computer parts: customers that wait for an answer or a delivery. -1 for everything else.
    public int ToDo = -1;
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

public partial class UsedInWindow : ModBehaviour
{
    public const string Title = "Supply chain";
    private static UsedInWindow _instance;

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
        _instance = this;
    }

    // After a button in the lower half changed something
    public static void Again()
    {
        if (_instance != null && _instance._window != null && _instance._window.Shown) { _instance.Refresh(); }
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
        SupplyLedger.Instance.Orders.Watch();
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
        _button = HUD.Instance.AddBottomButton(panel, Title,
            "Who uses your products, what your own products cost you in parts, licences and commission, and orders for your computer parts", Icons.Chain);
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
        PickWaiting();
    }

    // From a message: the window with the product that the message is about
    public static void Open(string message)
    {
        if (_instance == null) { return; }
        if (_instance._window == null || !_instance._window.Shown) { _instance.Toggle(); }
        if (_instance.ShowsCosts()) { _instance._view.Selected = 0; }
        PartRow about = null;
        for (int i = 0; i < _instance._parts.Items.Count; i++)
        {
            PartRow row = (PartRow)_instance._parts.Items[i];
            // LightFast 2 and not LightFast
            if (message.Contains(row.Part.Name) && (about == null || row.Part.Name.Length > about.Part.Name.Length)) { about = row; }
        }
        if (about == null) { return; }
        _instance._parts.Select(about, false);
        _instance.ShowBuyers();
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.InitialTitle = Title;
        _window.NonLocTitle = Title;
        // Wide enough for all columns, where the screen is
        _window.MinSize = new Vector2(Mathf.Clamp(Screen.width / Options.UISize - 40f, 1300f, 1720f), 600f);
        _window.WindowSizeID = "SupplyChainUsedIn2";

        _view = WindowManager.SpawnComboBox();
        // The texts are not in the game's language files
        _view.LocalizeContent = false;
        _view.UpdateContent<string>(new string[] { "Who uses my products", "What my products cost" });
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
        Words(_parts, "Product", PartName, 140f);
        _parts.AddFilterColumn("To do", PartToDoText, delegate(object a, object b) { return PartToDo(a).CompareTo(PartToDo(b)); }, false, GUIListView.FilterType.Number,
            delegate(object x) { return Math.Max(0.0, PartToDo(x)); }, 75f, null);
        PlainHeader(_parts, "To do");
        Column(_parts, "Type", PartType, 110f);
        Column(_parts, "Company", PartCompany, 135f);
        Column(_parts, "Price", PartPrice, 90f);
        Number(_parts, "Used in", PartUsedIn, false, 85f);
        Number(_parts, "Being built", PartBuilding, false, 110f);
        Number(_parts, "Sold directly", PartDirect, false, 115f);
        Number(_parts, "Sold in other products", PartInside, false, 185f);
        Number(_parts, "Daily users", PartUsers, false, 105f);
        Number(_parts, "Users in other products", PartUsersInside, false, 190f);
        Number(_parts, "In stock", PartStock, false, 90f);
        Number(_parts, "Paid last month", PartLastMonth, true, 135f);
        Number(_parts, "Paid in total", PartTotal, true, 115f);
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
        _buyers.AddFilterColumn("Units sold", BuyerUnitsText, delegate(object a, object b) { return BuyerUnits(a).CompareTo(BuyerUnits(b)); }, false,
            GUIListView.FilterType.Number, delegate(object x) { return Math.Max(0.0, BuyerUnits(x)); }, 110f, null);
        PlainHeader(_buyers, "Units sold");
        Words(_buyers, "Terms", BuyerTerms, 265f);
        _buyers.AddFilterColumn("Network load", BuyerLoadText, delegate(object a, object b) { return BuyerLoad(a).CompareTo(BuyerLoad(b)); }, false,
            GUIListView.FilterType.Number, delegate(object x) { return BuyerLoad(x); }, 125f, null);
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
        _costs.AddFilterColumn("Units sold", delegate(object x) { return ((CostRow)x).Product == null ? "In development" : CostUnits(x).ToString("N0"); },
            delegate(object a, object b) { return CostUnits(a).CompareTo(CostUnits(b)); }, false, GUIListView.FilterType.Number,
            delegate(object x) { return CostUnits(x); }, 115f, null);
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
        if (PartOrdersWindow.Instance != null) { PartOrdersWindow.Instance.Build(_window, NewTick()); }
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

    // The same tick box as Archived, for the lower half
    private static Toggle NewTick()
    {
        ProductWindow model = HUD.Instance.PlayerProductWindow;
        if (model == null || model.ArchivedToggle == null) { return WindowManager.SpawnCheckbox(); }
        GameObject copy = UnityEngine.Object.Instantiate<GameObject>(model.ArchivedToggle.gameObject);
        copy.SetActive(true);
        Toggle tick = copy.GetComponent<Toggle>();
        tick.onValueChanged = new Toggle.ToggleEvent();
        tick.group = null;
        tick.interactable = true;
        GUIToolTipper tip = copy.GetComponent<GUIToolTipper>();
        if (tip != null)
        {
            tip.Localize = false;
            tip.ToolTipValue = "Show former customers";
            tip.TooltipDescription = "Computers that are no longer sold, and companies that stopped ordering from you";
        }
        TextLoc[] translate = copy.GetComponentsInChildren<TextLoc>(true);
        for (int i = 0; i < translate.Length; i++) { translate[i].enabled = false; }
        return tick;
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

    // The selected product is one of the player's computer parts
    private bool ShowsOrders()
    {
        PartRow selected = ShowsCosts() ? null : _parts.GetFirstSelected<PartRow>();
        return selected != null && PartOrdersWindow.Instance != null && SupplyLedger.Instance.Orders.IsPart(selected.Part);
    }

    // When the window opens: the part with customers that wait, if nothing is selected
    private void PickWaiting()
    {
        if (ShowsCosts() || _parts.GetFirstSelected<PartRow>() != null) { return; }
        for (int i = 0; i < _parts.Items.Count; i++)
        {
            PartRow row = (PartRow)_parts.Items[i];
            if (row.ToDo <= 0) { continue; }
            _parts.Select(row, false);
            ShowBuyers();
            return;
        }
    }

    private void OnView()
    {
        ShowView();
        Refresh();
    }

    private void ShowView()
    {
        bool costs = ShowsCosts();
        _onlyMine.gameObject.SetActive(!costs);
        _price.gameObject.SetActive(!costs);
        // Alone in the view of costs, so it takes the whole row there
        RectTransform place = _archived.GetComponent<RectTransform>();
        place.anchorMin = new Vector2(costs ? 0f : 0.5f, place.anchorMin.y);
        place.offsetMin = new Vector2(costs ? 8f : 2f, place.offsetMin.y);
        _parts.gameObject.SetActive(!costs);
        _sum.gameObject.SetActive(costs);
        _costs.gameObject.SetActive(costs);
        _lines.gameObject.SetActive(costs);
        ShowLower();
    }

    // Who builds on a product, or for a computer part who ordered it
    private void ShowLower()
    {
        bool orders = ShowsOrders();
        _buyers.gameObject.SetActive(!ShowsCosts() && !orders);
        if (PartOrdersWindow.Instance != null) { PartOrdersWindow.Instance.Show(orders); }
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
}
