using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Business software is not bought in shops. What shops would have sold becomes the budget of businesses, and they buy through
// contracts at the Price for companies. The same rules count for the player and for all other companies.
public partial class BusinessCustomers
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
        bool kind;
        if (_kinds.TryGetValue(category, out kind)) { return kind; }
        string type = category.Parent.Name;
        kind = Array.IndexOf(WholeTypes, type) >= 0 || Array.IndexOf(Categories, type + "/" + category.Name) >= 0;
        _kinds[category] = kind;
        return kind;
    }

    // Asked for every product every day, and the answer never changes
    private static Dictionary<SoftwareCategory, bool> _kinds = new Dictionary<SoftwareCategory, bool>();

    public static bool Buys(SoftwareProduct product)
    {
        return product != null && !product.IsMock && !product.InHouse && IsKind(product.Category);
    }

    public void Clear()
    {
        _kinds.Clear();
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
        return "business markets " + Markets.Count + ", contracts " + contracts + " of " + all + ", yearly " + (yearly / 1e6).ToString("0.0", c) + "M, taken "
            + (_taken / 1e6).ToString("0.0", c) + "M, paid " + (_paid / 1e6).ToString("0.0", c)
            + "M, chose anew " + _signed + ", stayed " + _stayed + ", went without " + _without + ", ended early " + _ended + ", not taken " + _skipped
            + ", let down " + _fell + ", pleased " + _rose + NamesOfPlayer() + ", business prices " + _modes[CompanyPrices.Cheap] + " "
                + _modes[CompanyPrices.Normal] + " " + _modes[CompanyPrices.Expensive] + " " + _modes[CompanyPrices.Extortion];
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
}
