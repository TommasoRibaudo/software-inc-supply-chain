// What a part costs its buyer, agreed on the day the project starts and fixed from then on.
// Good parts ask more, and the price climbs steeply near the top. Age makes no difference by itself.
public class PartTerms
{
    // Compared with the standard component the game would charge for: 0.8 for a poor part to 1.4 for a great one
    public const double LowPrice = 0.8;
    // The maker and its group pay this for their own parts
    public const double MakingCost = 0.6;

    // Computer parts: times the price of the standard component. 0 for tools.
    public double Price = 0.0;
    // Computer parts: how much of Price comes from the player's choice of price
    public double Extra = 0.0;
    public int Mode = 0;
    // How much of Price or Share an old customer pays on top
    public double Raise = 0.0;
    // Which part of Price or Share is above the normal price, from 0 to 1
    public double Over = 0.0;
    // Tools: share of the product's sales
    public double Share = 0.0;
}
