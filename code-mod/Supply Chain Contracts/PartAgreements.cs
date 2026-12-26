using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

// What a project in development agreed to pay for one part or tool
public class PartAgreement
{
    public uint BuyerID;
    public uint PartID;
    public float BasePrice;
    public float UnitPrice;
    public double Share;
}

// Deals of projects that are not released yet. Written down on the day they start, so what the player sees is what gets paid.
// After the release the deal lives on in the SupplyLink.
public class PartAgreements
{
    private Dictionary<string, PartAgreement> _all = new Dictionary<string, PartAgreement>();

    public void Clear()
    {
        _all.Clear();
    }

    private static string Key(uint buyer, uint part)
    {
        return buyer + ":" + part;
    }

    public PartAgreement Find(uint buyer, uint part)
    {
        PartAgreement found;
        return _all.TryGetValue(Key(buyer, part), out found) ? found : null;
    }

    public PartAgreement Agree(PartChoice choice, uint buyer, SoftwareProduct part, Company company, SDateTime when, SoftwareCategory category, int parts)
    {
        PartAgreement deal = Find(buyer, part.ID);
        if (deal != null) { return deal; }
        float standard = SupplyLedger.PartPrice(category, part.Type.Name);
        PartTerms terms = choice.Terms(part, part.Type.Name, company, when, standard, parts);
        deal = new PartAgreement();
        deal.BuyerID = buyer;
        deal.PartID = part.ID;
        deal.BasePrice = standard;
        // An order from before these were written down already has a price
        deal.UnitPrice = SupplyLedger.Instance.Orders.AgreedPrice(buyer, part.ID, (float)(standard * terms.Price));
        deal.Share = terms.Share;
        _all[Key(buyer, part.ID)] = deal;
        if (Publishers.Pays(part, company)) 
        {
            choice.Habits.Remember(buyer, part.ID, terms);
            SupplyLedger.Instance.Court.Remember(buyer, part.ID, terms);
        }
        return deal;
    }

    // Once a day, after companies picked their parts. simulated: before a new game, where prices are only written down once a month.
    public void OnDay(PartChoice choice, SDateTime now, bool simulated)
    {
        HashSet<string> alive = new HashSet<string>();
        List<SimulatedCompany.ProductPrototype> running = choice.Running();
        for (int i = 0; i < running.Count; i++)
        {
            SimulatedCompany.ProductPrototype project = running[i];
            if (project.Needs.Count == 0) { continue; }
            uint id = project.ForceID();
            foreach (SoftwareProduct part in project.Needs.Values)
            {
                if (part == null || part.IsMock || part.Type == null) { continue; }
                alive.Add(Key(id, part.ID));
                Agree(choice, id, part, project.DevCompany, simulated ? now : project.DevStart, project.Category, project.Needs.Count);
            }
        }
        Company player = GameSettings.Instance.MyCompany;
        if (player != null && !simulated)
        {
            foreach (WorkItem work in player.WorkItems)
            {
                SoftwareWorkItem project = work as SoftwareWorkItem;
                if (project == null || project.AddOn || !project.SWID.HasValue || project.Needs == null || project.SWCategory == null) { continue; }
                foreach (SoftwareProduct need in project.Needs.Values)
                {
                    SoftwareProduct part = need != null && need.IsMock ? need.MockSucceeded : need;
                    if (part == null || part.Type == null) { continue; }
                    alive.Add(Key(project.SWID.Value, part.ID));
                    Agree(choice, project.SWID.Value, part, player, project.DevStart, project.SWCategory, project.Needs.Count);
                }
            }
        }
        // Released, cancelled, or built with something else after all
        List<string> keys = new List<string>(_all.Keys);
        for (int i = 0; i < keys.Count; i++) { if (!alive.Contains(keys[i])) { _all.Remove(keys[i]); } }
    }

    public string Save()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        StringBuilder text = new StringBuilder("SCAGREE1");
        foreach (PartAgreement a in _all.Values)
        {
            text.Append('\n').Append(a.BuyerID).Append('|').Append(a.PartID).Append('|').Append(a.BasePrice.ToString("R", c));
            text.Append('|').Append(a.UnitPrice.ToString("R", c)).Append('|').Append(a.Share.ToString("R", c));
        }
        return text.ToString();
    }

    public void Load(string text)
    {
        Clear();
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        if (lines[0] != "SCAGREE1") { return; }
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f.Length != 5) { continue; }
            PartAgreement a = new PartAgreement();
            a.BuyerID = uint.Parse(f[0], c);
            a.PartID = uint.Parse(f[1], c);
            a.BasePrice = float.Parse(f[2], c);
            a.UnitPrice = float.Parse(f[3], c);
            a.Share = double.Parse(f[4], c);
            _all[Key(a.BuyerID, a.PartID)] = a;
        }
    }
}
