using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Business software is not bought in shops. What shops would have sold becomes the budget of businesses, and they buy through
// contracts at the Price for companies. The same rules count for the player and for all other companies.
public class BusinessCustomers
{
    public bool On = true;
    // How long a contract lasts
    public int Months = 36;
    public int Larges = 10;
    public int Smalls = 36;
    // Share of the money that comes from the large ones
    public double LargeShare = 0.5;
    // Times the usual yearly price
    public double CheapPrice = 0.7;
    // The usual price, compared with what shops would have taken. Known makers ask more than usual, so that together businesses spend as much as shops did.
    public double UsualPrice = 0.85;
    public double ExpensivePrice = 1.5;
    // And Extortion
    public double ExtortionPrice = 2.0;
    // What is asked on top of the Expensive price hurts this many times as much when there are enough other makers, and not at all when there are none
    public double Outrage = 3.0;
    // How much of the price still counts for a business that has only one maker to go to
    public double Alone = 0.35;
    private double _crowd = 1.0;
    // What a perfect product is worth compared with a useless one, and what asking more than the cheap price weighs
    public double LargeQuality = 2.0;
    public double SmallQuality = 1.4;
    public double LargeCost = 0.2;
    public double SmallCost = 0.4;
    // How much less a fully known maker suffers from asking more than Cheap
    public double NameHelps = 0.8;
    // Share of businesses that comes across a product without any marketing, and how far a fully known name replaces marketing
    public double Found = 0.05;
    public double NameHeard = 0.5;
    // How much the large ones differ in size and in their good and bad years. 0: all the same.
    public double Vary = 1.0;
    private const double Sizes = 0.8;        // from 0.45 to 2.2 times the usual size
    private const double LongYears = 0.4;    // growing or shrinking over several years
    private const double ShortYears = 0.2;   // a good or a bad year
    private const int Settling = 36;         // months until the customers of an older save have their real size
    // For tests: a product that the player got from another company comes without its customers
    public bool Bare = false;
    // How differently customers judge the same product
    public double Spread = 0.2;
    // Each year of age makes a product less attractive
    public double YearOlder = 0.04;
    // Before they have used a product, this much of their opinion comes from its maker's name instead of from what they can see. 0: they know everything.
    public double Promise = 0.5;
    // The quality they expect of a maker nobody knows, and of the most famous one
    public double HopeUnknown = 0.4;
    public double HopeFamous = 0.9;
    // How much a difference between what they expected and what they got weighs when the contract ends
    public double Regret = 4.0;
    // Differences this small go unnoticed
    public double Slack = 0.03;
    // What each point of disappointment costs the name, and the most that one product can cost
    public double Harm = 5.0;
    public double MostHarm = 0.75;
    // What each point above expectations brings, and the most that one product can bring
    public double Praise = 0.5;
    public double MostPraise = 0.1;
    // With fewer customers than this share of the market there is less talk
    public double Talk = 0.15;
    // The first contract for a product it has not used before lasts 1 to this many months. 0: as long as any other.
    public int Trial = 12;
    // Below this they do without
    public double Least = -0.15;

    private const int Tries = 5;

    public List<BusinessMarket> Markets = new List<BusinessMarket>();
    // What each product had sold when the mod last looked
    private Dictionary<uint, double> _seen = new Dictionary<uint, double>();
    private Dictionary<uint, double> _cut = new Dictionary<uint, double>();
    // Share of the market that ever signed for a product, and how much of the talk about it is done, from 0 to 1
    private Dictionary<uint, double> _signedUp = new Dictionary<uint, double>();
    private Dictionary<uint, double> _told = new Dictionary<uint, double>();
    private int _fell, _rose;
    private int _month = -1;
    private bool _loaded = false;
    // Different in every match, so that nobody knows beforehand who will grow
    private uint _seed = 0u;
    // The month from which the large customers of an older save go their own way. 0 when they always did.
    private int _start = 0;
    private double _taken, _paid;
    private int _signed, _stayed, _without, _skipped, _ended;
    private const double DesignerShare = 0.05;   // the game's own
    private int[] _modes = new int[CompanyPrices.Count];

    // One text each: the game's compiler stumbles over long lists in braces
    private static readonly string[] WholeTypes = "Human Resources Software|Enterprise Management|Business Intelligence|Groupware|Identity and Access Management|Integration Middleware|Network Management|IT Service Management".Split('|');
    private static readonly string[] Categories = "Database Software/Database Server|Database Software/Distributed Database|Version Control/Centralized Version Control|Version Control/Distributed Version Control|Developer Tools/Collaborative Development Platform|Accounting Software/Corporate Accounting|Accounting Software/Financial Consolidation|Customer Relationship Management/Sales CRM|Customer Relationship Management/Customer Service Platform|Project Management/Team Project Platform|Project Management/Portfolio Management|Document Management/Team Document Workspace|Document Management/Records Management|Backup and Recovery/Server Backup|Backup and Recovery/Disaster Recovery Platform|Virtualization Software/Server Virtualization|Virtualization Software/Container Platform|Build Automation/Continuous Integration Server|Build Automation/Delivery Platform|Software Testing/Test Automation Suite|Software Testing/Performance Testing Platform|Web Development Software/Web Application Platform".Split('|');

    private static readonly string[] Places = "Northfield|Harbour|Lakeside|Westbrook|Summit|Riverside|Union|Eastgate|Pioneer|Meridian|Oakridge|Crestview|Highland|Bayside|Stonebridge|Fairmont|Kingsway|Silverton|Ashford|Redwood|Granite|Sterling|Beacon|Milford|Cedar|Atlantic|Pacific|Central|Northern|Southgate".Split('|');
    private static readonly string[] Kinds = "Bank|Hospital|University|Insurance|Airlines|City Council|Retail|Logistics|Telecom|Energy|Motors|Media".Split('|');

    public static bool IsKind(SoftwareCategory category)
    {
        if (category == null || category.Parent == null || SupplyLedger.Instance == null || !SupplyLedger.Instance.Businesses.On) { return false; }
        string type = category.Parent.Name;
        return Array.IndexOf(WholeTypes, type) >= 0 || Array.IndexOf(Categories, type + "/" + category.Name) >= 0;
    }

    public static bool Buys(SoftwareProduct product)
    {
        return product != null && !product.IsMock && !product.InHouse && IsKind(product.Category);
    }

    public void Clear()
    {
        Markets.Clear();
        _seen.Clear();
        _cut.Clear();
        _signedUp.Clear();
        _told.Clear();
        _fell = _rose = 0;
        _month = -1;
        _loaded = false;
        _seed = 0u;
        _start = 0;
        _taken = _paid = 0.0;
        _signed = _stayed = _without = _skipped = _ended = 0;
        _modes = new int[CompanyPrices.Count];
    }

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        int contracts = 0;
        int all = 0;
        double yearly = 0.0;
        for (int i = 0; i < Markets.Count; i++)
        {
            yearly += Markets[i].Yearly();
            for (int j = 0; j < Markets[i].Customers.Count; j++)
            {
                all++;
                if (Markets[i].Customers[j].Product != 0u) { contracts++; }
            }
        }
        return "business markets " + Markets.Count + ", contracts " + contracts + " of " + all + ", yearly " + (yearly / 1e6).ToString("0.0", c) + "M, taken " + (_taken / 1e6).ToString("0.0", c) + "M, paid " + (_paid / 1e6).ToString("0.0", c)
            + "M, chose anew " + _signed + ", stayed " + _stayed + ", went without " + _without + ", ended early " + _ended + ", not taken " + _skipped
            + ", let down " + _fell + ", pleased " + _rose + NamesOfPlayer() + ", business prices " + _modes[CompanyPrices.Cheap] + " " + _modes[CompanyPrices.Normal] + " " + _modes[CompanyPrices.Expensive] + " " + _modes[CompanyPrices.Extortion];
    }

    // For tests
    private static string NamesOfPlayer()
    {
        Company player = GameSettings.Instance == null ? null : GameSettings.Instance.MyCompany;
        if (player == null) { return ""; }
        string text = "";
        for (int i = 0; i < player.Products.Count; i++)
        {
            SoftwareProduct p = player.Products[i];
            if (Buys(p)) { text += ", player name for " + p.ID + " " + SupplyLedger.Instance.Choice.Names.Of(player, p.Type).ToString("0.00", CultureInfo.InvariantCulture); }
        }
        return text;
    }

    private static int MonthOf(SDateTime time)
    {
        return time.Year * 12 + time.Month;
    }

    private static double Sales(SoftwareProduct product)
    {
        return product.Sum - product.LicenseSum;
    }

    private static uint Hash(string text)
    {
        unchecked
        {
            uint x = 2166136261u;
            for (int i = 0; i < text.Length; i++) { x = (x ^ text[i]) * 16777619u; }
            return x;
        }
    }

    // The same customer always has the same number, so its name and taste need not be saved
    private static uint Number(BusinessMarket market, BusinessCustomer customer)
    {
        return Hash(market.Type + "/" + market.Category) + (uint)customer.Index * 7919u;
    }

    public static string KindOf(BusinessMarket market, BusinessCustomer customer)
    {
        return Kinds[(int)((Hash(market.Type + "/" + market.Category) + (uint)customer.Index * 5u) % (uint)Kinds.Length)];
    }

    public static string NameOf(BusinessMarket market, BusinessCustomer customer)
    {
        return Places[(int)((Hash(market.Category) / 7u + (uint)customer.Index * 7u) % (uint)Places.Length)] + " " + KindOf(market, customer);
    }

    // Share of the market's money. The large ones divide their part by how big each of them is at the moment.
    public double Weight(BusinessMarket market, BusinessCustomer customer)
    {
        if (!customer.Large) { return (1.0 - LargeShare) / Smalls; }
        double sum = 0.0;
        for (int i = 0; i < market.Customers.Count; i++) { if (market.Customers[i].Large) { sum += Size(market, market.Customers[i]); } }
        return LargeShare * Size(market, customer) / sum;
    }

    // Times the usual size. In an older save everybody starts at 1, so nobody's contract jumps.
    private double Size(BusinessMarket market, BusinessCustomer customer)
    {
        if (Vary <= 0.0) { return 1.0; }
        if (_seed == 0u) { _seed = (uint)new System.Random().Next(1, int.MaxValue); }
        uint number = unchecked(Number(market, customer) ^ _seed);
        double settled = _start <= 0 ? 1.0 : Math.Max(0.0, Math.Min(1.0, (_month - _start) / (double)Settling));
        double size = settled * Sizes * (2.0 * PartChoice.Trait(number, 21u) - 1.0) + Course(number, _month);
        if (settled < 1.0) { size -= (1.0 - settled) * Course(number, _start); }
        return Math.Exp(Vary * size);
    }

    // How well it is doing: slow growth or decline, with better and worse years on top
    private static double Course(uint number, int month)
    {
        return LongYears * Wave(number, month, 48, 1000u) + ShortYears * Wave(number, month, 14, 5000u);
    }

    // Goes smoothly from one chance number between -1 and 1 to the next. Customers do not turn in the same month.
    private static double Wave(uint number, int month, int length, uint kind)
    {
        int at = Math.Max(0, month) + (int)(PartChoice.Trait(number, kind) * length);
        uint step = (uint)(at / length);
        double t = (at % length) / (double)length;
        t = t * t * (3.0 - 2.0 * t);
        double from = PartChoice.Trait(number, kind + 1u + step);
        double to = PartChoice.Trait(number, kind + 2u + step);
        return 2.0 * (from + (to - from) * t) - 1.0;
    }

    // What a contract brings in a year. The price is fixed; the market and the customer behind it still grow or shrink.
    public double YearlyOf(BusinessMarket market, BusinessCustomer customer)
    {
        return market.Yearly() * UsualPrice * Weight(market, customer) * customer.Price;
    }

    // Without false precision
    public static string Money(double amount)
    {
        double step = Math.Pow(10.0, Math.Max(0.0, Math.Floor(Math.Log10(Math.Max(1.0, amount))) - 2.0));
        return Utilities.Currency(Math.Round(amount / step) * step, true, false);
    }

    // How many small businesses one group stands for
    public int Firms(BusinessMarket market, SoftwareCategory category)
    {
        return (int)Math.Max(1.0, Math.Round(market.Yearly() * (1.0 - LargeShare) / Smalls / Math.Max(1.0, category.IdealPrice * 20.0)));
    }

    public BusinessMarket MarketOf(SoftwareCategory category)
    {
        if (category == null || category.Parent == null) { return null; }
        for (int i = 0; i < Markets.Count; i++) { if (Markets[i].Category == category.Name && Markets[i].Type == category.Parent.Name) { return Markets[i]; } }
        return null;
    }

    private BusinessMarket Open(SoftwareCategory category)
    {
        BusinessMarket market = MarketOf(category);
        if (market != null) { return market; }
        market = new BusinessMarket();
        market.Type = category.Parent.Name;
        market.Category = category.Name;
        for (int i = 0; i < Larges + Smalls; i++)
        {
            BusinessCustomer customer = new BusinessCustomer();
            customer.Index = i;
            customer.Large = i < Larges;
            market.Customers.Add(customer);
        }
        Markets.Add(market);
        return market;
    }

    private static double Loss(SoftwareProduct product, SoftwareProduct.LossType kind)
    {
        int i = (int)kind;
        return product.LossBreakdown == null || product.LossBreakdown.Length <= i ? 0.0 : product.LossBreakdown[i];
    }

    // An existing save: counting starts now, and everybody already has a contract with whoever sells to them today, so no maker loses a year of income
    public void Begin(MarketSimulation sim, SDateTime now, bool simulated)
    {
        if (!On) { return; }
        string kinds = "";
        foreach (SoftwareType type in sim.SoftwareTypes.Values)
        {
            foreach (SoftwareCategory category in type.Categories.Values) { if (IsKind(category)) { kinds += (kinds == "" ? "" : ", ") + category.Name; } }
        }
        Debug.Log("Supply Chain Contracts: sold to businesses: " + kinds);
        if (_loaded || simulated) { return; }
        _loaded = true;
        _month = MonthOf(now);
        _start = _month;
        Dictionary<BusinessMarket, List<SoftwareProduct>> sellers = new Dictionary<BusinessMarket, List<SoftwareProduct>>();
        List<SoftwareProduct> all = new List<SoftwareProduct>(sim.GetAllProducts(false));
        double keep = 1.0 - MarketSimulation.DistributionStandardCut;
        for (int i = 0; i < all.Count; i++)
        {
            if (!Buys(all[i])) { continue; }
            _seen[all[i].ID] = Sales(all[i]);
            _cut[all[i].ID] = Loss(all[i], SoftwareProduct.LossType.Distribution);
            if (Gone(all[i]) || all[i].LastMonthGross <= 0f || SDateTime.GetMonths(all[i].LastSale, now) > 2f) { continue; }
            BusinessMarket market = Open(all[i].Category);
            if (market.Months.Count == 0) { market.Months.Add(0.0); }
            market.Months[0] += all[i].LastMonthGross * keep;
            if (!sellers.ContainsKey(market)) { sellers[market] = new List<SoftwareProduct>(); }
            sellers[market].Add(all[i]);
        }
        foreach (KeyValuePair<BusinessMarket, List<SoftwareProduct>> s in sellers)
        {
            double sum = s.Key.Months[0] / keep;
            for (int i = 0; i < s.Key.Customers.Count; i++)
            {
                BusinessCustomer customer = s.Key.Customers[i];
                double place = (customer.Large ? (i + 0.5) / Larges : (i - Larges + 0.5) / Smalls) * sum;
                SoftwareProduct maker = null;
                for (int j = 0; j < s.Value.Count; j++)
                {
                    maker = s.Value[j];
                    place -= maker.LastMonthGross;
                    if (place <= 0.0) { break; }
                }
                customer.Product = maker.ID;
                // They keep paying what they pay today
                customer.Price = 1.0 / UsualPrice;
                customer.Maker = Hold.Who(maker.DevCompany);
                customer.Held = SupplyLedger.Instance.Choice.Habits.PerProduct;
                customer.Until = _month + 1 + (int)(PartChoice.Trait(Number(s.Key, customer), 11u) * (Months - 1));
                customer.Choices = 1;
            }
        }
    }

    // What was sold while the mod was not looking stays with whoever sold it
    public void StartCounting(MarketSimulation sim)
    {
        if (!On) { return; }
        foreach (SoftwareProduct product in sim.GetAllProducts(false))
        {
            if (!Buys(product)) { continue; }
            _seen[product.ID] = Sales(product);
            _cut[product.ID] = Loss(product, SoftwareProduct.LossType.Distribution);
        }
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
        value -= (Alone + (1.0 - Alone) * _crowd) * (customer.Large ? LargeCost : SmallCost) * (PriceFor(customer, maker, mode) - CheapPrice + (Outrage * _crowd - 1.0) * Math.Max(0.0, PriceFor(customer, maker, mode) - ExpensivePrice)) * (1.0 - NameHelps * rules.Names.Of(product.DevCompany, product.Type));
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
        return (product.ID != 0u && customer.Product == product.ID) || customer.Maker == Hold.Who(product.DevCompany) || PartChoice.Trait(number + 32452843u * (uint)look, product.ID + 7u) < heard;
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
                if (Bare && customer.Product != 0u && selling.ContainsKey(customer.Product) && selling[customer.Product].DevCompany.LocalPlayer && customer.Maker != Hold.Who(selling[customer.Product].DevCompany))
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
                customer.Until = month + (trial ? 1 + (int)(PartChoice.Trait(number + (uint)customer.Choices, 11u) * Trial) : fresh ? 1 + (int)(PartChoice.Trait(number + (uint)customer.Choices, 11u) * Months) : Months);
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
            SupplyLedger.Instance.News.Hear("customer", Newspaper.Section.Business, 0.3 + 0.5 * Press.Size(yearly * 10.0), best.DevCompany, old == null ? null : old.DevCompany, old == null ? name + " signs with " + best.DevCompany.Name : Press.Either(best.ID + (uint)name.Length, name + " signs with " + best.DevCompany.Name, best.DevCompany.Name + " wins " + name + " from " + old.DevCompany.Name),
                name + " will use " + best.Name + " from now on" + (old == null ? "" : " and leaves " + old.Name + " by " + old.DevCompany.Name) + ". Customers of this size spend about " + Money(yearly) + " a year on " + Press.Market(market.Type, market.Category) + ".");
            return;
        }
        string why = "";
        if (sad) { why = best == null ? ": it expected more, and does without for now" : ": it expected more and takes " + best.Name; }
        else if (best == null) { why = " and does without for now"; }
        else if (best.RealQuality > old.RealQuality + 0.05) { why = " for " + best.Name + ", which is better"; }
        else if (SDateTime.GetMonths(old.Release, best.Release) > 12f) { why = " for " + best.Name + ", which is newer"; }
        else { why = " for " + best.Name; }
        NotificationManager.AddNotification(new ProductDetailNotification(old, name + " leaves your " + old.Name + why, Icons.Name, NotificationManager.NotificationType.Warning, null));
    }

    // null when businesses do not buy this kind of product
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
        for (int m = 0; m < CompanyPrices.Count; m++) { f.Large[m] = m == CompanyPrices.NotForSale ? 0.0 : f.Yearly * LargeShare / Larges * (m == CompanyPrices.Cheap ? CheapPrice : (m == CompanyPrices.Expensive ? ExpensivePrice : (m == CompanyPrices.Extortion ? ExtortionPrice : 1.0))); }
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
                    if (Knows(number, customer, rivals[k], heard[k], choice) && Deals(number, choice, customer, rivals[k], theirs)) { best = Math.Max(best, Value(number, customer, choice, rivals[k], theirs, now, mostUsers)); }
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

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCBUS1");
        if (!_loaded) { return ""; }
        text.Append("\nT|").Append(_month);
        text.Append("\nV|").Append(_seed).Append('|').Append(_start);
        for (int i = 0; i < Markets.Count; i++)
        {
            BusinessMarket m = Markets[i];
            text.Append("\nM|").Append(m.Type).Append('|').Append(m.Category).Append('|').Append(m.ThisMonth.ToString("R", c));
            for (int j = 0; j < m.Months.Count; j++) { text.Append('|').Append(m.Months[j].ToString("R", c)); }
            for (int j = 0; j < m.Customers.Count; j++)
            {
                BusinessCustomer b = m.Customers[j];
                text.Append("\nC|").Append(b.Index).Append('|').Append(b.Large ? 1 : 0).Append('|').Append(b.Product).Append('|').Append(b.Maker).Append('|').Append(b.Mode).Append('|').Append(b.Price.ToString("R", c));
                text.Append('|').Append(b.Until).Append('|').Append(b.Held.ToString("R", c)).Append('|').Append(b.Choices).Append('|').Append(b.PaidTotal.ToString("R", c)).Append('|').Append(b.PaidThisMonth.ToString("R", c)).Append('|').Append(b.PaidLastMonth.ToString("R", c));
                text.Append('|').Append(b.Expected.ToString("R", c)).Append('|').Append(b.Left);
            }
        }
        foreach (KeyValuePair<uint, double> s in _signedUp)
        {
            double told;
            _told.TryGetValue(s.Key, out told);
            text.Append("\nR|").Append(s.Key).Append('|').Append(s.Value.ToString("R", c)).Append('|').Append(told.ToString("R", c));
        }
        foreach (KeyValuePair<string, double> d in SupplyLedger.Instance.Choice.Names.Doubts) { text.Append("\nD|").Append(d.Key).Append('|').Append(d.Value.ToString("R", c)); }
        foreach (KeyValuePair<uint, double> p in _seen)
        {
            double cut;
            _cut.TryGetValue(p.Key, out cut);
            text.Append("\nP|").Append(p.Key).Append('|').Append(p.Value.ToString("R", c)).Append('|').Append(cut.ToString("R", c));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        if (string.IsNullOrEmpty(text)) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCBUS1") { return; }
        BusinessMarket market = null;
        _start = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f[0] == "T") { _month = int.Parse(f[1], c); }
            else if (f[0] == "V")
            {
                _seed = uint.Parse(f[1], c);
                _start = int.Parse(f[2], c);
            }
            else if (f[0] == "M")
            {
                market = new BusinessMarket();
                market.Type = f[1];
                market.Category = f[2];
                market.ThisMonth = double.Parse(f[3], c);
                for (int j = 4; j < f.Length; j++) { market.Months.Add(double.Parse(f[j], c)); }
                Markets.Add(market);
            }
            else if (f[0] == "C" && market != null)
            {
                BusinessCustomer b = new BusinessCustomer();
                b.Index = int.Parse(f[1], c);
                b.Large = f[2] == "1";
                b.Product = uint.Parse(f[3], c);
                b.Maker = uint.Parse(f[4], c);
                b.Mode = int.Parse(f[5], c);
                b.Price = double.Parse(f[6], c);
                b.Until = int.Parse(f[7], c);
                b.Held = double.Parse(f[8], c);
                b.Choices = int.Parse(f[9], c);
                b.PaidTotal = double.Parse(f[10], c);
                b.PaidThisMonth = double.Parse(f[11], c);
                b.PaidLastMonth = double.Parse(f[12], c);
                if (f.Length > 14)
                {
                    b.Expected = double.Parse(f[13], c);
                    b.Left = uint.Parse(f[14], c);
                }
                market.Customers.Add(b);
            }
            else if (f[0] == "R")
            {
                _signedUp[uint.Parse(f[1], c)] = double.Parse(f[2], c);
                _told[uint.Parse(f[1], c)] = double.Parse(f[3], c);
            }
            else if (f[0] == "D") { SupplyLedger.Instance.Choice.Names.Doubts[f[1]] = double.Parse(f[2], c); }
            else if (f[0] == "P")
            {
                _seen[uint.Parse(f[1], c)] = double.Parse(f[2], c);
                _cut[uint.Parse(f[1], c)] = double.Parse(f[3], c);
            }
        }
        // From before they differed
        if (_start < 0) { _start = _month; }
        _loaded = true;
    }
}
