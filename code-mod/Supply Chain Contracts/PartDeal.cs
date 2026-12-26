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
}
