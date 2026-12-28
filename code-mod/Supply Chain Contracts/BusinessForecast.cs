using System.Collections.Generic;

// What businesses would do with a product at each price, if all of them could choose today
public class BusinessForecast
{
    // Share of the market's money whose owners would choose it, by price
    public double[] Share = new double[CompanyPrices.Count];
    // A year, once every contract has come up
    public double[] Income = new double[CompanyPrices.Count];
    // What one large customer pays a year
    public double[] Large = new double[CompanyPrices.Count];
    public int Rivals = 0;
    public HashSet<uint> Makers = new HashSet<uint>();
    public double Yearly = 0.0;
    // Share of businesses that has heard of the product
    public double Heard = 0.0;
}
