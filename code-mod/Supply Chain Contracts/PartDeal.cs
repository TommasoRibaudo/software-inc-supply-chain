// What the player and one computer have between them, over all orders. Fixed price, from the day the computer's project started.
public class PartDeal
{
    public uint BuyerID;
    public uint PartID;
    public float UnitPrice;
    public float BasePrice;
    // Delivered but not yet sold inside a computer
    public double Stock;
    public double Delivered;
    // Paid before the computer was released, when there was no link to book it on yet
    public double Early;
    public double SoldThisMonth;
    // Orders in a row that were declined, left unanswered or not delivered in time
    public int Refused;
    public SDateTime NextAsk;
    // Why they do not order any more: 0 they still do, or it was not written down. 1 declined, 2 no answers or late deliveries, 3 the player stopped.
    public int Why;
    // The part they took instead, or nothing for standard parts
    public string After = "";
    // The player said yes, so later orders come without asking again
    public bool Agreed;
    // Computers they expect to sell in total, as told in the offer
    public double Expected;
    // 0 no visit, 1 a visitor has to be sent, 2 the visitor is on the way and is expected before VisitBy
    public int Visit;
    public uint Guest;
    public SDateTime VisitBy;
}
