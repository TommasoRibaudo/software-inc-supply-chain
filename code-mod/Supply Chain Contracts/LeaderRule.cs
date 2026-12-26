// How one project management task works
public class LeaderRule
{
    // A price of CompanyPrices, or the one of the product before it
    public const int SamePrice = -1;
    public int Price = SamePrice;
    // Free, Prefer or Only, as for subsidiaries
    public int Supply = SubsidiarySupply.Free;
    // The project management software it runs on, 0 for none
    public uint Tool = 0u;
    public double Paid = 0.0;
}
