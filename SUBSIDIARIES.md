# Your own parts and your subsidiaries: is it fun?

Research and design, 23 December 2026. "Checked" means read in the game's code or measured in test matches. "Guess" means not tested.

## Short answer

Yes, if owning a supplier is a bet and not a free bonus. The fun is in the question "do I use my own mediocre chip, or pay a rival for the better one?" It stops being fun when owning everything is always right, or when you must steer every subsidiary by hand.

## What real companies do

- **Apple** moved Macs from Intel to its own chips. Mac sales were about $25B in 2019 and $37.4B in 2021, though working from home helped too. An analyst puts the Mac margin at 28.5% before and 39.5% after. Lesson: a *good* part of your own pays off in cost and fit.
- **Samsung** makes Exynos chips, yet reportedly used Qualcomm's for every Galaxy S25 because too few of its own came out usable. Lesson: a good owner still buys from a rival when its own part falls short.
- **Google** uses its own Tensor chip in Pixels although Qualcomm's is faster, for control over its AI features and lower cost.
- **EA** moved BioWare to its in-house Frostbite engine, built for shooters. Developers reportedly built much from scratch, and it is often blamed for trouble on Andromeda and Anthem. People disagree on how far EA forced it. Lesson: "use ours" can hurt.
- **Research** is split. Owning a supplier can weaken its drive to improve, but in Peruvian fishmeal, owned suppliers delivered better quality. Owners may also give rivals a worse part.

In other tycoon games, GearCity players complain about too much hand management and too little automation. Capitalism Lab lets you hire a CEO per subsidiary and set only the broad policy. I found little on what Software Inc. players think of subsidiaries.

## What the game already does (checked)

| You want to | Today |
|---|---|
| Tell a subsidiary what kind of product to make | Yes: pick its specialization in its company window |
| Order one exact product, with parts you choose | Yes: design it and hand it to the subsidiary. It keeps your parts (tested) |
| Let it run by itself | Yes, a switch per subsidiary |
| Use your parts for free inside the group | Yes |
| Make a self-running subsidiary prefer your parts | Not in the game itself. **Now yes**, with the mod |
| Get something extra from parts that belong together | **No** |

So "guiding companies" mostly exists. The missing piece is supply.

## What I would build

1. **One supply policy per subsidiary**: *Free choice*, *Prefer ours* or *Only ours*. One click, no orders to repeat. "Only ours" is the EA case: free parts, but you live with their quality.
2. **A small fit bonus for your own parts**, about +2% quality (guess), and only when the part is at least "Good" and from your second generation or later. It never makes up for a poor part, so a rival's great chip can still be the right choice.
3. **Show it**: the policy in the company window, and "in-house" next to the part in the design window.

I would leave out internal prices between your own companies, and orders per project. Both are work without a real decision.

### The supply policy as built

| Setting | What a subsidiary does in projects it starts by itself |
|---|---|
| Free choice (default) | Chooses like any other company. Your parts cost it little, but get no other advantage |
| Prefer ours | Takes your best part that is at most two years behind in technology. A rival's only counts when it is at least 0.15 better in quality, and then has to be worth its price |
| Only ours | Always your best part of under five years old, even if worse. The product then uses the part's older technology |

- Without a usable part of your own it chooses freely. A part is not usable when the project has a feature that needs newer technology.
- Products you order, and companies that do not run themselves, keep the parts you picked.
- "Ours" is anything made by you or by a company you own.

## Does the price follow quality or age?

**Now it does.** The rule is in [CONTRACTS.md](CONTRACTS.md), the tests in [RESULTS.md](RESULTS.md). Below is what was found before it was built. Buyers leaving does not lower a price directly: when better rivals appear, a part falls behind the average and gets cheaper that way.

### Before

The licence fee is always 10 times the retail price, and the price itself has nothing to do with quality (correlation 0.03). In the test, swapping a mediocre game engine for a great one moved the forecast from -4% to 0% and cost $17 a month more. So today "take the best one" is always right, which is not a decision.

What the test computers show:

| | Best parts | Worst parts |
|---|---|---|
| Quality of a computer that would be 0.72 | 0.74 | 0.67 |
| Sales income, ordered computers, six worlds | $2.42B | $2.22B |

Good parts are worth about 9% of sales income, and the parts bill is about 14 to 16% of it. That suggests terms like these (guess, to be tested):

- **Computer parts**: 30% cheaper to 30% dearer per unit, by quality and age. That moves about 4 to 5% of sales either way: enough to matter, not enough to decide on its own.
- **Tools and engines**: the monthly fee is too small to matter, so good ones also ask 1 to 5% of sales. Weak or old ones ask nothing.
- **Old products get new terms**: each year without a successor the owner cuts the price. When buyers leave, it cuts again.

The choice becomes real: the premium chip for the flagship, last year's cheap one for the budget line.

## Order of work

| Step | Result | Fun |
|---|---|---|
| 1. Terms follow quality (**built**; the age part was tried and removed) | Every part choice becomes a trade-off, also without subsidiaries | High |
| 2. Supply policy per subsidiary (**built**) | Owning a chip maker becomes a strategy | High |
| 3. Your own terms for your products (**built**: Price for companies) | Win buyers by price or by quality | High, needs step 1 |
| 4. Fit bonus | A reward for a second generation | Medium |

Terms came first: while parts cost almost nothing extra, "free from my own company" is no advantage.

## Sources

[Fortune on Mac sales](https://fortune.com/2022/01/28/apple-mac-earnings-macbook-m1-chips/), [SemiAnalysis on Mac margins](https://newsletter.semianalysis.com/p/apple-tsmc-the-partnership-that-built), [T3 on the Galaxy S25 chip](https://www.t3.com/news/samsung-galaxy-s25-snapdragon-exclusive), [Android Authority on Tensor](https://www.androidauthority.com/google-tensor-pros-cons-3476310/), [Kotaku on Anthem](https://kotaku.com/how-bioware's-anthem-went-wrong-1833723385), [the ex-BioWare head on Frostbite](https://wccftech.com/ex-bioware-boss-ea-creative-freedom/amp/), [supplier incentives (IZA)](https://repec.iza.org/dp856.pdf), [fishmeal suppliers (NBER)](https://nber.org/system/files/working_papers/w23949/w23949.pdf), [worse parts for rivals](https://hal.inrae.fr/hal-03283942v1/file/10.AllainChambolleRey2016.pdf), [GearCity review summary](https://vaporlens.app/app/285110/gear_city), [Capitalism Lab subsidiaries](https://capitalismlab.com/subsidiary-dlc/), [Sid Meier on interesting decisions](https://gamedeveloper.com/design/gdc-2012-sid-meier-on-how-to-see-games-as-sets-of-interesting-decisions). Read as search extracts, not in full.
