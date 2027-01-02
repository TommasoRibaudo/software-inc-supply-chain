using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// The years the game simulates before a new game starts.
public partial class SupplyLedger
{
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
}
