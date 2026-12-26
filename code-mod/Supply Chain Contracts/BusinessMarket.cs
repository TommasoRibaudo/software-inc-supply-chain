using System.Collections.Generic;

// Everybody who buys one category of business software, and what they spend
public class BusinessMarket
{
    public string Type;
    public string Category;
    public List<BusinessCustomer> Customers = new List<BusinessCustomer>();
    // What shops would have sold in each of the last twelve months. The newest is last.
    public List<double> Months = new List<double>();
    public double ThisMonth = 0.0;

    public double Yearly()
    {
        double sum = 0.0;
        for (int i = 0; i < Months.Count; i++) { sum += Months[i]; }
        return Months.Count == 0 ? 0.0 : sum * 12.0 / Months.Count;
    }
}
