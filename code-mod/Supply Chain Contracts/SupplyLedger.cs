using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class SupplyLedger : ModBehaviour
{
    public static SupplyLedger Instance;

    public List<SupplyLink> Links = new List<SupplyLink>();
    public bool Running = false;
    // A plain field: the game's compiler rejects a property here
    public PartChoice Choice = new PartChoice();

    public ProductCosts Costs = new ProductCosts();
    // Batches of the player's computer parts
    public PartOrders Orders = new PartOrders();
    // Rich companies that go after what earns a lot
    public Copycats Copies = new Copycats();
    public MonopolyCourt Court = new MonopolyCourt();
    // Who buys business software, and their contracts
    public BusinessCustomers Businesses = new BusinessCustomers();
    // What distribution platforms are built on
    public Platforms Stores = new Platforms();
    // What the player agreed with publishers
    public Publishers Publishing = new Publishers();
    // Apps that only run on their maker's own systems
    public ConsumerHold Apps = new ConsumerHold();
    // What customers and buyers of the player's products ask of its servers
    public NetworkLoad Network = new NetworkLoad();

    // What gets into the newspaper
    public Press News = new Press();

    // Which products of the expansions need each other
    public ProductLinks Needs = new ProductLinks();

    private HashSet<string> _known = new HashSet<string>();
    private MarketSimulation _sim;
    // The match that all this belongs to, also while the mod is switched off
    private MarketSimulation _owner;
    // The last day that was counted, or -1 when that is not known
    private int _until = -1;
    private bool _hooked = false;
    // What projects in development agreed to pay
    public PartAgreements Agreements = new PartAgreements();
    // Free tools that communities make
    public OpenSource Community = new OpenSource();

    // Only while the game simulates the market before a new game
    private const double MostSeconds = 60.0;
    private bool _waiting = false;
    private bool _inMonth = false;
    private bool _failed = false;
    private float _patience = 0f;
    private int _month = -1;
    private int _startMonth = -1;
    private int _months = 0;
    // True on the game's own thread only. The simulation has another one.
    [ThreadStatic]
    private static bool _gameThread;
    private double _spent = 0.0;

    // Required product type -> name of the generic component it replaces
    private static string ComponentName(string partType)
    {
        if (partType == "Motherboard") { return "Mainboard"; }
        if (partType == "Computer Case") { return "Chassis"; }
        if (partType == "Graphics Card") { return "Graphics card"; }
        if (partType == "Power Supply") { return "Power supply"; }
        return partType;
    }

    public override void OnActivate()
    {
        Instance = this;
        if (_hooked) { return; }
        _hooked = true;
        // Not in any window: only for testing the balance
        Choice.Worth = Number("Worth", Choice.Worth);
        Choice.Effect = Number("Effect", Choice.Effect);
        Choice.Fame = Number("Fame", Choice.Fame);
        Choice.Focus = Number("Focus", Choice.Focus);
        Choice.Loyal = Number("Loyal", Choice.Loyal);
        Choice.Fit = Number("Fit", Choice.Fit);
        Choice.TopShare = Number("TopShare", Choice.TopShare);
        Choice.PriceRise = Number("PriceRise", Choice.PriceRise);
        Choice.Prices.CheapUnit = Number("CheapUnit", Choice.Prices.CheapUnit);
        Choice.Prices.ExpensiveUnit = Number("ExpensiveUnit", Choice.Prices.ExpensiveUnit);
        Choice.LookBack = (int)Number("LookBack", Choice.LookBack);
        Choice.YearBehind = Number("YearBehind", Choice.YearBehind);
        Choice.Survey = Number("Survey", 0.0) > 0.0;
        Choice.Habits.Feel = Number("Hold", Choice.Habits.Feel);
        Choice.Prices.ExtortionShare = Number("ExtortionShare", Choice.Prices.ExtortionShare);
        Choice.Prices.ExtortionExtra = Number("ExtortionExtra", Choice.Prices.ExtortionExtra);
        Choice.Prices.ExtortionUnit = Number("ExtortionUnit", Choice.Prices.ExtortionUnit);
        Choice.Raises = Number("Raises", 1.0) > 0.0;
        ProductCosts.Limit = Number("MostCommission", ProductCosts.Limit);
        Court.On = Number("Court", 1.0) > 0.0;
        Court.Auto = (int)Number("CourtPay", 0.0);
        Court.Share = Number("CourtShare", Court.Share);
        Court.Months = Number("CourtMonths", Court.Months);
        Court.Claim = Number("Claim", Court.Claim);
        Court.Refund = Number("Refund", Court.Refund);
        Choice.Crowded = Number("Crowded", Choice.Crowded);
        Choice.NameFeel = Number("NameFeel", Choice.NameFeel);
        Choice.Names.PerCustomer = Number("PerCustomer", Choice.Names.PerCustomer);
        Choice.Names.ForNormal = Number("ForNormal", Choice.Names.ForNormal);
        Choice.Names.ForExtortion = Number("ForExtortion", Choice.Names.ForExtortion);
        Choice.Names.ForExpensive = Number("ForExpensive", Choice.Names.ForExpensive);
        Choice.Names.Fixed = Number("Name", Choice.Names.Fixed);
        Choice.Prices.CheapTrust = Number("CheapTrust", Choice.Prices.CheapTrust);
        Choice.Thinkers = Number("Thinkers", 1.0) > 0.0;
        Choice.Names.Haggle = Number("Haggle", 0.0) > 0.0;
        Choice.AskMonths = Number("AskMonths", Choice.AskMonths);
        Choice.PriceFeel = Number("PriceFeel", Choice.PriceFeel);
        Choice.Prices.Usual = (int)Number("Price", 0.0);
        Choice.Prices.LaterMonths = (int)Number("LaterMonths", 0.0);
        Choice.Prices.Later = (int)Number("Later", 0.0);
        Orders.Auto = (int)Number("Orders", 0.0);
        Copies.On = Number("Copy", 1.0) > 0.0;
        Copies.Defence = Number("Defence", Copies.Defence);
        Copies.DefendAfter = Number("DefendAfter", Copies.DefendAfter);
        Copies.DefendFirst = Number("DefendFirst", 1.0) > 0.0;
        Copies.Comeback = Number("Comeback", Copies.Comeback);
        Copies.Nerve = Number("Nerve", Copies.Nerve);
        Copies.Years = Number("CopyYears", Copies.Years);
        Copies.Richest = (int)Number("Richest", Copies.Richest);
        Copies.Answers = Number("Answers", 1.0) > 0.0;
        Copies.Rush = Number("Rush", Copies.Rush);
        Copies.Quick = Number("Quick", 1.0) > 0.0;
        Copies.NewFor = (int)Number("NewFor", Copies.NewFor);
        Community.On = Number("Open", 1.0) > 0.0;
        Community.GapMonths = Number("OpenGap", Community.GapMonths);
        Community.Chance = Number("OpenChance", Community.Chance);
        Community.StartLevel = Number("OpenLevel", Community.StartLevel);
        Community.HighShare = Number("OpenShare", Community.HighShare);
        Community.Most = (int)Number("OpenMost", Community.Most);
        Community.GiveUp = (int)Number("OpenGiveUp", Community.GiveUp);
        Businesses.On = Number("Business", 1.0) > 0.0;
        Businesses.Months = (int)Number("BusMonths", Businesses.Months);
        Businesses.LargeShare = Number("BusLarge", Businesses.LargeShare);
        Businesses.Vary = Number("BusVary", Businesses.Vary);
        Businesses.CheapPrice = Number("BusCheap", Businesses.CheapPrice);
        Businesses.ExpensivePrice = Number("BusExpensive", Businesses.ExpensivePrice);
        Businesses.Alone = Number("BusAlone", Businesses.Alone);
        Businesses.Outrage = Number("BusOutrage", Businesses.Outrage);
        Businesses.ExtortionPrice = Number("BusExtortion", Businesses.ExtortionPrice);
        Businesses.LargeQuality = Number("BusLargeQuality", Businesses.LargeQuality);
        Businesses.SmallQuality = Number("BusSmallQuality", Businesses.SmallQuality);
        Businesses.LargeCost = Number("BusLargeCost", Businesses.LargeCost);
        Businesses.SmallCost = Number("BusSmallCost", Businesses.SmallCost);
        Businesses.Spread = Number("BusSpread", Businesses.Spread);
        Businesses.YearOlder = Number("BusOlder", Businesses.YearOlder);
        Businesses.Promise = Number("BusPromise", Businesses.Promise);
        Businesses.HopeUnknown = Number("BusHopeUnknown", Businesses.HopeUnknown);
        Businesses.HopeFamous = Number("BusHopeFamous", Businesses.HopeFamous);
        Businesses.Regret = Number("BusRegret", Businesses.Regret);
        Businesses.Harm = Number("BusHarm", Businesses.Harm);
        Businesses.Praise = Number("BusPraise", Businesses.Praise);
        Businesses.MostPraise = Number("BusMostPraise", Businesses.MostPraise);
        Businesses.MostHarm = Number("BusMostHarm", Businesses.MostHarm);
        Businesses.Slack = Number("BusSlack", Businesses.Slack);
        Businesses.Talk = Number("BusTalk", Businesses.Talk);
        Businesses.Trial = (int)Number("BusTrial", Businesses.Trial);
        Businesses.Least = Number("BusLeast", Businesses.Least);
        Businesses.NameHelps = Number("BusName", Businesses.NameHelps);
        Businesses.UsualPrice = Number("BusUsual", Businesses.UsualPrice);
        Businesses.Found = Number("BusFound", Businesses.Found);
        Businesses.Bare = Number("BusBare", 0.0) > 0.0;
        Businesses.NameHeard = Number("BusHeard", Businesses.NameHeard);
        Stores.On = Number("Platforms", 1.0) > 0.0;
        DigitalShift.On = Number("Digital", 1.0) > 0.0;
        Publishers.On = Number("Publishers", 1.0) > 0.0;
        Apps.On = Number("Exclusive", 1.0) > 0.0;
        Apps.Others = Number("ExclusiveOthers", 1.0) > 0.0;
        Apps.Follow = Number("Follow", Apps.Follow);
        Apps.Keep = Number("Keep", Apps.Keep);
        Apps.MostGain = Number("MostGain", Apps.MostGain);
        Apps.Tired = Number("Tired", Apps.Tired);
        Apps.Rest = Number("Rest", Apps.Rest);
        Apps.Believers = Number("Believers", Apps.Believers);
        Apps.Belief = Number("Belief", Apps.Belief);
        Apps.Renew = Number("Renew", Apps.Renew);
        Apps.Grip = Number("Grip", Apps.Grip);
        Apps.Tell = Number("HoldLog", 0.0) > 0.0;
        Network.On = Number("Network", 1.0) > 0.0;
        Network.Bought = Number("NetBought", 0.0) > 0.0;
        Network.Inside = Number("NetInside", Network.Inside);
        Network.Business = Number("NetBusiness", Network.Business);
        Needs.On = Number("Links", 1.0) > 0.0;
        Needs.Parts.On = Number("Hardware", 1.0) > 0.0;
        Needs.Start();
        Publishers.AddCondition();
        MonopolyCourt.AddTexts();
        GameSettings.GameReady += OnGameReady;
        GameSettings.OnQuit += OnGameQuit;
        TimeOfDay.OnDayPassed += OnDay;
        TimeOfDay.OnMonthPassed += OnMonth;
        GameSettings game = GameSettings.Instance;
        MarketSimulation sim = game == null ? null : game.simulation;
        // Another match than when the mod was switched off. The game did not hand over what is in its save.
        if (sim != _owner)
        {
            Deserialize(sim == null || game.ModData == null ? null : game.ModData.Get<WriteDictionary>(ParentMod.Meta.Name, null), GameReader.LoadMode.Full);
            // Nobody knows since when the mod was off
            if (sim != null && _until < 0) { _until = 0; }
        }
        if (sim != null) { OnGameReady(null, null); }
    }

    private double Number(string name, double usual)
    {
        double value;
        string text = LoadSetting(name, "");
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : usual;
    }

    public override void OnDeactivate()
    {
        if (!_hooked) { return; }
        _hooked = false;
        GameSettings.GameReady -= OnGameReady;
        GameSettings.OnQuit -= OnGameQuit;
        TimeOfDay.OnDayPassed -= OnDay;
        TimeOfDay.OnMonthPassed -= OnMonth;
        Needs.Stop();
        Copies.Stop(_sim);
        StopRunning();
        Publishers.RemoveCondition();
    }

    // Months since the match began or was loaded
    private int _played = 0;

    private void StopRunning()
    {
        StopWaiting();
        Network.Restore();
        Stores.Stop();
        DigitalShift.Stop();
        if (_sim != null) { _sim.OnProductReleased -= OnReleased; }
        _sim = null;
        Running = false;
    }

    private void Clear()
    {
        _owner = null;
        _until = -1;
        Links.Clear();
        _known.Clear();
        Costs.Clear();
        Choice.Names.Forget();
        Choice.Prices.Clear();
        Choice.ForgetThoughts();
        Choice.Habits.Clear();
        Court.Clear();
        Orders.Clear();
        Businesses.Clear();
        Network.Clear();
        Stores.Clear();
        Publishing.Clear();
        Apps.Clear();
        Copies.Clear();
        Agreements.Clear();
        Community.Clear();
        News.Clear();
        Choice.Names.Goodwill.Clear();
        Choice.Names.Doubts.Clear();
        Choice.UsualGap = PartChoice.StartGap;
        if (OwnProjects.Instance != null) { OwnProjects.Instance.Clear(); }
        if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Clear(); }
        if (Leaders.Instance != null) { Leaders.Instance.Clear(); }
    }

    private void OnGameQuit(object sender, EventArgs e)
    {
        StopRunning();
        Clear();
    }

    // For a new game this comes twice: before the game simulates the years before the start, and after that
    private void OnGameReady(object sender, EventArgs e)
    {
        StopRunning();
        if (IsStarting(GameSettings.Instance)) { Wait(); }
        else { Begin(); }
    }

    private static bool IsStarting(GameSettings game)
    {
        if (game.PreSimActive) { return true; }
        if (game.PreSimFinished) { return false; }
        foreach (SoftwareProduct any in game.simulation.GetAllProducts(true)) { return false; }
        return true;
    }

    // The market of a new game is about to be simulated, or it has just begun
    private void Wait()
    {
        Clear();
        _waiting = true;
        _patience = 10f;
        _sim = GameSettings.Instance.simulation;
        _owner = _sim;
        _month = -1;
        _startMonth = -1;
        _gameThread = true;
        _months = 0;
        _failed = false;
        _spent = 0.0;
        if (Number("Presim", 1.0) <= 0.0 || _sim.Random is MarketStart) { return; }
        MarketStart random = new MarketStart();
        random.Inner = _sim.Random;
        random.Ledger = this;
        _sim.Random = random;
    }

    private void StopWaiting()
    {
        _waiting = false;
        if (_sim == null) { return; }
        MarketStart random = _sim.Random as MarketStart;
        if (random != null) { _sim.Random = random.Inner; }
    }

    private void Update()
    {
        GameSettings game = GameSettings.Instance;
        if (!_hooked || game == null || game.simulation == null) { return; }
        Needs.OnFrame();
        if (Running)
        {
            Stores.OnFrame();
            Publishing.OnFrame();
            Network.OnFrame(this, _sim);
            Copies.OnFrame(_sim);
        }
        if (!_waiting)
        {
            if (_sim == null && !Running && game.PreSimActive) { Wait(); }
            return;
        }
        if (game.PreSimActive || game.PreSimFinished) { return; }
        // Nothing is being simulated after all
        _patience -= Time.unscaledDeltaTime;
        if (_patience > 0f) { return; }
        StopRunning();
        Begin();
    }

    // Only the simulation's own thread may go on, so nothing else touches the market in the meantime
    public void OnDraw()
    {
        GameSettings game = GameSettings.Instance;
        if (!_waiting || _gameThread || _inMonth || _failed || game == null || !game.PreSimActive) { return; }
        SDateTime now = SDateTime.Now();
        int month = now.Year * 12 + now.Month;
        if (month == _month || month == _startMonth) { return; }
        // Between two months the clock shows the first day of the game. The first date seen can be that one.
        bool first = _month < 0;
        if (!first && month > _month + 6)
        {
            _startMonth = month;
            return;
        }
        if (month < _month) { _startMonth = _month; }
        _month = month;
        if (first) { return; }
        _inMonth = true;
        DateTime began = DateTime.Now;
        // A mistake here must not end the game's own simulation
        try { SimulatedMonth(now); }
        catch (Exception problem)
        {
            _failed = true;
            Debug.Log("Supply Chain Contracts: stopped before the start: " + problem);
        }
        _spent += (DateTime.Now - began).TotalSeconds;
        // Starting a game must not take forever: the rest is agreed when it begins
        if (_spent > MostSeconds) { _failed = true; }
        _inMonth = false;
        // The player left the game in the meantime
        if (!_waiting) { Clear(); }
    }

    // The same as in a real game, once a month: parts, prices, deals and payments.
    // Without the rich companies that copy others: they change what a company makes, and the simulation may be reading that right now.
    private void SimulatedMonth(SDateTime now)
    {
        if (_months == 0) { Choice.Start(_sim); }
        _months++;
        List<SoftwareProduct> released = Choice.Released();
        for (int i = 0; i < released.Count; i++) { OnReleased(null, released[i]); }
        Choice.OnDay(now);
        Agreements.OnDay(Choice, now, true);
        TurnMonth();
        Businesses.Settle(_sim, now, 1.0);
        Pay(now);
    }

    private void Begin()
    {
        int simulated = _months;
        if (simulated > 0) { Debug.Log("Supply Chain Contracts: before the start " + simulated + " months, " + Links.Count + " links, " + _spent.ToString("0.0", CultureInfo.InvariantCulture) + " s" + (_failed ? ", stopped early" : "") + ", " + Choice.Summary()); }
        _months = 0;
        _sim = GameSettings.Instance.simulation;
        _owner = _sim;
        // The match went on without the mod: switched off, stopped for other players, or saved in between
        bool gap = _until >= 0 && _until != Today();
        Orders.Begin();
        // Products released before the mod was watching. Counting starts now: no back pay.
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(true));
        for (int i = 0; i < all.Count; i++) { AddFromTools(all[i], true); }
        int freed = FreeUpdateTools();
        if (gap || simulated > 0 && _failed) { StartCounting(); }
        if (simulated > 0) { Choice.ForgetThoughts(); }
        _sim.OnProductReleased += OnReleased;
        if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Usual = (int)Number("Supply", 0.0); }
        Choice.Start(_sim);
        Businesses.Begin(_sim, SDateTime.Now(), simulated > 0);
        DigitalShift.Begin();
        Stores.Begin(_sim, SDateTime.Now(), Choice);
        Publishing.Begin();
        if (gap)
        {
            Businesses.StartCounting(_sim);
            Publishing.StartCounting();
            Copies.StartCounting();
        }
        _until = Today();
        Apps.Begin(_sim);
        if (OwnProjects.Instance != null) { OwnProjects.Instance.Begin(GameSettings.Instance.MyCompany); }
        MonopolyCourt.AddTexts();
        Costs.Begin(Links);
        Running = true;
        _played = 0;
        Choice.Prices.Usual = Choice.Prices.LaterMonths > 0 ? (int)Number("Price", 0.0) : Choice.Prices.Usual;
        int late = AgreeLate();
        Agreements.OnDay(Choice, SDateTime.Now(), false);
        if (!OtherPlayers()) { Network.OnDay(this, _sim); }
        Debug.Log("Supply Chain Contracts: watching " + Links.Count + " links, " + late + " agreed late, " + freed + " from updates made free" + (gap ? ", counting again after a time without the mod" : ""));
    }

    // An update only costs the licence of its tools: the parts agreed at the release stay the only ones that are paid.
    // Older versions took a tool from an update for one of a product from before the mod, and let it ask its price as well.
    // The part from the release always comes first in the list. What was paid stays paid.
    private int FreeUpdateTools()
    {
        HashSet<string> first = new HashSet<string>();
        int done = 0;
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            if (first.Add(link.BuyerID + ":" + link.PartType)) { continue; }
            if (link.Agreed && link.UnitPrice <= 0f && link.Share <= 0.0) { continue; }
            // The game's own companies do not choose tools for an update
            SoftwareProduct buyer = Find(link.BuyerID);
            Company maker = buyer == null ? null : buyer.DevCompany;
            if (maker == null || !(maker.IsLocalPlayer || maker.IsPlayerOwned(true))) { continue; }
            link.Agreed = true;
            link.BasePrice = 0f;
            link.UnitPrice = 0f;
            link.Share = 0.0;
            done++;
        }
        return done;
    }

    private bool HasLink(uint buyer, string partType)
    {
        for (int i = 0; i < Links.Count; i++) { if (Links[i].BuyerID == buyer && Links[i].PartType == partType) { return true; } }
        return false;
    }

    private static int Today()
    {
        SDateTime now = SDateTime.Now();
        return (now.Year * 12 + now.Month) * 100 + now.Day;
    }

    // What was sold while the mod was not looking stays unpaid
    private void StartCounting()
    {
        for (int i = 0; i < Links.Count; i++)
        {
            SoftwareProduct buyer = Find(Links[i].BuyerID);
            if (buyer == null) { continue; }
            Links[i].LastUnits = buyer.UnitSum;
            Links[i].LastSales = Sales(buyer);
        }
    }

    // Products that are already out but never made a deal, from before the mod or because an older version lost it. They pay from now on.
    private int AgreeLate()
    {
        Choice.Names.Forget();
        Dictionary<uint, int> parts = new Dictionary<uint, int>();
        for (int i = 0; i < Links.Count; i++)
        {
            int n;
            parts.TryGetValue(Links[i].BuyerID, out n);
            parts[Links[i].BuyerID] = n + 1;
        }
        int done = 0;
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink link = Links[i];
            if (link.Agreed) { continue; }
            link.Agreed = true;
            SoftwareProduct buyer = Find(link.BuyerID);
            SoftwareProduct part = Find(link.PartID);
            if (buyer == null || part == null || part.Type == null || buyer.DevCompany == null) { continue; }
            float standard = PartPrice(buyer.Category, link.PartType);
            PartTerms terms = Choice.LateTerms(part, buyer.DevCompany, buyer.DevStart, standard, parts[link.BuyerID]);
            link.BasePrice = standard;
            link.UnitPrice = Orders.AgreedPrice(buyer.ID, part.ID, (float)(standard * terms.Price));
            link.Share = terms.Share;
            link.LastUnits = buyer.UnitSum;
            link.LastSales = Sales(buyer);
            done++;
        }
        return done;
    }

    private void OnReleased(object sender, SoftwareProduct product)
    {
        if (product == null || product.IsMock) { return; }
        Dictionary<string, SoftwareProduct> needs = FindNeeds(product);
        if (needs == null)
        {
            AddFromTools(product, false);
            return;
        }
        // Includes the maker's own parts, which the game itself does not record
        foreach (KeyValuePair<string, SoftwareProduct> need in needs) { AddLink(product, need.Value, 0u, needs.Count, true); }
    }

    private Dictionary<string, SoftwareProduct> FindNeeds(SoftwareProduct product)
    {
        SimulatedCompany ai = product.DevCompany as SimulatedCompany;
        if (ai != null)
        {
            SimulatedCompany.ProductPrototype project = Choice.ProjectOf(product);
            if (project != null) { return project.Needs; }
        }
        if (product.DevCompany != null && product.DevCompany.WorkItems != null)
        {
            foreach (WorkItem work in product.DevCompany.WorkItems)
            {
                SoftwareWorkItem software = work as SoftwareWorkItem;
                if (software != null && software.SWID.HasValue && software.SWID.Value == product.ID) { return software.Needs; }
            }
        }
        return null;
    }

    private void AddFromTools(SoftwareProduct product, bool old)
    {
        if (product == null || product.IsMock) { return; }
        List<SoftwareProduct> tools = new List<SoftwareProduct>();
        foreach (ValueTuple<SoftwareProduct, float> tool in product.GetTools()) { tools.Add(tool.Item1); }
        for (int i = 0; i < tools.Count; i++) { AddLink(product, tools[i], product.UnitSum, tools.Count, !old); }
    }

    private void AddLink(SoftwareProduct buyer, SoftwareProduct part, uint unitsSoFar, int parts, bool agree)
    {
        if (part != null && part.IsMock && part.MockSucceeded != null) { part = part.MockSucceeded; }
        if (part == null || part.Type == null || !Requires(buyer.Features, part.Type.Name)) { return; }
        if (_known.Contains(buyer.ID + ":" + part.ID)) { return; }
        // The game keeps the tools of updates in the same list. A product from before the mod keeps the first of each kind, the one from its release.
        if (!agree && HasLink(buyer.ID, part.Type.Name)) { return; }
        _known.Add(buyer.ID + ":" + part.ID);
        SupplyLink link = new SupplyLink();
        link.BuyerID = buyer.ID;
        link.PartID = part.ID;
        link.PartType = part.Type.Name;
        float standard = PartPrice(buyer.Category, part.Type.Name);
        link.UnitPrice = standard;
        link.LastUnits = unitsSoFar;
        // Before a new game the release is noticed a month late, so the first sales still have to be counted
        link.LastSales = unitsSoFar == 0u ? 0.0 : Sales(buyer);
        PartAgreement deal = Agreements.Find(buyer.ID, part.ID);
        if (deal == null && agree) { deal = Agreements.Agree(Choice, buyer.ID, part, buyer.DevCompany, buyer.DevStart, buyer.Category, parts); }
        if (deal != null)
        {
            link.Agreed = true;
            link.BasePrice = deal.BasePrice;
            link.UnitPrice = Orders.AgreedPrice(buyer.ID, part.ID, deal.UnitPrice);
            link.Share = deal.Share;
        }
        // Units from before the mod was watching cost the standard price
        link.Spent = (double)unitsSoFar * standard;
        Links.Add(link);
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

    // Multiplayer is not supported: every player's game would pay. The game's network classes are closed to mods.
    private bool OtherPlayers()
    {
        foreach (Company company in _sim.GetAllCompanies())
        {
            if (company.Player && !company.LocalPlayer) { return true; }
        }
        return false;
    }

    // Old products nobody owns any more, and what communities make. Free for everyone.
    public static bool IsFree(SoftwareProduct product)
    {
        return product != null && product.DevCompany != null && product.DevCompany == GameSettings.Instance.simulation.PublicDomain;
    }

    public static SoftwareProduct Find(uint id)
    {
        return GameSettings.Instance.simulation.GetProduct(id, false, true, false);
    }

    private void OnDay(object sender, EventArgs e)
    {
        if (!Running) { return; }
        if (OtherPlayers())
        {
            Copies.Stop(_sim);
            StopRunning();
            return;
        }
        _until = Today();
        SDateTime now = SDateTime.Now();
        Choice.OnDay(now);
        Copies.OnDay(_sim, now);
        // Before the agreements, which forget a project once it is finished
        Stores.OnDay(_sim, now, Choice);
        Agreements.OnDay(Choice, now, false);
        // First what customers paid, because the makers of tools get a share of it
        Businesses.Settle(_sim, now, 1.0 / Math.Max(1, GameSettings.DaysPerMonth));
        Pay(now);
        Orders.OnDay(now, Links);
        Publishing.OnDay(now);
        Costs.OnDay(Links);
        Apps.OnDay(_sim, now);
        Network.OnDay(this, _sim);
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
        if (extra < 0.0 && buyer.DevCompany.IsLocalPlayer && (buyer.LossBreakdown == null || buyer.LossBreakdown.Length <= copies || buyer.LossBreakdown[copies] < -extra)) { return; }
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

    private void OnMonth(object sender, EventArgs e)
    {
        if (_waiting) { return; }
        TurnMonth();
        if (Running)
        {
            _played++;
            Choice.Prices.ChangeLater(_played, Choice.AllProducts(), Choice.Names);
            Stores.OnMonth();
            Publishing.OnMonth(SDateTime.Now());
            Costs.OnMonth(Links);
            Choice.OnMonth();
            Orders.OnMonth(SDateTime.Now(), Links);
            Copies.OnMonth(_sim, SDateTime.Now(), Links);
            Court.OnMonth(_sim, SDateTime.Now(), Links, Choice);
            Community.OnMonth(_sim, SDateTime.Now(), Choice);
            if (Leaders.Instance != null) { Leaders.Instance.OnMonth(SDateTime.Now()); }
            News.OnMonth(SDateTime.Now());
        }
    }

    // Saved as one text, so a save still loads if the mod is removed.
    // Company is what the game uses to move a company to another building. Building is only a building, without a company in it.
    public override void Serialize(WriteDictionary data, GameReader.LoadMode mode)
    {
        if (mode == GameReader.LoadMode.Building) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCLINKS1");
        for (int i = 0; i < Links.Count; i++)
        {
            SupplyLink l = Links[i];
            text.Append('\n').Append(l.BuyerID).Append('|').Append(l.PartID).Append('|').Append(l.PartType);
            text.Append('|').Append(l.UnitPrice.ToString("R", c)).Append('|').Append(l.LastUnits);
            text.Append('|').Append(l.PaidTotal.ToString("R", c)).Append('|').Append(l.PaidThisMonth.ToString("R", c));
            text.Append('|').Append(l.PaidLastMonth.ToString("R", c)).Append('|').Append(l.FreeUnits.ToString("R", c));
            text.Append('|').Append(l.BasePrice.ToString("R", c)).Append('|').Append(l.Share.ToString("R", c)).Append('|').Append(l.LastSales.ToString("R", c)).Append('|').Append(l.Spent.ToString("R", c)).Append('|').Append(l.Agreed ? 1 : 0);
        }
        data["Links"] = text.ToString();
        data["Agreements"] = Agreements.Save();
        data["Community"] = Community.Save(Choice.Names);
        data["Costs"] = Costs.Save();
        data["Prices"] = Choice.Prices.Save();
        data["Hold"] = Choice.Habits.Save();
        data["Court"] = Court.Save();
        data["Orders"] = Orders.Save();
        data["Copies"] = Copies.Save();
        data["Business"] = Businesses.Save();
        data["Platforms"] = Stores.Save();
        data["Publishers"] = Publishing.Save();
        data["Apps"] = Apps.Save();
        data["Thoughts"] = Choice.SaveThoughts();
        data["News"] = News.Save();
        data["Until"] = (Running ? Today() : _until).ToString(c);
        data["UsualGap"] = Choice.UsualGap.ToString("R", c);
        if (SubsidiarySupply.Instance != null) { data["Supply"] = SubsidiarySupply.Instance.Save(); }
        if (Leaders.Instance != null) { data["Leaders"] = Leaders.Instance.Save(); }
        if (OwnProjects.Instance != null && OwnProjects.Instance.Loaded)
        {
            StringBuilder done = new StringBuilder();
            foreach (uint id in OwnProjects.Instance.Done) { done.Append(id).Append('|'); }
            data["OwnDone"] = "SC1|" + done;
            data["OwnParts"] = OwnProjects.Instance.SaveQuality();
        }
        if (Running) { Debug.Log("Supply Chain Contracts: " + Choice.Summary() + ", " + Orders.Summary() + ", " + Copies.Summary() + ", " + Community.Summary() + ", " + Court.Summary() + ", " + Businesses.Summary() + ", " + Stores.Summary() + ", " + Publishing.Summary() + ", " + Costs.Summary(Links) + ", " + Apps.Summary() + ", " + Network.Summary() + ", " + News.Summary()); }
        // After the summary, which shows the figures of the running game
        Network.Pause();
        Copies.Pause(_sim);
    }

    public override void Deserialize(WriteDictionary data, GameReader.LoadMode mode)
    {
        if (mode == GameReader.LoadMode.Building) { return; }
        Clear();
        if (data == null) { return; }
        double gap;
        if (double.TryParse(data.Get<string>("UsualGap", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out gap)) { Choice.UsualGap = gap; }
        int until;
        if (int.TryParse(data.Get<string>("Until", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out until)) { _until = until; }
        Choice.LoadThoughts(data.Get<string>("Thoughts", ""));
        News.Load(data.Get<string>("News", ""));
        if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Load(data.Get<string>("Supply", "")); }
        if (Leaders.Instance != null) { Leaders.Instance.Load(data.Get<string>("Leaders", "")); }
        Costs.Load(data.Get<string>("Costs", ""));
        Choice.Prices.Load(data.Get<string>("Prices", ""));
        Choice.Habits.Load(data.Get<string>("Hold", ""));
        Court.Load(data.Get<string>("Court", ""));
        Orders.Load(data.Get<string>("Orders", ""));
        Copies.Load(data.Get<string>("Copies", ""));
        Businesses.Load(data.Get<string>("Business", ""));
        Stores.Load(data.Get<string>("Platforms", ""));
        Publishing.Load(data.Get<string>("Publishers", ""));
        Apps.Load(data.Get<string>("Apps", ""));
        Agreements.Load(data.Get<string>("Agreements", ""));
        Community.Load(data.Get<string>("Community", ""), Choice.Names);
        string own = data.Get<string>("OwnDone", "");
        if (own.StartsWith("SC1|") && OwnProjects.Instance != null)
        {
            string[] ids = own.Split('|');
            uint id;
            for (int i = 1; i < ids.Length; i++) { if (uint.TryParse(ids[i], out id)) { OwnProjects.Instance.Done.Add(id); } }
            OwnProjects.Instance.Loaded = true;
        }
        if (OwnProjects.Instance != null) { OwnProjects.Instance.LoadQuality(data.Get<string>("OwnParts", "")); }
        string text = data.Get<string>("Links", "");
        if (string.IsNullOrEmpty(text)) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f.Length < 9) { continue; }
            SupplyLink l = new SupplyLink();
            l.BuyerID = uint.Parse(f[0], c);
            l.PartID = uint.Parse(f[1], c);
            l.PartType = f[2];
            l.UnitPrice = float.Parse(f[3], c);
            l.LastUnits = uint.Parse(f[4], c);
            l.PaidTotal = double.Parse(f[5], c);
            l.PaidThisMonth = double.Parse(f[6], c);
            l.PaidLastMonth = double.Parse(f[7], c);
            l.FreeUnits = double.Parse(f[8], c);
            // Saves from before prices followed quality have nine fields
            if (f.Length >= 12)
            {
                l.BasePrice = float.Parse(f[9], c);
                l.Share = double.Parse(f[10], c);
                l.LastSales = double.Parse(f[11], c);
            }
            if (f.Length >= 13) { l.Spent = double.Parse(f[12], c); }
            else
            {
                // Saves from before costs were counted: work it out from the units
                double paid = l.Share <= 0.0 && l.UnitPrice > 0f ? l.PaidTotal / l.UnitPrice : 0.0;
                l.Spent = l.PaidTotal + l.FreeUnits * UnitCost(l, false, true) + Math.Max(0.0, l.LastUnits - l.FreeUnits - paid) * Standard(l);
            }
            // Older saves do not say so: whoever pays something has a deal
            l.Agreed = f.Length >= 14 ? f[13] == "1" : l.BasePrice > 0f || l.Share > 0.0;
            if (_known.Add(l.BuyerID + ":" + l.PartID)) { Links.Add(l); }
        }
    }
}
