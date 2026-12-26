using System;

// Before a new game the game simulates the market of the years before it, on a thread of its own and without telling mods about it.
// It does draw random numbers all the time, from an object that can be replaced. This one passes every draw on, and tells the ledger.
public class MarketStart : Random
{
    public Random Inner;
    public SupplyLedger Ledger;

    public override int Next()
    {
        Ledger.OnDraw();
        return Inner.Next();
    }

    public override int Next(int max)
    {
        Ledger.OnDraw();
        return Inner.Next(max);
    }

    public override int Next(int min, int max)
    {
        Ledger.OnDraw();
        return Inner.Next(min, max);
    }

    public override double NextDouble()
    {
        Ledger.OnDraw();
        return Inner.NextDouble();
    }

    public override void NextBytes(byte[] buffer)
    {
        Inner.NextBytes(buffer);
    }

    protected override double Sample()
    {
        return Inner.NextDouble();
    }
}
