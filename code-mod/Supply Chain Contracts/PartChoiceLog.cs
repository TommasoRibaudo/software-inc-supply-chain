using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Counts for the log, and the survey that the test matches switch on. Nothing here changes the game.
public partial class PartChoice
{
    public string Summary()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return "projects " + _projects + ", parts " + _parts + ", with a choice " + _withChoice + ", swapped " + _swapped + ", best taken " + _best
            + ", own parts by policy " + _ours + ", chose the player " + _chosen + ", refused by the player " + _refused + ", without another option " + _noOther
            + (Survey ? ", survey picks " + _surveyPicks[1].ToString("0.0", c) + " " + _surveyPicks[0].ToString("0.0", c) + " " + _surveyPicks[2].ToString("0.0", c)
            + " income " + _surveyIncome[1].ToString("0.0", c) + " " + _surveyIncome[0].ToString("0.0", c) + " " + _surveyIncome[2].ToString("0.0", c) + " best "
                + _surveyBest[1] + " " + _surveyBest[0] + " " + _surveyBest[2]
            + " unit " + _unitIncome[1].ToString("0.0", c) + " " + _unitIncome[0].ToString("0.0", c) + " " + _unitIncome[2].ToString("0.0", c) + " unitbest "
                + _unitBest[1] + " " + _unitBest[0] + " " + _unitBest[2]
            + " unitpicks " + _unitPicks[1].ToString("0.0", c) + " " + _unitPicks[0].ToString("0.0", c) + " " + _unitPicks[2].ToString("0.0", c) + " real "
                + _unitChosen + " older " + _unitOlder + " worth " + _unitWorth.ToString("0.0", c) + " name " + (_nameSum / Math.Max(1, _nameCount)).ToString("0.00", c) : "")
            + ", rivals' prices " + _aiModes[1] + " " + _aiModes[0] + " " + _aiModes[2] + " " + _aiModes[4] + ", undercut " + _undercut + ", prices by crowd" + CrowdText()
            + ", average quality change " + (_projects == 0 ? 0.0 : _shift / _projects).ToString("0.0000", c);
    }

    public void OnMonth()
    {
        if (!Survey) { return; }
        List<SoftwareProduct> all = new List<SoftwareProduct>(_sim.GetAllProducts(false));
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].DevCompany != GameSettings.Instance.MyCompany || !CompanyPrices.CanSet(all[i])) { continue; }
            Forecast f = Ask(all[i]);
            _nameSum += f.Name;
            _nameCount++;
            int top = 0;
            for (int m = 1; m < CompanyPrices.Count; m++) { if (f.Income[m] > f.Income[top]) { top = m; } }
            if (f.Income[top] > 0.0) { _surveyBest[top]++; }
            if (f.Income[top] > 0.0 && f.PerUnit) { _unitBest[top]++; }
            for (int m = 0; m < CompanyPrices.Count; m++)
            {
                _surveyPicks[m] += f.Picks[m];
                _surveyIncome[m] += f.Income[m] / 1000000.0;
                if (f.PerUnit) { _unitIncome[m] += f.Income[m] / 1000000.0; }
                if (f.PerUnit) { _unitPicks[m] += f.Picks[m]; }
            }
        }
    }

    private void Record(Forecast f, int chosen)
    {
        double normal = f.Income[CompanyPrices.Normal];
        if (normal <= 0.0) { return; }
        int makers = f.Makers.Count;
        int crowd = makers <= 2 ? makers : (makers <= 4 ? 3 : 4);
        _crowdCount[crowd]++;
        _crowdModes[crowd, chosen]++;
        for (int m = 0; m < CompanyPrices.Count; m++) { _crowdIncome[crowd, m] += Math.Min(5.0, f.Income[m] / normal); }
    }

    private string CrowdText()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        string text = "";
        int[] order = new int[] { CompanyPrices.Cheap, CompanyPrices.Normal, CompanyPrices.Expensive, CompanyPrices.Extortion };
        for (int i = 0; i < Crowds; i++)
        {
            text += (i == 0 ? "" : " /");
            for (int k = 0; k < order.Length; k++) { text += " " + _crowdModes[i, order[k]]; }
            for (int k = 0; k < order.Length; k++) { text += " " + _crowdIncome[i, order[k]].ToString("0.00", c); }
            text += " " + _crowdCount[i];
        }
        return text;
    }
}
