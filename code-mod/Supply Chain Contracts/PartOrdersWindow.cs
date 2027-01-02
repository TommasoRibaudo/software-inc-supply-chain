using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The lower half of the Supply chain window when one of the player's computer parts is selected: who builds with it, and what the player has to do for them
public class PartOrdersWindow : ModBehaviour
{
    public static PartOrdersWindow Instance;

    private const string Red = "#AA0000FF";
    private const string Green = "#00AA00FF";
    private const float Side = 0.19f;          // of the width, for the tick box next to the buttons

    private GUIWindow _window;
    private GUIListView _list;
    private Button _make;
    private Button _accept;
    private Button _decline;
    private Button _deliver;
    private Button _pause;
    private Button _stop;
    private Toggle _former;
    private SoftwareProduct _part;
    private PartNeeds _needs;
    private bool _on = false;

    public override void OnActivate()
    {
        Instance = this;
    }

    public override void OnDeactivate()
    {
    }

    public void Show(bool on)
    {
        _on = on;
        if (_list == null) { return; }
        _list.gameObject.SetActive(on);
        if (!on)
        {
            _former.gameObject.SetActive(false);
            Place(new Button[0]);
        }
    }

    // tick: a tick box that looks like the game's own
    public void Build(GUIWindow window, Toggle tick)
    {
        _window = window;
        _list = WindowManager.SpawnList();
        WindowManager.AddElementToWindow(_list.gameObject, _window, new Rect(8f, 48f, -16f, -90f), new Rect(0f, 0.5f, 1f, 0.5f));
        _list.MultiSelect = false;
        UsedInWindow.Words(_list, "Computer", RowName, 150f);
        UsedInWindow.Column(_list, "Company", RowCompany, 160f);
        UsedInWindow.Number(_list, "They want", RowWants, delegate(object x) { return Known(RowWants(x)); }, 105f);
        UsedInWindow.Words(_list, "Deliver by", RowBy, 130f);
        UsedInWindow.Words(_list, "What you have to do", RowTodo, 340f);
        UsedInWindow.Number(_list, "Price each", RowPrice, true, 110f);
        UsedInWindow.Number(_list, "You keep", RowKeeps, KeepsLabel, 105f);
        UsedInWindow.Number(_list, "Expected sales", RowExpected, delegate(object x) { return Known(RowExpected(x)); }, 130f);
        UsedInWindow.Words(_list, "Used of delivered", RowUsed, 150f);
        UsedInWindow.Number(_list, "Daily users", RowUsers, false, 105f);
        UsedInWindow.Number(_list, "Earned so far", RowEarned, true, 125f);
        PriceWindow.Tip(_list, "You keep", "What you keep of each one you make yourself, after components and your publisher, before power and wages");
        PriceWindow.Tip(_list, "Expected sales", "How many of this computer they expect to sell. They order more parts by themselves when they run low");
        _list.OnSelectChange = OnSelect;
        _list.OnDoubleClick = Open;

        _former = tick;
        _former.GetComponentInChildren<Text>().text = "Show former customers";
        _former.isOn = false;
        _former.onValueChanged.AddListener(OnFormer);
        WindowManager.AddElementToWindow(_former.gameObject, _window, new Rect(8f, -34f, -12f, 26f), new Rect(0f, 1f, Side, 0f));
        _make = NewButton(Make);
        _accept = NewButton(Accept);
        _accept.GetComponentInChildren<Text>().text = "Accept";
        _decline = NewButton(Decline);
        _decline.GetComponentInChildren<Text>().text = "Decline";
        _deliver = NewButton(Deliver);
        _pause = NewButton(Pause);
        _stop = NewButton(Stop);
        _stop.GetComponentInChildren<Text>().text = "Stop supplying";
    }

    private Button NewButton(UnityEngine.Events.UnityAction action)
    {
        Button button = WindowManager.SpawnButton();
        button.onClick.AddListener(action);
        WindowManager.AddElementToWindow(button.gameObject, _window, new Rect(4f, -34f, -8f, 26f), new Rect(0f, 1f, 0.5f, 0f));
        return button;
    }

    // Shows only these, side by side
    private void Place(Button[] shown)
    {
        Button[] all = new Button[] { _make, _accept, _decline, _deliver, _pause, _stop };
        float left = _former.gameObject.activeSelf ? Side : 0f;
        for (int i = 0; i < all.Length; i++)
        {
            int at = Array.IndexOf(shown, all[i]);
            all[i].gameObject.SetActive(at >= 0);
            if (at < 0) { continue; }
            RectTransform place = all[i].GetComponent<RectTransform>();
            float width = (1f - left) / shown.Length;
            place.anchorMin = new Vector2(left + width * at, place.anchorMin.y);
            place.anchorMax = new Vector2(left + width * (at + 1), place.anchorMax.y);
            place.offsetMin = new Vector2(at == 0 && left == 0f ? 8f : 4f, place.offsetMin.y);
            place.offsetMax = new Vector2(at == shown.Length - 1 ? -8f : -4f, place.offsetMax.y);
        }
    }

    // Returns the line above the list
    public string Refresh(SoftwareProduct part, string why)
    {
        if (_list == null) { return ""; }
        PartCustomer old = _part == part ? _list.GetFirstSelected<PartCustomer>() : null;
        _part = part;
        _needs = SupplyLedger.Instance.Orders.Needs(part, null);
        List<PartCustomer> all = Customers(part);
        int former = 0;
        for (int i = 0; i < all.Count; i++) { if (all[i].State == PartCustomer.Former) { former++; } }
        _former.gameObject.SetActive(former > 0);
        _list.Items.Clear();
        PartCustomer pick = null;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].State == PartCustomer.Former && !_former.isOn) { continue; }
            _list.Items.Add(all[i]);
            if (pick == null || (old != null && all[i].ID == old.ID)) { pick = all[i]; }
        }
        if (pick != null) { _list.Select(pick, false); }
        ShowDetails();
        return Headline(all, former == all.Count ? why : "");
    }

    private void OnSelect(bool direct)
    {
        if (_on) { ShowDetails(); }
    }

    private void OnFormer(bool on)
    {
        if (_on && _part != null) { Refresh(_part, ""); }
    }

    private static List<PartCustomer> Customers(SoftwareProduct part)
    {
        PartOrders orders = SupplyLedger.Instance.Orders;
        Dictionary<uint, PartCustomer> found = new Dictionary<uint, PartCustomer>();
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i].PartID != part.ID) { continue; }
            SoftwareProduct product = SupplyLedger.Find(links[i].BuyerID);
            if (product == null) { continue; }
            PartCustomer row = Row(found, product.ID, part);
            row.Product = product;
            row.Link = links[i];
            row.Price = links[i].UnitPrice;
        }
        List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            if (!running[i].Needs.ContainsValue(part)) { continue; }
            PartCustomer row = Row(found, running[i].ForceID(), part);
            row.Project = running[i];
            PartAgreement agreed = SupplyLedger.Instance.Agreements.Find(row.ID, part.ID);
            if (agreed != null) { row.Price = agreed.UnitPrice; }
        }
        List<PartDeal> deals = orders.Deals(part.ID);
        for (int i = 0; i < deals.Count; i++)
        {
            PartCustomer row = Row(found, deals[i].BuyerID, part);
            row.Deal = deals[i];
            row.Price = deals[i].UnitPrice;
            row.Order = orders.OrderOf(deals[i].BuyerID, part.ID);
            if (row.Product == null) { row.Product = SupplyLedger.Find(deals[i].BuyerID); }
            if (row.Product == null && row.Project == null) { row.Project = orders.Project(deals[i].BuyerID); }
        }
        PartNeeds needs = orders.Needs(part, null);
        List<PartCustomer> all = new List<PartCustomer>();
        foreach (PartCustomer row in found.Values)
        {
            // Cancelled before it came out
            if (row.Product == null && row.Project == null) { continue; }
            row.Name = row.Product != null ? row.Product.Name : row.Project.Name;
            row.Company = row.Product != null ? row.Product.DevCompany : row.Project.DevCompany;
            Describe(row, needs, orders);
            all.Add(row);
        }
        all.Sort(delegate(PartCustomer a, PartCustomer b)
        {
            if (a.State != b.State) { return a.State.CompareTo(b.State); }
            if (a.Order != null && b.Order != null) { return a.Order.Deadline.CompareTo(b.Order.Deadline); }
            return a.Users != b.Users ? b.Users.CompareTo(a.Users) : string.Compare(a.Name, b.Name);
        });
        return all;
    }

    private static PartCustomer Row(Dictionary<uint, PartCustomer> found, uint id, SoftwareProduct part)
    {
        PartCustomer row;
        if (found.TryGetValue(id, out row)) { return row; }
        row = new PartCustomer();
        row.ID = id;
        row.Part = part;
        found[id] = row;
        return row;
    }

    private static string Paint(string text, string colour)
    {
        return "<color=" + colour + ">" + text + "</color>";
    }

    // What the player has to do for this customer, and how many people use the part in that computer
    private static void Describe(PartCustomer row, PartNeeds needs, PartOrders orders)
    {
        bool byOrder = row.Deal != null || (row.Link != null ? orders.Applies(row.Link, row.Product, row.Part) : row.Project != null && orders.Applies(row.Part,
            row.Company, row.Project.DevStart, SupplyLedger.PartPrice(row.Project.Category, row.Part.Type.Name)));
        if (row.Link != null)
        {
            row.Used = orders.Used(row.Link, row.Product, row.Part);
            row.Users = orders.UsersOf(row.Link, row.Product, row.Part);
        }
        if (row.Order != null && row.Order.State == PartOrder.Offered)
        {
            row.State = PartCustomer.Offer;
            row.Todo = "Answer by " + row.Order.AnswerBy.ToCompactString();
            return;
        }
        if (row.Order != null)
        {
            double missing = PartOrders.Missing(row.Order);
            row.State = PartCustomer.Deliver;
            double make = orders.ToMake(row.Order, row.Part);
            if (make <= 0.0) { row.Todo = Paint("Deliver, you have enough", Green); }
            else if (needs.Late && needs.Short != null && row.Order.Deadline >= needs.Short.Deadline)
            {
                row.State = PartCustomer.Late;
                row.Todo = Paint("Make " + make.ToString("N0") + " more, or you will be late", Red);
            }
            else if (!PartOrders.Covered(row.Part, needs.Make)) { row.Todo = "Make " + make.ToString("N0") + " more"; }
            else { row.Todo = "Nothing, your factory is making them"; }
            return;
        }
        string product = row.Product == null ? "" : row.Product.Name;
        if (row.Product != null && (row.Product.Archived || row.Company == null || row.Company.Bankrupt))
        {
            row.State = PartCustomer.Former;
            row.Todo = "Nothing, " + product + " is no longer sold";
        }
        else if (PartOrders.Ended(row.Deal))
        {
            row.State = PartCustomer.Former;
            row.Todo = (row.Deal.Why == 1 ? "You declined" : (row.Deal.Why == 2 ? "You did not answer or deliver twice" : row.Deal.Why == 3 ? "You stopped supplying them" : "They stopped ordering")) + ", they use "
                + (row.Deal.After == "" ? "standard parts" : row.Deal.After);
        }
        else if (!byOrder)
        {
            row.State = row.Product == null ? PartCustomer.Coming : PartCustomer.Selling;
            row.Todo = Publishers.Pays(row.Part, row.Company) ? "Nothing, they pay for every computer they sell" : "Nothing, they get it at making cost";
        }
        else if (row.Product != null)
        {
            row.State = PartCustomer.Selling;
            row.Todo = "Nothing now, they order again when they run low";
        }
        else
        {
            row.State = PartCustomer.Coming;
            row.Todo = row.Deal == null || row.Deal.Visit != 0 ? "Nothing now, they will come with an offer" : (row.Deal.Agreed
                ? "Nothing now, they order again when they run low" : "Nothing now, they may ask you later");
        }
    }

    // The most important thing to do for this part, in one sentence
    private string Headline(List<PartCustomer> all, string why)
    {
        string part = _part.Name;
        // Nothing to say about it while the factory is making enough in time
        if (_needs.Late || (_needs.Make > 0.0 && !PartOrders.Covered(_part, _needs.Make))) { return MakeText(all); }
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].State == PartCustomer.Deliver && _part.PhysicalCopies >= PartOrders.Missing(all[i].Order)) { return "You have enough " + part + " to deliver "
                + PartOrders.Missing(all[i].Order).ToString("N0") + " to " + all[i].Company.Name + " now."; }
        }
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].State == PartCustomer.Offer) { return all[i].Company.Name + " wants " + PartOrders.Missing(all[i].Order).ToString("N0") + " " + part + " for "
                + all[i].Name + " by " + all[i].Order.Deadline.ToCompactString() + ". Answer by " + all[i].Order.AnswerBy.ToCompactString() + "."; }
        }
        PartCustomer next = null;
        double least = double.MaxValue;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].State == PartCustomer.Former) { continue; }
            double months = MonthsLeft(all[i]);
            if (next != null && months >= least) { continue; }
            next = all[i];
            least = months;
        }
        if (next != null)
        {
            return "Nothing to do for " + part + " now." + (least > 99.0 ? "" : (least < 1.5 ? " " + next.Company.Name + " has enough for about a month." : " "
                + next.Company.Name + " has enough for about " + Math.Round(least).ToString("N0") + " more months."));
        }
        return "No computer is built with " + part + " now. " + why;
    }

    private string MakeText(List<PartCustomer> all)
    {
        PartOrder order = _needs.Short;
        string who = "the customer";
        for (int i = 0; i < all.Count; i++) { if (all[i].Order == order) { who = all[i].Company.Name; } }
        string text = "You need " + _needs.ShortBy.ToString("N0") + " more " + _part.Name + " for " + who + " by " + order.Deadline.ToCompactString();
        text = _needs.Late ? Paint(text + ", or you pay up to " + Utilities.Currency(PartOrders.Fine(order), true, false) + ".", Red) : text + ".";
        return text + (_needs.Shops >= 1.0 ? " That includes what shops will sell until then." : "") + (_needs.Waiting >= 1.0 ? " Another "
            + _needs.Waiting.ToString("N0") + " are made, but not picked up yet." : "");
    }

    // How long the parts a customer has will last at today's sales
    private static double MonthsLeft(PartCustomer row)
    {
        if (row.Deal == null || row.Product == null) { return double.MaxValue; }
        double monthly = row.Product.GetLastPhysicalSales() * (double)GameSettings.DaysPerMonth;
        return monthly < 1.0 ? double.MaxValue : row.Deal.Stock / monthly;
    }

    private void ShowDetails()
    {
        PartCustomer row = _list.GetFirstSelected<PartCustomer>();
        List<Button> shown = new List<Button>();
        SayFine(_accept, null);
        SayFine(_make, null);
        if (_part == null) { return; }
        if (row != null)
        {
            bool offer = row.Order != null && row.Order.State == PartOrder.Offered;
            if (offer)
            {
                SayFine(_accept, row);
                SayFine(_make, row);
            }
            if (row.Order != null)
            {
                double missing = PartOrders.Missing(row.Order);
                PartNeeds needs = offer ? SupplyLedger.Instance.Orders.Needs(_part, row.Order) : _needs;
                bool enough = offer ? needs.Owed <= needs.Stock : SupplyLedger.Instance.Orders.ToMake(row.Order, _part) <= 0.0;
                bool make = !enough && needs.Make > 0.0 && !PartOrders.Covered(_part, needs.Make);
                if (make || (offer && enough))
                {
                    bool can = enough || PartOrders.CanMake(_part);
                    Write(_make, enough ? "Accept and deliver now" : (!can ? "No assembly line can make it" : (offer ? "Accept and produce " : "Produce ")
                        + needs.Make.ToString("N0") + " (" + Utilities.Currency(needs.Make * PartOrders.MakingCost(_part), true, false) + ")"), can);
                    shown.Add(_make);
                }
                if (offer)
                {
                    shown.Add(_accept);
                    shown.Add(_decline);
                }
                else
                {
                    // They can go out before an earlier order, when the player wants that
                    bool ready = _part.PhysicalCopies >= missing;
                    Write(_deliver, ready ? "Deliver " + missing.ToString("N0") + " now" : "You need " + (missing - _part.PhysicalCopies).ToString("N0")
                        + " more to deliver", ready);
                    shown.Add(_deliver);
                }
            }
            if (!offer && row.Deal != null && row.Deal.Agreed && row.State != PartCustomer.Former) { shown.Add(_stop); }
        }
        PrintJob job = GameSettings.Instance.GetPrintJob(_part);
        if (job != null)
        {
            Write(_pause, job.Priority > 0f ? "Pause production" : "Resume production", true);
            shown.Add(_pause);
        }
        Place(shown.ToArray());
    }

    // When the mouse is over a button that accepts an offer: what not delivering costs. row: null for no text
    private static void SayFine(Button button, PartCustomer row)
    {
        GUIToolTipper tip = button.GetComponent<GUIToolTipper>();
        if (tip == null) { tip = button.gameObject.AddComponent<GUIToolTipper>(); }
        tip.Localize = false;
        tip.Disabled = row == null;
        tip.ToolTipValue = "Accept";
        tip.TooltipDescription = row == null ? "" : "If you deliver nothing by " + row.Order.Deadline.ToCompactString() + ", you pay " + row.Company.Name + " "
            + Utilities.Currency(PartOrders.Fine(row.Order), true, false) + ".";
    }

    // Two digits are enough for an estimate
    private static double Round(double units)
    {
        double step = Math.Pow(10.0, Math.Max(0.0, Math.Floor(Math.Log10(units)) - 1.0));
        return Math.Round(units / step) * step;
    }

    private static void Write(Button button, string text, bool on)
    {
        button.GetComponentInChildren<Text>().text = text;
        button.interactable = on;
    }

    private PartOrder Selected()
    {
        PartCustomer row = _list.GetFirstSelected<PartCustomer>();
        return row == null ? null : row.Order;
    }

    private void Accept()
    {
        PartOrder order = Selected();
        if (order != null) { SupplyLedger.Instance.Orders.Accept(order); }
        UsedInWindow.Again();
    }

    private void Make()
    {
        PartOrder order = Selected();
        PartOrders orders = SupplyLedger.Instance.Orders;
        if (order == null || _part == null) { return; }
        PartNeeds needs = orders.Needs(_part, order);
        bool enough = order.State == PartOrder.Offered && needs.Owed <= needs.Stock;
        orders.Accept(order);
        if (enough) { orders.DeliverNow(order); }
        else if (needs.Make > 0.0) { orders.Produce(_part, needs.Make); }
        UsedInWindow.Again();
    }

    private void Decline()
    {
        PartCustomer row = _list.GetFirstSelected<PartCustomer>();
        if (row == null || row.Order == null) { return; }
        PartOrder order = row.Order;
        string text = row.Project != null && row.Deal.Delivered <= 0.0 ? row.Company.Name + " will build " + row.Name + " with another company's part, or a standard one."
            : row.Company.Name + " will use standard parts in " + row.Name + " from now on.";
        WindowManager.Instance.ShowMessageBox("Decline this order?\n" + text + " You lose this customer for this computer.", true, DialogWindow.DialogType.Question,
            delegate
            {
                SupplyLedger.Instance.Orders.Decline(order);
                UsedInWindow.Again();
            });
    }

    private void Deliver()
    {
        PartOrder order = Selected();
        if (order != null) { SupplyLedger.Instance.Orders.DeliverNow(order); }
        UsedInWindow.Again();
    }

    private void Stop()
    {
        PartCustomer row = _list.GetFirstSelected<PartCustomer>();
        if (row == null || row.Deal == null) { return; }
        PartDeal deal = row.Deal;
        PartOrders orders = SupplyLedger.Instance.Orders;
        double cost = orders.StopCost(deal);
        string text = row.Project != null && deal.Delivered <= 0.0 ? row.Company.Name + " will build " + row.Name + " with another company's part, or a standard one."
            : row.Company.Name + " will use standard parts in " + row.Name + " from now on.";
        if (cost > 0.0) { text += " You still owe them " + PartOrders.Missing(row.Order).ToString("N0") + ", so you pay " + Utilities.Currency(cost, true, false)
            + (PartOrders.Missing(row.Order) > 1000.0 ? " and your business reputation drops." : "."); }
        WindowManager.Instance.ShowMessageBox("Stop supplying this customer?\n" + text, true, DialogWindow.DialogType.Question,
            delegate
            {
                SupplyLedger.Instance.Orders.Stop(deal);
                UsedInWindow.Again();
            });
    }

    private void Pause()
    {
        if (_part != null) { SupplyLedger.Instance.Orders.Pause(_part); }
        UsedInWindow.Again();
    }

    private void Open()
    {
        PartCustomer row = _list.GetFirstSelected<PartCustomer>();
        if (row != null) { UsedInWindow.ShowDetails(row.Product, row.Company); }
    }

    private static object RowName(object x) { return ((PartCustomer)x).Name; }
    private static object RowCompany(object x) { return ((PartCustomer)x).Company == null ? "-" : ((PartCustomer)x).Company.Name; }
    private static object RowTodo(object x) { return ((PartCustomer)x).Todo; }
    private static double RowPrice(object x) { return ((PartCustomer)x).Price; }
    private static double RowWants(object x) { return ((PartCustomer)x).Order == null ? 0.0 : PartOrders.Missing(((PartCustomer)x).Order); }
    private static object RowBy(object x) { return ((PartCustomer)x).Order == null ? "-" : ((PartCustomer)x).Order.Deadline.ToCompactString(); }
    private static object Known(double amount) { return amount <= 0.0 ? "-" : amount.ToString("N0"); }

    // Only an estimate until the computer is out
    private static double RowExpected(object x)
    {
        PartCustomer row = (PartCustomer)x;
        return row.Project == null || row.Deal == null || row.Deal.Expected <= 0.0 ? 0.0 : Round(row.Deal.Expected);
    }

    private static bool PaysPrice(PartCustomer row)
    {
        return row.Price > 0.0 && row.State != PartCustomer.Former && Publishers.Pays(row.Part, row.Company);
    }

    private static double RowKeeps(object x)
    {
        PartCustomer row = (PartCustomer)x;
        return PaysPrice(row) ? PartOrders.Keeps(row.Part, row.Price, PartOrders.MakingCost(row.Part)) : 0.0;
    }

    private static object KeepsLabel(object x)
    {
        if (!PaysPrice((PartCustomer)x)) { return "-"; }
        double keeps = RowKeeps(x);
        string text = Utilities.Currency(keeps, true, false);
        return keeps < 0.0 ? Paint(text, Red) : text;
    }

    private static double RowUsers(object x) { return Math.Floor(((PartCustomer)x).Users); }

    private static object RowUsed(object x)
    {
        PartCustomer row = (PartCustomer)x;
        if (row.Deal != null && row.Deal.Delivered <= 0.0) { return "-"; }
        if (row.Deal == null) { return row.Used > 0.0 ? row.Used.ToString("N0") : "-"; }
        return row.Used.ToString("N0") + " of " + row.Deal.Delivered.ToString("N0");
    }

    private static double RowEarned(object x)
    {
        PartCustomer row = (PartCustomer)x;
        return (row.Link == null ? 0.0 : row.Link.PaidTotal) + (row.Deal == null ? 0.0 : row.Deal.Early);
    }
}
