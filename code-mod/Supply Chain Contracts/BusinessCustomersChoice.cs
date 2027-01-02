using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// How a business chooses the product it signs for, and the forecast of that for a maker.
public partial class BusinessCustomers
{
    private static List<SoftwareProduct> Offers(Dictionary<uint, SoftwareProduct> selling, BusinessMarket market, SDateTime now)
    {
        List<SoftwareProduct> offers = new List<SoftwareProduct>();
        foreach (SoftwareProduct product in selling.Values)
        {
            if (product.Category.Name != market.Category || product.Type.Name != market.Type || !IsOffer(product, now)) { continue; }
            offers.Add(product);
        }
        return offers;
    }

    private static bool IsOffer(SoftwareProduct product, SDateTime now)
    {
        return product.Release <= now && product.FairPrice(now) && SupplyLedger.Instance.Choice.Prices.Mode(product) != CompanyPrices.NotForSale;
    }

    // Times the usual price for this customer
    private double PriceFor(BusinessCustomer customer, uint maker, int mode)
    {
        if (mode == CompanyPrices.Cheap) { return CheapPrice; }
        if (mode == CompanyPrices.Expensive) { return ExpensivePrice; }
        if (mode == CompanyPrices.Extortion) { return ExtortionPrice; }
        return 1.0;
    }

    // How good a customer thinks a product is. Who has used it knows; all others also go by the name of its maker.
    private double Looks(BusinessCustomer customer, SoftwareProduct product)
    {
        double real = PartChoice.QualityOf(product);
        if (Promise <= 0.0 || (product.ID != 0u && (product.ID == customer.Product || product.ID == customer.Left))) { return real; }
        double name = SupplyLedger.Instance.Choice.Names.Of(product.DevCompany, product.Type);
        return (1.0 - Promise) * real + Promise * (HopeUnknown + (HopeFamous - HopeUnknown) * name);
    }

    // How much worse a product was than its customer expected. Below 0: better.
    private double Gap(BusinessCustomer customer, SoftwareProduct product)
    {
        if (Promise <= 0.0 || customer.Expected <= 0.0 || product.ID == 0u || product.ID != customer.Product) { return 0.0; }
        double gap = customer.Expected - PartChoice.QualityOf(product);
        return Math.Abs(gap) <= Slack ? 0.0 : (gap > 0.0 ? gap - Slack : gap + Slack);
    }

    // At the end of its first contract a customer tells others whether the product was what it hoped for. All customers of a product together change the name once.
    private void Judge(BusinessMarket market, BusinessCustomer customer, SoftwareProduct product)
    {
        double gap = Gap(customer, product);
        customer.Expected = 0.0;
        if (gap == 0.0 || product.DevCompany == null) { return; }
        double signed;
        double told;
        _signedUp.TryGetValue(product.ID, out signed);
        _told.TryGetValue(product.ID, out told);
        double part = Math.Min(1.0 - told, Weight(market, customer) / Math.Max(Talk, signed));
        if (part <= 0.0) { return; }
        _told[product.ID] = told + part;
        double all = gap > 0.0 ? Math.Min(MostHarm, Harm * gap) : Math.Min(MostPraise, Praise * -gap);
        double change = 1.0 - Math.Pow(1.0 - all, part);
        if (gap > 0.0)
        {
            _fell++;
            SupplyLedger.Instance.Choice.Names.Fall(product.DevCompany, product.Type, change);
        }
        else
        {
            _rose++;
            SupplyLedger.Instance.Choice.Names.Rise(product.DevCompany, product.Category, change);
        }
    }

    // What a product at this price is worth to a customer
    private double Value(uint number, BusinessCustomer customer, int choice, SoftwareProduct product, int mode, SDateTime now, double mostUsers)
    {
        PartChoice rules = SupplyLedger.Instance.Choice;
        uint maker = Hold.Who(product.DevCompany);
        double taste = 0.7 + 0.6 * PartChoice.Trait(number, 0u);
        double value = (customer.Large ? LargeQuality : SmallQuality) * taste * Looks(customer, product);
        double gap = Gap(customer, product);
        value -= Regret * gap;
        // Only what is asked on top of the cheap price counts, and less so when everybody knows the maker
        value -= (Alone + (1.0 - Alone) * _crowd) * (customer.Large ? LargeCost : SmallCost) * (PriceFor(customer, maker, mode) - CheapPrice
            + (Outrage * _crowd - 1.0) * Math.Max(0.0, PriceFor(customer, maker, mode) - ExpensivePrice)) * (1.0 - NameHelps * rules.Names.Of(product.DevCompany, product.Type));
        value += Spread * (2.0 * PartChoice.Trait(number + 104729u * (uint)choice, product.ID) - 1.0);
        value -= YearOlder * Math.Max(0.0, SDateTime.GetMonths(PartChoice.OutSince(product), now) / 12.0);
        value -= rules.NameFeel * _crowd * (customer.Large ? 1.0 : 0.5) * rules.Names.Short(product, mode);
        value += rules.Fame * product.Userbase / mostUsers;
        if (maker == customer.Maker && gap <= 0.0) { value += rules.Loyal + rules.Habits.Feel * customer.Held; }
        return value;
    }

    // Who is a customer already does not start to doubt the maker, unless the price goes up
    private bool Deals(uint number, int choice, BusinessCustomer customer, SoftwareProduct product, int mode)
    {
        if (product.ID != 0u && product.ID == customer.Product && PriceFor(customer, customer.Maker, mode) <= customer.Price + 0.001) { return true; }
        return Deals(number, choice, product.DevCompany, mode);
    }

    // How much better its maker's name makes a product look to new customers than it is. Below 0: it is better than people expect.
    public double Overrated(SoftwareProduct product)
    {
        if (Promise <= 0.0 || product == PartChoice.Draft || product.DevCompany == null) { return 0.0; }
        double name = SupplyLedger.Instance.Choice.Names.Of(product.DevCompany, product.Type);
        double gap = Promise * (HopeUnknown + (HopeFamous - HopeUnknown) * name - PartChoice.QualityOf(product));
        return Math.Abs(gap) <= Slack ? 0.0 : gap;
    }

    private static bool Deals(uint number, int choice, Company maker, int mode)
    {
        return PartChoice.Trait(number + 15485863u * (uint)choice, maker.ID + 3u) < SupplyLedger.Instance.Choice.Prices.Trust(maker, mode);
    }

    // Nobody buys what he never heard of. Marketing makes a product known, and so does the name of its maker.
    private double Heard(SoftwareProduct product)
    {
        double known = product == PartChoice.Draft ? 0.0 : PartChoice.Clamp(product.GetAwareness());
        known = Math.Max(known, NameHeard * SupplyLedger.Instance.Choice.Names.Of(product.DevCompany, product.Type));
        return Found + (1.0 - Found) * known;
    }

    // look: a new number each time somebody looks around, so that who finds nothing today may find something next month
    private static bool Knows(uint number, BusinessCustomer customer, SoftwareProduct product, double heard, int look)
    {
        return (product.ID != 0u && customer.Product == product.ID) || customer.Maker == Hold.Who(product.DevCompany) || PartChoice.Trait(number
            + 32452843u * (uint)look, product.ID + 7u) < heard;
    }

    private static double MostUsers(List<SoftwareProduct> offers)
    {
        double most = 1.0;
        for (int i = 0; i < offers.Count; i++) { most = Math.Max(most, offers[i].Userbase); }
        return most;
    }

    private void Choose(Dictionary<uint, SoftwareProduct> selling, SDateTime now, int month)
    {
        CompanyPrices prices = SupplyLedger.Instance.Choice.Prices;
        Hold habits = SupplyLedger.Instance.Choice.Habits;
        for (int i = 0; i < Markets.Count; i++)
        {
            BusinessMarket market = Markets[i];
            List<SoftwareProduct> offers = null;
            double[] heard = null;
            double mostUsers = 1.0;
            for (int j = 0; j < market.Customers.Count; j++)
            {
                BusinessCustomer customer = market.Customers[j];
                if (Bare && customer.Product != 0u && selling.ContainsKey(customer.Product) && selling[customer.Product].DevCompany.LocalPlayer
                    && customer.Maker != Hold.Who(selling[customer.Product].DevCompany))
                {
                    customer.Product = 0u;
                    customer.Maker = 0u;
                    customer.Held = 0.0;
                }
                bool early = customer.Product != 0u && !selling.ContainsKey(customer.Product);
                if (customer.Product != 0u && !early && month < customer.Until) { continue; }
                if (early) { _ended++; }
                if (offers == null)
                {
                    offers = Offers(selling, market, now);
                    mostUsers = MostUsers(offers);
                    _crowd = SupplyLedger.Instance.Choice.Crowd(offers, null);
                    heard = new double[offers.Count];
                    for (int k = 0; k < offers.Count; k++) { heard[k] = Heard(offers[k]); }
                }
                uint number = Number(market, customer);
                SoftwareProduct best = null;
                double most = Least;
                for (int k = 0; k < offers.Count; k++)
                {
                    int mode = prices.Mode(offers[k]);
                    if (!Knows(number, customer, offers[k], heard[k], month) || !Deals(number, customer.Choices, customer, offers[k], mode)) { continue; }
                    double value = Value(number, customer, customer.Choices, offers[k], mode, now, mostUsers);
                    if (value <= most) { continue; }
                    most = value;
                    best = offers[k];
                }
                SoftwareProduct old = null;
                selling.TryGetValue(customer.Product, out old);
                double hope = best == null ? 0.0 : Looks(customer, best);
                bool sad = old != null && Gap(customer, old) > 0.0;
                Tell(market, customer, old, best, sad);
                if (old != null) { Judge(market, customer, old); }
                bool fresh = customer.Product == 0u || early;
                bool trial = Promise > 0.0 && Trial > 0 && best != null && best.ID != customer.Product && best.ID != customer.Left;
                if (best == null)
                {
                    _without++;
                    if (customer.Product != 0u) { customer.Left = customer.Product; }
                    customer.Product = 0u;
                    continue;
                }
                uint maker = Hold.Who(best.DevCompany);
                int chosen = prices.Mode(best);
                bool stays = maker == customer.Maker;
                double held = stays ? customer.Held : 0.0;
                if (!stays) { customer.Held = 0.0; }
                customer.Price = PriceFor(customer, maker, chosen);
                // As with companies that build on a product: a high price creates no habit
                customer.Held = Math.Min(habits.MostProducts, held + (chosen == CompanyPrices.Expensive || chosen == CompanyPrices.Extortion ? 0.0 : habits.PerProduct));
                customer.Maker = maker;
                // The total is what it paid for this product, not to whoever came before
                if (customer.Product != best.ID)
                {
                    customer.PaidTotal = customer.PaidLastMonth = 0.0;
                    if (customer.Product != 0u) { customer.Left = customer.Product; }
                    customer.Expected = hope;
                    double signed;
                    _signedUp.TryGetValue(best.ID, out signed);
                    _signedUp[best.ID] = signed + Weight(market, customer);
                }
                customer.Product = best.ID;
                customer.Mode = chosen;
                customer.Choices++;
                // The first contracts have different lengths, so that they do not all end on one day
                customer.Until = month + (trial ? 1 + (int)(PartChoice.Trait(number + (uint)customer.Choices, 11u) * Trial) : fresh ? 1
                    + (int)(PartChoice.Trait(number + (uint)customer.Choices, 11u) * Months) : Months);
                _modes[chosen]++;
                if (stays) { _stayed++; }
                else { _signed++; }
            }
        }
    }

    // Only about large customers. The player has to know who leaves; the rest is news.
    private static void Tell(BusinessMarket market, BusinessCustomer customer, SoftwareProduct old, SoftwareProduct best, bool sad)
    {
        if (!customer.Large || !SupplyLedger.Instance.Running || old == best) { return; }
        Company player = GameSettings.Instance.MyCompany;
        bool had = old != null && old.DevCompany == player;
        bool has = best != null && best.DevCompany == player;
        string name = NameOf(market, customer);
        if (!had || has)
        {
            // Staying with the same maker is no news
            if (best == null || (old != null && old.DevCompany == best.DevCompany)) { return; }
            double yearly = SupplyLedger.Instance.Businesses.YearlyOf(market, customer);
            SupplyLedger.Instance.News.Hear("customer", Newspaper.Section.Business, 0.3 + 0.5 * Press.Size(yearly * 10.0), best.DevCompany, old == null ? null
                : old.DevCompany, old == null ? name + " signs with " + best.DevCompany.Name : Press.Either(best.ID + (uint)name.Length, name + " signs with "
                + best.DevCompany.Name, best.DevCompany.Name + " wins " + name + " from " + old.DevCompany.Name),
                name + " will use " + best.Name + " from now on" + (old == null ? "" : " and leaves " + old.Name + " by " + old.DevCompany.Name)
                    + ". Customers of this size spend about " + Money(yearly) + " a year on " + Press.Market(market.Type, market.Category) + ".");
            return;
        }
        string why = "";
        if (sad) { why = best == null ? ": it expected more, and does without for now" : ": it expected more and takes " + best.Name; }
        else if (best == null) { why = " and does without for now"; }
        else if (best.RealQuality > old.RealQuality + 0.05) { why = " for " + best.Name + ", which is better"; }
        else if (SDateTime.GetMonths(old.Release, best.Release) > 12f) { why = " for " + best.Name + ", which is newer"; }
        else { why = " for " + best.Name; }
        NotificationManager.AddNotification(new ProductDetailNotification(old, name + " leaves your " + old.Name + why, Icons.Name,
            NotificationManager.NotificationType.Warning, null));
    }

    // null when businesses do not buy this kind of product
    // What all businesses together spend on this kind of software in a year. 0 when nobody sells it yet.
    public double Spending(SoftwareCategory category)
    {
        BusinessMarket market = IsKind(category) ? MarketOf(category) : null;
        return market == null ? 0.0 : market.Yearly() * UsualPrice;
    }

    public BusinessForecast Ask(SoftwareProduct product, List<SoftwareProduct> all, SDateTime now)
    {
        if (!Buys(product) || product.DevCompany == null) { return null; }
        BusinessForecast f = new BusinessForecast();
        BusinessMarket market = MarketOf(product.Category);
        if (market == null) { return f; }
        f.Yearly = market.Yearly() * UsualPrice;
        List<SoftwareProduct> rivals = new List<SoftwareProduct>();
        uint us = Hold.Who(product.DevCompany);
        for (int i = 0; i < all.Count; i++)
        {
            SoftwareProduct p = all[i];
            if (p == product || !Buys(p) || p.Category != product.Category || Gone(p) || Hold.Who(p.DevCompany) == us || !IsOffer(p, now)) { continue; }
            rivals.Add(p);
            f.Makers.Add(Hold.Who(p.DevCompany));
        }
        f.Rivals = rivals.Count;
        _crowd = SupplyLedger.Instance.Choice.Crowd(rivals, product.DevCompany);
        bool usable = product.FairPrice(now);
        double mostUsers = Math.Max(MostUsers(rivals), product.Userbase);
        f.Heard = Heard(product);
        double[] heard = new double[rivals.Count];
        for (int k = 0; k < rivals.Count; k++) { heard[k] = Heard(rivals[k]); }
        CompanyPrices prices = SupplyLedger.Instance.Choice.Prices;
        for (int m = 0; m < CompanyPrices.Count; m++) { f.Large[m] = m == CompanyPrices.NotForSale ? 0.0
            : f.Yearly * LargeShare / Larges * (m == CompanyPrices.Cheap ? CheapPrice : (m == CompanyPrices.Expensive ? ExpensivePrice
            : (m == CompanyPrices.Extortion ? ExtortionPrice : 1.0))); }
        for (int j = 0; j < market.Customers.Count; j++)
        {
            BusinessCustomer customer = market.Customers[j];
            uint number = Number(market, customer);
            double weight = Weight(market, customer) / Tries;
            for (int t = 0; t < Tries; t++)
            {
                int choice = customer.Choices + t;
                double best = Least;
                for (int k = 0; k < rivals.Count; k++)
                {
                    int theirs = prices.Mode(rivals[k]);
                    if (Knows(number, customer, rivals[k], heard[k], choice) && Deals(number, choice, customer, rivals[k], theirs)) { best = Math.Max(best,
                        Value(number, customer, choice, rivals[k], theirs, now, mostUsers)); }
                }
                if (!Knows(number, customer, product, f.Heard, choice)) { continue; }
                for (int m = 0; m < CompanyPrices.Count; m++)
                {
                    if (!usable || m == CompanyPrices.NotForSale || !Deals(number, choice, customer, product, m)) { continue; }
                    if (Value(number, customer, choice, product, m, now, mostUsers) <= best) { continue; }
                    f.Share[m] += weight;
                    f.Income[m] += weight * f.Yearly * PriceFor(customer, us, m);
                }
            }
        }
        return f;
    }
}
