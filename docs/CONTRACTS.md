# Licence contracts: design

Status: steps 1 and 2 are built and tested (see [RESULTS.md](RESULTS.md)). Balance is tested without the game window (see [research/headless](../research/headless/README.md)). Steps 3 and 4 are design only. "Checked" means read in the installed game's code (Beta 1.8.42) or measured in the 2020 test save (Strict + Hardware).

## The idea

The owner of a part or tool sets the terms for using it. Companies compare the offers and sign the one that is worth most to them. Money keeps flowing after release, and the owner can see who uses the product and what each user pays.

## What the game does today (checked)

- A licence costs a monthly fee per worker during development, then nothing.
- AI companies rank options by feature score and tech year, plus a little randomness. **The licence price is not part of the ranking.** The product's retail price only has to pass a fairness check, and a player's product is sometimes turned down because of business reputation.
- **The quality of a chosen tool has no effect.** `SoftwareType.MaxQuality` calculates one, but nothing calls it. In the save, tool quality and product quality are unrelated (games -0.12, desktops 0.17, laptops 0.03). Only tech level matters.
- AI companies do pay for hardware parts: each unit is bought at 1.2 x the parts price. The money goes to nobody.

Two consequences: a better product gives nobody a reason to pay more, and a bad contract scares nobody away. Contracts only make sense if both are changed.

## The contract maker

| Term | What it does | Good for |
|---|---|---|
| Development fee | Today's monthly fee; can be zero | Editors, developer tools |
| Signing fee | One payment at the start | Engines, chip designs |
| Price per unit | Paid for every copy sold | Processors, memory, cases |
| Revenue share | A percentage of the buyer's sales | Engines, backends, databases |
| Free until | Nothing is owed below a number of units or an amount of revenue | Attracting small companies |
| Volume price | A lower rate above a number of units | Winning big PC makers |

Presets fill these in: **Parts supply**, **Engine deal**, **Database licence**, **Free to use**. Later additions: exclusivity, minimum yearly payment, "not for my competitors".

Rules:
- A signed contract is fixed for that product. New terms only apply to new projects.
- Your own products, and companies in the same group, stay free for tools. Computer parts cost them the making price.
- For parts, the unit price replaces the generic part cost instead of being added to it.
- All contracts on one product together are capped, so nobody can sign away their whole income.

## How AI companies decide

For each offer:

    value = expected sales x gain from a better part
          - signing fee - development fee - expected unit price or revenue share
          - penalty for risk

1. **Expected sales** come from the company's own earlier products of that type, or the market median if it has none.
2. **They can be wrong.** In the save that forecast is about right in the middle, but one time in ten it is under 0.26x of the real result and one time in ten over 4.9x. This makes terms interesting: a revenue share is safe for a company that may flop, a signing fee is a bargain for one that has a hit.
3. **Personality.** The game already gives each company a business-sense value. High: compares carefully. Low: overvalues fame and ignores small print.
4. **Limits.** It must be able to afford the signing fee, and it refuses contracts above a share of expected sales.
5. **There is always a way out.** If every offer is refused, it takes the best option on the standard licence. Without this, greedy terms could stop whole product types from being made.
6. AI owners need contracts too: a preset per product type, adjusted by business sense, and lowered when nobody signs.

### First trial of the rule

Run outside the game on 645 real choices from the save (typically 5 options each), with rivals asking 1%. Share of buyers won:

| Your terms | You have the best product | You have the worst product |
|---|---|---|
| Free | 89% | 1% |
| 1% | 71% | 0% |
| 2% | 49% | 0% |
| 5% | 8% | 0% |
| 10% | 0% | 0% |

The direction is right: quality earns a higher price, and greed loses buyers. The exact numbers depend on how much quality is worth, which is my guess (0.2). At 0.1 the 2% column falls from 49% to 28%, at 0.4 it rises to 68%. Free but bad should win more than 1%, so the rule needs a stronger pull for small companies.

### As built in step 2

At the end of the day a company starts a project, the mod compares, for each part, every product it could have licensed:

    value = expected sales x (0.2 x quality + a pull towards the popular choice) - licence fee

- Expected sales: median of the company's own products of that type that are 1 to 10 years old, or of the whole market.
- Business sense: low means misjudging quality (by up to 0.15) and following the popular choice (up to 0.1).
- It skips fees above a quarter of expected sales or above its cash. The game's own pick is always allowed, so nobody is left without a part.
- Your business reputation counts as in the game: a poor one makes companies pass over your product.
- **Technology: up to two years behind is allowed**, at 0.1 (on the scale of the quality term) per year, and the product is held back to that technology. The game plans a project around the part it picked itself, one of the newest, so asking for the same technology left most companies with one valid option. Older than two years never counts.
- Products you order from a subsidiary keep the parts you picked. For its own projects, see the supply policy in [SUBSIDIARIES.md](SUBSIDIARIES.md).

The finished product then gains or loses quality: 0.15 x how much its parts are better than what companies usually pick, averaged over its parts. Counting from the usual pick instead of the average part stops the whole market from drifting upwards. Projects that were already running are left alone.

**Your own products follow the same rule.** The Dependencies page of the design window shows the quality of each chosen tool, and what they do together ("about -4% quality"). The change is made once, when the project goes into beta, and a message names the best and the weakest part. Parts are compared with what was on sale when the project began, so a long project is not punished for new rivals. Contract work and add-ons are left alone, and so are projects already in beta when you first switch the mod on.

### Prices that follow quality (built)

Every part is compared with the others of its type on sale on the day a project starts. `place` runs from 0 (0.25 or more below the average quality) to 1 (0.25 or more above it).

| | Price |
|---|---|
| Computer parts | standard component price x (0.8 + 0.6 x place²), so 20% off to 40% extra |
| Tools and engines | 8% x place² of the product's sales, divided by the number of tools it needs |
| Your own parts and your group's | making cost (60% of the standard price) for computer parts, free for tools |

- The price climbs steeply near the top on purpose. With a straight line, either the best or the cheapest part would always win.
- The price is fixed when the project starts. Later price cuts only count for new projects. For a product ordered from a subsidiary, that is the day the subsidiary starts.
- The game charges the standard component price itself, so the mod only books the difference: extra costs or savings under the cost of copies, shares of sales under licences.
- Age has no effect of its own. It was built and removed on 23 December 2026: it made some options beat others on both quality and price, which left the player fewer to weigh.
- AI companies weigh these prices: `sales x ((0.2 x taste x quality + liking + popularity) / number of parts - price) - licence fee`.
- **Companies differ.** `taste` is 0.1 for a third of them (budget makers), 1 for a third and 1.9 for a third (premium makers). `liking` is up to 0.08 for or against each supplier, and one company in three adds 0.08 for a supplier it used before. The same company always has the same character.
- The terms of a project are written down on the day it starts, and used again at release. Products that are already out without a deal get one when the save is loaded: the market of the day they started, but no more than the maker's name allows today. No back pay.
- Before a new game the game simulates the years before the start. The mod takes part once a month: choice of parts, prices, names, deals and payments, without the copying described below and without open source. It stops after 60 seconds of its own work; what is left makes a deal at the start. `Presim` = 0 in the settings switches this off.
- The game's small monthly licence fee stays.

### Your own price (built)

For every product of yours that others build on, you choose what they pay. It opens from **Price for companies** in My Releases (next to Change price), in the Action list of the product's own window, and in **Used in**.

| Choice | Computer parts | Tools and engines |
|---|---|---|
| Cheap | 0.15 x standard price less than normal. For parts you make yourself: no more than the cheapest rival, but at least 1.1 x what the components cost | half the usual share of sales |
| Normal | the price that follows quality, above | the same |
| Expensive | 0.3 x standard price more | 1.5 x the usual share, plus 1% divided by the number of tools |
| Extortion | 0.6 x standard price more | 2 x the usual share, plus 2% divided by the number of tools |
| Not for sale | only you and your subsidiaries can start new products with it | the same |

- The window is only a table: what they pay, what you keep of each computer part you make (red for a loss), how many of the projects started in the past year would take your product, and what you could earn. The last row is what rivals ask. "Would choose it" already leaves out companies that will not deal with you because of your business reputation.
- The rest is where you need it: what businesses spend is a row in the design document, what a copy costs and what companies pay for it are rows in the game's window for ordering copies, and the reason nobody picks a product is in *Supply chain*.
- Budget companies (a third) hardly mind the age of a Cheap part.
- The forecast asks each project started in the past year with the same rule the companies really use. It is an estimate: the companies' own misjudgements are drawn anew.
- **Companies mind the price of your computer parts more than the rule for AI prices says**: 0.2 (on the scale of the quality term) per standard part price above or below Normal. Added when part orders came, because you now pay for the components: without it Expensive usually won.
- "You could earn" is after the components of computer parts, not after wages, factory or transport.
- Not for sale: a company that wanted your product takes the best other one, if need be an older one. If there is none at all, it still gets yours at the Expensive price, so no product gets stuck.
- The price counts from the day a project starts. Running projects and finished products keep theirs.
- **Used in** shows the choice per product, and products in development that have picked yours. A message tells you which companies started one.

### A company's name decides its price (built)

The same rules count for you, your subsidiaries and all other companies.

- **Name**, 0 to 100% per type of product: fans of that type (the game's own number), or half of the fans elsewhere. Each product other companies released in the last five years with your part inside adds 6% of what is missing, up to half.
- **Normal needs 25%, Expensive 60%, Extortion 85%, Cheap needs nothing.** What is missing counts against you: 0.6 (on the scale of the quality term) x the gap. With fewer than three other makers it counts less, and with none not at all.
- **No price cap by name any more** (24 December 2026). It can be switched on for tests with `Haggle=1`. What is missing in your name still counts against you.
- **Business reputation:** at Cheap, half of the companies that would not deal with you still do. If they have no other option, they deal with anyone.
- **Other companies choose Cheap, Normal, Expensive or Extortion themselves**, when a product is new and once a year after that, with the same forecast you see. Less business sense means more mistakes. All versions of a product by one maker get the same price, so a maker does not compete with itself. How often they choose Extortion depends on the competition: almost always without another maker, about one in ten with five or more ([RESULTS.md](RESULTS.md), "Extortion and competition").
- **Companies get used to a maker** (`Hold.cs`): 25% for each product in a row built with its products of one type, up to 75%, plus 12.5% for each other type from the same maker, up to 25%. At 100% staying is worth 0.1 on the scale of the quality term. Switching to another maker sets the first part back to 0. A product bought at Expensive or Extortion adds nothing.
- **Extortion** is a price like the others, one step above Expensive and the same for everyone. The fewer other makers there are, the better it works. Other companies use it too, also towards you. Until 27 December 2026 this was "Raise for regulars": Normal for new customers and more for companies used to the maker. Nobody had asked for that rule and it was hard to understand, so it is gone. Old saves that used it now ask Extortion.
- **The monopoly lawsuit** (`MonopolyCourt.cs`): whoever supplies 70% of a type to other companies' new products and asks more than normal gets a warning after a year. From two years on, the customer who paid the most extra can sue for 1.5 times everything paid above normal, in the game's own lawsuit window. Other companies give 75% back and ask normal prices for five years. Settings for tests: `Court`, `CourtPay` (1 pays at once, needed in test matches), `CourtShare`, `CourtMonths`, `Claim`, `Refund`. Details: [MONOPOLY.md](MONOPOLY.md), "Second rule".
- **A tool without any rival** is priced on its own quality (`place` = 0.5 + half its quality). Before, losing the last rival made a tool cheaper. Computer parts are unchanged.

Signing fees, thresholds and end dates are not built.

### Part orders (built)

Computer parts made by the player are supplied in batches, not paid per computer sold. Tools and engines stay licences, and AI companies still pay each other automatically.

- **The offer:** when a company starts a computer with your part, it sends a visitor to your reception, usually more than a year before the release. The offer says which computer, the price, how many computers they expect to sell, and the first order: 20% of that, due at the release, or within 3 months if that is later. Without a receptionist, with the game's deals switched off, or when the visitor leaves without being helped, the same offer comes as a message.
- **One answer for the whole deal:** after a yes, all later orders come by themselves.
- **Repeat orders:** when the delivered parts cover less than 2 months of sales, for 3 months of sales. Orders are between 1,000 and 1,000,000 units and use at most half the buyer's cash.
- **Where:** in *Supply chain*, when one of your computer parts is selected: one row per computer, what you have to do for it, and the buttons for that. The arrow on a message opens it. *To do* in the upper list counts the customers that wait.
- **Accept or decline** there, within a month. No haggling: the price is the one from the day the project started, so "Price for companies" decides it.
- **Stop supplying** ends a deal. What is still open costs the same as being late.
- **Orders ship from your stock** every day, nearest deadline first, and are paid on delivery. The first order waits until 4 months before the release, so shops can sell that stock until then. *Deliver now* sends a whole order at once.
- **Produce** starts the game's own production job for what is missing, including what shops will sell from the same stock until the deadline, in boxes of 1,000. The job's maximum goes down by what is delivered, so nothing is made that nobody ordered. *Pause production* sets the job's priority to 0.
- **Late:** a penalty of 10% of the missing value, and lost business reputation above 1,000 missing units. These are the numbers of the game's own printing deals.
- **Declined:** the buyer is lost for that computer. Before the release, if nothing was delivered yet, it takes the best other part that fits, or one up to 2 years older, or else a standard part, and the quality effect changes with it. After the release it uses standard parts.
- **Unanswered or late:** the buyer uses standard parts and asks again after 3 months. After two in a row it is lost in the same way.
- **Only computers that got parts** count as customers for your name.
- **The list of customers says it all, without a text below it:** how many they want, by when, what you have to do, price each, what you keep of each one you make (after components and the publisher's share of what is left after them) and expected sales. What not delivering costs appears over the Accept button. "Price for companies" shows it for parts you make, the window for ordering copies warns in red when a copy costs more than it brings in.
- **What to produce** is only shown when something still has to be made and no running production covers it, or when it will be late.
- **Your publisher** gets its share of what is left after the components, not of the whole price. For tools, which have no components, it still shares in the whole payment.
- **Price floor:** your Normal price is at least 1.2 x what the components of the part cost you. Without it many orders would have lost money. Cheap goes down to 1.1 x. Finished copies ordered from outside cost 2 x the components, so orders usually need your own factory.
- If you sell the product to another company, buyers first use up the parts you delivered. After that they pay the new owner per computer.
- Computers whose project began before this version keep the old payment per computer sold.
- The game's own `PrintDeal` was not used: it allows one job per product, so two companies could not order the same part.

## What you would see

- **Used in** (per product): every product built on yours, its maker, units sold, contract, paid last month, paid in total. Plus one line: sold directly / sold inside other products.
- **What my products cost** (built, same window): cost per unit = computer parts at their agreed price + other standard parts at the game's price + commission (tools, publisher, stores, lead designer, patents, framework, partners). "Paid in total" adds the development licences. Products in development are listed with the deals agreed so far. Assembly, ready-made copies, marketing and staff are not in it.
- **Price for companies** (built): the price per product, with a forecast for each choice.
- **Before you sign** (when you are the buyer): offers side by side, with the cost at low, expected and high sales.
- Messages when a company signs, refuses (with the reason: too expensive, too old, reputation) or ships a hit.

Active users stay as they are, since they also drive support work. Since 28 December 2026 the users of products built on yours add server load, see [FEEDBACK.md](FEEDBACK.md).

## How it can be built (checked unless noted)

- It needs a C# mod. The game's simple scripts run only on the player's own products.
- Product lists, tools, units, payments between companies, day and release events, new windows and saving mod data are all open to mods.
- The mod keeps its own books and pays daily from the change in units and income. The game has a built-in per-sale royalty, but it is a fixed percentage with no threshold and no end.
- AI companies choose a tool and start the project in the same step, so the mod corrects the choice at the end of that day, by replacing the licence. Built and tested in step 2.
- The replacement must have at least the same tech level, or features could become invalid.
- The quality effect has to be added by the mod, for AI projects (built and tested in step 2) and for the player's (built and tested).
- A tool list holds only paid tools. Parts from your own company must be recorded by the mod at release.

## Build order

| Step | Result | Done when |
|---|---|---|
| 1 | Records and the "Used in" window; parts paid per unit at the generic price | Payments add up in a 1980-2020 match, and the economy matches a match without the mod |
| 2 | Part quality matters; AI companies weigh terms | Better parts win more buyers, and no product type disappears |
| 3 | Your own price per product (built) | Changing terms visibly changes who signs |
| 4 | AI companies set and adjust their own terms | Prices settle instead of running to zero or to the cap |

Step 2 comes before the contract maker on purpose: without it, any terms you set would be ignored.

### Big companies copy what makes money (built and tested)

When someone earns a lot with a part or tool, the richest companies notice, and now and then one of them makes its own. High profits then bring rivals. It was meant to replace the price cap by name, but it comes too late for that.

| Question | Rule (`Copycats.cs`) |
|---|---|
| What do they see? | What other companies paid each maker for a type of product, over about a year. A new success therefore takes some months to show |
| When is it tempting? | When a copy would earn more than a normal product does in its whole life. They count on half of the best maker's income for three years, and on less when others are already making one |
| Who can do it? | The 10 richest companies, if they have three times a normal product's earnings in the bank, and do not make this type already |
| Do all of them? | No. Each decides for itself, from rich to less rich. Better business sense and a bigger prize make a yes more likely. The first yes is the only one |
| How often? | Once a year for each type of product |
| How long does it take? | They wait until they have room for a project, then need the game's normal development time |
| What does the copy cost them? | The game's normal costs, and the project they would have done instead |
| What do you see? | A message when they start, with the year it should be out: always when you are the one being copied, and when somebody else is, only if you earn well with that type yourself |
| Who can be copied? | Everyone, by the same rule. Your subsidiaries never copy by themselves |

How it works: the game lets each company start projects from its own list of product types. The mod sets that list to the copy until the project has started, then puts the usual list back. The game does the rest. If the mod is removed from a save in those few days, that company keeps making only that one type.

- **Result:** about 5 copies in ten years, about 3 processor makers instead of 2, no flood. See [RESULTS.md](RESULTS.md).
- **The price cap is off** (24 December 2026). Without it Expensive earns an unknown company the most on average, but sells in fewer matches. Most of that money comes from buyers who have hardly any other choice. See the third round in [RESULTS.md](RESULTS.md).
- **Decided:** it stays like this. Whoever has the only modern part can ask a lot, even without a name. Buyers do not postpone their product because of it.

## Open source (built, tested in test matches; the window not yet)

Volunteers fill gaps in the market with free tools (`OpenSource.cs`). They belong to the public domain, which the game already treats as free for everyone.

| Question | Rule |
|---|---|
| Which types? | Tools that others license. No computer parts, no operating systems |
| When? | Two makers or fewer, or an average price of 3% of sales or more, while at least 3 projects need one. After 18 months of that: 5% chance per month. At most 4 projects at a time. They stop after 24 months without users |
| How good? | The first version aims at 60% of the best paid tool's quality. Each version adds 5 points, up to 85%. Technology up to two years behind |
| New versions | Every 24 months |
| When does it end? | After 4 years without anyone building on it, unless you pay |
| What can you pay? | $5,000, $20,000 or $60,000 a month. Up to twice as fast, up to 100% of the best paid tool, and up to 40% more name for that type of tool. The name fades when you stop |
| What is the catch? | Your rivals get the better free tool too, and it competes with your own |

- Consumers can use it too. The game treats a free product like one with a fair price, so it takes customers from paid ones. It does not pull down the usual price of a category.
- Settings for testing: `Open`, `OpenGap`, `OpenChance`, `OpenLevel`, `OpenShare`, `OpenMost`, `OpenGiveUp`.

## Open choices

- How much a better part should improve the product. Now 0.15; 0.3 also kept the economy stable in four long test matches.
- Multiplayer: not planned.
