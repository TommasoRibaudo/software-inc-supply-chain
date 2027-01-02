using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// What businesses pay each day, and the shop sales that the contracts replace.
public partial class BusinessCustomers
{
    private static double Loss(SoftwareProduct product, SoftwareProduct.LossType kind)
    {
        int i = (int)kind;
        return product.LossBreakdown == null || product.LossBreakdown.Length <= i ? 0.0 : product.LossBreakdown[i];
    }

    // Nobody is left to pay
    private static bool Gone(SoftwareProduct product)
    {
        return SupplyLedger.NoMaker(product) || SupplyLedger.IsFree(product) || product.Archived;
    }

    // What the publisher got of these shop sales, by the game's own rule: a smaller part once it earned enough
    private static double PublisherPart(SoftwareProduct product, double sold)
    {
        PublisherDeal deal = product.Publishing;
        if (deal == null || deal.Publisher == null) { return 0.0; }
        double part = sold * deal.Royalty;
        if (deal.Recoup > 0f && (deal.Cut - part) / deal.Invested >= deal.Recoup) { part = sold * deal.PostRoyalty; }
        return Math.Max(0.0, Math.Min(part, deal.Cut));
    }

    private static double DesignerPart(SoftwareProduct product, double sold)
    {
        return product.DesignerRoyalties && product.LeadDesigner != null ? sold * DesignerShare : 0.0;
    }

    // A royalty of the player that was paid for nothing. Negative: one that is due.
    private static void GiveBack(SoftwareProduct product, double amount, SoftwareProduct.LossType kind, SDateTime now)
    {
        if (amount == 0.0) { return; }
        product.DevCompany.MakeTransaction(amount, Company.TransactionCategory.Royalties, true, product.Name, false);
        product.AddLoss((float)-amount, kind, true, false);
        // More profit, the same sales
        product.AddToCashflow(0, 0, 0, 0f, (float)amount, 0f, now);
    }

    // part: which part of a month has passed. careful: before a new game, when nobody may go bankrupt.
    public void Settle(MarketSimulation sim, SDateTime now, double part)
    {
        if (!On) { return; }
        _loaded = true;
        List<SoftwareProduct> all = new List<SoftwareProduct>(sim.GetAllProducts(false));
        Dictionary<uint, SoftwareProduct> selling = new Dictionary<uint, SoftwareProduct>();
        Dictionary<uint, double> taken = new Dictionary<uint, double>();
        Dictionary<uint, double> gross = new Dictionary<uint, double>();
        double usualCut = MarketSimulation.DistributionStandardCut;
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct product = all[i];
            if (!Buys(product) || Gone(product)) { continue; }
            selling[product.ID] = product;
            double before;
            double sales = Sales(product);
            // A product that came out before the mod was looking gets no bill for the past
            if (!_seen.TryGetValue(product.ID, out before)) { before = SDateTime.GetMonths(product.Release, now) <= 2f ? 0.0 : sales; }
            double sold = Math.Max(0.0, sales - before);
            _seen[product.ID] = sales;
            if (sold <= 0.0) { continue; }
            double net = sold * (1.0 - usualCut);
            // LocalPlayer alone is true for the other companies too
            if (product.DevCompany.IsLocalPlayer)
            {
                // The player sees every figure, so the shop's part has to disappear as well
                double cut = Loss(product, SoftwareProduct.LossType.Distribution);
                double old;
                _cut.TryGetValue(product.ID, out old);
                double fee = Math.Max(0.0, Math.Min(sold, cut - old));
                net = sold - fee;
                if (fee > 0.0)
                {
                    product.AddLoss((float)-fee, SoftwareProduct.LossType.Distribution, true, false);
                    // Only from the sales: the game took the shop's part out of the profit already
                    product.AddToCashflow(0, 0, 0, (float)-fee, 0f, 0f, now);
                }
                _cut[product.ID] = Loss(product, SoftwareProduct.LossType.Distribution);
                _seen[product.ID] = Sales(product);
            }
            taken[product.ID] = net;
            gross[product.ID] = sold;
        }
        Dictionary<uint, double> paid = new Dictionary<uint, double>();
        for (int i = 0; i < Markets.Count; i++)
        {
            BusinessMarket market = Markets[i];
            for (int j = 0; j < market.Customers.Count; j++)
            {
                BusinessCustomer customer = market.Customers[j];
                if (customer.Product == 0u || !selling.ContainsKey(customer.Product)) { continue; }
                double amount = YearlyOf(market, customer) / 12.0 * part;
                if (amount <= 0.0) { continue; }
                double sum;
                paid.TryGetValue(customer.Product, out sum);
                paid[customer.Product] = sum + amount;
                customer.PaidThisMonth += amount;
                customer.PaidTotal += amount;
            }
        }
        foreach (KeyValuePair<uint, SoftwareProduct> s in selling)
        {
            double shop;
            double contracts;
            taken.TryGetValue(s.Key, out shop);
            paid.TryGetValue(s.Key, out contracts);
            bool mine = s.Value.DevCompany.IsLocalPlayer;
            // The publisher and the lead designer got their part of the shop sales, so the player does not have that money
            double publisher = 0.0;
            double designer = 0.0;
            if (mine && shop > 0.0)
            {
                double sold;
                gross.TryGetValue(s.Key, out sold);
                publisher = PublisherPart(s.Value, sold);
                designer = DesignerPart(s.Value, sold);
            }
            // The shop money may be spent already. Nobody goes bankrupt over it.
            double total = contracts - shop + publisher + designer;
            if (total < 0.0 && !s.Value.DevCompany.CanMakeTransaction(total))
            {
                _skipped++;
                shop = publisher = designer = 0.0;
            }
            double change = contracts - shop;
            if (mine)
            {
                if (publisher > 0.0)
                {
                    PublisherDeal deal = s.Value.Publishing;
                    deal.Publisher.MakeTransaction(-publisher, Company.TransactionCategory.Royalties, true, s.Value.Name, false);
                    // Not with AddCut: that would cost the player its good name with the publisher
                    deal.Cut -= publisher;
                    GiveBack(s.Value, publisher, SoftwareProduct.LossType.Publisher, now);
                }
                // The designer gets the same part of the contracts instead
                GiveBack(s.Value, designer - DesignerPart(s.Value, contracts), SoftwareProduct.LossType.LeadDesigner, now);
                // The publisher's part of the contracts follows in Publishers.OnDay
                if (s.Value.Publishing != null) { SupplyLedger.Instance.Publishing.FromBusinesses[s.Key] = contracts; }
            }
            _taken += shop;
            _paid += contracts;
            if (shop > 0.0) { Open(s.Value.Category).ThisMonth += shop; }
            if (change == 0.0) { continue; }
            s.Value.DevCompany.MakeTransaction(change, Company.TransactionCategory.Sales, true, s.Value.Name, true);
            s.Value.AddToCashflow(0, 0, 0, (float)change, 0f, now);
            _seen[s.Key] = Sales(s.Value);
        }
        int month = MonthOf(now);
        if (month == _month) { return; }
        _month = month;
        for (int i = 0; i < Markets.Count; i++)
        {
            BusinessMarket market = Markets[i];
            market.Months.Add(market.ThisMonth);
            market.ThisMonth = 0.0;
            if (market.Months.Count > 12) { market.Months.RemoveAt(0); }
            for (int j = 0; j < market.Customers.Count; j++)
            {
                market.Customers[j].PaidLastMonth = market.Customers[j].PaidThisMonth;
                market.Customers[j].PaidThisMonth = 0.0;
            }
        }
        KeepShopPrices(sim, selling, now);
        SupplyLedger.Instance.Choice.Names.Fade();
        Choose(selling, now, month);
    }

    // The player no longer sees this price. The game still uses it: for the licence in development, and to tell whether a product is overpriced.
    private static void KeepShopPrices(MarketSimulation sim, Dictionary<uint, SoftwareProduct> selling, SDateTime now)
    {
        foreach (SoftwareProduct product in selling.Values)
        {
            if (product.DevCompany != GameSettings.Instance.MyCompany) { continue; }
            // Nobody has to print boxes for it
            product.StockNotifications = false;
            double usual = GameVersions.UsualPrice(sim, product, now);
            if (usual > 0.0 && (product.Price > usual * 1.02 || product.Price < usual * 0.7)) { product.ChangePrice((float)usual); }
        }
    }
}
