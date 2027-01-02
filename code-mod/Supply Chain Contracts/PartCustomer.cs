// One computer that one of the player's parts goes into, as a row of the Supply chain window
public class PartCustomer
{
    // What comes first in the list
    public const int Late = 0;
    public const int Offer = 1;
    public const int Deliver = 2;
    public const int Selling = 3;
    public const int Coming = 4;
    public const int Former = 5;

    public uint ID;
    public string Name;
    public Company Company;
    public SoftwareProduct Part;
    // Not released yet: Project instead of Product
    public SoftwareProduct Product;
    public SimulatedCompany.ProductPrototype Project;
    public SupplyLink Link;
    public PartDeal Deal;
    public PartOrder Order;
    public int State;
    public string Todo;
    public double Price;
    // Inside computers that were sold
    public double Used;
    public double Users;
}
