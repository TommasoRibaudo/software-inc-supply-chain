// A company outside the software trade that uses a product, or a group of small ones that decide together.
// It pays by the year, at the price of the day it signed, until its contract ends.
public class BusinessCustomer
{
    public int Index;
    public bool Large;
    // 0 while it has nothing
    public uint Product = 0u;
    public uint Maker = 0u;
    public int Mode = CompanyPrices.Normal;
    // Times the usual price. Fixed until the contract ends.
    public double Price = 1.0;
    // The month in which it chooses again
    public int Until = 0;
    // How used it is to the maker, from 0 to 1
    public double Held = 0.0;
    // How often it has chosen. It judges products anew each time.
    public int Choices = 0;
    // How good it thought the product would be when it signed. 0 once it has made up its mind, and for contracts from before.
    public double Expected = 0.0;
    // The product it used before this one, whose real quality it knows
    public uint Left = 0u;
    public double PaidTotal = 0.0;
    public double PaidThisMonth = 0.0;
    public double PaidLastMonth = 0.0;
}
