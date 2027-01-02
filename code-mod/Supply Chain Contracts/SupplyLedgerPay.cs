using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// The payments between products, once a day.
public partial class SupplyLedger
{
    // Required product type -> name of the generic component it replaces
    private static string ComponentName(string partType)
    {
        if (partType == "Motherboard") { return "Mainboard"; }
        if (partType == "Computer Case") { return "Chassis"; }
        if (partType == "Graphics Card") { return "Graphics card"; }
        if (partType == "Power Supply") { return "Power supply"; }
        return partType;
    }

    public static bool NoMaker(SoftwareProduct part)
    {
        return part == null || part.DevCompany == null || part.DevCompany.Bankrupt;
    }

    // The game's price for the standard version of this part
    public static double Standard(SupplyLink link)
    {
        return link.BasePrice > 0f ? link.BasePrice : link.UnitPrice;
    }

    // What one unit costs the buyer, without a share of sales
    public static double UnitCost(SupplyLink link, bool makerGone, bool own)
    {
        if (makerGone) { return Standard(link); }
        if (own) { return link.BasePrice > 0f ? link.BasePrice * PartTerms.MakingCost : link.UnitPrice; }
        return link.UnitPrice;
    }

    // What customers paid, without what other companies paid for using it
    private static double Sales(SoftwareProduct product)
    {
        return product.Sum - product.LicenseSum;
    }

    // Companies license everything a type can need. Only count what the released features use.
    public static bool Requires(FeatureBase[] features, string partType)
    {
        if (features == null) { return false; }
        for (int i = 0; i < features.Length; i++)
        {
            SpecFeature group = features[i] as SpecFeature;
            if (group != null && group.Dependencies != null && Array.IndexOf(group.Dependencies, partType) >= 0) { return true; }
        }
        return false;
    }

    // What the game already charges the buyer for the standard version of this part. 0 for tools.
    public static float PartPrice(SoftwareCategory category, string partType)
    {
        if (category == null || !category.Hardware || category.Manufacturing == null) { return 0f; }
        string name = ComponentName(partType);
        HardwareComponent[] parts = category.Manufacturing.Components;
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Name == name) { return parts[i].Price; }
        }
        return 0f;
    }

    // What was sold since the last time
    private void Pay(SDateTime now)
    {
        Dictionary<uint, double> take = new Dictionary<uint, double>();
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            if (link.UnitPrice <= 0f && link.Share <= 0.0) { continue; }
            SoftwareProduct buyer = Find(link.BuyerID);
            if (buyer == null) { continue; }
            uint units = buyer.UnitSum;
            uint sold = units > link.LastUnits ? units - link.LastUnits : 0u;
            link.LastUnits = units;
            double sales = Sales(buyer);
            double earned = Math.Max(0.0, sales - link.LastSales);
            link.LastSales = Math.Max(link.LastSales, sales);
            if (sold == 0u && (link.Share <= 0.0 || earned <= 0.0)) { continue; }
            SoftwareProduct part = Find(link.PartID);
            // Parts that were delivered before the player sold the product are paid for already
            if (sold > 0u && !Orders.Applies(link, buyer, part))
            {
                sold -= Orders.UseStock(link, sold);
                if (sold == 0u && link.Share <= 0.0) { continue; }
            }
            if (NoMaker(part) || buyer.DevCompany == null)
            {
                // Contracts with businesses bring in money without a copy being sold
                link.FreeUnits += Math.Max(1u, sold);
                link.Spent += sold * UnitCost(link, true, false);
                continue;
            }
            // Who uses a product for free is the game's own licence rule: the owner, its group, and holders of 25% or more. And a publisher with free use.
            if (!Publishers.Pays(part, buyer.DevCompany))
            {
                // Contracts with businesses bring in money without a copy being sold
                link.FreeUnits += Math.Max(1u, sold);
                link.Spent += sold * UnitCost(link, false, true);
                // They get it at making cost instead of the standard price the game charged
                if (link.BasePrice > 0f) { ChangePartsBill(buyer, part, sold * link.BasePrice * (PartTerms.MakingCost - 1.0)); }
                continue;
            }
            // The player is paid when a batch is delivered, not when a computer is sold
            if (Orders.Applies(link, buyer, part))
            {
                Orders.Sold(link, sold);
                continue;
            }
            // A payment must not bankrupt anyone before a new game: the simulation may be going through its companies right now
            double share = link.Share;
            if (share > 0.0 && earned > 0.0)
            {
                double kept;
                if (!take.TryGetValue(buyer.ID, out kept))
                {
                    kept = Costs.ToolsTake(buyer, Links);
                    take[buyer.ID] = kept;
                }
                share *= kept;
            }
            double charge = sold * Math.Max(0.0, (double)link.UnitPrice - link.BasePrice) + earned * share;
            if (_waiting && !buyer.DevCompany.CanMakeTransaction(-charge)) { continue; }
            double amount = (double)sold * link.UnitPrice;
            // The game charged the standard price, so only the difference is new to the buyer
            if (link.BasePrice > 0f) { ChangePartsBill(buyer, part, sold * ((double)link.UnitPrice - link.BasePrice)); }
            if (link.Share > 0.0 && earned > 0.0)
            {
                double royalty = earned * share;
                buyer.DevCompany.MakeTransaction(-royalty, Company.TransactionCategory.Licenses, true, part.Name, true);
                buyer.AddLoss((float)royalty, SoftwareProduct.LossType.Licenses, true, false);
                if (Running) { Costs.Took(buyer, royalty, Links); }
                amount += royalty;
            }
            if (amount <= 0.0) { continue; }
            part.DevCompany.MakeTransaction(amount, Company.TransactionCategory.Licenses, true, part.Name, true);
            part.AddToCashflow(0, 0, 0, 0f, (float)amount, now);
            link.PaidTotal += amount;
            link.Spent += amount;
            link.PaidThisMonth += amount;
        }
    }

    // Booked where the game books the cost of copies, so the product's own figures stay right
    public static void ChangePartsBill(SoftwareProduct buyer, SoftwareProduct part, double extra)
    {
        if (extra == 0.0) { return; }
        if (Instance != null && Instance.Running) { Instance.Costs.Took(buyer, extra, Instance.Links); }
        buyer.DevCompany.MakeTransaction(-extra, Company.TransactionCategory.Distribution, true, part.Name, true);
        int copies = (int)SoftwareProduct.LossType.Copies;
        // The cost chart cannot show less than nothing
        if (extra < 0.0 && buyer.DevCompany.IsLocalPlayer && (buyer.LossBreakdown == null || buyer.LossBreakdown.Length <= copies
            || buyer.LossBreakdown[copies] < -extra)) { return; }
        buyer.AddLoss((float)extra, SoftwareProduct.LossType.Copies, true, false);
    }

    private void TurnMonth()
    {
        for (int i = 0; i < Links.Count; i++)
        {
            Links[i].PaidLastMonth = Links[i].PaidThisMonth;
            Links[i].PaidThisMonth = 0.0;
        }
    }
}
