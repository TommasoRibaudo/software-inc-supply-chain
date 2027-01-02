using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The column "Licence" in the game's product lists: paid, free or open source.
// What volunteers still work on can be supported from the actions of the product itself.
public class Licences : ModBehaviour
{
    private const string ColumnName = "ProductLicence";
    private const string Action = "Support the volunteers";

    private GUIWindow _window;
    private Text _hint;
    private Text _effect;
    private Text _next;
    private GUICombobox _amount;
    private OpenProject _project;
    private bool _showing = false;
    private float _wait = 0f;

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        if (_window != null) { UnityEngine.Object.Destroy(_window.gameObject); }
        _window = null;
    }

    private void Update()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.3f;
        // The game copies this window to make the others. Touched before it is shown, it would hand them columns that do not work.
        ProductWindow main = HUD.Instance.GetProductWindow(null);
        ProductWindow picker = HUD.Instance.GetProductWindow("DesignDoc");
        if (main != null && main.Window != null && main.Window.Shown) { AddColumn(main); }
        AddColumn(picker);
        AddColumn(HUD.Instance.PlayerProductWindow);
        List<ProductWindow> lists = WindowManager.FindWindowType<ProductWindow>();
        for (int i = 0; i < lists.Count; i++) { if (lists[i] != main) { AddColumn(lists[i]); } }
        List<ProductDetailWindow> details = WindowManager.FindWindowType<ProductDetailWindow>();
        for (int i = 0; i < details.Count; i++) { AddAction(details[i]); }
        if (_window == null || !_window.Shown) { return; }
        // The volunteers stopped, or another game was loaded
        if (!SupplyLedger.Instance.Community.Projects.Contains(_project)) { _window.Close(); }
        else { ShowProject(); }
    }

    // The game shows every column whose name starts with "Product"
    private static void AddColumn(ProductWindow window)
    {
        if (window == null || window.ProductList == null) { return; }
        GUIListView list = window.ProductList;
        RemoveCopies(list);
        // The game fills its own columns first
        if (list["ProductReview"] == null || list[ColumnName] != null) { return; }
        list.AddColumn(ColumnName, Label, delegate(object a, object b) { return string.Compare(Label(a).ToString(), Label(b).ToString()); }, false, 130f, null);
        GUIColumn added = list[ColumnName];
        if (added == null) { return; }
        added.Header.text = "Licence";
        added.transform.SetSiblingIndex(list["ProductReview"].transform.GetSiblingIndex() + 1);
    }

    // A window copied from one that was open already has its columns twice, and the first ones are dead
    private static void RemoveCopies(GUIListView list)
    {
        if (list.ContentPanel == null || list.GUIColumns == null || list.GUIColumns.Count == 0) { return; }
        Transform panel = list.ContentPanel.transform;
        for (int i = panel.childCount - 1; i >= 0; i--)
        {
            GUIColumn column = panel.GetChild(i).GetComponent<GUIColumn>();
            if (column == null || list.GUIColumns.Contains(column)) { continue; }
            column.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(column.gameObject);
        }
    }

    private static object Label(object x)
    {
        SoftwareProduct product = x as SoftwareProduct;
        if (product == null) { return ""; }
        return Of(product);
    }

    public static string Of(SoftwareProduct product)
    {
        if (product.InHouse) { return "In-house"; }
        if (!SupplyLedger.IsFree(product)) { return product.OpenSource ? "Free" : "Paid"; }
        OpenProject project = ProjectOf(product);
        if (project == null) { return "Free"; }
        return project.Monthly > 0.0 && project.ProductID == product.ID ? "Open source, you pay " + Utilities.Currency(project.Monthly, true, false) : "Open source";
    }

    // What volunteers still work on. Older versions count too.
    private static OpenProject ProjectOf(SoftwareProduct product)
    {
        if (SupplyLedger.Instance == null || product.Type == null || !SupplyLedger.IsFree(product)) { return null; }
        OpenProject project = SupplyLedger.Instance.Community.Of(product.Type.Name);
        if (project == null || project.ProductID == 0u) { return null; }
        return project.ProductID == product.ID || product.Name == project.Name || product.Name.StartsWith(project.Name + " ") ? project : null;
    }

    private void AddAction(ProductDetailWindow window)
    {
        if (window == null || window.product == null || window.ActionCombo == null || window.IsAddon) { return; }
        OpenProject project = ProjectOf(window.product);
        if (project == null) { return; }
        List<object> items = window.ActionCombo.Items;
        for (int i = 0; i < items.Count; i++) { if (items[i].ToString() == Action) { return; } }
        items.Add(new GUICombobox.ComboAction(Action, delegate { Open(project); }));
        // The game hides the list when a product has no actions
        window.ActionCombo.gameObject.SetActive(true);
    }

    private void Open(OpenProject project)
    {
        _project = project;
        if (_window == null) { Build(); }
        _window.NonLocTitle = Title(project);
        _window.Show();
        ShowProject();
    }

    private static string Title(OpenProject project)
    {
        return "Support " + project.Name;
    }

    private void Build()
    {
        _window = WindowManager.SpawnWindow();
        _window.OnlyHide = true;
        _window.StartHidden = false;
        _window.InitialTitle = Title(_project);
        _window.NonLocTitle = Title(_project);
        _window.MinSize = new Vector2(520f, 270f);
        _window.WindowSizeID = "SupplyChainSupport";
        _hint = Line(8f, 60f);
        _effect = Line(72f, 60f);
        _next = Line(136f, 40f);
        Text label = WindowManager.SpawnLabel();
        label.text = "Your support";
        WindowManager.AddElementToWindow(label.gameObject, _window, new Rect(8f, 184f, 110f, 26f), new Rect(0f, 0f, 0f, 0f));
        _amount = WindowManager.SpawnComboBox();
        // The texts are not in the game's language files
        _amount.LocalizeContent = false;
        string[] choices = new string[OpenSource.Amounts.Length];
        for (int i = 0; i < choices.Length; i++) { choices[i] = i == 0 ? "Nothing" : Utilities.Currency(OpenSource.Amounts[i], true, false) + " a month"; }
        _amount.UpdateContent<string>(choices);
        _amount.OnSelectedChanged.AddListener(OnAmount);
        WindowManager.AddElementToWindow(_amount.gameObject, _window, new Rect(124f, 184f, 240f, 26f), new Rect(0f, 0f, 0f, 0f));
    }

    private Text Line(float top, float height)
    {
        Text text = WindowManager.SpawnLabel();
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(text.gameObject, _window, new Rect(8f, top, -16f, height), new Rect(0f, 0f, 1f, 0f));
        return text;
    }

    private void OnAmount()
    {
        if (_showing || _project == null) { return; }
        _project.Monthly = OpenSource.Amounts[_amount.Selected];
        ShowProject();
    }

    private void ShowProject()
    {
        int selected = 0;
        for (int i = 0; i < OpenSource.Amounts.Length; i++) { if (_project.Monthly >= OpenSource.Amounts[i]) { selected = i; } }
        // Showing the amount is not the same as choosing it
        _showing = true;
        if (_amount.Selected != selected) { _amount.Selected = selected; }
        _showing = false;
        string type = Localization.LocTry(_project.Type);
        _hint.text = "About " + Math.Round(_project.Level * 100.0) + "% as good as the best paid " + type
            + ". Free for everyone, also for your rivals. With support it gets better and new versions come sooner"
            + (Rival(_project) ? ". It competes with your own " + type : "");
        double thanks;
        SupplyLedger.Instance.Choice.Names.Goodwill.TryGetValue(_project.Type, out thanks);
        _effect.text = "Your name among companies that need this type: +" + Math.Round(Math.Max(0.0, thanks) * 100.0)
            + "% from your support. A bigger name lets you ask more for your own products of this type";
        int months = OpenSource.MonthsLeft(_project);
        int users = SupplyLedger.Instance.Community.Users(_project, SupplyLedger.Instance.Choice);
        _next.text = "Next version in " + months + (months == 1 ? " month. " : " months. ") + users + (users == 1 ? " product is" : " products are")
            + " being built on it. You paid " + Utilities.Currency(_project.Paid, true, false) + " so far";
    }

    private static bool Rival(OpenProject project)
    {
        List<SoftwareProduct> own = GameSettings.Instance.MyCompany.Products;
        for (int i = 0; i < own.Count; i++) { if (own[i].Type.Name == project.Type && !own[i].InHouse) { return true; } }
        return false;
    }
}
