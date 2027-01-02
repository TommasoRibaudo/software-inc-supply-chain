using System;
using System.Collections.Generic;
using UnityEngine;

// A company that starts a computer with one of the player's parts comes to the reception and offers a deal.
// The visitor is one of the game's own guests and carries nothing of this mod, so a save also loads without it.
public partial class PartOrders
{
    private const int NoVisit = 0;
    private const int Planned = 1;
    private const int OnTheWay = 2;

    // Found again by its number after loading
    private Dictionary<PartDeal, Actor> _guests = new Dictionary<PartDeal, Actor>();
    private HashSet<PartDeal> _atDesk = new HashSet<PartDeal>();

    // Every frame
    public void Watch()
    {
        PartDeal due = null;
        foreach (PartDeal deal in _deals.Values) { if (deal.Visit != NoVisit && (due = Check(deal)) != null) { break; } }
        if (due == null) { return; }
        bool came = _atDesk.Contains(due);
        due.Visit = NoVisit;
        _guests.Remove(due);
        _atDesk.Remove(due);
        Propose(due, came);
    }

    // Returns the deal when the offer is due: the visitor is done, or nobody will come. Without a receptionist it is only a message.
    private PartDeal Check(PartDeal deal)
    {
        Actor guest;
        if (deal.Visit == Planned)
        {
            guest = Send(deal);
            if (guest == null) { return deal; }
            deal.Visit = OnTheWay;
            deal.Guest = guest.DID;
            _guests[deal] = guest;
            return null;
        }
        if (!_guests.TryGetValue(deal, out guest))
        {
            // Right after loading the game still has to put everybody in their place
            guest = FindGuest(deal.Guest);
            if (guest == null) { return SDateTime.Now() > deal.VisitBy ? deal : null; }
            _guests[deal] = guest;
        }
        if (guest == null) { return deal; }
        bool there = guest.UsingPoint != null && guest.UsingPoint.Parent != null && guest.UsingPoint.Parent.Type == "Desk" && guest.CurrentPath == null;
        if (there)
        {
            _atDesk.Add(deal);
            return null;
        }
        // The game clears the place at the desk when they have said what they came for
        if (_atDesk.Contains(deal) && guest.UsingPoint == null) { return deal; }
        return SDateTime.Now() > deal.VisitBy ? deal : null;
    }

    private static Actor FindGuest(uint id)
    {
        foreach (Actor guest in GameSettings.Instance.sActorManager.Others["Guests"]) { if (guest != null && guest.DID == id) { return guest; } }
        return null;
    }

    // The same way the game sends the visitors for its own deals
    private Actor Send(PartDeal deal)
    {
        string name;
        Company buyer = BuyerOf(deal, out name);
        if (buyer == null || GameSettings.Instance.Difficulty.Deals < 0.5f) { return null; }
        SDateTime? time = DealWindow.FindReceptionTime();
        if (!time.HasValue) { return null; }
        bool female = UnityEngine.Random.value > 0.5f;
        Actor guest = GameSettings.Instance.SpawnActor(female, false, true, "Business");
        guest.employee.Employ(buyer, time.Value, false);
        guest.employee.Salary = 2500f;
        guest.AItype = AI.AIType.Guest;
        GameSettings.Instance.sActorManager.AddToAwaiting(guest, time.Value, true);
        deal.VisitBy = time.Value + new SDateTime(1, 0, 0);
        return guest;
    }

    // Who builds the computer, or null when it was cancelled
    private Company BuyerOf(PartDeal deal, out string name)
    {
        SoftwareProduct product = SupplyLedger.Find(deal.BuyerID);
        SimulatedCompany.ProductPrototype project = product == null ? Project(deal.BuyerID) : null;
        name = product != null ? product.Name : (project == null ? "" : project.Name);
        return product != null ? product.DevCompany : (project == null ? null : project.DevCompany);
    }

    // The first order of a deal. Saying yes counts for all later orders too.
    private void Propose(PartDeal deal, bool came)
    {
        string name;
        Company buyer = BuyerOf(deal, out name);
        SoftwareProduct part = SupplyLedger.Find(deal.PartID);
        SDateTime now = SDateTime.Now();
        deal.NextAsk = now + DeliverMonths;
        if (buyer == null || buyer.Bankrupt || SupplyLedger.NoMaker(part) || part.DevCompany != GameSettings.Instance.MyCompany) { return; }
        SimulatedCompany.ProductPrototype project = Project(deal.BuyerID);
        SDateTime deadline = now + DeliverMonths;
        if (project != null && project.ReleaseDate > deadline) { deadline = project.ReleaseDate; }
        PartOrder order = Offer(deal.BuyerID, part, buyer, deal.Expected * FirstShare, now, deadline);
        if (order == null) { return; }
        Tell(buyer.Name + (came ? " came to see you. They want" : " wants") + " to build " + name + " with your " + part.Name + " and " + (came ? "pay " : "pays ")
            + Utilities.Currency(order.UnitPrice, true, false) + " for each. Answer in " + UsedInWindow.Title + " by " + order.AnswerBy.ToCompactString() + ".",
            NotificationManager.NotificationType.Neutral);
    }

    // What it costs to stop now: the same as being late with what is still open
    public double StopCost(PartDeal deal)
    {
        PartOrder order = OrderOf(deal.BuyerID, deal.PartID);
        return order == null || order.State != PartOrder.Accepted ? 0.0 : Fine(order);
    }

    public void Stop(PartDeal deal)
    {
        if (Ended(deal)) { return; }
        PartOrder order = OrderOf(deal.BuyerID, deal.PartID);
        string name;
        Company buyer = BuyerOf(deal, out name);
        if (order != null)
        {
            if (order.State == PartOrder.Accepted && buyer != null) { Punish(order, SupplyLedger.Find(deal.PartID), buyer); }
            Orders.Remove(order);
        }
        End(deal, 3);
    }

    // Returns what the player had to pay for parts that were not delivered
    private double Punish(PartOrder order, SoftwareProduct part, Company buyer)
    {
        double fine = Fine(order);
        part.DevCompany.MakeTransaction(-fine, Company.TransactionCategory.Deals, true, part.Name, false);
        buyer.MakeTransaction(fine, Company.TransactionCategory.Deals, true, part.Name, false);
        if (Missing(order) > 1000.0) { part.DevCompany.ChangeBusinessRep(-0.25f, "Printing", 1f); }
        _fines += fine;
        return fine;
    }
}
