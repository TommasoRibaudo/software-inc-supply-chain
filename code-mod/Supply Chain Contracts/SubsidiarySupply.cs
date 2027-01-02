using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Whose parts a subsidiary uses in the projects it starts by itself. Products the player orders keep the parts the player picked.
public class SubsidiarySupply : ModBehaviour
{
    public const int Free = 0;
    public const int Prefer = 1;
    public const int Only = 2;

    public static SubsidiarySupply Instance;

    // Only for testing: what a subsidiary does when nothing was chosen
    public int Usual = Free;

    private static readonly string[] Names = new string[] { "Parts: free choice", "Parts: prefer ours", "Parts: only ours" };
    private const string Help = "Which parts and tools this company uses in projects it starts by itself. Your group's own parts: computer parts at making cost, tools for free.\n\n"
        + "Free choice: whatever suits it best.\n"
        + "Prefer ours: ours, if at most two years behind in technology, unless a rival's is clearly better and worth its price.\n"
        + "Only ours: always ours when we have one, even if it is worse or older.\n\n"
        + "Without a usable part of our own it buys from others. Products you order keep the parts you picked.";

    private Dictionary<uint, int> _modes = new Dictionary<uint, int>();
    private HashSet<SimulatedCompany.ProductPrototype> _ordered = new HashSet<SimulatedCompany.ProductPrototype>();
    private float _wait = 0f;

    public override void OnActivate()
    {
        Instance = this;
    }

    public override void OnDeactivate()
    {
        List<CompanyDetailWindow> windows = WindowManager.FindWindowType<CompanyDetailWindow>();
        for (int i = 0; i < windows.Count; i++)
        {
            Transform box = Find(windows[i]);
            if (box != null) { UnityEngine.Object.Destroy(box.gameObject); }
        }
    }

    public void Clear()
    {
        _modes.Clear();
        _ordered.Clear();
    }

    public int Mode(Company company)
    {
        int mode;
        return _modes.TryGetValue(company.ID, out mode) ? mode : Usual;
    }

    public void SetMode(Company company, int mode)
    {
        _modes[company.ID] = mode;
    }

    // Did the player design this one? Ordered products wait in the queue first, the company's own ideas start at once.
    public bool Ordered(SimulatedCompany company, SimulatedCompany.ProductPrototype project)
    {
        return _ordered.Contains(project) || !company.Autonomous;
    }

    public void Forget(SimulatedCompany.ProductPrototype project)
    {
        _ordered.Remove(project);
    }

    private void Update()
    {
        SupplyLedger ledger = SupplyLedger.Instance;
        if (ledger == null || !ledger.Running || GameSettings.Instance == null || GameSettings.Instance.simulation == null) { return; }
        // Every frame, because an order can start on the day it was given
        foreach (Company company in GameSettings.Instance.simulation.GetAllCompanies())
        {
            SimulatedCompany ai = company as SimulatedCompany;
            if (ai == null || ai.ProjectQueue.Count == 0) { continue; }
            for (int i = 0; i < ai.ProjectQueue.Count; i++) { _ordered.Add(ai.ProjectQueue[i]); }
        }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.3f;
        List<CompanyDetailWindow> windows = WindowManager.FindWindowType<CompanyDetailWindow>();
        for (int i = 0; i < windows.Count; i++) { Show(windows[i]); }
    }

    private static Transform Find(CompanyDetailWindow window)
    {
        if (window == null) { return null; }
        GUICombobox[] boxes = window.GetComponentsInChildren<GUICombobox>(true);
        for (int i = 0; i < boxes.Length; i++) { if (boxes[i].name == "SupplyChainPolicy") { return boxes[i].transform; } }
        return null;
    }

    // Right below the lowest button of the game's subsidiary panel, just as wide
    private static void Place(Transform box, GameObject panel)
    {
        Button lowest = null;
        // Since 2.0 the lowest one is there but hidden, so its place is free
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (lowest == null || buttons[i].transform.position.y < lowest.transform.position.y) { lowest = buttons[i]; }
        }
        Transform parent = lowest == null ? panel.transform : lowest.transform.parent;
        box.SetParent(parent, false);
        if (lowest == null || parent.GetComponent<LayoutGroup>() != null) { return; }
        RectTransform above = lowest.GetComponent<RectTransform>();
        RectTransform rect = box.GetComponent<RectTransform>();
        rect.anchorMin = above.anchorMin;
        rect.anchorMax = above.anchorMax;
        rect.pivot = above.pivot;
        rect.sizeDelta = above.sizeDelta;
        rect.anchoredPosition = above.anchoredPosition;
        if (lowest.gameObject.activeSelf) { rect.anchoredPosition -= new Vector2(0f, above.rect.height + 4f); }
    }

    private void Show(CompanyDetailWindow window)
    {
        if (window == null || window.company == null || window.SubsidiaryPanel == null || !window.company.IsPlayerOwned(true)) { return; }
        if (Find(window) != null) { return; }
        Company company = window.company;
        GUICombobox box = WindowManager.SpawnComboBox();
        box.name = "SupplyChainPolicy";
        // The texts are not in the game's language files
        box.LocalizeContent = false;
        Place(box.transform, window.SubsidiaryPanel);
        LayoutElement size = box.gameObject.GetComponent<LayoutElement>();
        if (size == null) { size = box.gameObject.AddComponent<LayoutElement>(); }
        size.minHeight = 24f;
        size.preferredHeight = 24f;
        box.UpdateContent<string>(Names);
        box.Selected = Mode(company);
        GUIToolTipper tip = box.gameObject.GetComponent<GUIToolTipper>();
        if (tip == null) { tip = box.gameObject.AddComponent<GUIToolTipper>(); }
        tip.Localize = false;
        tip.ToolTipValue = "Supply";
        tip.TooltipDescription = Help;
        box.OnSelectedChanged.AddListener(delegate { SetMode(company, box.Selected); });
    }

    public string Save()
    {
        StringBuilder text = new StringBuilder("SC1");
        foreach (KeyValuePair<uint, int> m in _modes) { text.Append('|').Append(m.Key).Append(':').Append(m.Value); }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        string[] all = text.Split('|');
        for (int i = 1; i < all.Length; i++)
        {
            string[] m = all[i].Split(':');
            uint id;
            int mode;
            if (m.Length == 2 && uint.TryParse(m[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && int.TryParse(m[1],
                out mode)) { _modes[id] = Math.Max(Free, Math.Min(Only, mode)); }
        }
    }
}
