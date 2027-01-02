using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Whoever uses the player's product needs its servers too: large businesses with a contract, and the users of what other companies built on it.
// The game multiplies a product's active users by what one user needs. Active users also decide sales and support, so they stay as they are:
// what one user needs goes up instead. Every window, server and bill of the game then follows by itself.
public class NetworkLoad
{
    public bool On = true;
    // How much of the network a user of a product built on it needs, compared with a user of the product itself
    public double Inside = 0.25;
    // The same for the people at a large business
    public double Business = 0.5;

    // For tests: products that the player got from another company count as well
    public bool Bought = false;

    // An old product can have no users of its own left. The game would then switch its servers off, while others still depend on it.
    private const int FewestUsers = 100;

    // What the game itself asks for one user, for each product that was changed
    private Dictionary<uint, float> _usual = new Dictionary<uint, float>();
    private Dictionary<uint, double> _inside = new Dictionary<uint, double>();
    private Dictionary<uint, double> _business = new Dictionary<uint, double>();
    private bool _paused = false;

    public void Clear()
    {
        _usual.Clear();
        _inside.Clear();
        _business.Clear();
        _paused = false;
    }

    private static double Of(Dictionary<uint, double> all, uint id)
    {
        double value;
        return all.TryGetValue(id, out value) ? value : 0.0;
    }

    private static void Add(Dictionary<uint, double> all, uint id, double more)
    {
        if (more > 0.0) { all[id] = Of(all, id) + more; }
    }

    private float Usual(SoftwareProduct product)
    {
        float usual;
        return _usual.TryGetValue(product.ID, out usual) ? usual : product.ServerReq;
    }

    // The game lets a company host only what it made itself, not what it bought. Stores have their own rules for traffic.
    private bool Counts(SoftwareProduct product)
    {
        return IsOwn(product) && (Bought || product.InventorID == product.DevCompany.ID) && Usual(product) > 0f && !Platforms.IsPlatform(product.Type);
    }

    // Company.LocalPlayer alone is true for the other companies too
    private static bool IsOwn(SoftwareProduct product)
    {
        return product != null && !product.IsMock && product.DevCompany != null && product.DevCompany.IsLocalPlayer;
    }

    // How many people at this customer work with the product. It follows the size of the customer, not the price it agreed on.
    public static double People(BusinessCustomers all, BusinessMarket market, BusinessCustomer customer, SoftwareProduct product)
    {
        double price = product.Price > 0f ? product.Price : product.Category.IdealPrice;
        if (price <= 0.0) { return 0.0; }
        double copies = market.Yearly() * all.Weight(market, customer) / price;
        // A copy is used for as long as the contract lasts. A subscription is paid again every month.
        return copies * (product.SubscriptionBased ? 1.0 : all.Months) / 12.0;
    }

    private void Count(SupplyLedger ledger)
    {
        _inside.Clear();
        _business.Clear();
        for (int i = 0; i < ledger.Links.Count; i++)
        {
            SoftwareProduct part = SupplyLedger.Find(ledger.Links[i].PartID);
            if (Counts(part)) { AddBuyer(part, SupplyLedger.Find(ledger.Links[i].BuyerID)); }
        }
        List<SupplyLink> stores = ledger.Stores.Links;
        for (int i = 0; i < stores.Count; i++)
        {
            if (!stores[i].Agreed) { continue; }
            SoftwareProduct part = SupplyLedger.Find(stores[i].PartID);
            if (Counts(part)) { AddBuyer(part, Platforms.SoftwareOf(stores[i].BuyerID)); }
        }
        if (!ledger.Businesses.On) { return; }
        List<BusinessMarket> markets = ledger.Businesses.Markets;
        for (int i = 0; i < markets.Count; i++)
        {
            for (int j = 0; j < markets[i].Customers.Count; j++)
            {
                BusinessCustomer customer = markets[i].Customers[j];
                // The small ones are the active users that the game already counts
                if (!customer.Large || customer.Product == 0u) { continue; }
                SoftwareProduct product = SupplyLedger.Find(customer.Product);
                if (Counts(product)) { Add(_business, product.ID, People(ledger.Businesses, markets[i], customer, product) * Business); }
            }
        }
    }

    private double UsersOf(SoftwareProduct part, SoftwareProduct buyer)
    {
        // What the player makes with it is not another company
        return buyer == null || buyer.DevCompany == null || buyer.DevCompany == part.DevCompany ? 0.0 : buyer.Userbase * Inside;
    }

    private float PerUser(SoftwareProduct product)
    {
        return Utilities.BandwidthFactor(1f, SDateTime.Now()) * Usual(product);
    }

    // What one product built on it asks of the player's servers
    public double LoadOf(SoftwareProduct part, SoftwareProduct buyer)
    {
        return On && Counts(part) ? UsersOf(part, buyer) * PerUser(part) : 0.0;
    }

    // And one large business
    public double LoadOf(SoftwareProduct product, BusinessMarket market, BusinessCustomer customer)
    {
        return On && customer.Large && Counts(product) ? People(SupplyLedger.Instance.Businesses, market, customer, product) * Business * PerUser(product) : 0.0;
    }

    private void AddBuyer(SoftwareProduct part, SoftwareProduct buyer)
    {
        Add(_inside, part.ID, UsersOf(part, buyer));
    }

    public void OnDay(SupplyLedger ledger, MarketSimulation sim)
    {
        _paused = false;
        if (!On) { return; }
        Count(ledger);
        foreach (SoftwareProduct product in sim.GetAllProducts(true))
        {
            double extra = Counts(product) ? Of(_inside, product.ID) + Of(_business, product.ID) : 0.0;
            float usual;
            if (extra < 1.0)
            {
                if (!_usual.TryGetValue(product.ID, out usual)) { continue; }
                product.ServerReq = usual;
                _usual.Remove(product.ID);
                continue;
            }
            if (!_usual.TryGetValue(product.ID, out usual))
            {
                usual = product.ServerReq;
                _usual[product.ID] = usual;
            }
            if (product.Userbase < FewestUsers) { product.Userbase = FewestUsers; }
            product.ServerReq = (float)(usual * (1.0 + extra / product.Userbase));
            if (!Hosted(product)) { product.RegisterServer(); }
        }
    }

    private static bool Hosted(SoftwareProduct product)
    {
        GameSettings game = GameSettings.Instance;
        if (product.ExternalHostingActive || game.UnsupportedServerItems.Contains(product)) { return true; }
        foreach (ServerGroup group in game.GetAllServerGroups(false, true)) { if (group.Items.Contains(product)) { return true; } }
        return false;
    }

    // Saves hold the game's own figures, so nothing is left behind without the mod. The next frame puts the load back.
    public void Pause()
    {
        if (_usual.Count == 0) { return; }
        Restore();
        _paused = true;
    }

    public void OnFrame(SupplyLedger ledger, MarketSimulation sim)
    {
        if (_paused) { OnDay(ledger, sim); }
    }

    public void Restore()
    {
        foreach (KeyValuePair<uint, float> usual in _usual)
        {
            SoftwareProduct product = GameSettings.Instance == null || GameSettings.Instance.simulation == null ? null : SupplyLedger.Find(usual.Key);
            if (product != null) { product.ServerReq = usual.Value; }
        }
        _usual.Clear();
        _paused = false;
    }

    // For the Supply chain window. Empty for a product without a network.
    public string Text(SoftwareProduct product)
    {
        if (!On || !Counts(product)) { return ""; }
        double inside = Of(_inside, product.ID);
        double business = Of(_business, product.ID);
        if (inside + business < 1.0) { return ""; }
        float factor = PerUser(product);
        string text = "Your servers carry " + Utilities.Bandwidth((float)(factor * (product.Userbase + inside + business))) + " for it: "
            + Utilities.Bandwidth(factor * product.Userbase) + " for its own users";
        if (business >= 1.0) { text += ", " + Utilities.Bandwidth((float)(factor * business)) + " for large businesses"; }
        if (inside >= 1.0) { text += ", " + Utilities.Bandwidth((float)(factor * inside)) + " for products built on it"; }
        return text;
    }

    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("network");
        foreach (KeyValuePair<uint, float> usual in _usual)
        {
            SoftwareProduct product = SupplyLedger.Find(usual.Key);
            if (product == null) { continue; }
            text.Append(" [").Append(product.ID).Append(' ').Append(product.Type.Name).Append(": users ").Append(product.Userbase).Append(", inside ")
                .Append(Of(_inside, usual.Key).ToString("0", c));
            text.Append(", businesses ").Append(Of(_business, usual.Key).ToString("0", c)).Append(", need ").Append(usual.Value.ToString("R", c)).Append(" now ")
                .Append(product.ServerReq.ToString("R", c)).Append(Hosted(product) ? "" : ", not hosted").Append(']');
        }
        if (GameSettings.Instance == null) { return text.ToString(); }
        foreach (SoftwareProduct own in GameSettings.Instance.simulation.GetAllProducts(true))
        {
            if (!IsOwn(own) || own.ServerReq <= 0f || _usual.ContainsKey(own.ID)) { continue; }
            text.Append(" [").Append(own.ID).Append(' ').Append(own.Type.Name).Append(": unchanged, users ").Append(own.Userbase).Append(", need ")
                .Append(own.ServerReq.ToString("R", c)).Append(']');
        }
        return text.ToString();
    }
}
