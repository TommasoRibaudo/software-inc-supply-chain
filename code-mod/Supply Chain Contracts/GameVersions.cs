using System;
using System.Collections.Generic;

// What Beta 1 (1.8) and Beta 2 (2.0) of the game do differently. The game itself defines SWINCBETA1 or SWINCBETA2 when it compiles a mod.
public static class GameVersions
{
    // How well a company does business, from 0 to 1. In 2.0 that is a skill of its CEO, who gets better with the years.
    public static double BusinessSense(SimulatedCompany ai)
    {
#if SWINCBETA1
        return PartChoice.Clamp(ai.BusinessSavy);
#else
        return PartChoice.Clamp(ai.GetCEOBusiness(SDateTime.Now()));
#endif
    }

    // The shop price the design window suggests. In 2.0 it also depends on the kind of customers.
    public static double UsualPrice(DesignDocumentWindow window, SoftwareCategory category)
    {
        MarketSimulation sim = GameSettings.Instance.simulation;
#if SWINCBETA1
        return sim.GetIdealMarketPrice(category, window.SubscriptionToggle.isOn) * category.PerceivedValue(window.GetFeatures(), window.GetTechLevelDict(false));
#else
        return sim.PickPricing(category, window.GetFeatures(), window.GetTechLevelDict(false), window.SubscriptionToggle.isOn, category.GetInitialAudience(window.GetSubmarkets()));
#endif
    }

    // The same for a product that is out
    public static double UsualPrice(MarketSimulation sim, SoftwareProduct product, SDateTime now)
    {
#if SWINCBETA1
        return sim.GetIdealMarketPrice(product.Category, product.SubscriptionBased) * product.PerceivedValue(now, true);
#else
        return sim.GetIdealMarketPrice(product) * product.PerceivedValue(now, true);
#endif
    }

    public static void SetUsers(SoftwareProduct product, double users)
    {
#if SWINCBETA1
        product.ChangeUserbase((int)users);
#else
        product.ChangeUserbase((uint)users);
#endif
    }

    // A finished product for the public domain, free and without bugs
    public static SoftwareProduct FreeProduct(MarketSimulation sim, string name, SoftwareType type, SoftwareCategory category, SoftwareProduct[] systems,
        double work, double quality, double[] focus,
        SDateTime began, SDateTime now, SoftwareProduct before, FeatureBase[] features, Dictionary<string, TechLevel> techs)
    {
        double[] reviews = new double[] { quality, quality, quality };
        Dictionary<SoftwareProduct, float> tools = new Dictionary<SoftwareProduct, float>();
#if SWINCBETA1
        return new SoftwareProduct(name, type, category, systems, 1.0, 1.0, work, work, reviews, 0.5, 0f, false, focus, began, now, 0, false,
            sim.PublicDomain, before, sim.GetID(), 0.0, features, techs, null, 0u, null, 0f, tools, null, null);
#else
        // Volunteers do not advertise, so there is no hype
        return new SoftwareProduct(name, type, category, systems, 1.0, 1.0, work, work, reviews, 0.5, category.GetInitialAudience(focus), 0f, false, focus, began, now, 0, false,
            sim.PublicDomain, before, sim.GetID(), 0.0, features, techs, null, 0u, 0f, null, 0f, tools, null, null);
#endif
    }

    // What a publisher paid for a press release that the game did not book on the product. 1.8 makes one at the end of the design and loses it. 2.0 does not make that one.
    public static double LostPressRelease()
    {
#if SWINCBETA1
        double cost = 0.0;
        float[] press = HUD.Instance.marketingWindow.PressOptionCost;
        for (int i = 0; i < press.Length; i++) { cost += press[i]; }
        return cost;
#else
        return 0.0;
#endif
    }

    // The same category in another product type
    public static SoftwareCategory CopyCategory(SoftwareType type, SoftwareCategory category)
    {
#if SWINCBETA1
        return new SoftwareCategory(type, category, null, null, null, null);
#else
        return new SoftwareCategory(type, category, null, null, null, null, null);
#endif
    }
}
