using System;
using UnityEngine;

// The game has a table with the share of sales that is still on disc in each year. It follows real life until 2015 and then almost stops:
// 61% digital from 2021 on, for good. Here digital keeps growing, to 90% in 2026.
public static class DigitalShift
{
    public static bool On = true;

    // From 2016 to 2026
    private static double[] Later = new double[] { 0.38, 0.33, 0.29, 0.26, 0.21, 0.18, 0.16, 0.14, 0.12, 0.11, 0.10 };
    // 1970 to 2015 stay as they are
    private const int Kept = 46;

    private static double[] _game = null;
    private static double[] _longer = null;

    public static void Begin()
    {
        Stop();
        double[] now = MarketSimulation.PhysicalVsDigital;
        // Another mod or a new version of the game changed the table: leave it alone
        if (!On || now == null || now.Length != 52 || Math.Abs(now[Kept - 1] - 0.44) > 0.005 || Math.Abs(now[now.Length - 1] - 0.39) > 0.005) { return; }
        _longer = new double[Kept + Later.Length];
        for (int i = 0; i < Kept; i++) { _longer[i] = now[i]; }
        for (int i = 0; i < Later.Length; i++) { _longer[Kept + i] = Later[i]; }
        _game = now;
        MarketSimulation.PhysicalVsDigital = _longer;
        Debug.Log("Supply Chain Contracts: digital sales grow to " + (100.0 - _longer[_longer.Length - 1] * 100.0).ToString("0") + "%");
    }

    public static void Stop()
    {
        if (_game != null && MarketSimulation.PhysicalVsDigital == _longer) { MarketSimulation.PhysicalVsDigital = _game; }
        _game = null;
        _longer = null;
    }
}
