using System;
using System.Collections.Generic;
using UnityEngine;

// The job "news": after the days of the match it opens the newspaper and "Supply chain" of companies and products as a player does, and writes down what is there.
// news:show also stops at each window for a picture, which needs a window (run.py --window).
public class NewsLook
{
    private int _step = 0;
    private bool _show;
    private List<Company> _companies = new List<Company>();
    private List<SoftwareProduct> _products = new List<SoftwareProduct>();

    public NewsLook(bool show)
    {
        _show = show;
    }

    private static List<GUIWindow> Shown()
    {
        List<GUIWindow> shown = new List<GUIWindow>();
        foreach (GUIWindow w in UnityEngine.Object.FindObjectsOfType<GUIWindow>()) { if (w.Shown) { shown.Add(w); } }
        return shown;
    }

    private static string Lines(Component from)
    {
        string all = "";
        foreach (UnityEngine.UI.Text t in from.GetComponentsInChildren<UnityEngine.UI.Text>())
        {
            string room = t.text.Length > 40 && t.preferredHeight > t.rectTransform.rect.height + 1f ? " TOO LONG" : "";
            all += " / " + t.text.Replace("\n", " ") + room;
        }
        return all;
    }

    private void Report(string start)
    {
        bool found = false;
        foreach (GUIWindow w in Shown())
        {
            if (w.NonLocTitle == null || !w.NonLocTitle.StartsWith(start)) { continue; }
            found = true;
            Debug.Log("RUNNER look " + w.NonLocTitle + Lines(w));
            foreach (GUIListView list in w.GetComponentsInChildren<GUIListView>())
            {
                string rows = "";
                foreach (object item in list.Items)
                {
                    rows += " //";
                    foreach (GUIColumn column in list.GUIColumns) { if (column.Label != null) { rows += " | " + column.Label(item); } }
                }
                Debug.Log("RUNNER look list of " + list.Items.Count + rows);
            }
        }
        if (!found) { Debug.Log("RUNNER look MISSING window " + start); }
    }

    private static void CloseAll()
    {
        foreach (GUIWindow w in Shown()) { w.Close(); }
    }

    private float Picture(string name)
    {
        if (!_show) { return 1f; }
        Debug.Log("RUNNER look picture " + name);
        return 14f;
    }

    // Seconds until the next step, or 0 when done
    public float Step()
    {
        int step = _step++;
        Company player = GameSettings.Instance.MyCompany;
        if (step == 0)
        {
            int ours = 0;
            foreach (NotificationHeader h in NotificationManager.Instance.Headers)
            {
                foreach (UINotification n in h.Notifications) { if (n.Message != null && n.Message.Icon == "SupplyChain") { ours++; Debug.Log("RUNNER look notification: " + n.Label.text); } }
            }
            Debug.Log("RUNNER look notifications " + ours);
            Newspaper paper = Newspaper.Instance;
            SDateTime last = SDateTime.Now();
            int days = 0, stories = 0;
            bool any = false;
            foreach (KeyValuePair<SDateTime, List<Newspaper.Story>> day in paper.Stories)
            {
                days++;
                stories += day.Value.Count;
                if (day.Value.Count > 1 && (!any || day.Key > last)) { last = day.Key; any = true; }
            }
            Debug.Log("RUNNER look paper keeps " + stories + " stories of " + days + " days");
            paper.ShowNow(true);
            paper.SetDate(last, false, false);
            return 2f;
        }
        if (step == 1)
        {
            Debug.Log("RUNNER look paper" + Lines(Newspaper.Instance));
            return Picture("paper");
        }
        if (step == 2)
        {
            Newspaper.Instance.ShowNow(false);
            // The companies that make the most now, and the makers of systems
            List<SimulatedCompany> all = new List<SimulatedCompany>();
            foreach (Company c in GameSettings.Instance.simulation.GetAllCompanies()) { SimulatedCompany ai = c as SimulatedCompany; if (ai != null && !ai.Bankrupt) { all.Add(ai); } }
            all.Sort(delegate(SimulatedCompany a, SimulatedCompany b) { return b.Products.Count.CompareTo(a.Products.Count); });
            for (int i = 0; i < all.Count && _companies.Count < 5; i++) { _companies.Add(all[i]); }
            for (int i = 0; i < all.Count && _companies.Count < 9; i++)
            {
                bool systems = false;
                foreach (SoftwareProduct p in all[i].Products) { if (p.Type.Name == "Operating System" && !p.Archived) { systems = true; } }
                if (systems && !_companies.Contains(all[i])) { _companies.Add(all[i]); }
            }
            // The newest ones, those the player developed first
            foreach (SoftwareProduct p in player.Products) { _products.Add(p); }
            _products.Sort(delegate(SoftwareProduct a, SoftwareProduct b) { return b.Release.CompareTo(a.Release); });
            if (_products.Count > 3) { _products.RemoveRange(3, _products.Count - 3); }
            return 1f;
        }
        int turn = (step - 3) / 3;
        int part = (step - 3) % 3;
        if (turn < _companies.Count)
        {
            if (part == 0)
            {
                CloseAll();
                HUD.Instance.companyWindow.ShowCompanyDetails(_companies[turn]);
                return 2f;
            }
            if (part == 1)
            {
                foreach (CompanyDetailWindow w in UnityEngine.Object.FindObjectsOfType<CompanyDetailWindow>())
                {
                    if (w.company != _companies[turn]) { continue; }
                    UnityEngine.UI.Button button = null;
                    foreach (UnityEngine.UI.Button b in w.GetComponentsInChildren<UnityEngine.UI.Button>()) { if (b.name == "SupplyChainDetails") { button = b; } }
                    Debug.Log("RUNNER look button of " + w.company.Name + ": " + (button != null));
                    if (button != null) { button.onClick.Invoke(); }
                }
                return 1f;
            }
            Report("Supply chain: ");
            return turn == 0 || turn == 5 ? Picture("company " + turn) : 0.2f;
        }
        turn -= _companies.Count;
        if (turn < _products.Count)
        {
            if (part == 0)
            {
                CloseAll();
                HUD.Instance.GetProductWindow(null).ShowProductDetails(_products[turn]);
                return 2f;
            }
            if (part == 1)
            {
                foreach (ProductDetailWindow w in UnityEngine.Object.FindObjectsOfType<ProductDetailWindow>())
                {
                    foreach (object item in new List<object>(w.ActionCombo.Items)) { if (item.ToString() == "Supply chain") { ((GUICombobox.ComboAction)item).DoAction(); break; } }
                }
                return 1f;
            }
            Report("Supply chain: ");
            return turn == 0 ? Picture("product") : 0.2f;
        }
        if (turn == _products.Count && part == 0)
        {
            CloseAll();
            UnityEngine.UI.Button open = null;
            foreach (UnityEngine.UI.Button b in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
            {
                GUIToolTipper tip = b.GetComponentInParent<GUIToolTipper>();
                if (tip != null && tip.ToolTipValue == "Supply chain" && b.name != "SupplyChainDetails") { open = b; }
            }
            Debug.Log("RUNNER look bottom button: " + (open != null));
            if (open != null) { open.onClick.Invoke(); }
            foreach (GUIWindow w in Shown()) { if (w.NonLocTitle == "Supply chain") { w.GetComponentInChildren<GUICombobox>().Selected = 2; } }
            return 2f;
        }
        if (turn == _products.Count && part == 1)
        {
            Report("Supply chain");
            return Picture("orders");
        }
        CloseAll();
        return 0f;
    }
}
