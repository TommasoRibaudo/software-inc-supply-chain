// One product (Buyer) built on another (Part). Kept as long as the save, also after either product leaves the market.
public class SupplyLink
{
    public uint BuyerID;
    public uint PartID;
    public string PartType;
    // Price per unit in base currency. 0 = no unit price, only the game's own licence during development.
    public float UnitPrice;
    // Buyer's unit count when payments were last made
    public uint LastUnits;
    // The game's own price for the standard component, which the buyer already pays. 0 for deals from before prices followed quality.
    public float BasePrice;
    // Share of the buyer's sales, for tools
    public double Share;
    public double LastSales;
    // Whether the two ever made a deal. A deal can also be that a tool costs nothing.
    public bool Agreed;
    // Units sold without payment: same owner, a buyer with 25% or more of the maker, or a maker that is gone
    public double FreeUnits;
    // What the part has cost the buyer, also when it is made by its own group or its maker is gone
    public double Spent;
    public double PaidTotal;
    public double PaidThisMonth;
    public double PaidLastMonth;
}
