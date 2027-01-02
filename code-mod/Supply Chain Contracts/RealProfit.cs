using System;
using System.Collections.Generic;
using UnityEngine;

// My Releases shows sales minus expenses, but the game leaves the publisher's part of the sales out of the expenses
// and counts the marketing and copies the publisher paid. Here both are put right, in that list and on the product's own page.
// The income chart on that page does not know what tools take either.
public class RealProfit : ModBehaviour
{
    private class Changed
    {
        public GUIColumn Column;
        public Func<object, object> Label;
        public Comparison<object> Comparison;
        public Func<object, object> Filter;
        public Func<object, double> Total;
    }

    private List<Changed> _changed = new List<Changed>();
    private float _wait = 0f;

    public override void OnActivate()
    {
    }

    public override void OnDeactivate()
    {
        for (int i = 0; i < _changed.Count; i++)
        {
            Changed old = _changed[i];
            if (old.Column == null) { continue; }
            old.Column.Label = old.Label;
            old.Column.Comparison = old.Comparison;
            old.Column.GetFilterValue = old.Filter;
            old.Column.Total = old.Total;
        }
        _changed.Clear();
    }

    // What the game's expenses are off by: positive when the product cost more than it says
    private static double Missing(object x)
    {
        SoftwareProduct product = x as SoftwareProduct;
        SupplyLedger ledger = SupplyLedger.Instance;
        return product == null || ledger == null || !ledger.Running ? 0.0 : ledger.Costs.MissingExpenses(product);
    }

    private static double Expenses(object x)
    {
        SoftwareProduct product = x as SoftwareProduct;
        return product == null ? 0.0 : product.Loss + Missing(x);
    }

    private static double Profit(object x)
    {
        SoftwareProduct product = x as SoftwareProduct;
        return product == null ? 0.0 : product.Sum - Expenses(x);
    }

    private void Update()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        _wait -= Time.unscaledDeltaTime;
        if (_wait > 0f) { return; }
        _wait = 0.3f;
        ProductWindow mine = HUD.Instance.PlayerProductWindow;
        if (mine == null || mine.ProductList == null) { return; }
        Change(mine.ProductList["ProductIncome"], Profit);
        Change(mine.ProductList["ProductLoss"], Expenses);
    }

    // After the game wrote its own figure on the product's page
    private void LateUpdate()
    {
        if (SupplyLedger.Instance == null || !SupplyLedger.Instance.Running || HUD.Instance == null) { return; }
        List<ProductDetailWindow> pages = ProductDetailWindow.OpenProductWindows;
        for (int i = 0; i < pages.Count; i++)
        {
            ProductDetailWindow page = pages[i];
            if (page == null || page.IsAddon || page.product == null || page.Window == null || !page.Window.Shown || page.RightSh == null
                || page.RightSh.ToolTips == null) { continue; }
            Income(page);
            if (Math.Abs(Missing(page.product)) < 0.5) { continue; }
            Costs(page);
            string right = Money(Expenses(page.product));
            // Expenses are the last line
            if (page.RightSh.ValueText.text.Contains(right)) { continue; }
            page.RightSh.UpdateValue(page.RightSh.ToolTips.Length - 1, right, true);
        }
    }

    // The page draws several things in the same chart, so only what is exactly the game's income is changed
    private static void Income(ProductDetailWindow page)
    {
        List<double> tools = SupplyLedger.Instance.Costs.ToolsByMonth(page.product);
        if (tools == null || page.barChart == null || page.barChart.Values.Count == 0) { return; }
        List<float> bars = page.barChart.Values[0];
        List<float> income = page.product.GetCashflow(false);
        List<float> licences = page.product.GetCashflow(true);
        if (bars.Count == 0 || bars.Count != income.Count) { return; }
        bool wrong = false;
        for (int i = 0; i < bars.Count; i++)
        {
            float games = income[i] - (i < licences.Count ? licences[i] : 0f);
            float real = i < tools.Count ? (float)(games - tools[i]) : games;
            bool changed = Math.Abs(bars[i] - real) < 1f;
            if (!changed && Math.Abs(bars[i] - games) >= 1f) { return; }
            if (!changed) { wrong = true; }
        }
        if (!wrong) { return; }
        for (int i = 0; i < bars.Count; i++) { bars[i] = (float)(income[i] - (i < licences.Count ? licences[i] : 0f) - (i < tools.Count ? tools[i] : 0.0)); }
        page.barChart.UpdateCachedBars();
    }

    private static void Costs(ProductDetailWindow page)
    {
        double[] books = page.product.LossBreakdown;
        if (books == null || page.ExtraChart == null) { return; }
        // Is it the cost chart, as the game drew it?
        List<float> pie = page.ExtraChart.Values;
        int at = 0;
        for (int i = 0; i < books.Length; i++)
        {
            if (books[i] <= 0.0) { continue; }
            if (at >= pie.Count || pie[at] != (float)books[i]) { return; }
            at++;
        }
        if (at == 0 || at != pie.Count) { return; }
        double[] own = ProductCosts.Books(page.product);
        if (own == null) { return; }
        List<string> labels = new List<string>();
        pie.Clear();
        for (int i = 0; i < own.Length; i++)
        {
            if (own[i] < 0.5) { continue; }
            pie.Add((float)own[i]);
            labels.Add(((SoftwareProduct.LossType)i).ToString().Loc() + "\n(" + Money(own[i]) + ")");
        }
        page.ExtraChart.SetLabels(labels);
        page.ExtraChart.UpdateCachedPie();
    }

    private static string Money(double x)
    {
        return Utilities.Currency(x, true, false);
    }

    private void Change(GUIColumn column, Func<object, double> value)
    {
        // The game fills its columns when the window opens for the first time
        if (column == null || column.Label == null) { return; }
        for (int i = 0; i < _changed.Count; i++) { if (_changed[i].Column == column) { return; } }
        Changed old = new Changed();
        old.Column = column;
        old.Label = column.Label;
        old.Comparison = column.Comparison;
        old.Filter = column.GetFilterValue;
        old.Total = column.Total;
        _changed.Add(old);
        // Products without a publisher keep the game's own text
        column.Label = delegate(object x) { return Math.Abs(Missing(x)) < 0.5 ? old.Label(x) : Money(value(x)); };
        column.Comparison = delegate(object a, object b) { return value(a).CompareTo(value(b)); };
        column.Total = delegate(object x) { return value(x); };
        column.TotalDirty = true;
        // The game filters in the currency of the player
        column.GetFilterValue = delegate(object x) { return Utilities.CurrencyMul(value(x)); };
        column.UpdateElements();
    }
}
