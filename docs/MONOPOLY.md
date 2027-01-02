# Monopolies and the Adobe run: is it fun?

Research and design, 23 December 2026. The first rule is in the mod since 24 December 2026, see "First rule: raise for regulars". The rest is a simple model outside the game. "Checked" means read in the game's code (Beta 1.8.42) or counted in saved matches. "Calculated" means worked out from those formulas, not measured in a match. "Guess" means not tested.

## Short answer

The game has monopolies, but no monopoly behaviour. If yours is the only product on the market you can charge 1.75 times the fair price and lose nobody. If a rival has even 5% of the market, that same price costs you half your customers. Nobody is ever stuck, nobody gets angry, no rival comes for your profits, and no regulator exists.

So an Adobe run today is one step: be alone, set 1.75x. The fun version is a bet: **how hard do you squeeze, and for how long, before customers and regulators turn on you?**

## Real life

### Do stuck customers pay more?

**Yes, they pay more. No, not any price.** What someone will pay is capped by their next best option. Being stuck makes that option worse, so the cap rises. They still leave when it is reached.

| Finding | Meaning for a game |
|---|---|
| A monopolist's best markup depends on how strongly buyers react to price ([Lerner index](https://en.wikipedia.org/wiki/Lerner_index)) | There is a best price, and it is not "as high as possible". Some people simply go without |
| Switching costs tend to give "bargains, then ripoffs": cheap to get you in, expensive once you are in ([Farrell and Klemperer](https://eml.berkeley.edu/~farrell/ftp/lockin2.pdf)) | Two phases with opposite good moves |
| The evidence is mixed. Small switching costs can even make markets more competitive; in weakly competitive markets they make things worse ([Cabral](https://pages.stern.nyu.edu/~lcabral/workingpapers/scostsAug08.pdf)) | Being stuck should only pay off when there is little competition |
| The effect can be modest: easier switching of US toll-free numbers cut wholesale prices by about 4.4% ([cited here](https://www.wne.uw.edu.pl/inf/wyd/WP/WNE_WP114.pdf)) | Do not make it a money printer |
| Windows was priced far below its monopoly price, in one model because a higher price would attract a rival ([Hall](https://web.stanford.edu/~rehall/Quantification-AER-May-2000.pdf)) | A high price should invite competitors |
| With strong network effects, allowing piracy can raise a monopolist's profit ([Conner and Rumelt](https://ideas.repec.org/a/inm/ormnsc/v37y1991i2p125-139.html)) | "Free for students" is a real strategy |
| A safe leader has less reason to innovate ([Arrow, discussed by Shapiro](https://www.nber.org/chapters/c12360.pdf)) | Coasting should be tempting, then dangerous |

### What Adobe did

| Step | What happened |
|---|---|
| Buy the rival | Adobe got FreeHand with Macromedia in 2005 and announced in 2007 it would stop developing it. A lawsuit said Illustrator went from $399 to $599. That is the plaintiffs' claim; a judge [let the case go ahead](https://courthousenews.com/web-designers-can-fight-for-crippled-freehand/), and I did not check how it ended |
| Rent instead of sell | Profit fell 65% in 2013, from $833M to $290M ([10-K](https://www.sec.gov/Archives/edgar/data/0000796343/000079634314000004/adbe10kfy13.htm)). Two years later [revenue was up 15%](https://www.theregister.co.uk/2015/12/11/adobe_q4_fy2015_results/) |
| Raise the price | The full bundle went from about $50 to $70 a month by 2025, according to [price trackers](https://subscriptionpriceguide.com/services/adobe-cc/) |
| Make leaving expensive | Hidden cancellation fees led to a [$150M settlement](https://www.newsshooter.com/2026/03/13/adobe-has-agreed-to-a-150m-settlement-for-hiding-fees-and-preventing-consumers-from-easily-cancelling-software-subscriptions/) in March 2026, without admitting fault |
| Buy the next rival | Regulators stood in the way of the $20B Figma deal. [It cost Adobe a $1B fee](https://fortune.com/2023/12/18/adobe-figma-breakup-european-regulators-merger/) |
| The answer | Canva made the rival Affinity suite [free](https://www.howtogeek.com/affinity-is-now-a-free-adobe-photoshop-and-illustrator-alternative/) in 2025 |
| The score | $23.8B revenue in 2025, [about 37% operating margin](https://vectorshift.ai/research/companies/adobe/earnings/2025-q4-summary) |

### Two other squeezes

- **VMware** after Broadcom bought it. In a survey, [87% said they were cutting back, but only 4% had fully left](https://www.networkworld.com/article/4180754/will-broadcoms-vmware-strategy-keep-paying-big-dividends.html), and revenue still grew 13%. Lesson: stuck customers pay **and** quietly start leaving. The bill comes later.
- **Unity** announced a fee per install in 2023. Developers revolted, the free engine Godot [doubled its users](https://gameworldobserver.com/2024/03/27/godot-doubled-user-base-after-unity-controversy), and the fee was cancelled a year later. Lesson: changing the terms for people who already depend on you hurts most.

## What the game does today

### The price of being alone (calculated)

A product's sales are its appeal divided by the appeal of everything on sale. Price is part of appeal. When you are alone, you are divided by yourself, so the price drops out. Only above 1.75x the fair price do sales fall, to zero at 2x.

| Your share at a fair price | Best price | Extra income | At 1.75x you keep |
|---|---|---|---|
| 100% | 1.75x | +75% | 100% of customers |
| 95% | 1.26x | +16% | 51% |
| 90% | 1.18x | +9% | 34% |
| 70% | 1.10x | +2% | 15% |
| 50% | 1.00x | none | 10% |

This is a cliff. In real life 95% of the market is nearly as good as 100%. Old products still count a little, and so does a rival's announced release, so an exact 100% is rarer than the count below suggests.

### Everything else (checked)

| In real life | In the game |
|---|---|
| Stuck customers | No. Users leave at a fixed speed per product type, whether or not there is a rival |
| Raising the price on a live product | Punished for good, everywhere: +10% loses 27% of new sales, +25% loses 57%. Monopolists too. A new version starts clean |
| Subscriptions | Exist, for the player only: AI companies never use them. Existing subscribers do not react to a price rise at all until 1.75x |
| Moving buyers to subscriptions | Punished a little: the bonus for being a sequel is cut by 25% |
| Is renting better? | For a 2D Editor, a plain subscriber pays 0.46x the one-off price in total. With online features and constant updates it reaches about 1.8x (upper end) |
| Anger about prices | Lower review scores, but I found no link from reviews to sales. Fans depend on quality, not price |
| High profits attract rivals | No. AI companies go where the fewest releases are planned. They do not look at who already sells there, or what they earn |
| AI monopolists squeeze | In shops, no: they always ask 0.8 to 1.1x the fair price. For tools, our mod now lets AI owners choose Cheap, Normal or Expensive once a year, but that hurts only a little (see below) |
| Buying rivals | Allowed when you own all their shares. Nobody objects |
| Antitrust | None in the game itself. The mod adds it with the game's own lawsuits, see "Second rule" |

In our mod, one part already works like a monopoly: if you own the only modern option, companies must take it, and "Expensive" makes them look at products up to two years older. But nothing gets harder to leave over time.

### Monopolies are common (counted)

Markets with a product under five years old, idle player:

| | One company | Two | Three or more | Leader has over 70% of users |
|---|---|---|---|---|
| 1990, 1 world | 18% | 31% | 51% | 63% |
| 2000, 6 worlds | 30% | 36% | 34% | 70% |
| 2010, 6 matches | 25% | 35% | 40% | 65% |

About a quarter of all markets have one seller, and that seller never uses it. So these rules would shape the whole world, not only your company.

## What I would build

One new idea, **hold**, plus three things the game already has. There is no Trust number: market recognition does that job.

| Part | In the game today (checked) | What we would add |
|---|---|---|
| **Hold**: how hard it is to leave you | Good apps already help sell an operating system, and apps can only be sold to users of the systems they run on | Users stay longer and accept a higher price when more is built around your product |
| **Market recognition** | Grows when you sell good products and multiplies your sales. Price does not touch it | Squeezing costs you recognition, so your next products sell worse too |
| **Lawyers** | Lawsuits exist: settle, or let staff with the Law skill work on the case before the deadline. Losing costs money and business reputation; even winning costs a little reputation | A new reason to be sued: abuse of a monopoly |
| **Rivals** | Do not look at who earns what | High prices in a market you own attract a challenger |

### Hold comes from the ecosystem

In the game, Computer, Console and Phone (from 1995) are all kinds of Operating System, and many products run on both Computer and Phone. So the ecosystem you described can be counted from what exists:

- a computer system and a phone from the same company;
- apps other companies make for them;
- your own apps on them;
- products built with your tools (the 2D Editor, for example).

If you ask developers too much, they stop making apps and your hold falls. An ecosystem has to be looked after.

### Your moves

| Move | You gain | You pay |
|---|---|---|
| Cheap for companies (exists) | More products built on yours, more hold | Income |
| Release a phone, make your own apps | Hold | Development money |
| Move to subscription (exists) | Steady income; price rises reach existing users | A bad year |
| Raise the price | Money now | Recognition, users, a challenger, a lawsuit |
| Hire lawyers | You can win the case and go on | Wages, always |
| Settle | The case is over today | Money, and it can come back |

### AI companies do it to you

If your game needs a 2D Editor and one company owns that market, its price goes up at your next project. You pay, switch, or build your own. That gives you a reason to break a monopoly, not only to own one. Tested in "When an AI company squeezes you" below.

## The simple model

[playground.html](../research/monopoly/playground.html) has sliders. `node research/monopoly/situations.js` prints every situation. The code is in [model.js](../research/monopoly/model.js); the playground holds its own copy.

You and one rival for 30 years, month by month, sometimes with a challenger. **From the game:** the price curve, the 1.75x limit, the quality curve, ageing and how users leave. **Simplified:** recognition, a new version every four years, one market, and court decided only by the number of lawyers. **Guesses:** every strength in the new rules (`G` at the top of the file). It shows which rules make an interesting choice, not real amounts of money.

"Squeeze" means 1.5x the fair price from year 12. All rows below compare with always asking the fair price in the same situation.

| Situation | Money over 30 years |
|---|---|
| Today's game, alone, 1.75x from the start | +82%, nobody pushes back |
| Subscription, one product, squeeze | -39% |
| Subscription, ecosystem, squeeze, no lawyers | -2% (two lost lawsuits, one challenger) |
| Same, 6 lawyers | +6% |
| Same, settle every time | +6% |
| Same, but new customers pay the high price too | -47% |
| Same, but you stop improving | -58% |
| Ecosystem, 2x instead of 1.5x | -55% |

When a better rival arrives in year 15 and you ask the fair price, one product drops from about 53% to 48% of users. The ecosystem stays at about 84%.

### What it taught us

1. **The ecosystem is what makes squeezing possible.** With one product it is a mistake, with the ecosystem it is a gamble.
2. **Squeeze existing customers, not new ones.** With the high price for everybody, it fails even with the ecosystem.
3. **Too many punishments kill the fun.** In the first version the lawsuit, the challenger, the lost recognition and the leaving users each made sense, but together a fair price always won. They need to be mild.
4. **Lawyers become part of the strategy.** Without them the best price is about 1.1x. With 9 lawyers it is about 1.45x, but only with the full ecosystem; otherwise their wages cost more than they bring in.
5. **The gains are small.** The best squeeze adds about 6%. The bigger effect is timing: more money in the first years, a smaller company later.

Halving the guesses or raising them by half, one at a time, kept the best price without lawyers between 1.0x and 1.35x.

## When an AI company squeezes you

[squeezed.html](../research/monopoly/squeezed.html) has the controls, `node research/monopoly/owner.js` prints the tables, the code is in [owner.js](../research/monopoly/owner.js). An AI company owns the 2D Editor your games need, and 15 other companies use it too. Averages of 40 simulated markets over 25 years.

**Counted in saved matches** (2000 and 2010): a typical 2D Editor earns about what a typical game does ($92M and $68M against $73M and $77M), and 20 to 30% of games were made while only one company sold modern editors. **From the game and our mod:** an editor takes 35/40 of the work of a game, tool prices, how companies differ, the cost of older technology. **Guesses:** how fast hold grows, how fast the owner raises its price, challengers, court.

### In our mod it now hurts a little

- **The price of a sole seller was fixed on 24 December 2026.** Before, a tool without a rival counted as average, so a sole seller asked less than a leader with a worse rival (at most about 1.3% of a game's sales against 2.0%). Now its own quality counts: a good editor (quality 0.8) can ask up to about 3.6% from a game that needs three tools.
- For a studio making one game a year, that is about 0.9 of a game in 25 years. Making your own editor early and selling it now beats paying. From about year 9, paying costs only 0.1 of a game more than the best other answer.
- Not tested in matches: the player as the sole seller of a tool.
- These are upper limits. The mod also caps prices by how well known the maker is, which the model leaves out. In 12 test matches the typical (median) sole seller asked 1.55%, against 0.79% before the fix.
- In the saved matches about 2% of tool uses would still be cheaper from the same maker without rivals, when the rivals are very poor.

### With hold, the answer depends on when you act

The owner may now ask as much as its customers will bear. Its price climbs to about 9% in year 5 and settles near 7% after a challenger has arrived. Sole seller, one game a year, in games won or lost over 25 years compared with the mod's Normal price:

| Your answer | Act in year 3 | Year 6 | Year 9 | Year 15 |
|---|---|---|---|---|
| Keep paying | -1.2 | -1.2 | -1.2 | -1.2 |
| Switch to another editor | -0.2 | -0.3 | **-0.3** | -0.7 |
| Make one, only for yourself | -1.3 | -1.4 | -1.6 | -1.7 |
| Make one and sell it | **+1.9** | **+1.0** | -0.6 | -1.6 |
| Send 5 lawyers | -0.3 | -0.6 | -0.5 | **-0.4** |

- **Early, a squeeze is a chance:** angry customers come to you. Without a squeeze the same editor, made in year 3, brings only 0.15 games.
- **Late, everybody is used to the owner or the challenger,** so your editor finds few buyers.
- **Lawyers only help against a real monopoly.** With a rival in the market the owner is below 70%, there is no case, and you pay them for nothing. Switching is then the answer.
- **An editor only for yourself is never the best answer** in any case tried.
- **Greed eats the owner too.** After 25 years it has kept about 10% of its other customers. With a rival around, an owner that thinks ahead earns about 10% more. AI owners should differ in this, and the game's business sense value can decide it.

### What it means for the rules

1. Challengers must be slow. When one came in year 4, waiting and then switching nearly always won.
2. The sole seller's tool price had to be fixed first (done). Without it no AI monopoly could matter.
3. Halving and doubling every guess, one at a time, left selling your own editor as the best answer in year 6 in most cases. Switching wins only when challengers come twice as fast, or when your editor sells half as well (for studios with up to one game a year).

### An Adobe run, as it would play

The 2D Editor is the right product: games, office software, antivirus, audio tools and web tools all need one.

1. **1980s, bargain.** Good editor, cheap for companies, free for students. Little money, hold climbs.
2. **1990s, the standard.** Most games are built on yours. A rival appears: beat it, or buy it before you pass 70%?
3. **2000s, the switch.** The next version is subscription only. One bad year, then steady income.
4. **2010s, the squeeze.** Three price rises. Record profit, recognition slipping, lawyers busy.
5. **2020s, the bill.** A challenger and a lawsuit arrive together. Hold on, reform, or sell at the top?

## First rule: raise for regulars

In the mod since 24 December 2026 (`Hold.cs`), tested in test matches. The changed window has not been seen on screen.

**Replaced on 27 December 2026 by Extortion, a plain price above Expensive for everyone, see [CONTRACTS.md](CONTRACTS.md). This section and its tables describe the old rule.** It was a choice in Price for companies: Raise for regulars. New customers paid Normal. Companies that were used to your products paid more. AI owners could choose it too, also against you.

| | How it works (all numbers are guesses) |
|---|---|
| Getting used to you | 25% for each product in a row built with yours, up to 75%. Plus 12.5% for each other type of your products they use, up to 25% |
| What it does | Leaving costs them something, up to as much as half the difference between a useless and a perfect tool |
| What you can ask | On top of Normal, up to 7.5% of sales for all tools together, or 0.3 of a standard computer part |
| What it costs you | Everyone who pays it is only half as used to you afterwards, and your name goes down for five years |
| Expensive | Nobody gets used to a maker while paying Expensive |
| AI owners | The more business sense, the less they raise |

**Is it a real choice?** `node research/monopoly/regulars.js`, 200 simulated markets of 25 years, income compared with always Normal:

| Situation | Always raise | Cheap for 6 years, then raise | Raise only while most are used to you |
|---|---|---|---|
| One product, one good rival | -25% | -5% | -9% |
| Several products that belong together, one rival | -37% | **+19%** | **+17%** |
| Alone | -9% | -11% | **+25%** |
| Alone, a rival comes in year 8 | -22% | -30% | +5% |

So in the model the ecosystem and the timing decide.

**In real matches** (24 per choice, ten years, six worlds of 2000; what other companies paid you, compared with Normal, with the 95% range):

| You are | Always raise | Expensive | Raise after five years |
|---|---|---|---|
| The only seller of 2D editors | +7% (+1 to +13%), 31 customers instead of 39 | -12% (-38 to +14%) | -6% (-28 to +16%) |
| Owner of a product of every type | +7% (-23 to +38%) | -9% (-28 to +10%) | +13% (-10 to +35%), after five years at Cheap |

- **Expensive is no longer the obvious choice for a sole seller,** as it was in the model. New rivals and open source arrive.
- **Raising earns a little more now and costs customers.** Only the +7% of the sole seller is outside chance. The table compares six choices, so even that one could be luck.
- With a normal rival the test says nothing: the player had only one or two customers.
- **The market stays healthy:** 24 matches with and 24 without the rule show no clear change in number of products, quality, sales or cash of AI companies. All 38,973 payments that could be checked were right.
- Not tested: more than ten years, and an AI company raising its price for the player.

Table: [2026-12-24-regulars.txt](../research/headless/results/2026-12-24-regulars.txt).

### Business and consumer products

| Product | What holds the customer | What we do |
|---|---|---|
| Tools and parts that companies build with | Products in a row, other products of the same maker | In the mod, see above |
| Business products ([BUSINESS-CUSTOMERS.md](BUSINESS-CUSTOMERS.md), not built) | Their 3-year contract, then the same rule: contracts in a row instead of products in a row | The same choice raises the price **only when a contract is renewed**. The small businesses, who are one line, use an average. The limits stay, so a new company can always get in |
| Consumer products | A computer system, a phone and the apps on them | Later: it changes sales of every product. Shops have one price for everybody, so there is no price for regulars there; a price rise in a subscription does that job |

A maker's business products and tools count together: a company that runs on your database and builds with your editor is held by both.

Already in the mod, so not built twice: **challengers** are the rich companies that copy what earns a lot, and open source projects. **Recognition** is the company's name. The lawsuit is in the mod too, see below.

## Second rule: the monopoly lawsuit

In the mod since 24 December 2026 (`MonopolyCourt.cs`), tested in test matches. All numbers are guesses.

**Owning a market is allowed, and so is a high price. Doing both for long ends in court.**

| | How it works |
|---|---|
| Owning a market | 70% of the products other companies built in the last three years with a type of product use yours (your subsidiaries count as you). At least 8 products, or it is not a market |
| Squeezing | You ask Expensive or Raise for regulars today, and customers pay more than the normal price because of it |
| Warning | After 12 months: "Companies complain about you". The price window also says it before you choose |
| Stopping | Back to a normal price and the complaints fade as fast as they came, even while old deals run on |
| Lawsuit | From 24 months, a chance of about one in six each month. The company that paid the most extra sues for 1.5 times everything above the normal price, in the game's own window: settle, or let your lawyers work on it. The more of the market you own, the sooner the chance to settle ends and the more reputation the case costs; your lawyers get slightly more time. Small sums (under $100,000 extra) never go to court |
| Other companies | The same rule. They have no lawyers in the game, so they give 75% of the extra back, to you too, and ask normal prices for five years |

**In real matches** (24 per choice, ten years; what other companies paid you minus the claims, against always Normal, with the 95% range). The player paid every claim in full, so lawyers can only make this better:

| You are | Raise, no lawsuits | Raise, with lawsuits | Raise and stop after 18 months | Expensive, with lawsuits |
|---|---|---|---|---|
| The only seller of 2D editors | +17% (-2 to +37%) | +18% (-6 to +42%), sued in 16 of 24 | +23% (+11 to +35%), never sued | +7% (-11 to +25%), sued in 15 of 24 |
| Owner of a product of every type | -1% (-21 to +18%) | -6% (-17 to +5%), sued in 1 of 24 | +5% (-5 to +14%) | -3% (-17 to +11%), never sued |

- **The lawsuit is a real bill, not a disaster.** A claim is about $11M, against $124M earned in ten years by a sole seller who keeps raising.
- **Stopping in time is at least as good as going on.** The differences between the choices are inside chance, so no choice is clearly best.
- **It only hits a market you own.** Somebody with a product of every type owns hardly any of them, and was sued once.
- **Other companies are caught 1.7 times per ten years** and give back $8M in total. No clear effect on the whole market: products, quality, sales, cash and bankruptcies stay the same. All 78,097 payments that could be checked were right.
- **The real buttons work:** in 12 matches the window opened 9 times. Settling took exactly the claim, and court made a normal legal case.
- Not tested: lawyers winning a case, the warning and the price window on screen, and loading a real save in the middle of a complaint (saving and loading the data itself was tested).
- An AI owner cannot be sued by you: they always settle by themselves.

Table: [2026-12-24-lawsuit.txt](../research/headless/results/2026-12-24-lawsuit.txt).

## Is it fun?

- **Fun:** when to stop squeezing. You see the risk, and greed is your own choice.
- **Fun:** being the victim. It makes "build my own" a real decision.
- **Not fun:** a random fine for being successful. A lawsuit must come from your prices, never from size alone.
- **Not fun:** a menu of evil buttons where one is always right. Each move needs a match where it loses.
- **Leave out:** region prices, separate contracts per customer, new court screens. The game's own lawsuit window is enough.

## Order of work

| Step | Result | Fun | Risk |
|---|---|---|---|
| 1. Hold, and recognition lost by squeezing, for companies that build on a product, AI owners included | Squeezing and being squeezed | High | Low: the mod already decides these choices, and test matches can test it |
| 2. Challengers | Greed has a price | High | Medium: must not flood markets |
| 3. The same for ordinary buyers: slope instead of cliff, price rises, subscriptions | The full Adobe run | High | Highest: changes sales for every product |
| 4. Monopoly lawsuits, using the game's lawyers (done for companies that build on a product) | A reason to keep a legal team | Medium | Medium |
| 5. Student edition, exit fee, blocked takeovers | More ways to play | Medium | Low |

Start with step 1. It fits the "Price for companies" window and is worth having even if we stop there. Step 1 without step 2 would favour the leader too much, so plan them as a pair.

**Done when** (test matches, many seeds): squeezing from day one earns less than bargain-then-squeeze; never squeezing is a good choice in some matches; no product type disappears; and the richest company does not simply keep getting richer.

### Can a mod do it?

- Price effect, user numbers and the AI companies' project lists can be changed by mods, and lawsuits can be started from a mod (checked). Changing them daily without side effects is untested.
- A live product cannot be turned into a subscription. It has to be the next version, just like Creative Cloud.
- The new company name rule (Unknown, Known, Famous) is already based on market recognition, so squeezing would lower your name too, without a new number.

## Apps only on your own system (built, 28 December 2026)

**The rule:** when an app runs only on its maker's own systems, some of the people it turns away buy that system to get it. The rest buy another app. No button and no lawsuit: you choose by picking the systems in the game's own design window, and porting the app ends it. It works the same for every company. Code: `ConsumerHold.cs`, off with `Exclusive` = 0.

- **Who is turned away:** people on other systems who would have picked this app, by the game's own split between the apps on each system.
- **Who follows:** at most 70% of them. Less if there is another good app on their system, if your system is worse, old or dear, or if the app costs less than half as much as the system.
- **Who stays (the hold):** fewer people leave your system, at most 64% fewer. The hold is 2 x how much your users would miss your apps (what part of them would choose the app, how much better it is than the next one, how much it costs) x how big and well known you are (your share of the market, full at half of it, and the game's market recognition). It fades over five years or when a better app comes out, and faster if you overcharge for the system. Famous makers may overcharge up to twice as long.
- **Who buys again:** of the people who are held although their old version has had its day, up to 5% buy your newest system instead of going on with the old one. Fewer if it is worse than theirs, old or dear.
- **Rivals:** 30% of the makers of systems believe in it, always the same ones. They have one app at a time made for their own system, in the game's normal way, with their next free slot. After a year they look at the numbers and open it up if it does not pay. If you have a system too, you hear about it while they are making it. `ExclusiveOthers` = 0 switches this off.
- **Left out on purpose:** apps that are exclusive to somebody else's system. That needs deals between companies, which the game does not have for this.

### Is it fun?

Yes. A hit on a good system earns 7 to 13% more in three years if only that system has it. A weak app, a cheap tool or a poor system makes no clear difference. So you have to judge your own app and system first, and bring out new versions to keep the hold.

- **Being big and famous counts:** the hold keeps 38% more users for a big, famous maker after three years and 15% more for a small one.
- **Charging more hardly works.** 1.75x the fair price is the best for everybody, with or without the hold, because the game cuts sales above it and stops them at 2x. At 1.85x the hold softens the fall for a famous maker (+18% income).
- **Buying the next version pays for the big and famous only:** +9% income in three years, nothing measurable for a small maker.
- **Rivals do it, but it hardly hurts:** 1 to 7 exclusive apps in ten years (2.6 on average). A small maker of systems earned the same with and without them (0% +- 4%). Ordinary products lose nothing either. There are 1.5 fewer new systems of 17 in ten years, because those makers also make apps.

### Did the model get it right?

`research/monopoly/exclusive.py` got the direction right (good systems gain, poor ones do not), but it is older than the hold by size and the upgrades, so its numbers are too low. The guesses before every round of matches are in `exclusive-predictions*.txt`, with the ones that were wrong: rivals who never chose it (twice), a hold that counted owners of the app (only 1 to 3% of the users own one), and upgrades that made big makers 70% richer (mostly a fault, see RESULTS.md). Numbers in RESULTS.md.

## Open points

- The price table comes from the formulas. One test match with a single seller at 1x and 1.75x should confirm it before step 3.
- The strength of hold, the 70% line and all speeds are guesses. The model has not been compared with a real match.
- Lowering recognition from a mod is untested.
- Sources were read as search extracts, not in full. Price trackers and surveys are weaker than the company filings.
