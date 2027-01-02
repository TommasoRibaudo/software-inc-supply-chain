using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Writing the mod's data into the saved game and reading it back.
public partial class SupplyLedger
{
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
            text.Append('|').Append(l.BasePrice.ToString("R", c)).Append('|').Append(l.Share.ToString("R", c)).Append('|').Append(l.LastSales.ToString("R", c))
                .Append('|').Append(l.Spent.ToString("R", c)).Append('|').Append(l.Agreed ? 1 : 0);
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
        if (Running) { Debug.Log("Supply Chain Contracts: " + Choice.Summary() + ", " + Orders.Summary() + ", " + Copies.Summary() + ", " + Community.Summary()
            + ", " + Court.Summary() + ", " + Businesses.Summary() + ", " + Stores.Summary() + ", " + Publishing.Summary() + ", " + Costs.Summary(Links) + ", "
            + Apps.Summary() + ", " + Network.Summary() + ", " + News.Summary() + ", " + WorkText()); }
        // After the summary, which shows the figures of the running game
        Network.Pause();
        Copies.Pause(_sim);
    }

    private delegate void Part();

    // A text in the save that is not a number counts as 0 (see Num), so one damaged record does not cost the player the rest.
    // Anything worse is caught by the game itself, which then switches the whole mod off: nothing here can prevent that.
    private static void Read(string name, Part part)
    {
        Num.Bad = 0;
        try { part(); }
        catch (Exception problem) { Debug.Log("Supply Chain Contracts: could not read \"" + name + "\" from the save: " + problem); }
        if (Num.Bad > 0) { Debug.Log("Supply Chain Contracts: " + Num.Bad + " damaged numbers in \"" + name + "\" of the save were read as 0"); }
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
        Read("Thoughts", delegate { Choice.LoadThoughts(data.Get<string>("Thoughts", "")); });
        Read("News", delegate { News.Load(data.Get<string>("News", "")); });
        Read("Supply", delegate { if (SubsidiarySupply.Instance != null) { SubsidiarySupply.Instance.Load(data.Get<string>("Supply", "")); } });
        Read("Leaders", delegate { if (Leaders.Instance != null) { Leaders.Instance.Load(data.Get<string>("Leaders", "")); } });
        Read("Costs", delegate { Costs.Load(data.Get<string>("Costs", "")); });
        Read("Prices", delegate { Choice.Prices.Load(data.Get<string>("Prices", "")); });
        Read("Hold", delegate { Choice.Habits.Load(data.Get<string>("Hold", "")); });
        Read("Court", delegate { Court.Load(data.Get<string>("Court", "")); });
        Read("Orders", delegate { Orders.Load(data.Get<string>("Orders", "")); });
        Read("Copies", delegate { Copies.Load(data.Get<string>("Copies", "")); });
        Read("Business", delegate { Businesses.Load(data.Get<string>("Business", "")); });
        Read("Platforms", delegate { Stores.Load(data.Get<string>("Platforms", "")); });
        Read("Publishers", delegate { Publishing.Load(data.Get<string>("Publishers", "")); });
        Read("Apps", delegate { Apps.Load(data.Get<string>("Apps", "")); });
        Read("Agreements", delegate { Agreements.Load(data.Get<string>("Agreements", "")); });
        Read("Community", delegate { Community.Load(data.Get<string>("Community", ""), Choice.Names); });
        Read("OwnDone", delegate { LoadOwn(data); });
        Read("Links", delegate { LoadLinks(data.Get<string>("Links", "")); });
    }

    private void LoadOwn(WriteDictionary data)
    {
        string own = data.Get<string>("OwnDone", "");
        if (own.StartsWith("SC1|") && OwnProjects.Instance != null)
        {
            string[] ids = own.Split('|');
            uint id;
            for (int i = 1; i < ids.Length; i++) { if (uint.TryParse(ids[i], out id)) { OwnProjects.Instance.Done.Add(id); } }
            OwnProjects.Instance.Loaded = true;
        }
        if (OwnProjects.Instance != null) { OwnProjects.Instance.LoadQuality(data.Get<string>("OwnParts", "")); }
    }

    private void LoadLinks(string text)
    {
        if (string.IsNullOrEmpty(text)) { return; }
        CultureInfo c = CultureInfo.InvariantCulture;
        string[] lines = text.Split('\n');
        for (int i = 1; i < lines.Length; i++)
        {
            string[] f = lines[i].Split('|');
            if (f.Length < 9) { continue; }
            SupplyLink l = new SupplyLink();
            l.BuyerID = Num.U(f[0]);
            l.PartID = Num.U(f[1]);
            l.PartType = f[2];
            l.UnitPrice = Num.F(f[3]);
            l.LastUnits = Num.U(f[4]);
            l.PaidTotal = Num.D(f[5]);
            l.PaidThisMonth = Num.D(f[6]);
            l.PaidLastMonth = Num.D(f[7]);
            l.FreeUnits = Num.D(f[8]);
            // Saves from before prices followed quality have nine fields
            if (f.Length >= 12)
            {
                l.BasePrice = Num.F(f[9]);
                l.Share = Num.D(f[10]);
                l.LastSales = Num.D(f[11]);
            }
            if (f.Length >= 13) { l.Spent = Num.D(f[12]); }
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
