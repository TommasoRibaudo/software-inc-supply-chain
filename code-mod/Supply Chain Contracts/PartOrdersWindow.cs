using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The view "Part orders" of the Supply chain window: batches of computer parts that companies want to buy from the player, like the game's Deals
public class PartOrdersWindow : ModBehaviour
{
    public static PartOrdersWindow Instance;

    private GUIWindow _window;
    private GUIListView _list;
    private Text _hint;
    private Text _cost;
    private Button _accept;
    private Button _decline;

    public override void OnActivate()
    {
        Instance = this;
    }

    public override void OnDeactivate()
    {
    }

    public void Show(bool on)
    {
        if (_list == null) { return; }
        _list.gameObject.SetActive(on);
        _hint.gameObject.SetActive(on);
        _cost.gameObject.SetActive(on);
        _accept.gameObject.SetActive(on);
        _decline.gameObject.SetActive(on);
    }

    // Below the choice of view in the Supply chain window
    public void Build(GUIWindow window)
    {
        _window = window;
        _list = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_list.gameObject, _window, new Rect(8f, 32f, -16f, -132f), new Rect(0f, 0f, 1f, 1f));
        _list.MultiSelect = false;
        UsedInWindow.Column(_list, "Company", RowCompany, 140f);
        UsedInWindow.Words(_list, "For", RowBuyer, 150f);
        UsedInWindow.Words(_list, "Part", RowPart, 150f);
        UsedInWindow.Number(_list, "Amount", RowAmount, false, 90f);
        UsedInWindow.Number(_list, "Price each", RowPrice, true, 90f);
        UsedInWindow.Number(_list, "Total", RowTotal, true, 105f);
        UsedInWindow.Column(_list, "Status", RowState, 170f);
        UsedInWindow.Column(_list, "Deliver before", RowDeadline, 120f);
        _list.OnSelectChange = OnSelect;

        _hint = Line(-96f);
        _cost = Line(-70f);
        _accept = WindowManager.SpawnButton();
        _accept.GetComponentInChildren<Text>().text = "Accept";
        _accept.onClick.AddListener(Accept);
        WindowManager.AddElementToWindow(_accept.gameObject, _window, new Rect(8f, -34f, -12f, 26f), new Rect(0f, 1f, 0.5f, 0f));
        _decline = WindowManager.SpawnButton();
        _decline.GetComponentInChildren<Text>().text = "Decline";
        _decline.onClick.AddListener(Decline);
        WindowManager.AddElementToWindow(_decline.gameObject, _window, new Rect(4f, -34f, -12f, 26f), new Rect(0.5f, 1f, 0.5f, 0f));
    }

    private Text Line(float top)
    {
        Text text = WindowManager.SpawnLabel();
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        WindowManager.AddElementToWindow(text.gameObject, _window, new Rect(8f, top, -16f, 24f), new Rect(0f, 1f, 1f, 0f));
        return text;
    }

    public void Refresh()
    {
        if (_list == null) { return; }
        PartOrder old = _list.GetFirstSelected<PartOrder>();
        List<PartOrder> orders = new List<PartOrder>(SupplyLedger.Instance.Orders.Orders);
        orders.AddRange(SupplyLedger.Instance.Orders.Finished);
        // What needs an answer comes first, what is done last
        orders.Sort(delegate(PartOrder a, PartOrder b) { return a.State != b.State ? a.State.CompareTo(b.State) : a.Deadline.CompareTo(b.Deadline); });
        _list.Items.Clear();
        for (int i = 0; i < orders.Count; i++) { _list.Items.Add(orders[i]); }
        if (old != null && orders.Contains(old)) { _list.Select(old, false); }
        ShowDetails();
    }

    private void OnSelect(bool direct)
    {
        ShowDetails();
    }

    private void ShowDetails()
    {
        PartOrder order = _list.GetFirstSelected<PartOrder>();
        SoftwareProduct part = order == null ? null : SupplyLedger.Find(order.PartID);
        bool open = part != null && order.State == PartOrder.Offered;
        _accept.interactable = open;
        _decline.interactable = open;
        _cost.text = "";
        if (part == null)
        {
            _hint.text = _list.Items.Count > 0 ? "Select an order" : "No orders now. Companies order when they build a computer with one of your parts";
            return;
        }
        if (order.State == PartOrder.Finished)
        {
            _hint.text = "You delivered all " + order.Amount.ToString("N0") + " " + part.Name + " and got " + Utilities.Currency(RowTotal(order), true, false) + " for them";
            return;
        }
        double promised = 0.0;
        List<PartOrder> all = SupplyLedger.Instance.Orders.Orders;
        for (int i = 0; i < all.Count; i++) { if (all[i].PartID == order.PartID && all[i].State == PartOrder.Accepted) { promised += PartOrders.Missing(all[i]); } }
        _hint.text = part.Name + ": " + part.PhysicalCopies.ToString("N0") + " in stock, " + promised.ToString("N0") + " promised. Accepted orders ship from your stock by themselves";
        double make = PartOrders.MakingCost(part);
        double buy = part.GetPrintPrice(false);
        _cost.text = "Components for one: " + Utilities.Currency(make, true, false) + " (" + Left(order.UnitPrice - make) + "). Ordered as finished copies: " + Utilities.Currency(buy, true, false) + " (" + Left(order.UnitPrice - buy) + ")."
            + " Penalty for what is still missing: " + Utilities.Currency(PartOrders.Fine(order), true, false);
    }

    private static string Left(double each)
    {
        return each >= 0.0 ? "you keep " + Utilities.Currency(each, true, false) : "you lose " + Utilities.Currency(-each, true, false);
    }

    private void Accept()
    {
        PartOrder order = _list.GetFirstSelected<PartOrder>();
        if (order != null) { SupplyLedger.Instance.Orders.Accept(order); }
        Refresh();
    }

    private void Decline()
    {
        PartOrder order = _list.GetFirstSelected<PartOrder>();
        if (order != null) { SupplyLedger.Instance.Orders.Decline(order); }
        Refresh();
    }

    private static object RowBuyer(object x)
    {
        PartOrder order = (PartOrder)x;
        SoftwareProduct product = SupplyLedger.Find(order.BuyerID);
        if (product != null) { return product.Name; }
        SimulatedCompany.ProductPrototype project = SupplyLedger.Instance.Orders.Project(order.BuyerID);
        return project == null ? "-" : project.Name;
    }

    private static object RowCompany(object x)
    {
        PartOrder order = (PartOrder)x;
        SoftwareProduct product = SupplyLedger.Find(order.BuyerID);
        if (product != null) { return product.DevCompany == null ? "-" : product.DevCompany.Name; }
        SimulatedCompany.ProductPrototype project = SupplyLedger.Instance.Orders.Project(order.BuyerID);
        return project == null ? "-" : project.DevCompany.Name;
    }

    private static object RowPart(object x)
    {
        SoftwareProduct part = SupplyLedger.Find(((PartOrder)x).PartID);
        return part == null ? "-" : part.Name;
    }

    private static double RowAmount(object x) { return ((PartOrder)x).Amount; }
    private static double RowPrice(object x) { return ((PartOrder)x).UnitPrice; }
    private static double RowTotal(object x) { return (double)((PartOrder)x).Amount * ((PartOrder)x).UnitPrice; }

    private static object RowState(object x)
    {
        PartOrder order = (PartOrder)x;
        if (order.State == PartOrder.Offered) { return "Answer before " + order.AnswerBy.ToVeryCompactString(); }
        if (order.State == PartOrder.Finished) { return "Done " + order.AnswerBy.ToVeryCompactString(); }
        return order.Delivered.ToString("N0") + " delivered";
    }

    private static object RowDeadline(object x) { return ((PartOrder)x).Deadline.ToVeryCompactString(); }
}
