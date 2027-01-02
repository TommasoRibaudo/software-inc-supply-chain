using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// "Price for companies" in the design screen, next to the shop price. Business software is not sold in shops, so there it is the only price.
// The choice is kept under the number the product will have, and counts from the day it is released.
public class DesignPrice : ModBehaviour
{
    private Button _button;
    private Text _label;
    // What was chosen for the product on screen
    private bool _chosen = false;
    private int _mode = CompanyPrices.Normal;
    private string _for = "";
    private string _name = "";
    private bool _hid = false;
    // The box Subscription-based, hidden for the same products as the shop price
    private Toggle _rent = null;
    private List<GameObject> _shop = new List<GameObject>();
    // Projects that already have their price
    private HashSet<WorkItem> _known = null;
    private Company _player = null;
    private float _wait = 0f;

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        ShowShopPrice(true);
        if (_rent != null) { _rent.gameObject.SetActive(true); }
        _rent = null;
        if (_button != null) { UnityEngine.Object.Destroy(_button.gameObject); }
        _button = null;
    }

    private void Update()
    {
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || GameSettings.Instance == null || GameSettings.Instance.MyCompany == null)
        {
            _known = null;
            return;
        }
        Company player = GameSettings.Instance.MyCompany;
        // Every frame, because the design screen forgets what was on it once the project starts
        Watch(ledger.Choice, player);
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f || HUD.Instance == null) { return; }
        _wait = 0.15f;
        Show(ledger.Choice, HUD.Instance.docWindow, player);
    }

    private void Watch(PartChoice choice, Company player)
    {
        bool first = _known == null || _player != player;
        if (first)
        {
            _known = new HashSet<WorkItem>();
            _player = player;
        }
        else
        {
            // One can end on the same day that another begins, so the number says nothing
            bool any = _known.Count != player.WorkItems.Count;
            foreach (WorkItem work in player.WorkItems) { any = any || !_known.Contains(work); }
            if (!any) { return; }
        }
        HashSet<WorkItem> now = new HashSet<WorkItem>();
        foreach (WorkItem work in player.WorkItems)
        {
            now.Add(work);
            DesignDocument design = work as DesignDocument;
            if (first || design == null || _known.Contains(work) || design.SWID.HasValue || design.SWCategory == null || design.contract != null
                || design.ActiveDeal != null || design.AddOn) { continue; }
            bool ours = _for == Key(design.SWCategory) && design.SoftwareName == _name;
            bool sold = Has(design.SWCategory) && !design.InHouse;
            int mode = ours && _chosen ? _mode : Usual(choice, design.SWCategory.Parent, design.SequelTo, player);
            AutoDevWorkItem task = design.AutoDev && !ours && Leaders.Instance != null ? Leaders.TaskOf(design) : null;
            if (task != null)
            {
                mode = Leaders.Instance.NewProject(choice, task, design, mode);
                string problem = LeaderSystems.Choose(task, design, Leaders.Instance.Rule(task).Systems);
                Leaders.Tell(task, design, problem);
            }
            if (!sold) { continue; }
            choice.Prices.SetProject(design.ForceID(), mode);
            Debug.Log("Supply Chain Contracts: project " + design.SWID.Value + " will ask " + CompanyPrices.Name(mode));
            if (ours) { _chosen = false; }
        }
        _known = now;
    }

    private static string Key(SoftwareCategory category)
    {
        return category.Parent.Name + "/" + category.Name;
    }

    private static bool Has(SoftwareCategory category)
    {
        return category != null && category.Parent != null && (category.Parent.Licensable() || BusinessCustomers.IsKind(category));
    }

    // The price of the product before it. Otherwise Cheap while nobody knows the company.
    private static int Usual(PartChoice choice, SoftwareType type, SoftwareProduct before, Company player)
    {
        if (before != null && CompanyPrices.CanSet(before)) { return choice.Prices.Mode(before); }
        return choice.Names.Of(player, type) < choice.Names.ForNormal ? CompanyPrices.Cheap : CompanyPrices.Normal;
    }

    private void Show(PartChoice choice, DesignDocumentWindow window, Company player)
    {
        if (window == null || window.Window == null || !window.Window.Shown || window.PriceText == null)
        {
            _chosen = false;
            return;
        }
        SoftwareType type = window.SelectedType;
        SoftwareCategory category = type == null ? null : window.GetCategory(type);
        if (category != null && window.ProductName != null)
        {
            string key = Key(category);
            if (key != _for) { _chosen = false; }
            _for = key;
            _name = window.ProductName.text;
        }
        bool house = window.HouseToggle != null && window.HouseToggle.isOn;
        bool show = Has(category) && !house && window.Subsidiairy == null;
        bool only = show && BusinessCustomers.IsKind(category);
        if (_button == null)
        {
            _hid = false;
            Build(window);
        }
        if (_button == null) { return; }
        ShowShopPrice(!only);
        ShowRent(window, category, !only);
        if (_button.gameObject.activeSelf != show) { _button.gameObject.SetActive(show); }
        if (!show) { return; }
        // The game still needs a fair shop price behind the scenes
        if (only)
        {
            float usual = (float)GameVersions.UsualPrice(window, category);
            if (usual > 0f && Math.Abs(window.Price / usual - 1f) > 0.02f) { window.SelectDefaultPrice(); }
        }
        if (!_chosen) { _mode = Usual(choice, type, window.SequelTo, player); }
        string text = PriceWindow.Label + ": " + CompanyPrices.Name(_mode);
        if (_label.text != text) { _label.text = text; }
    }

    private void Build(DesignDocumentWindow window)
    {
        // The rows of this list are placed by the game: two in a row, or one when its name starts with -F
        Transform list = window.PriceText.transform.parent;
        int place = window.PriceText.transform.GetSiblingIndex();
        _shop.Clear();
        _shop.Add(window.PriceText.gameObject);
        // The word Price in front of it
        if (place > 0) { _shop.Add(list.GetChild(place - 1).gameObject); }
        _button = WindowManager.SpawnButton();
        _button.gameObject.name = "-FSupplyChainPrice";
        _button.transform.SetParent(list, false);
        _label = _button.GetComponentInChildren<Text>();
        _label.resizeTextMaxSize = _label.fontSize;
        _label.resizeTextMinSize = 6;
        _label.resizeTextForBestFit = true;
        _button.onClick.AddListener(Open);
        _button.transform.SetSiblingIndex(place + 1);
    }

    private void ShowShopPrice(bool on)
    {
        if (_hid != on) { return; }
        for (int i = 0; i < _shop.Count; i++) { if (_shop[i] != null) { _shop[i].SetActive(on); } }
        _hid = !on;
    }

    // Businesses pay every month anyway, so renting instead of selling says nothing for them
    private void ShowRent(DesignDocumentWindow window, SoftwareCategory category, bool on)
    {
        Toggle box = window.SubscriptionToggle;
        if (box == null) { return; }
        if (!on)
        {
            _rent = box;
            // Off without the game's own question to a publisher. A new version of a rented product comes with it on.
            if (box.isOn)
            {
                Toggle.ToggleEvent told = box.onValueChanged;
                box.onValueChanged = new Toggle.ToggleEvent();
                box.isOn = false;
                box.onValueChanged = told;
            }
            if (box.gameObject.activeSelf) { box.gameObject.SetActive(false); }
            return;
        }
        if (_rent == null) { return; }
        _rent = null;
        // The same rule as the game's own
        box.gameObject.SetActive(!window.IsDistribution() && category != null && !category.Hardware);
    }

    private void Open()
    {
        DesignDocumentWindow window = HUD.Instance.docWindow;
        SoftwareType type = window.SelectedType;
        SoftwareCategory category = type == null ? null : window.GetCategory(type);
        if (!Has(category) || PriceWindow.Instance == null) { return; }
        SoftwareProduct draft = DraftOf(window, type, category);
        PartChoice.Draft = draft;
        string name = window.ProductName.text == "" ? "the new product" : window.ProductName.text;
        PriceWindow.Instance.Open(draft, name, _mode, Pick);
    }

    // The product as it would be if the team does a good job
    private static SoftwareProduct DraftOf(DesignDocumentWindow window, SoftwareType type, SoftwareCategory category)
    {
        SoftwareProduct draft = new SoftwareProduct();
        draft.Type = type;
        draft.Category = category;
        draft.DevCompany = GameSettings.Instance.MyCompany;
        draft.Features = window.GetFeatures().ToArray();
        draft.TechLevels = window.GetTechLevelDict(false);
        draft.Price = window.Price;
        draft.LicenseCost = window.Price * 10f;
        // The same as the game's own row Manufacturing cost. The game only fills this in for a finished product.
        if (category.Hardware)
        {
            float cost;
            int mask;
            int input;
            category.Manufacturing.GetProcessInfo(window.GetFeatures(), null, out cost, out mask, out input);
            draft.HardwarePrice = cost;
        }
        return draft;
    }

    private void Pick(int mode)
    {
        _mode = mode;
        _chosen = true;
    }
}
