using System.Collections.Generic;

// What the projects that started in the past year would do with a product at each price. One entry per choice, in the order of CompanyPrices.
public class Forecast
{
    public int Projects;
    public int TooOld;
    // Share of companies that deal with you at all, from your business reputation
    public double[] Trust;
    // How well companies know the maker, from 0 to 1
    public double Name;
    // How many projects would like it best at this price, whether they deal with you or not
    public double[] Picks;
    // The same, without the projects whose maker does not deal with you because of your business reputation
    public double[] Deals;
    // Expected from the projects that do deal with you, after the components of computer parts
    public double[] Income;
    // Lowest and highest price they would pay
    public double[] Low;
    public double[] High;
    // The same for a maker everybody knows: what the player asks, before their name brings it down
    public double[] AskLow;
    public double[] AskHigh;
    // The game's own licence during development, per person and month
    public double Fee;
    public double RivalFeeLow;
    // A free one that companies could take instead, or null
    public SoftwareProduct FreeRival;
    public bool PerUnit;
    public int Rivals;
    // Other makers with something these projects or businesses could take instead
    public HashSet<uint> Makers = new HashSet<uint>();
    public double RivalLow;
    public double RivalHigh;
    // Businesses that use it, or null when they do not buy this kind of product
    public BusinessForecast Business;
}
