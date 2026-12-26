using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// One part, tool or licence inside one product
public class CostLine
{
    public SoftwareProduct Buyer;
    // null for the standard parts that no product stands behind
    public SoftwareProduct Part;
    public SupplyLink Link;
    public double PerUnit;
    public double Licence;
    public double Total;
    public bool Own;
    public bool MakerGone;
}

// What one product costs its maker in parts and licences
public class CostRow
{
    public SoftwareProduct Product;
    // Filled in Row: the game's compiler trips over a "new" here, in a class without methods
    public List<CostLine> Lines;
    public double PerUnit;
    public double Licence;
    public double Total;
    public double LastMonth;
}

// What the products of the player and the player's subsidiaries cost in parts and licences
public class ProductCosts
{
    private Dictionary<uint, double> _monthStart = new Dictionary<uint, double>();
    private Dictionary<uint, double> _lastMonth = new Dictionary<uint, double>();

    public void Clear()
    {
        _monthStart.Clear();
        _lastMonth.Clear();
    }

    private static bool Ours(SoftwareProduct product)
    {
        Company maker = product.DevCompany;
        return maker != null && !product.IsMock && (maker == GameSettings.Instance.MyCompany || maker.IsPlayerOwned(true));
    }

    // Products that use nothing are left out
    public List<CostRow> Rows(List<SupplyLink> links)
    {
        Dictionary<uint, List<SupplyLink>> byBuyer = new Dictionary<uint, List<SupplyLink>>();
        for (int i = 0; i < links.Count; i++)
        {
            List<SupplyLink> some;
            if (!byBuyer.TryGetValue(links[i].BuyerID, out some))
            {
                some = new List<SupplyLink>();
                byBuyer[links[i].BuyerID] = some;
            }
            some.Add(links[i]);
        }
        List<CostRow> rows = new List<CostRow>();
        foreach (SoftwareProduct product in GameSettings.Instance.simulation.GetAllProducts(true))
        {
            if (product == null || !Ours(product)) { continue; }
            List<SupplyLink> used;
            byBuyer.TryGetValue(product.ID, out used);
            CostRow row = Row(product, used);
            if (row.Lines.Count == 0) { continue; }
            _lastMonth.TryGetValue(product.ID, out row.LastMonth);
            rows.Add(row);
        }
        return rows;
    }

    private static CostRow Row(SoftwareProduct product, List<SupplyLink> links)
    {
        CostRow row = new CostRow();
        row.Product = product;
        row.Lines = new List<CostLine>();
        // The game's price for all standard components together
        double other = product.Category != null && product.Category.Hardware ? product.HardwarePrice : 0.0;
        HashSet<uint> done = new HashSet<uint>();
        if (links != null)
        {
            for (int i = 0; i < links.Count; i++)
            {
                SupplyLink link = links[i];
                CostLine line = new CostLine();
                line.Buyer = product;
                line.Link = link;
                line.Part = SupplyLedger.Find(link.PartID);
                line.MakerGone = SupplyLedger.NoMaker(line.Part);
                line.Own = !line.MakerGone && !line.Part.HasToPay(product.DevCompany);
                line.PerUnit = SupplyLedger.UnitCost(link, line.MakerGone, line.Own);
                if (link.Share > 0.0 && !line.Own && !line.MakerGone) { line.PerUnit += link.Share * product.Price; }
                line.Licence = line.Part == null ? 0.0 : product.GetToolValue(line.Part);
                line.Total = link.Spent + line.Licence;
                other -= SupplyLedger.Standard(link);
                done.Add(link.PartID);
                row.Lines.Add(line);
            }
        }
        // Licences the game asked for during development, for things the finished product does not use
        foreach (ValueTuple<SoftwareProduct, float> tool in product.GetTools())
        {
            if (tool.Item1 == null || tool.Item2 <= 0f || !done.Add(tool.Item1.ID)) { continue; }
            CostLine line = new CostLine();
            line.Buyer = product;
            line.Part = tool.Item1;
            line.Licence = tool.Item2;
            line.Total = tool.Item2;
            row.Lines.Add(line);
        }
        if (other > 0.005)
        {
            CostLine line = new CostLine();
            line.Buyer = product;
            line.PerUnit = other;
            line.Total = other * product.UnitSum;
            row.Lines.Add(line);
        }
        for (int i = 0; i < row.Lines.Count; i++)
        {
            row.PerUnit += row.Lines[i].PerUnit;
            row.Licence += row.Lines[i].Licence;
            row.Total += row.Lines[i].Total;
        }
        return row;
    }

    public void OnMonth(List<SupplyLink> links)
    {
        List<CostRow> rows = Rows(links);
        SDateTime now = SDateTime.Now();
        Dictionary<uint, double> start = new Dictionary<uint, double>();
        _lastMonth.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            uint id = rows[i].Product.ID;
            double before;
            // Not seen a month ago: new this month, or older and just bought. Only the first really cost something last month.
            if (!_monthStart.TryGetValue(id, out before)) { before = SDateTime.GetMonthsFlat(rows[i].Product.Release, now) <= 1 ? 0.0 : rows[i].Total; }
            _lastMonth[id] = Math.Max(0.0, rows[i].Total - before);
            start[id] = rows[i].Total;
        }
        _monthStart = start;
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SC1");
        foreach (KeyValuePair<uint, double> m in _monthStart)
        {
            double last;
            _lastMonth.TryGetValue(m.Key, out last);
            text.Append('|').Append(m.Key).Append(':').Append(m.Value.ToString("R", c)).Append(':').Append(last.ToString("R", c));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] all = text.Split('|');
        for (int i = 1; i < all.Length; i++)
        {
            string[] m = all[i].Split(':');
            uint id;
            double start;
            double last;
            if (m.Length != 3 || !uint.TryParse(m[0], NumberStyles.Integer, c, out id)) { continue; }
            if (!double.TryParse(m[1], NumberStyles.Float, c, out start) || !double.TryParse(m[2], NumberStyles.Float, c, out last)) { continue; }
            _monthStart[id] = start;
            _lastMonth[id] = last;
        }
    }
}
