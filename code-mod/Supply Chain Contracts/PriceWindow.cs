using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One choice in the window
public class PriceRow
{
    public int Mode;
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

    private GUIWindow _window;
    private GUIListView _list;
    private Text _question;
    private Text _meaning;
    private Text _market;
    private Text _name;
    private Text _note;
    private SoftwareProduct _product;
    // Set while a price is chosen in the design screen, for a product that does not exist yet
    private Action<int> _chosen;
    private Forecast _forecast;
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
        if (_window == null) { Build(); }
        _product = product;
        _chosen = chosen;
        _forecast = SupplyLedger.Instance.Choice.Ask(product);
        _window.NonLocTitle = Label + ": " + name;
        _question.text = _forecast.Business == null ? "What should other companies pay to build " + name + " into their products?"
            : (product.Type.Licensable() ? "What should companies pay to use " + name + " or build it into their products?" : "What should businesses pay to use " + name + "?");
        _list.Items.Clear();
        PriceRow current = null;
        for (int i = 0; i < Order.Length; i++)
        {
            PriceRow row = new PriceRow();
            row.Mode = Order[i];
            row.Forecast = _forecast;
            _list.Items.Add(row);
            if (Order[i] == now) { current = row; }
        }
        _window.Show();
        _list.Select(current, false);
        _market.text = MarketText(_product, _forecast);
        _name.text = NameText();
        _note.text = (_chosen != null ? "An estimate, if the product turns out Good. " : "") + (_forecast.Business != null ? BusinessNote(product)
            : "The forecast looks at projects started in the past year. Your choice only counts for new ones."
            + (_forecast.PerUnit && product.DevCompany == GameSettings.Instance.MyCompany ? "\nThey order in batches. \"You could earn\" is what you keep if you make them yourself." : ""));
        ShowMeaning();
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.ShowCentered = true;
        _window.InitialTitle = Label;
        _window.NonLocTitle = Label;
        _window.MinSize = new Vector2(1060f, 538f);
        _window.WindowSizeID = "SupplyChainPrice7";

        _question = Line(6f, 24f);
        _list = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_list.gameObject, _window, new Rect(8f, 34f, -16f, 188f), new Rect(0f, 0f, 1f, 0f));
        _list.MultiSelect = false;
        UsedInWindow.Plain(_list, "Price", RowName, 130f);
        UsedInWindow.Plain(_list, "You ask", RowAsk, 250f);
        UsedInWindow.Plain(_list, "They pay", RowPay, 250f);
        UsedInWindow.Plain(_list, "Would choose it", RowPicks, 235f);
        UsedInWindow.Plain(_list, "You could earn", RowIncome, 170f);
        _list.OnSelectChange = OnSelect;
        _list.OnDoubleClick = Accept;
        _meaning = Line(228f, 40f);
        _name = Line(272f, 40f);
        _market = Line(316f, 76f);
        _note = Line(396f, 78f);

        Button ok = WindowManager.SpawnButton();
        ok.GetComponentInChildren<Text>().text = Localization.Loc("OK");
        ok.onClick.AddListener(Accept);
        WindowManager.AddElementToWindow(ok.gameObject, _window, new Rect(8f, -34f, -12f, 26f), new Rect(0f, 1f, 0.5f, 0f));
        Button cancel = WindowManager.SpawnButton();
        cancel.GetComponentInChildren<Text>().text = Localization.Loc("Cancel");
        cancel.onClick.AddListener(Cancel);
        WindowManager.AddElementToWindow(cancel.gameObject, _window, new Rect(4f, -34f, -12f, 26f), new Rect(0.5f, 1f, 0.5f, 0f));
    }

    private Text Line(float top, float height)
    {
        Text text = WindowManager.SpawnLabel();
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(text.gameObject, _window, new Rect(8f, top, -16f, height), new Rect(0f, 0f, 1f, 0f));
        return text;
    }

    private void OnSelect(bool direct)
    {
        ShowMeaning();
    }

    private void Accept()
    {
        PriceRow row = _list.GetFirstSelected<PriceRow>();
        if (row != null && _chosen != null) { _chosen(row.Mode); }
        else if (row != null && _product != null) { SupplyLedger.Instance.Choice.Prices.Set(_product, row.Mode, Names().ForPrice(_product, row.Mode)); }
        _window.Close();
    }

    private void Cancel()
    {
        _window.Close();
    }

    private void ShowMeaning()
    {
        PriceRow row = _list.GetFirstSelected<PriceRow>();
        if (row == null) { _meaning.text = "Pick a price"; }
        else if (row.Mode == CompanyPrices.Cheap) { _meaning.text = _forecast.Name < Names().ForNormal
            ? "Cheap: the way in while few companies know you. You earn less from each one."
            : "Cheap: you earn less from each one, but budget companies do not mind if it is a bit old."; }
        else if (row.Mode == CompanyPrices.Expensive) { _meaning.text = _forecast.Name < Names().ForExpensive
            ? "Expensive: a gamble. Few companies pay this much to a name they do not know, but those that do bring in a lot."
            : "Expensive: you earn more from each one, but some will go to a rival and nobody gets used to you."; }
        else if (row.Mode == CompanyPrices.Extortion) { _meaning.text = "Extortion: the highest price. It pays off when companies have few other makers to go to. With many rivals most of them leave."; }
        else if (row.Mode == CompanyPrices.NotForSale) { _meaning.text = _forecast.Business != null
            ? "Not for sale: no new customers. Contracts that are already signed run out." : "Not for sale: only you and your subsidiaries can build with it."; }
        else { _meaning.text = _forecast.Name < Names().ForNormal ? "Normal: companies prefer a name they know, so you may lose some of them."
            : "Normal: the usual price for this quality."; }
        if (row == null) { return; }
        _meaning.text += CourtText(row.Mode);
        // For one of the player's computer parts: what is left of this price
        if (_forecast.PerUnit && row.Mode != CompanyPrices.NotForSale && _product.DevCompany == GameSettings.Instance.MyCompany)
        {
            _market.text = MarketText(_product, _forecast) + "\n" + PartOrders.Verdict(_product, (_forecast.Low[row.Mode] + _forecast.High[row.Mode]) / 2.0);
        }
    }

    private string BusinessNote(SoftwareProduct product)
    {
        int years = (int)Math.Round(SupplyLedger.Instance.Businesses.Months / 12.0);
        double heard = _forecast.Business == null ? 0.0 : _forecast.Business.Heard;
        BusinessCustomers all = SupplyLedger.Instance.Businesses;
        double over = all.Overrated(product);
        string promise = over > 0.0
            ? "\nYour name promises more than this product delivers: it sells well at first, but customers leave when their first contract ends, and your name suffers."
            : (over < 0.0 ? "\nThis product is better than your name suggests: happy customers stay and make you better known." : "");
        string first = all.Promise > 0.0 && all.Trial > 0 ? "A business first signs for up to " + all.Trial + " months, then for " + years
            + " years, at the price of that day." : "Businesses sign for " + years + " years at the price of that day.";
        return first + " The amount is for one large customer. A known name makes a high price easier." + promise
            + "\nAbout " + Math.Round(heard * 100.0) + "% of businesses " + (product == PartChoice.Draft ? "will hear of it by themselves" : "have heard of it")
                + "." + (heard < 0.95 ? " Marketing and a known name bring more." : "");
    }

    // Only what the choice on screen would lead to
    private string CourtText(int mode)
    {
        MonopolyCourt court = SupplyLedger.Instance.Court;
        if (!court.On || (mode != CompanyPrices.Expensive && mode != CompanyPrices.Extortion)) { return ""; }
        double share = court.ShareOf(_product.DevCompany, _product.Type.Name);
        if (share < court.Share) { return ""; }
        int months = court.MonthsSoFar(_product.DevCompany, _product.Type.Name);
        return " You own this market (" + Math.Round(share * 100.0) + "%): after about " + Math.Round(court.Months / 12.0)
            + " years at this price, companies take you to court" + (months > 0 ? ". That is " + months + " months so far." : ".");
    }

    private static CompanyNames Names()
    {
        return SupplyLedger.Instance.Choice.Names;
    }

    // How famous the maker is, and how to become more so
    private string NameText()
    {
        int customers = Names().Customers(_product.DevCompany, _product.Type);
        string text = "Your name: " + Names().Label(_forecast.Name) + " (" + Math.Round(_forecast.Name * 100.0) + "%).";
        if (_forecast.Makers.Count == 0 && (_forecast.Projects > 0 || (_forecast.Business != null && _forecast.Business.Yearly > 0.0))) { return text
            + " Nobody else makes this, so companies hardly mind a high price."; }
        if (_forecast.Name >= Names().ForExtortion) { return text + " You can ask any price."; }
        if (_forecast.Name >= Names().ForExpensive) { return text + " You can ask a high price. For Extortion you want " + Math.Round(Names().ForExtortion * 100.0) + "%."; }
        if (_forecast.Name < Names().ForNormal) { text += " Few companies know you yet, so many choose someone else unless you are cheap. For Normal you want "
            + Math.Round(Names().ForNormal * 100.0) + "%."; }
        return text + " For Expensive you want " + Math.Round(Names().ForExpensive * 100.0) + "%. It grows with fans" + (_product.Type.Licensable()
            ? " and customers (" + customers + " so far)." : ".");
    }

    // The most important thing to know about this product's chances
    public static string MarketText(SoftwareProduct product, Forecast f)
    {
        string type = Localization.LocTry(product.Type.Name);
        if (f.Business != null && f.Projects == 0) { return BusinessText(product, f); }
        if (f.Projects == 0) { return "In the past year no other company started something that needs this type of product (" + type + ")."; }
        string rivals = f.Rivals == 0 ? "No rival has a usable alternative." : "Rivals ask " + Amount(f.RivalLow, f.RivalHigh, f.PerUnit) + ".";
        if (f.FreeRival != null) { rivals += " " + f.FreeRival.Name + " is free."; }
        if (!product.FairPrice(SDateTime.Now())) { return rivals + " Its shop price is too high, so companies skip it. Use Change price to lower it."; }
        if (f.TooOld == f.Projects) { return rivals + " This product is too old for new projects, so a lower price will not help."; }
        if (f.Trust[0] < 0.75) { return rivals + " Your business reputation is low: about " + Math.Round(f.Trust[0] * 100.0)
            + "% of companies will deal with you, or " + Math.Round(f.Trust[1] * 100.0) + "% if you are Cheap."; }
        // The game's own fee comes on top of what is chosen here
        if (f.Rivals > 0 && f.Fee > 1000.0 && f.Fee > 2.0 * f.RivalFeeLow) { return rivals + " Its licence during development is dear: " + Utilities.Currency(f.Fee,
            true, false) + " a month each, the cheapest rival " + Utilities.Currency(f.RivalFeeLow, true, false) + "."; }
        if (f.TooOld > 0) { return rivals + " It is too old for " + f.TooOld + " of the " + f.Projects + " newest projects."; }
        return rivals;
    }

    private static string BusinessText(SoftwareProduct product, Forecast f)
    {
        if (f.Business.Yearly <= 0.0) { return "Nobody sells this to businesses yet, so nobody knows what they will spend."; }
        string text = "Businesses spend about " + BusinessCustomers.Money(f.Business.Yearly) + " a year on this. " + (f.Business.Rivals == 0 ? "You have no rivals."
            : f.Business.Rivals + (f.Business.Rivals == 1 ? " rival product is on sale." : " rival products are on sale."));
        if ((SDateTime.Now() - PartChoice.OutSince(product)).Year >= 5) { return text + " This product is too old for new customers."; }
        if (f.Trust[0] < 0.75) { return text + " Your business reputation is low: about " + Math.Round(f.Trust[0] * 100.0)
            + "% of companies will deal with you, or " + Math.Round(f.Trust[1] * 100.0) + "% if you are Cheap."; }
        return text;
    }

    private static string Join(string a, string b)
    {
        return a == "" ? (b == "" ? "-" : b) : (b == "" ? a : a + ", " + b);
    }

    private static string Yearly(PriceRow row, double amount)
    {
        return row.Forecast.Business == null || row.Forecast.Business.Yearly <= 0.0 ? "" : BusinessCustomers.Money(amount) + " a year";
    }

    private static string Amount(double low, double high, bool perUnit)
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

    private static object RowName(object x) { return CompanyPrices.Name(((PriceRow)x).Mode); }

    private static object RowAsk(object x)
    {
        PriceRow row = (PriceRow)x;
        if (row.Mode == CompanyPrices.NotForSale) { return "-"; }
        return Join(row.Forecast.Projects == 0 ? "" : Amount(row.Forecast.AskLow[row.Mode], row.Forecast.AskHigh[row.Mode], row.Forecast.PerUnit),
            row.Forecast.Business == null ? "" : Yearly(row, row.Forecast.Business.Large[row.Mode]));
    }

    private static object RowPay(object x)
    {
        PriceRow row = (PriceRow)x;
        if (row.Mode == CompanyPrices.NotForSale) { return "-"; }
        BusinessForecast b = row.Forecast.Business;
        double paid = b == null ? 0.0 : b.Large[row.Mode];
        return Join(row.Forecast.Projects == 0 ? "" : Amount(row.Forecast.Low[row.Mode], row.Forecast.High[row.Mode], row.Forecast.PerUnit), b == null ? "" : Yearly(row, paid));
    }

    private static object RowPicks(object x)
    {
        PriceRow row = (PriceRow)x;
        string firms = row.Forecast.Business == null || row.Forecast.Business.Yearly <= 0.0 ? "" : Math.Round(row.Forecast.Business.Share[row.Mode] * 100.0) + "% of businesses";
        if (row.Forecast.Projects == 0) { return Join("", firms); }
        double picks = row.Forecast.Picks[row.Mode];
        if (picks > 0.0 && picks < 0.5) { return Join("fewer than 1 of " + row.Forecast.Projects + " projects", firms); }
        return Join((int)Math.Round(picks) + " of " + row.Forecast.Projects + " projects", firms);
    }

    private static object RowIncome(object x)
    {
        PriceRow row = (PriceRow)x;
        BusinessForecast b = row.Forecast.Business;
        if (row.Forecast.Projects == 0 && (b == null || b.Yearly <= 0.0)) { return "-"; }
        return BusinessCustomers.Money(row.Forecast.Income[row.Mode] + (b == null ? 0.0 : b.Income[row.Mode])) + (b == null || row.Forecast.Projects > 0 ? "" : " a year");
    }
}
