using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The columns of the Supply chain window, and what each cell shows.
public partial class UsedInWindow
{
    private static void Fill(GUIListView list, List<object> items)
    {
        list.Items.Clear();
        list.Items.AddRange(items);
    }

    // Without a filter, for a list of a few choices
    public static void Plain(GUIListView list, string name, Func<object, object> value, float width)
    {
        list.AddColumn(name, value, delegate(object a, object b) { return string.Compare(value(a).ToString(), value(b).ToString()); }, false, width, null);
        PlainHeader(list, name);
    }

    // Filtered by ticking values
    public static void Column(GUIListView list, string name, Func<object, object> value, float width)
    {
        Column(list, name, value, width, GUIListView.FilterType.Name);
    }

    // Filtered by typing a part of the text, because nearly every row says something else
    public static void Words(GUIListView list, string name, Func<object, object> value, float width)
    {
        Column(list, name, value, width, GUIListView.FilterType.Query);
    }

    private static void Column(GUIListView list, string name, Func<object, object> value, float width, GUIListView.FilterType filter)
    {
        list.AddFilterColumn(name, value, delegate(object a, object b) { return string.Compare(value(a).ToString(), value(b).ToString()); }, false, filter, value, width, null);
        PlainHeader(list, name);
    }

    public static void Number(GUIListView list, string name, Func<object, double> value, bool money, float width)
    {
        Func<object, object> label = delegate(object x)
        {
            double v = value(x);
            return money ? Utilities.Currency(v, true, false) : v.ToString("N0");
        };
        Number(list, name, value, label, width);
    }

    public static void Number(GUIListView list, string name, Func<object, double> value, Func<object, object> label, float width)
    {
        list.AddFilterColumn(name, label, delegate(object a, object b) { return value(a).CompareTo(value(b)); }, false, GUIListView.FilterType.Number,
            delegate(object x) { return value(x); }, width, null);
        PlainHeader(list, name);
    }

    // value: 0.5 for 50%
    private static void Percent(GUIListView list, string name, Func<object, double> value, float width)
    {
        list.AddFilterColumn(name, delegate(object x) { return ProductCosts.Percent(value(x)); }, delegate(object a,
            object b) { return value(a).CompareTo(value(b)); }, false, GUIListView.FilterType.Number, delegate(object x) { return value(x) * 100.0; }, width, null);
        PlainHeader(list, name);
    }

    // The game marks texts that are not in its language files
    private static void PlainHeader(GUIListView list, string name)
    {
        GUIColumn[] columns = list.GetComponentsInChildren<GUIColumn>(true);
        for (int i = 0; i < columns.Length; i++)
        {
            if (columns[i].HeaderValue == name) { columns[i].Header.text = name; }
        }
    }

    private static string CompanyName(SoftwareProduct p)
    {
        return p.DevCompany == null ? "" : p.DevCompany.Name;
    }

    private static object PartName(object x) { return ((PartRow)x).Part.Name; }
    private static object PartType(object x) { return Localization.LocTry(((PartRow)x).Part.Type.Name); }
    private static object PartCompany(object x) { return CompanyName(((PartRow)x).Part); }
    private static object PartPrice(object x)
    {
        SoftwareProduct part = ((PartRow)x).Part;
        if (SupplyLedger.IsFree(part)) { return Licences.Of(part); }
        return !part.InHouse && !part.IsMock && part.DevCompany != null && (part.Type.Licensable() || BusinessCustomers.Buys(part))
            ? CompanyPrices.Name(SupplyLedger.Instance.Choice.Prices.Mode(part)) : "-";
    }

    private static double PartToDo(object x) { return ((PartRow)x).ToDo; }
    private static object PartToDoText(object x) { return ((PartRow)x).ToDo < 0 ? "-" : ((PartRow)x).ToDo.ToString(); }
    private static double PartBuilding(object x) { return ((PartRow)x).Building; }
    private static double PartUsedIn(object x) { return ((PartRow)x).UsedIn; }
    private static double PartDirect(object x) { return ((PartRow)x).Part.UnitSum; }
    private static double PartInside(object x) { return ((PartRow)x).UnitsInside; }
    private static double PartUsers(object x) { return ((PartRow)x).Part.Userbase; }
    private static double PartUsersInside(object x) { return Math.Floor(((PartRow)x).UsersInside); }
    private static double PartStock(object x) { return ((PartRow)x).Part.PhysicalCopies; }
    private static double PartLastMonth(object x) { return ((PartRow)x).PaidLastMonth; }
    private static double PartTotal(object x) { return ((PartRow)x).PaidTotal; }

    private static object BuyerName(object x)
    {
        if (((BuyerRow)x).Market != null) { return "Uses it"; }
        return ((BuyerRow)x).Buyer == null ? ((BuyerRow)x).Project.Name : ((BuyerRow)x).Buyer.Name;
    }

    // The category only when it says something: many types have a single one, called Default
    private static object BuyerType(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return row.Customer.Large ? BusinessCustomers.KindOf(row.Market, row.Customer) : "Small businesses"; }
        SoftwareCategory category = row.Buyer == null ? row.Project.Category : row.Buyer.Category;
        string type = Localization.LocTry((row.Buyer == null ? row.Project.Type : row.Buyer.Type).Name);
        return category == null || category.Name == "Default" || category.Name == type ? type : type + " (" + Localization.LocTry(category.Name) + ")";
    }

    private static object BuyerCompany(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return row.Customer.Large ? BusinessCustomers.NameOf(row.Market, row.Customer) : row.Firms.ToString("N0") + " of them"; }
        return ((BuyerRow)x).Buyer == null ? ((BuyerRow)x).Project.DevCompany.Name : CompanyName(((BuyerRow)x).Buyer);
    }

    private static double BuyerUnits(object x) { return ((BuyerRow)x).Market != null ? 0.0 : ((BuyerRow)x).Buyer == null ? -1.0 : ((BuyerRow)x).Buyer.UnitSum; }
    private static object BuyerUnitsText(object x) { return ((BuyerRow)x).Market != null || ((BuyerRow)x).Store ? "-" : ((BuyerRow)x).Buyer == null
        ? "In development" : BuyerUnits(x).ToString("N0"); }
    // What it asks of the servers of the product's maker, when that is the player
    private static double BuyerLoad(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null) { return SupplyLedger.Instance.Network.LoadOf(row.Part, row.Market, row.Customer); }
        return row.Buyer == null ? 0.0 : SupplyLedger.Instance.Network.LoadOf(row.Part, row.Buyer);
    }
    private static object BuyerLoadText(object x)
    {
        double load = BuyerLoad(x);
        return load > 0.0 ? Utilities.Bandwidth((float)load) : "-";
    }
    private static double BuyerLastMonth(object x) { return ((BuyerRow)x).Market != null ? ((BuyerRow)x).LastMonth : ((BuyerRow)x).Link == null ? 0.0
        : ((BuyerRow)x).Link.PaidLastMonth; }
    private static double BuyerTotal(object x) { return ((BuyerRow)x).Market != null ? ((BuyerRow)x).Total : ((BuyerRow)x).Link == null ? 0.0 : ((BuyerRow)x).Link.PaidTotal; }

    private static object CostName(object x) { return ((CostRow)x).Name; }
    private static object CostCompany(object x) { return ((CostRow)x).Maker == null ? "" : ((CostRow)x).Maker.Name; }
    private static double CostUnits(object x) { return ((CostRow)x).Product == null ? 0.0 : ((CostRow)x).Product.UnitSum; }
    private static double CostPrice(object x) { return ((CostRow)x).Price; }
    private static double CostRate(object x) { return ((CostRow)x).Rate; }
    private static double CostPerUnit(object x) { return ((CostRow)x).PerUnit; }
    private static double CostLeft(object x) { return ProductCosts.Left((CostRow)x); }
    private static double CostLicence(object x) { return ((CostRow)x).Licence; }
    private static double CostLastMonth(object x) { return ((CostRow)x).LastMonth; }
    private static double CostTotal(object x) { return ((CostRow)x).Total; }
    // Everything it brought in, without everything in this list
    private static double CostKept(object x) { return ((CostRow)x).Product == null ? 0.0 : ((CostRow)x).Product.Sum - ((CostRow)x).Total; }

    private static object LineName(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.Name; }
        if (line.Part != null) { return line.Part.Name; }
        return line.Link == null ? "Other standard parts" : "No longer known";
    }

    private static object LineType(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return "Commission"; }
        if (line.Part != null) { return Localization.LocTry(line.Part.Type.Name); }
        return line.Link == null ? "" : Localization.LocTry(line.Link.PartType);
    }

    private static object LineMaker(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.By; }
        return line.Part == null ? "" : CompanyName(line.Part);
    }

    private static object LineTerms(object x)
    {
        CostLine line = (CostLine)x;
        if (line.Name != null) { return line.Terms; }
        if (line.Link == null) { return line.Part == null ? "Standard price" : "Only needed in development"; }
        if (line.MakerGone) { return line.PerUnit > 0.0 ? "Maker gone, standard price" : "Maker gone, free"; }
        if (SupplyLedger.IsFree(line.Part)) { return line.PerUnit > 0.0 ? "Public domain, making cost" : "Public domain, free"; }
        if (line.Own) { return line.PerUnit > 0.0 ? (line.Link.BasePrice > 0f ? "Own group, making cost" : "Own group, standard price") : "Own group, free"; }
        if (line.Asked > 0.0) { return ProductCosts.Percent(line.Rate) + " of sales, asked for " + ProductCosts.Percent(line.Asked); }
        if (line.Link.Share > 0.0) { return (line.Link.Share * 100.0).ToString("0.0") + "% of sales"; }
        return line.Link.UnitPrice > 0f ? "Per unit" : "Free after release";
    }

    private static double LineRate(object x) { return ((CostLine)x).Rate; }
    private static double LinePerUnit(object x) { return ((CostLine)x).PerUnit; }
    private static double LineLicence(object x) { return ((CostLine)x).Licence; }
    private static double LineTotal(object x) { return ((CostLine)x).Total; }

    private static object BuyerTerms(object x)
    {
        BuyerRow row = (BuyerRow)x;
        if (row.Market != null)
        {
            string yearly = BusinessCustomers.Money(row.Yearly) + " a year";
            // The end of a contract, in the year the game shows
            return row.Customer.Large ? yearly + ", until " + (1900 + row.Customer.Until / 12) : yearly + " together";
        }
        if (row.Link == null)
        {
            SimulatedCompany.ProductPrototype p = row.Project;
            float standard = SupplyLedger.PartPrice(p.Category, row.Part.Type.Name);
            if (SupplyLedger.IsFree(row.Part)) { return "Public domain, " + (standard > 0f ? Utilities.Currency(standard * PartTerms.MakingCost, true, false)
                + " per unit" : "free"); }
            if (Publishers.Free(row.Part, p.DevCompany)) { return "Your publisher, free"; }
            if (!row.Part.HasToPay(p.DevCompany)) { return "Group or part owner, " + (standard > 0f ? Utilities.Currency(standard * PartTerms.MakingCost, true,
                false) + " per unit" : "free"); }
            PartAgreement terms = SupplyLedger.Instance.Agreements.Agree(SupplyLedger.Instance.Choice, p.ForceID(), row.Part, p.DevCompany, p.DevStart, p.Category, p.Needs.Count);
            if (standard <= 0f && terms.Share < 0.0005) { return "Free after release"; }
            return standard > 0f ? Utilities.Currency(terms.UnitPrice, true, false) + (SupplyLedger.Instance.Orders.Applies(row.Part, p.DevCompany, p.DevStart,
                standard) ? " per unit, by order" : " per unit") : (terms.Share * 100.0).ToString("0.0") + "% of sales";
        }
        string free = row.Link.BasePrice > 0f ? Utilities.Currency(row.Link.BasePrice * PartTerms.MakingCost, true, false) + " per unit" : "free";
        if (SupplyLedger.IsFree(row.Part)) { return "Public domain, " + free; }
        if (row.Buyer.DevCompany == row.Part.DevCompany) { return "Own, " + free; }
        if (Publishers.Free(row.Part, row.Buyer.DevCompany)) { return "Your publisher, free"; }
        if (row.Buyer.DevCompany != null && !row.Part.HasToPay(row.Buyer.DevCompany)) { return "Group or part owner, " + free; }
        if (row.Link.Share > 0.0) { return (row.Link.Share * 100.0).ToString("0.0") + (row.Store ? "% of commission" : "% of sales"); }
        if (row.Link.UnitPrice <= 0f) { return "Free after release"; }
        return Utilities.Currency(row.Link.UnitPrice, true, false) + (SupplyLedger.Instance.Orders.Applies(row.Link, row.Buyer, row.Part) ? " per unit, by order" : " per unit");
    }
}
