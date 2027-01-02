using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Filling the lists of the Supply chain window.
public partial class UsedInWindow
{
    private void RefreshCosts()
    {
        CostRow old = _costs.GetFirstSelected<CostRow>();
        List<object> items = new List<object>();
        CostRow again = null;
        double month = 0.0;
        double total = 0.0;
        List<CostRow> rows = SupplyLedger.Instance.Costs.Rows(SupplyLedger.Instance.Links);
        // What loses money comes first, then what can still be changed, then what costs most now
        rows.Sort(delegate(CostRow a, CostRow b) { return ProductCosts.Loses(a) != ProductCosts.Loses(b) ? (ProductCosts.Loses(a) ? -1 : 1)
            : (a.Product == null) != (b.Product == null) ? (a.Product == null ? -1 : 1) : a.LastMonth != b.LastMonth ? b.LastMonth.CompareTo(a.LastMonth)
            : b.Total.CompareTo(a.Total); });
        for (int i = 0; i < rows.Count; i++)
        {
            // The sum is about all products, so archived ones count there
            month += rows[i].LastMonth;
            total += rows[i].Total;
            if (rows[i].Product != null && !_archived.isOn && IsArchived(rows[i].Product)) { continue; }
            items.Add(rows[i]);
            if (old != null && old.Product == rows[i].Product && old.Project == rows[i].Project) { again = rows[i]; }
        }
        _sum.text = "All products: " + Utilities.Currency(month, true, false) + " last month, " + Utilities.Currency(total, true, false) + " in total";
        Fill(_costs, items);
        if (again != null) { _costs.Select(again, false); }
        ShowLines();
        if (items.Count == 0 && rows.Count > 0) { _hint.text = "All your products are archived. Switch on Archived to see them"; }
    }

    private void ShowLines()
    {
        CostRow selected = _costs.GetFirstSelected<CostRow>();
        List<object> items = new List<object>();
        if (selected == null) { _hint.text = _costs.Items.Count > 0 ? "Select a product to see where the money goes" : "None of your products uses parts or pays commission yet"; }
        else
        {
            _hint.text = Verdict(selected);
            for (int i = 0; i < selected.Lines.Count; i++) { items.Add(selected.Lines[i]); }
        }
        Fill(_lines, items);
    }

    // What is left of the price, in words
    private static string Verdict(CostRow row)
    {
        string price = Utilities.Currency(row.Price, true, false);
        string left = Utilities.Currency(Math.Abs(ProductCosts.Left(row)), true, false);
        string rate = ProductCosts.Percent(row.Rate);
        bool project = row.Product == null;
        string sale = row.Subscription ? "monthly payment" : "sale";
        string text;
        if (row.Price <= 0.0) { text = row.Name + " has no price"; }
        else if (row.Product != null && row.Product.Archived) { text = row.Name + " is no longer sold"; }
        else if (ProductCosts.Loses(row)) { text = row.Name + (project ? " will lose " : " loses ") + left + " on every " + sale + " of " + price + ". Commission takes " + rate; }
        else { text = row.Name + (project ? " will keep " : " keeps ") + left + " of every " + sale + " of " + price + ". Commission takes " + rate; }
        text += project ? ", with the deals agreed so far. " : ". ";
        if (row.Subscription) { text += "Shops take " + (ProductCosts.Shops(true) * 100.0).ToString("0.#") + "% of the first payment, because it is a subscription. "; }
        if (row.ToolsTake < 1.0) { text += "The makers of its tools take less than they asked for, because you cannot pay more than "
            + ProductCosts.Percent(ProductCosts.Limit) + ". "; }
        text += "Printing, assembly, marketing and staff come on top.";
        if (row.Estimated) { text += " The game keeps no books for this product, so what it paid to stores and in royalties is an estimate."; }
        else if (row.Publisher >= 0.5) { text += " Your publisher took " + Utilities.Currency(row.Publisher, true, false) + " so far."; }
        return text;
    }

    private void Refresh()
    {
        _refresh = 2f;
        if (ShowsCosts())
        {
            RefreshCosts();
            return;
        }
        PartRow old = _parts.GetFirstSelected<PartRow>();
        uint keep = old == null ? 0u : old.Part.ID;
        Dictionary<uint, PartRow> rows = new Dictionary<uint, PartRow>();
        List<object> items = new List<object>();
        List<SupplyLink> links = SupplyLedger.Instance.Links;
        for (int i = 0; i < links.Count; i++)
        {
            PartRow row;
            if (!rows.TryGetValue(links[i].PartID, out row))
            {
                SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
                row = null;
                if (part != null && Listed(part))
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                }
                rows[links[i].PartID] = row;
            }
            if (row == null) { continue; }
            SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
            // A computer that never got the player's part is no customer
            if (buyer != null && SupplyLedger.Instance.Orders.Gone(links[i], buyer, row.Part)) { continue; }
            row.UsedIn++;
            // Computers sold with a standard part instead of yours do not count
            if (buyer != null) { row.UnitsInside += SupplyLedger.Instance.Orders.Applies(links[i], buyer, row.Part)
                ? SupplyLedger.Instance.Orders.Delivered(buyer.ID, row.Part.ID) : buyer.UnitSum; }
            if (buyer != null) { row.UsersInside += SupplyLedger.Instance.Orders.UsersOf(links[i], buyer, row.Part); }
            row.PaidLastMonth += links[i].PaidLastMonth;
            row.PaidTotal += links[i].PaidTotal;
        }
        // Distribution platforms that run on it
        links = SupplyLedger.Instance.Stores.Links;
        for (int i = 0; i < links.Count; i++)
        {
            PartRow row;
            if (!rows.TryGetValue(links[i].PartID, out row))
            {
                SoftwareProduct part = SupplyLedger.Find(links[i].PartID);
                row = null;
                if (part != null && Listed(part))
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                }
                rows[links[i].PartID] = row;
            }
            if (row == null) { continue; }
            // A newer version of the platform may run on something else
            if (links[i].Agreed && Platforms.SoftwareOf(links[i].BuyerID) != null) { row.UsedIn++; }
            row.PaidLastMonth += links[i].PaidLastMonth;
            row.PaidTotal += links[i].PaidTotal;
        }
        // Projects that have picked it already show here, long before the product is released
        List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            foreach (SoftwareProduct part in running[i].Needs.Values)
            {
                if (part == null || part.IsMock || !CompanyPrices.InGroup(part.DevCompany) || !Listed(part)) { continue; }
                PartRow row;
                if (!rows.TryGetValue(part.ID, out row) || row == null)
                {
                    row = new PartRow();
                    row.Part = part;
                    items.Add(row);
                    rows[part.ID] = row;
                }
                row.Building++;
            }
        }
        // Businesses that use it
        List<BusinessMarket> markets = SupplyLedger.Instance.Businesses.Markets;
        for (int i = 0; i < markets.Count; i++)
        {
            for (int j = 0; j < markets[i].Customers.Count; j++)
            {
                BusinessCustomer customer = markets[i].Customers[j];
                if (customer.Product == 0u) { continue; }
                PartRow row;
                if (!rows.TryGetValue(customer.Product, out row))
                {
                    SoftwareProduct part = SupplyLedger.Find(customer.Product);
                    if (part != null && Listed(part))
                    {
                        row = new PartRow();
                        row.Part = part;
                        items.Add(row);
                    }
                    rows[customer.Product] = row;
                }
                if (row == null) { continue; }
                if (customer.Large) { row.UsedIn++; }
                row.PaidLastMonth += customer.PaidLastMonth;
                row.PaidTotal += customer.PaidTotal;
            }
        }
        // What nobody uses yet is here too, to set its price and see why
        foreach (SoftwareProduct own in GameSettings.Instance.simulation.GetAllProducts(_archived.isOn))
        {
            PartRow row;
            if (!CompanyPrices.CanSet(own) || !Listed(own) || (rows.TryGetValue(own.ID, out row) && row != null)) { continue; }
            row = new PartRow();
            row.Part = own;
            items.Add(row);
            rows[own.ID] = row;
        }
        for (int i = 0; i < items.Count; i++)
        {
            PartRow row = (PartRow)items[i];
            if (SupplyLedger.Instance.Orders.IsPart(row.Part)) { row.ToDo = SupplyLedger.Instance.Orders.ToDo(row.Part.ID); }
        }
        Fill(_parts, items);
        PartRow again;
        if (keep != 0u && rows.TryGetValue(keep, out again) && again != null) { _parts.Select(again, false); }
        ShowBuyers();
    }

    private void ShowBuyers()
    {
        PartRow selected = _parts.GetFirstSelected<PartRow>();
        _price.interactable = selected != null && CompanyPrices.CanSet(selected.Part);
        ShowLower();
        if (ShowsOrders())
        {
            _hint.text = PartOrdersWindow.Instance.Refresh(selected.Part, Why(selected.Part));
            return;
        }
        List<object> items = new List<object>();
        if (selected == null)
        {
            if (_parts.Items.Count > 0) { _hint.text = "Select a product to see what is built on it"; }
            else if (_onlyMine.isOn && !_archived.isOn && HasArchived()) { _hint.text = "All your products are archived. Switch on Archived to see them"; }
            else { _hint.text = _onlyMine.isOn
                ? "You have no products that other companies can build on. They need to be released, and of a type that others license" : "No product is built on another yet"; }
        }
        else
        {
            AddBusinesses(selected.Part, items);
            _hint.text = (items.Count > 0 ? "Uses or builds on " : "Built on ") + selected.Part.Name;
            int hidden = 0;
            List<SupplyLink> links = SupplyLedger.Instance.Links;
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i].PartID != selected.Part.ID) { continue; }
                SoftwareProduct buyer = SupplyLedger.Find(links[i].BuyerID);
                if (buyer == null) { continue; }
                if (!_archived.isOn && IsArchived(buyer))
                {
                    hidden++;
                    continue;
                }
                BuyerRow row = new BuyerRow();
                row.Buyer = buyer;
                row.Part = selected.Part;
                row.Link = links[i];
                items.Add(row);
            }
            links = SupplyLedger.Instance.Stores.Links;
            for (int i = 0; i < links.Count; i++)
            {
                SoftwareProduct store = links[i].Agreed && links[i].PartID == selected.Part.ID ? Platforms.SoftwareOf(links[i].BuyerID) : null;
                if (store == null) { continue; }
                BuyerRow row = new BuyerRow();
                row.Buyer = store;
                row.Part = selected.Part;
                row.Link = links[i];
                row.Store = true;
                items.Add(row);
            }
            List<SimulatedCompany.ProductPrototype> running = SupplyLedger.Instance.Choice.Running();
            for (int i = 0; i < running.Count; i++)
            {
                if (!running[i].Needs.ContainsValue(selected.Part)) { continue; }
                BuyerRow row = new BuyerRow();
                row.Project = running[i];
                row.Part = selected.Part;
                items.Add(row);
            }
            if (hidden > 0) { _hint.text += ". " + hidden + (hidden == 1 ? " archived product is" : " archived products are") + " hidden"; }
            else if (items.Count == 0) { _hint.text = (BusinessCustomers.Buys(selected.Part) ? "Nobody uses " : "Nobody builds on ") + selected.Part.Name + ". "
                + Why(selected.Part); }
            string network = SupplyLedger.Instance.Network.Text(selected.Part);
            if (network != "") { _hint.text += ". " + network; }
        }
        Fill(_buyers, items);
    }

    private static bool HasArchived()
    {
        foreach (SoftwareProduct own in GameSettings.Instance.simulation.GetAllProducts(true)) { if (IsArchived(own)
            && own.DevCompany == GameSettings.Instance.MyCompany && CompanyPrices.CanSet(own)) { return true; } }
        return false;
    }

    // Large customers by name, then all small ones on one line
    private static void AddBusinesses(SoftwareProduct part, List<object> items)
    {
        BusinessCustomers all = SupplyLedger.Instance.Businesses;
        BusinessMarket market = all.MarketOf(part.Category);
        if (market == null) { return; }
        BuyerRow small = null;
        for (int i = 0; i < market.Customers.Count; i++)
        {
            BusinessCustomer customer = market.Customers[i];
            if (customer.Product != part.ID) { continue; }
            BuyerRow row = customer.Large ? null : small;
            if (row == null)
            {
                row = new BuyerRow();
                row.Part = part;
                row.Market = market;
                row.Customer = customer;
                items.Add(row);
                if (!customer.Large) { small = row; }
            }
            row.Firms += customer.Large ? 1 : all.Firms(market, part.Category);
            row.Yearly += all.YearlyOf(market, customer);
            row.LastMonth += customer.PaidLastMonth;
            row.Total += customer.PaidTotal;
        }
    }

    // The most important thing to know about this product's chances
    private static string MarketText(SoftwareProduct product, Forecast f, int mode)
    {
        string type = Localization.LocTry(product.Type.Name);
        if (f.Business != null && f.Projects == 0) { return BusinessText(product, f, mode); }
        if (f.Projects == 0) { return "In the past year no other company started something that needs this type of product (" + type + ")."; }
        string rivals = f.Rivals == 0 ? "No rival has a usable alternative." : "Rivals ask " + PriceWindow.Amount(f.RivalLow, f.RivalHigh, f.PerUnit) + ".";
        if (f.FreeRival != null) { rivals += " " + f.FreeRival.Name + " is free."; }
        if (!product.FairPrice(SDateTime.Now())) { return rivals + " Its shop price is too high, so companies skip it. Use Change price to lower it."; }
        if (f.TooOld == f.Projects) { return rivals + " This product is too old for new projects, so a lower price will not help."; }
        if (f.Trust[mode] < 0.75) { return rivals + " Your business reputation is low, so some companies will not deal with you."; }
        // The game's own fee comes on top of what is chosen here
        if (f.Rivals > 0 && f.Fee > 1000.0 && f.Fee > 2.0 * f.RivalFeeLow) { return rivals + " Its licence during development is dear: " + Utilities.Currency(f.Fee,
            true, false) + " a month each, the cheapest rival " + Utilities.Currency(f.RivalFeeLow, true, false) + "."; }
        if (f.TooOld > 0) { return rivals + " It is too old for " + f.TooOld + " of the " + f.Projects + " newest projects."; }
        return rivals;
    }

    private static string BusinessText(SoftwareProduct product, Forecast f, int mode)
    {
        if (f.Business.Yearly <= 0.0) { return "Nobody sells this to businesses yet, so nobody knows what they will spend."; }
        string text = "Businesses spend about " + BusinessCustomers.Money(f.Business.Yearly) + " a year on this. " + (f.Business.Rivals == 0 ? "You have no rivals."
            : f.Business.Rivals + (f.Business.Rivals == 1 ? " rival product is on sale." : " rival products are on sale."));
        if ((SDateTime.Now() - PartChoice.OutSince(product)).Year >= 5) { return text + " This product is too old for new customers."; }
        if (f.Trust[mode] < 0.75) { return text + " Your business reputation is low, so some companies will not deal with you."; }
        return text;
    }

    private string Why(SoftwareProduct part)
    {
        if (!CompanyPrices.CanSet(part)) { return ""; }
        CompanyPrices prices = SupplyLedger.Instance.Choice.Prices;
        int mode = prices.Mode(part);
        if (mode == CompanyPrices.NotForSale) { return "It is not for sale to other companies. Change that with " + PriceWindow.Label; }
        SDateTime now = SDateTime.Now();
        int day = (now.Year * 12 + now.Month) * 31 + now.Day;
        if (_whyFor == part.ID && _whyDay == day && _whyMode == mode) { return _why; }
        _whyFor = part.ID;
        _whyDay = day;
        _whyMode = mode;
        Forecast f = SupplyLedger.Instance.Choice.Ask(part);
        _why = MarketText(part, f, mode);
        if (f.Business != null && f.Projects == 0)
        {
            if (f.Business.Yearly > 0.0) { _why += " At today's price " + Math.Round(f.Business.Share[mode] * 100.0)
                + "% of businesses would choose it, when their contract ends"; }
            return _why;
        }
        if (f.Projects == 0) { return _why; }
        int cheap = (int)Math.Round(f.Deals[CompanyPrices.Cheap]);
        int today = (int)Math.Round(f.Deals[mode]);
        _why += " At today's price " + today + " of " + f.Projects + " projects would pick it" + (mode != CompanyPrices.Cheap && cheap > today ? ", when Cheap "
            + cheap : "") + ". Companies choose when they start a project";
        return _why;
    }
}
