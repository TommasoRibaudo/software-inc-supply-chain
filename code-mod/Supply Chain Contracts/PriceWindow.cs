using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One choice in the window
public class PriceRow
{
    public int Mode;
    public SoftwareProduct Product;
    public Forecast Forecast;
}

// "Price for companies": what others pay to build on a product of yours.
// Opened from My Releases (next to Change price), from the actions of a product, and from the Supply chain window.
public class PriceWindow : ModBehaviour
{
    public const string Label = "Price for companies";
    public static PriceWindow Instance;

    // From low to high, as a player reads it
    private static readonly int[] Order = new int[] { CompanyPrices.Cheap, CompanyPrices.Normal, CompanyPrices.Expensive, CompanyPrices.Extortion, CompanyPrices.NotForSale };
    // The last row: what other makers ask. Not a choice.
    private const int Rivals = -1;

    private GUIWindow _window;
    private GUIListView _list;
    private Button _ok;
    // Whether the window has the column for what the player keeps of each one
    private bool _made = false;
    private SoftwareProduct _product;
    // Set while a price is chosen in the design screen, for a product that does not exist yet
    private Action<int> _chosen;
    private CopyPrice _copies = new CopyPrice();
    private Button _button;
    // The game's own Change price
    private Button _shop;
    private float _wait = 0f;

    public override void OnActivate()
    {
        Instance = this;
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
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || HUD.Instance == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.2f;
        ShowButton(HUD.Instance.PlayerProductWindow);
        _copies.Show(HUD.Instance.copyOrderWindow);
        List<ProductDetailWindow> windows = WindowManager.FindWindowType<ProductDetailWindow>();
        for (int i = 0; i < windows.Count; i++) { AddAction(windows[i]); }
    }

    // A copy of the game's own Change price button, right behind it
    private void ShowButton(ProductWindow window)
    {
        if (window == null || window.ButtonPanel == null || window.ProductList == null) { return; }
        if (_button == null)
        {
            Button original = null;
            Button[] all = window.ButtonPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].onClick.GetPersistentEventCount() > 0 && all[i].onClick.GetPersistentMethodName(0) == "ChangePrice") { original = all[i]; }
            }
            if (original == null) { return; }
            GameObject copy = UnityEngine.Object.Instantiate<GameObject>(original.gameObject, original.transform.parent);
            copy.name = "SupplyChainPrice";
            _shop = original;
            _button = copy.GetComponent<Button>();
            _button.onClick = new Button.ButtonClickedEvent();
            _button.onClick.AddListener(OpenSelected);
            TextLoc[] translate = copy.GetComponentsInChildren<TextLoc>(true);
            for (int i = 0; i < translate.Length; i++) { translate[i].enabled = false; }
            ProductWindowButton info = copy.GetComponent<ProductWindowButton>();
            info.Label.text = Label;
            GUIToolTipper tip = copy.GetComponent<GUIToolTipper>();
            if (tip != null)
            {
                tip.Localize = false;
                tip.ToolTipValue = Label;
                tip.TooltipDescription = "What other companies pay to use this or build it into their own products";
            }
            copy.transform.SetSiblingIndex(original.transform.GetSiblingIndex() + 1);
            info.OnLocalized();
        }
        SoftwareProduct selected = window.Mode == 0 ? window.ProductList.GetFirstSelected<SoftwareProduct>() : null;
        bool show = selected != null && window.ProductList.Selected.Count == 1 && CompanyPrices.CanSet(selected);
        // Business software has no shop price to change
        if (_shop != null) { _shop.interactable = !(show && BusinessCustomers.Buys(selected)); }
        if (_button.gameObject.activeSelf != show) { _button.gameObject.SetActive(show); }
    }

    private void OpenSelected()
    {
        SoftwareProduct selected = HUD.Instance.PlayerProductWindow.ProductList.GetFirstSelected<SoftwareProduct>();
        if (selected != null) { Open(selected); }
    }

    // The same words in the Action list of a product's own window
    private void AddAction(ProductDetailWindow window)
    {
        if (window == null || window.product == null || window.ActionCombo == null || window.IsAddon || !CompanyPrices.CanSet(window.product)) { return; }
        List<object> items = window.ActionCombo.Items;
        int place = items.Count;
        string price = Localization.Loc("Changeprice");
        for (int i = 0; i < items.Count; i++)
        {
            string name = items[i].ToString();
            if (name == Label) { return; }
            if (name == price) { place = i + 1; }
        }
        // Business software has no shop price to change
        if (place > 0 && items[place - 1].ToString() == price && BusinessCustomers.Buys(window.product))
        {
            place--;
            items.RemoveAt(place);
        }
        SoftwareProduct product = window.product;
        items.Insert(place, new GUICombobox.ComboAction(Label, delegate { Open(product); }));
        if (!window.ActionCombo.gameObject.activeSelf) { window.ActionCombo.gameObject.SetActive(true); }
    }

    public void Open(SoftwareProduct product)
    {
        if (CompanyPrices.CanSet(product)) { Open(product, product.Name, SupplyLedger.Instance.Choice.Prices.Mode(product), null); }
    }

    // chosen: who wants to know the price, or null for a product that is out
    public void Open(SoftwareProduct product, string name, int now, Action<int> chosen)
    {
        Forecast forecast = SupplyLedger.Instance.Choice.Ask(product);
        // Only parts that the player makes have a cost for each one
        bool made = forecast.PerUnit && product.DevCompany == GameSettings.Instance.MyCompany;
        if (_window != null && made != _made)
        {
            UnityEngine.Object.Destroy(_window.gameObject);
            _window = null;
        }
        _made = made;
        if (_window == null) { Build(); }
        _product = product;
        _chosen = chosen;
        _window.NonLocTitle = Label + ": " + name;
        _list.Items.Clear();
        PriceRow current = null;
        for (int i = 0; i < Order.Length; i++)
        {
            PriceRow row = NewRow(Order[i], forecast);
            if (Order[i] == now) { current = row; }
        }
        if (forecast.Projects > 0 && forecast.Rivals > 0) { NewRow(Rivals, forecast); }
        _window.Show();
        _list.Select(current, false);
    }

    private PriceRow NewRow(int mode, Forecast forecast)
    {
        PriceRow row = new PriceRow();
        row.Mode = mode;
        row.Product = _product;
        row.Forecast = forecast;
        _list.Items.Add(row);
        return row;
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.ShowCentered = true;
        _window.InitialTitle = Label;
        _window.NonLocTitle = Label;
        _window.MinSize = new Vector2(_made ? 800f : 880f, 276f);
        _window.WindowSizeID = _made ? "SupplyChainPrice10" : "SupplyChainPrice10S";

        _list = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_list.gameObject, _window, new Rect(8f, 8f, -16f, 200f), new Rect(0f, 0f, 1f, 0f));
        _list.MultiSelect = false;
        UsedInWindow.Plain(_list, "Price", RowName, 120f);
        UsedInWindow.Plain(_list, "They pay", RowPay, _made ? 140f : 280f);
        if (_made)
        {
            UsedInWindow.Plain(_list, "You keep", RowKeep, 130f);
            Tip(_list, "You keep", "What is left of each one you make yourself, after components and your publisher's share");
        }
        UsedInWindow.Plain(_list, "Would choose it", RowPicks, _made ? 200f : 270f);
        Tip(_list, "Would choose it", "Business reputation and market recognition matter");
        UsedInWindow.Plain(_list, "You could earn", RowIncome, 150f);
        _list.OnSelectChange = OnSelect;
        _list.OnDoubleClick = Accept;

        _ok = WindowManager.SpawnButton();
        _ok.GetComponentInChildren<Text>().text = Localization.Loc("OK");
        _ok.onClick.AddListener(Accept);
        WindowManager.AddElementToWindow(_ok.gameObject, _window, new Rect(8f, -34f, -12f, 26f), new Rect(0f, 1f, 0.5f, 0f));
        Button cancel = WindowManager.SpawnButton();
        cancel.GetComponentInChildren<Text>().text = Localization.Loc("Cancel");
        cancel.onClick.AddListener(Cancel);
        WindowManager.AddElementToWindow(cancel.gameObject, _window, new Rect(4f, -34f, -12f, 26f), new Rect(0.5f, 1f, 0.5f, 0f));
    }

    public static void Tip(GUIListView list, string column, string text)
    {
        GUIColumn found = list[column];
        if (found == null || found.TipPanel == null) { return; }
        found.TipPanel.Localize = false;
        found.TipPanel.TooltipDescription = text;
    }

    private void OnSelect(bool direct)
    {
        PriceRow row = _list.GetFirstSelected<PriceRow>();
        _ok.interactable = row != null && row.Mode != Rivals;
    }

    private void Accept()
    {
        PriceRow row = _list.GetFirstSelected<PriceRow>();
        // What rivals ask is only there to compare
        if (row == null || row.Mode == Rivals) { return; }
        if (_chosen != null) { _chosen(row.Mode); }
        else if (_product != null) { SupplyLedger.Instance.Choice.Prices.Set(_product, row.Mode, SupplyLedger.Instance.Choice.Names.ForPrice(_product, row.Mode)); }
        _window.Close();
    }

    private void Cancel()
    {
        _window.Close();
    }

    private static string Join(string a, string b)
    {
        return a == "" ? (b == "" ? "-" : b) : (b == "" ? a : a + ", " + b);
    }

    private static string Yearly(PriceRow row, double amount)
    {
        return row.Forecast.Business == null || row.Forecast.Business.Yearly <= 0.0 ? "" : BusinessCustomers.Money(amount) + " a year";
    }

    public static string Amount(double low, double high, bool perUnit)
    {
        if (!perUnit && high < 0.0005) { return "nothing extra"; }
        return Range(low, high, perUnit) + (perUnit ? " per unit" : " of sales");
    }

    private static string Range(double low, double high, bool perUnit)
    {
        string a = perUnit ? Utilities.Currency(low, true, false) : (low * 100.0).ToString("0.0") + "%";
        string b = perUnit ? Utilities.Currency(high, true, false) : (high * 100.0).ToString("0.0") + "%";
        return a == b ? a : a + " to " + b;
    }

    private static object RowName(object x) { return ((PriceRow)x).Mode == Rivals ? "Rivals" : CompanyPrices.Name(((PriceRow)x).Mode); }

    private static bool Empty(PriceRow row) { return row.Mode == Rivals || row.Mode == CompanyPrices.NotForSale; }

    // Of each one the player makes. A loss is red.
    private static object RowKeep(object x)
    {
        PriceRow row = (PriceRow)x;
        if (Empty(row)) { return "-"; }
        double keeps = PartOrders.Keeps(row.Product, Middle(row.Forecast, row.Mode), PartOrders.MakingCost(row.Product));
        string text = Utilities.Currency(keeps, true, false);
        return keeps < 0.0 ? Utilities.FontColor(text, Color.red) : text;
    }

    public static double Middle(Forecast f, int mode) { return (f.Low[mode] + f.High[mode]) / 2.0; }

    private static string RivalsAsk(Forecast f)
    {
        if (f.RivalHigh <= 0.0) { return "Free"; }
        return f.FreeRival != null ? "Free to " + Amount(f.RivalHigh, f.RivalHigh, f.PerUnit) : Amount(f.RivalLow, f.RivalHigh, f.PerUnit);
    }

    private static object RowPay(object x)
    {
        PriceRow row = (PriceRow)x;
        if (row.Mode == Rivals) { return RivalsAsk(row.Forecast); }
        if (row.Mode == CompanyPrices.NotForSale) { return "-"; }
        BusinessForecast b = row.Forecast.Business;
        double paid = b == null ? 0.0 : b.Large[row.Mode];
        return Join(row.Forecast.Projects == 0 ? "" : Amount(row.Forecast.Low[row.Mode], row.Forecast.High[row.Mode], row.Forecast.PerUnit), b == null ? "" : Yearly(row, paid));
    }

    private static object RowPicks(object x)
    {
        PriceRow row = (PriceRow)x;
        if (Empty(row)) { return "-"; }
        string firms = row.Forecast.Business == null || row.Forecast.Business.Yearly <= 0.0 ? "" : Math.Round(row.Forecast.Business.Share[row.Mode] * 100.0) + "% of businesses";
        if (row.Forecast.Projects == 0) { return Join("", firms); }
        double picks = row.Forecast.Deals[row.Mode];
        if (picks > 0.0 && picks < 0.5) { return Join("fewer than 1 of " + row.Forecast.Projects + " projects", firms); }
        return Join((int)Math.Round(picks) + " of " + row.Forecast.Projects + " projects", firms);
    }

    private static object RowIncome(object x)
    {
        PriceRow row = (PriceRow)x;
        BusinessForecast b = row.Forecast.Business;
        if (Empty(row) || (row.Forecast.Projects == 0 && (b == null || b.Yearly <= 0.0))) { return "-"; }
        return BusinessCustomers.Money(row.Forecast.Income[row.Mode] + (b == null ? 0.0 : b.Income[row.Mode])) + (b == null || row.Forecast.Projects > 0 ? "" : " a year");
    }
}
