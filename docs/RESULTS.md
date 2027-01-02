# Test results

This page is a diary. Each section was written when its test was run, and says which version of the mod, the game and the expansions it used. Older sections describe the mod as it was then: rules have changed since, and some results were later found wrong and are marked so. Nothing was removed to make the mod look better.

**For the code as it is now**, read these two first:

- [Speed, and the release test (31 December 2026)](#speed-and-the-release-test-31-december-2026): 21 scripted scenarios, all passed, and 1,610 deals checked with 0 wrong payments.
- [FEEDBACK.md, "One test for everything"](FEEDBACK.md): the table of what is covered and what is still open.
- [Is the market more alive than without the mod?](#is-the-market-more-alive-than-without-the-mod-31-december-2026): 246 older matches with the mod against 101 without, and 30 against 30 with the code of 31 December.

Not repeated with the current code: the matches on the 2.0 beta (those are from 30 December).

The test matches run without a window, by script. The tables they produce are in `research/headless/results/`.

**Every match that was played is listed**, the bad ones too: [all-matches.jsonl](../research/headless/results/all-matches.jsonl) has one line for each of the 11,661 matches from 23 to 31 December 2026 (10,979 with the mod, 682 without). A line gives the run, the starting world and seed, the settings, the version of the code, the note written when it was started, and the key figures at the end: products, companies alive, cash, deals and what was paid for parts and tools. The full end state of every match is kept on my computer (1.6 GB, with content of the game and the expansions in it), so it is not in this repository. Ask in an issue if you want to see one.

# The first tests (22 and 23 December 2026)

Software Inc. Beta 1.8.42. Idle player, one day per month, Medium difficulty, all three expansions on. Market data was read from saves at checkpoints. Raw data and full tables: `research/soak-tests/`.

**These matches used Gaming Expansion 0.3.5.** It updated to 1.0.0 afterwards and the gaming links were redesigned. See "After the Gaming Expansion update" at the end.

## Verdict

The AI companies cope with the mod and use it. No market a product depends on ran dry in any modded match.

## The matches

| Match | Years | Products made | AI companies alive at the end |
|---|---|---|---|
| No Supply Chain (comparison) | 1980-2030 | 2,857 | 70 |
| Supply Chain | 1980-2010 | 1,624 (comparison at 2010: 1,612) | 71 |
| Strict + Hardware | 1980-2010 | 1,629 | 71 |
| Supply Chain, 2000 start | 2000-2010 | 1,361 | 62 |
| **Big run: Supply Chain + Hardware** | 1980-2030 | 2,819 | 73 |

## The big run

- **Everyone is working.** All 73 living AI companies released something in the last five years. None had negative money.
- **Output is normal.** 1% fewer products than the comparison over 50 years. By decade it was higher in the 1980s and 1990s and lower later; the largest gap was the 2010s (558 against 638).
- **Quality is normal.** Average by decade 0.71 to 0.74, against 0.71 to 0.75 without the mod.
- **Supply never dried up.** The AI only picks tools under five years old. The longest wait between releases was 4.0 years (Graphics Card); for databases it was 2.4, version control 1.3, processors 2.9.
- **The new links get used.** All 27 2D Editors, 20 3D Editors and 19 Audio Tools with the new feature group had all the tools they need. So did 31 Accounting products, 46 Web Development tools and 23 Esports Platforms.
- **Vendors earn from it.** Total licence income $518M against $438M. Database Software earned $23.3M, Version Control $5.0M, Groupware $4.6M, Processors $1.4M.
- **The added vendors survive.** Two "Infrastructure Vendors" companies were alive and releasing in 2030.

## As a player

Checked in the design document:

- Ticking the new group on a 2D Editor adds Database and Version Control slots, a $4,059 licence cost, and raises expected interest from 11% to 16%. Unticking it removes all of that.
- A Desktop Computer shows five part slots, already filled, with a $9,792 licence cost, and the chosen parts limit its tech level.

## What the tests can't tell you

- Each setup was played **once**. The game is random, so differences for a single product type (some better, some worse) can't be credited to the mod.
- The player was idle. Nobody has played a company with the mod: early-game cost, balance and being a tool vendor yourself are untested.
- Strict was only played together with Hardware, and only to 2010.
- In the 2000 start, no graphics card was under five years old for 1.9 years, in the history the game generates before 2000. It had no effect because Hardware was off, but with Hardware on it would have held back XR tools.
- A save lists only tools a company *paid* for. Companies use their own parts free, and those leave no trace. In a check of the Strict and big-run saves up to 2010, 62 of 67 missing parts were explained by the maker having its own. The other 5 fit the game's rule that parent, subsidiary and 25%-owned companies are also free, but I could not confirm that from the data.

## After the Gaming Expansion update

Pack version 0.2.0, Gaming Expansion 1.0.0, 23 December 2026. One match per setup, idle player.

| | Strict + Hardware | Supply Chain only |
|---|---|---|
| Years | 1980-2020 | 2000 start, to 2010 |
| Products | 2,190 | 918 |
| AI companies alive | 62 | 54 |
| Released something in the last 5 years | 61 | 54 |
| With negative money | 0 | 0 |
| Years without a pickable required tool | 0 | 0 |
| Longest wait for a required tool | 3.6 years (2D Editor) | 4.3 years (Network Management) |

- **New links are used.** With Strict to 2020: 39 Video Game Engines with Team Projects, 17 Server Hosting products, 18 Online Game Backends, 26 Anti-Cheat products and all 76 Video Game Engines (Developer Tools). Every one paid for all the tools it needs. In the main-pack match, 25 engines used Team Projects.
- **Strict doesn't choke multiplayer.** All 141 games released in the 2010s have multiplayer, although backends and anti-cheat now have required tools.
- **Networking can come late.** In the 1980 match the first networked tools shipped in 1997, against 1990 to 1994 in earlier matches. Until then every network link does nothing.
- **As a player:** ticking Team Projects on a game engine adds Version Control and Software Testing slots and raises expected interest from 14% to 18%.
- There is no unmodded match on 1.0.0, so these totals have no comparison. Don't compare them with the tables above: the expansion itself changed.
- Not tested: the main pack from 1980, the main pack past 2010, and an active player.

## Code mod, step 1: part payments

Seven matches with the code mod and seven without, 23 December 2026. All start from the same January 1990 save (Strict + Hardware) and run to January 2000, idle player. One match with the mod went on to 2020.

**Payments add up.** 528 links between a computer and a part were checked in six matches. Every one equals units sold x unit price, leaving out units that are free by the game's own rule (same owner, or 25% or more owned). The first match was run before free units were counted, so it is not in that check. Part makers received $1.2B to $1.7B per decade. Totals survive saving and loading.

**The economy, average of seven (range):**

| 1990-2000 | Without | With | Chance of a gap this big by luck |
|---|---|---|---|
| Cash of all AI companies | $10.0B (7.5-12.2) | $9.6B (6.9-11.2) | 68% |
| Products released | 517 (503-541) | 529 (503-549) | 17% |
| Computers released | 15.6 (14-17) | 15.9 (15-16) | 76% |
| Bankrupt companies | 0 | 0 | |
| Income of all products | $69.1B (65.2-76.5) | $64.3B (55.2-72.6) | 10% |
| of which operating systems | $17.5B (15.8-18.5) | $14.3B (10.4-17.9) | 2% |

**Read the luck column with care.** The seven matches in each group are not independent. They start from the same save and replay the same first months: 14 of the roughly 50 products released in 1990 were identical in all seven matches without the mod, and 21 in all seven with it. One early random difference is therefore counted seven times, and the percentages make gaps look less like luck than they are.

**Operating systems: the gap does not repeat.** They earned 18% less with the mod in the table above because new operating systems were of lower quality (0.61 against 0.71). The groups split by autumn 1990, when one got a good console operating system (quality 0.74) and the other a poor one (0.51) in all seven matches.

To test it properly, six different January 2000 worlds were each played to January 2010 twice, without and with the mod. The six worlds share their history up to 1990.

| World | Quality of new operating systems, without / with | Operating system income, without / with | Change |
|---|---|---|---|
| A | 0.705 / 0.798 | $24.1B / $28.2B | +17% |
| B | 0.736 / 0.681 | $23.3B / $18.9B | -19% |
| C | 0.741 / 0.715 | $22.3B / $22.3B | 0% |
| D | 0.757 / 0.751 | $27.4B / $26.0B | -5% |
| E | 0.741 / 0.718 | $27.0B / $26.0B | -4% |
| F | 0.748 / 0.745 | $29.7B / $30.6B | +3% |
| Average | -0.003 | | -1% (95% range: -14% to +11%) |

Income of all products changed by +1% on average (95% range: -4% to +7%). An 18% loss is outside the range, but six pairs cannot rule out a small effect. The game's code shows no link from part payments to operating system quality or sales. No change to the mod was needed.

**Many test matches without a window.** Matches can now run without the game window, using the game's own simulation in a private copy (see [research/headless](../research/headless/README.md)). Twelve test matches from the six worlds above, six without and six with the mod, behave like the twelve played on screen: none of the measures (products, quality, income, operating systems, companies, cash) differs by more than chance explains.

Average change with the mod, with its 95% range, over 108 test matches:

| | 1990-2000, 12 pairs | 2000-2010, 6 worlds x 4 | 1990-2020, 18 pairs |
|---|---|---|---|
| Income of all products | -2% (-8 to +4) | +3% (-2 to +7) | -1% (-6 to +4) |
| Operating system income | -1% (-11 to +9) | +6% (-3 to +15) | -5% (-17 to +7) |
| Products released | -2% (-5 to +1) | +2% (-1 to +4) | +1% (-2 to +3) |
| Average quality | 0% (-1 to +1) | 0% (-1 to 0) | -1% (-2 to 0) |
| Cash of all AI companies | -2% (-13 to +8) | -1% (-14 to +11) | -1% (-18 to +16) |
| Bankrupt companies | 0 and 0 | 0 and 0 | 0 and 0 |

No measurable effect on the economy. Cash varies a lot between matches, so an effect of up to about 15% there could still hide.

The first six 30-year pairs showed 40% more cash with the mod. Twelve fresh pairs showed 18% less, and together there is no change. That is how large chance is with few matches.

Payments: 6,110 links checked in the matches with the mod, 0 wrong. Another 1,362 could not be checked, because the game had already dropped the old computer from its records.

Not tested: a player who makes parts or computers, and the payments stopping in multiplayer.

Raw data for this section: `research/code-mod-step1/` (`ge00` and `off*` without the mod, `pay*` with it; `pAoff` to `pFon` are the six pairs, compared by `pairs.py`). The test matches are in `research/headless/results/`, as tables only.

## Code mod, step 2: part quality matters

AI companies now choose parts by value, and parts change the quality of the product (how: [CONTRACTS.md](CONTRACTS.md)). Goal: better parts win more buyers, and no product type disappears. Both are met.

**Who wins the buyers**, 1990-2020, where there was a choice:

| | Before (18 matches) | Now (24 matches) |
|---|---|---|
| Best option chosen | 26% | 42% |
| Worst option chosen | 26% | 12% |
| Rank of the chosen part (0 best, 1 worst, 0.5 is chance) | 0.50 | 0.32 |

The most used product of a type still has 19% of the users of that type (17% before), so nobody takes over the market.

**Economy**, average change against matches without the mod, with the 95% range. Part payments are left out of income here, because the game books them as sales of the part:

| | 1990-2020, 24 pairs | 2000-2010, 6 worlds x 4 |
|---|---|---|
| Product types released | 46 and 46 | 46 and 46 |
| Products released | +1% (-1 to +3) | +2% (0 to +4) |
| Average quality | -1.2% (-2.1 to -0.4) | +0.6% (+0.1 to +1.2) |
| Income of all products | +3% (-3 to +8) | +3% (-4 to +10) |
| Operating system income | +9% (+1 to +16) | +2% (-7 to +11) |
| Cash of all AI companies | 0% (-13 to +13) | +1% (-16 to +18) |
| Bankrupt companies | 0 and 0 | 0 and 0 |

Two small effects are probably real. Average quality moves by about 1%, down in long matches and up in short ones. Operating systems may earn somewhat more in long matches; the cause is unknown.

The first version raised quality by 1.7% and income by about 7% in the 2000 worlds, in two separate sets of matches, because companies now pick above-average parts. The effect is therefore counted from what companies usually pick.

**A player who owns a tool or part.** A recent product was handed to the player in January 2000, followed by five years. In world B, two matches each: the best game engine (quality 0.91) won 6 of about 41 buyers, the worst (0.47) 1 of about 40, and the best one with a poor business reputation (0.2) 1 to 3 of about 39. In four of the six worlds neither engine won any buyers. For the computer cases, which also won almost none, the cause was mostly technology: they were behind what new computers needed. Part payments reached the player in every match with sales.

Payments: 5,883 links checked, 0 wrong; 1,665 could not be checked because the computer was gone from the records.

The mod also saved, reloaded and played on without errors, and the "Used in" window listed the six games built on the player's engine. This was in a private copy of the game, the same version as the installed one.

Not tested: multiplayer. Tables: `research/headless/results/2026-12-23-step2.txt`.

### Your own products and ordered projects

In six 2000 worlds the test designed the same computer for the player and ordered it from a subsidiary, once with the best parts on sale and once with the worst. The team's work was filled in, so without the mod its quality is 0.720.

| | Best parts | Worst parts |
|---|---|---|
| Your computer | 0.732 to 0.755 | 0.661 to 0.677 |
| The same one from the subsidiary | the same | the same |
| Sold by the subsidiary, six worlds, about 3 years | 2.85M | 2.61M |

- The subsidiary kept the ordered parts. The best parts sold more in 5 of the 6 worlds.
- Saving in beta and loading again did not apply the change twice.
- A computer with the player's own processor worked, and that part stays free.
- The design window was checked on screen in the private copy.
- The rest of the market did not move: 12 pairs, no difference outside the 95% range, 46 of 46 product types.

Not tested: a full project played by hand, the message in beta on screen, and sales of the player's own computer. That one sold nothing with or without the mod, most likely because the test does no marketing.

Table: `research/headless/results/2026-12-23-own-products.txt`.

### Prices that follow quality and age

**The market stayed stable.** Twelve matches from 2000 and six from 1990, ten years each, all with a twin without the mod. No measure moved outside its 95% range, nobody went bankrupt, and from 2000 all 46 product types were still made (from 1990 45.7, against 45.5 without the mod). The 1990 runs vary a lot, so they only rule out large effects.

**There is a choice now.** What AI companies picked, six 2000 worlds:

| | Best on sale | Worst on sale |
|---|---|---|
| Computer parts, before | 34% | 13% |
| Computer parts, now | 28% | 24% |
| Tools, before | 39% | 13% |
| Tools, now | 35% | 15% |

**What it costs the player.** The same computer and the same game in six worlds, with 1,000 sales booked by the test:

| | Best parts | Worst parts |
|---|---|---|
| Computer (about $850), per unit against standard parts | $13 less to $9 more | $29 to $37 less |
| Game, share of sales | 3.2% to 5.8% | 0% to 1.0% |

- In all 24 the change in cash equalled the cost booked on the product, and the computers and best-part games were also checked against the agreed prices.
- With the player's own processor, that part came at making cost.
- Payments: 12,616 deals checked, 0 wrong. Another 998 were free for part of the time and cannot be checked from the end result.
- Saving and loading kept all 1,152 deals and paid on correctly. A save from the previous version kept its old deals, and only new projects got the new prices.
- The new column, the prices on the buttons and the heading were checked on screen, in the private copy. Its last wording for computers ("-$11 a unit") was changed after that and not looked at again.

Not tested: a full project played by hand, how the game's own cost charts look with the lower parts bill, and multiplayer.

Table: `research/headless/results/2026-12-23-prices.txt`.

### Is the market more varied?

Measured in the finished matches: six 2000 worlds, ten years, products released from 2002 on.

| | No mod | Mod, before prices | Mod, with prices |
|---|---|---|---|
| Buyers of the most used product of a type | 30% | 37% | 36% |
| Products that share a type's buyers (effective number) | 5.5 | 4.4 | 4.5 |
| Parts and tools nobody uses | 18% | 27% | 29% |
| Most used product changes, every two years | 82% | 72% | 71% |

- **The mod made the parts and tools market narrower, and prices did not repair that.** The narrowing came with step 2, when companies started to choose by quality. Without the mod they pick almost blindly, which spreads the buyers.
- The finished products did not change: same spread of quality and price, same number of companies sharing the sales.
- Prices do send more tool buyers to weak ones (23% to 28%) and fewer to good ones (43% to 38%).
- Expensive products do not use better parts than cheap ones. All companies judge offers by nearly the same rule, so they tend to agree on one winner.
- Prices do give the single buyer a choice: by the rule's own numbers the best tool is the best deal in 47% of cases.

By the user's test (keep prices only if the market gets more varied) the rule does not pass in this form.

Table: `research/headless/results/2026-12-23-variety.txt`.

### Companies with different priorities, and no age rule

Twelve matches per version (six 2000 worlds, ten years), 36 without the mod. The chosen version was played twice, with other seeds.

| | No mod | One rule for all, with age | Priorities, no age (two runs) |
|---|---|---|---|
| Buyers of the most used product of a type | 30% | 36% | 31% / 30% |
| Products that share a type's buyers | 5.5 | 4.5 | 5.5 / 5.7 |
| Makers that share a type's buyers | 2.6 | 2.2 | 2.4 / 2.6 |
| Parts and tools nobody uses | 17% | 29% | 12% / 12% |
| Most used product changes, every two years | 81% | 71% | 75% / 74% |
| Premium makers: picks from the good third | 26% | 38% | 38% / 37% |
| Budget makers: picks from the good third | 27% | 37% | 24% / 20% |

- Buyers spread out as much as without the mod, and premium makers still go for good parts. One measure stays behind: the most used product changes a little less often.
- Companies, income, quality and product types stayed within chance.

**The player's options**, every January, per type a product can need:

| | No mod | With age | Priorities, no age |
|---|---|---|---|
| On sale | 4.6 | 4.7 | 4.7 / 4.7 |
| 2D Editors on sale | 3.4 | 3.5 | 3.5 / 3.4 |
| Not beaten by another on both quality and price | 1.0 | 3.8 | 4.7 / 4.8 |

- The mod does not change how many products there are to choose from.
- The last row counts the mod's prices only, not the game's own licence fee, and says nothing about how close the options are. For a really expensive computer the best part is still always the best deal by the rule's own numbers.
- These matches ran with the age rule set to zero. It has since been taken out of the code, with the same formula left over. The final code was then loaded in the game and played for another 12 matches with the same picture: 5.6 products share the buyers, the most used one has 31%, and premium makers pick from the good third 35% of the time, budget makers 22%.
- Final code, payments: 10,820 deals checked, 0 wrong. A save from the version with age and one from before the prices both kept every deal and paid on correctly.
- Without the age discount the best parts cost the player more: $17 and $25 a computer above standard parts in two worlds, and 3.5% to 4% of sales for a game. The cash paid matched the booked cost to the cent.

Table: `research/headless/results/2026-12-23-priorities.txt`.

### Supply setting for subsidiaries

The player owned four companies that run themselves and one recent part of every type, either the best or the worst on sale. Twelve matches of four years for each setting.

| | Free choice | Prefer ours | Only ours |
|---|---|---|---|
| Your parts are good: share of parts that are yours | 7% | 47% | 59% |
| Your parts are poor: share of parts that are yours | 6% | 25% | 59% |
| Good: average quality of the parts used | 0.71 | 0.73 | 0.72 |
| Poor: average quality of the parts used | 0.71 | 0.70 | 0.62 |
| Paid to rivals, share of sales (good / poor) | 1.2% / 1.1% | 0.7% / 0.8% | 0.4% / 0.5% |
| Computer makers: parts bill per computer against standard parts (good / poor) | -$23 / -$19 | -$35 / -$38 | -$47 / -$49 |

- "Prefer ours" tells good parts from poor ones. In a first version it asked for the newest technology and did almost nothing (13% and 6%), so it now accepts parts two years behind.
- "Only ours" with poor parts costs about 0.02 in product quality. **No setting made a measurable difference to the group's income or cash in four years**; luck with single hits is much larger.
- An ordered game kept the parts the player picked in all eight tests.
- **A mistake from step 1 is fixed.** Companies that used a part from their own group were not recorded: "Used in" missed them, and the making cost was not applied. After the fix the market still matches a market without the mod (24 matches), and none of the 11,248 deals checked was wrong. Products released earlier stay unrecorded.
- The setting was chosen, saved and loaded again on screen. The explanation text was reworded afterwards and not looked at again.

Table: `research/headless/results/2026-12-23-supply.txt`.

### What my products cost

A second view in the "Used in" window, for the products of the player and their subsidiaries.

- Final version, 10 matches: 1,048 costs per part and 1,467 product totals recalculated from units sold, prices and hardware. None was wrong. Older saves loaded without losing a deal.
- Seen on screen in a test save: switching views, selecting a product, and the parts adding up to the cost per unit. One column was made wider afterwards and not looked at again.
- For computers from before the mod, the units sold earlier are counted at the game's standard price, which is what was paid. For older software only the licences paid during development are known.
- When the player orders finished computers from outside, the game charges twice the standard parts price. That surcharge is not in this view; it is in the game's own cost chart of the product.

### Your price for other companies

The player owned a recent part of every type (the best or the worst on sale) and one subsidiary, with a good business reputation. Twelve matches of four years for each choice, 96 in total.

| | Cheap | Normal | Expensive | Not for sale |
|---|---|---|---|---|
| Good products: times they were used in other companies' products | 24.8 | 22.1 | 18.2 | 9.8 |
| Good products: paid by other companies | $138M | $178M | $148M | $118M |
| Poor products: times they were used | 20.8 | 19.9 | 18.0 | 9.9 |
| Poor products: paid by other companies | $92M | $103M | $100M | $63M |

- **No choice always wins.** Each month every running project was also asked about all three prices (24 matches with the price on Normal). Over a whole match Cheap would have earned most in 7, Normal in 11, Expensive in 6. Per product and month: Cheap 26%, Normal 27%, Expensive 46%.
- **The first version was wrong**: Expensive earned most with good products ($212M against $169M for Normal), as many projects had no other modern option. Now companies also look at slightly older rivals when your price is Expensive. A general dislike of high prices was tried too, and made Cheap win nearly always.
- Matches differ a lot by luck, so small differences between these amounts mean nothing.
- **Not for sale only costs money** in these tests. The products still counted there were started before the ban, or by one of the few companies without any alternative. No benefit to the player's own group was measured.
- Agreed prices were as intended: Cheap 0.61 to 1.2 times the standard part price, Expensive 1.17 to 1.7.
- The forecast points the right way but overstates it: it expected Expensive to lose about 30% of the buyers compared with Normal, and in the matches it lost 10 to 18%. Projects that had started before the choice are part of that gap.
- Payments: 15,669 deals checked, 0 wrong. Costs: 4,627 checked, 0 wrong. Two older saves kept every deal and paid on correctly.
- Seen on screen in a test save: the three places to open it, choosing Expensive, and the choice still there after saving and loading. The message when a company starts building with your product was not seen on screen.

- **The market still matches a game without the mod** when you leave prices on Normal (60 matches of five years, in two rounds): products, quality, income and product types stayed within chance. The first round showed 7% more new operating systems, the second did not (+1%). Operating system quality was slightly lower in both (-1.4% and -2.1%, the second just outside chance), so that is worth watching. New companies went up in one round and down in the other.

Table: `research/headless/results/2026-12-23-prices.txt`.

### Part orders

The player owned a recent processor. Eight matches of five years accepting and making everything, eight accepting and making nothing, four leaving offers unanswered and then saved, loaded and played on for two years.

- **Payments: 54 computers supplied by order, 0 wrong.** Deals from the saves came back with the same price. Payments between AI companies: 3,229 checked, 0 wrong.
- Making everything: orders covered the sales (13.0 million parts for 11.7 million computers) and nothing was late. The player was paid 1.2 to 1.7 times the cost of the components.
- Making nothing: orders ran late and cost $2.6M to $5.3M in penalties per match.
- With the price floor, the processor still won 61% of the buyers on average. There is no match with the same version without the floor to compare it with, and two of the eight worlds had no recent processor to give.
- Not tested: a real factory. The test makes parts instantly at component cost, so whether a normal factory can keep up with the order sizes is open.
- Seen on screen in a test save: the button, an open offer after loading, its stock, cost and penalty figures, and accepting it. Declining and the messages were not seen. The button has the same icon as Used in.

### Prices and part orders together

The final numbers, tested with every order accepted and made at component cost. Twelve matches of five years for each price and quality, 72 in total. The matches ran on the previous build with the two changed numbers (`PriceFeel` 0.2, `CheapUnit` 0.15) set from outside; the build with those numbers as defaults has only been compiled.

| Profit on part orders per match, after components | Cheap | Normal | Expensive |
|---|---|---|---|
| Good parts, average | $25M | $47M | $64M |
| Good parts, middle match | $12M | $14M | $0M |
| Poor parts, average | $15M | $23M | $32M |
| Poor parts, middle match | $5M | $14M | $0M |

- **No price always wins, but Cheap is weak.** Of the 18 matches with any profit, Cheap was best in 3, Normal in 9, Expensive in 6. Expensive is a gamble: often no customer at all, sometimes a very large one. The averages are uncertain by about as much as they are large.
- **The forecast is too kind to Cheap.** It expected Cheap to earn 4 to 9% more than Normal on computer parts; in the matches it earned about a third to a half less. The cause is not known.
- Before the change Expensive earned most and Cheap was best in none of 24 matches.
- **Mistakes found and fixed:** the note in the price window was cut off and its earnings ignored the cost of making parts; after selling the rights to a product, buyers paid again for parts already delivered (the fix has not met a sale in a match yet); Part orders had the icon of Used in.
- Payments: 165 computers supplied by order, 30,209 other deals and 7,379 costs per part checked, 0 wrong. Two older saves kept every deal and paid on correctly.
- Market with prices on Normal (24 matches): two of ten measures stood out (new products +1.9%, operating system income +8.7%), neither of them in the earlier rounds. Operating system quality, slightly low in those two rounds, was 2% higher this time, so that looks like chance.
- Not tested: a real factory and its costs.

Table: `research/headless/results/2026-12-23-prices-and-orders.txt`.

### Why Cheap earns less (computer parts)

72 new matches of five years with good parts, 18 per row. "Price matters 5x / 25x" are settings that would never be used, to see whether price can win buyers at all.

| | Part choices won | Units delivered | Profit per match |
|---|---|---|---|
| Normal | 38 of 284 (13%) | 44M | $46M |
| Cheap | 48 of 307 (16%) | 57M | $32M |
| Cheap, price matters 5x | 58 of 275 (21%) | 72M | $37M |
| Cheap, price matters 25x | 85 of 299 (28%) | 95M | $44M |

- **Cheap leaves about half as much per part** (about $10 instead of $19), so it needs nearly twice the units. It got 30% more here, and none more in the earlier 24 matches per price.
- **Most buyers are lost on technology, not on price.** 96% of the choices lost at Cheap and Normal went to a part newer than the player's. A company first drops every part older than its project needs, and only then looks at the price. Even at 25x, three quarters of the choices still went to newer parts.
- **The rules are lopsided:** an Expensive offer lets in rivals' parts up to two years behind, but a Cheap part that is a year behind is still not considered.
- **The tests make it look worse than it may be:** the player never releases a newer part, so theirs age for five years.
- **The forecast** asks every running project what it would pick today, also those that chose long ago. Real choices are made once, when a project starts. That probably makes it too kind to Cheap; not proven.

Table: `research/headless/results/2026-12-23-why-cheap.txt`.

### Cheap for older parts, and an honest forecast

Budget companies (a third of all) now accept the player's Cheap part when it is up to two years behind what their project needs. The forecast only asks projects that started in the past year.

- **Forecast:** proven fair. It asks each project about 12 times, and at every price it says 10 to 13 times what companies really chose.
- **Cheap wins more budget companies:** 42 of 243 choices (17%), against 25 of 210 (12%) with the old rule and 22 of 210 (10%) at Normal. A four-year limit adds nothing (32 of 204).
- **It does not earn more:** too few parts are only one or two years behind, and the margin is still about half.
- **Expensive earns most on average in every test,** but half of the matches bring little or nothing. The averages are uncertain by about a quarter to a third.

| Profit on part orders per match | Cheap | Normal | Expensive |
|---|---|---|---|
| Good parts, 18 matches each | $28M | $49M | $66M |
| Poor parts, 18 matches each | $15M | $20M | $36M |
| Good parts again, final version | $31M | $48M | $72M |

The prices were fixed for five years and the player never released a newer part. In the forecast, Cheap was the best choice for a third of the product-months, Normal for 40%.

Final version: 165 computers supplied by order, 22,739 payments and 5,525 unit prices checked, 0 wrong. 12 matches with the mod against 12 without: new products and quality unchanged; OS income +5.9% and companies' cash +6.5% are not zero.

Table: `research/headless/results/2026-12-23-cheap-older.txt`.

### A company's name decides its price

Average profit on part orders per match of five years, good parts:

| Company | Cheap | Normal | Expensive | Matches per price |
|---|---|---|---|---|
| Unknown (0%, poor reputation) | $25M | $22M | $16M | 54 |
| Known (40%) | $25M | $39M | $32M | 18 |
| Famous (80%, full reputation) | $35M | $39M | $66M | 36 |

The famous row includes matches without beating down, which makes no difference at 80%. The averages are uncertain by about a quarter to a half, so small gaps mean nothing.

- **Why there was often one valid option:** the game plans a computer around a nearly newest part, and the mod asked every other part to be as modern. On top of that only about 3 processors from 2 or 3 makers are on sale, also without the mod.
- **More options alone were not enough:** an unknown company still made $45M at Expensive against $26M at Cheap. With the price beaten down as well: $20M against $24M.
- **Cheap builds a name:** a company that starts unknown had 14 customers in its best type after five years at Cheap, 10 at Normal or Expensive.
- **Forecast:** 11 to 16 times what companies really paid at every price for an unknown company (it asks each project about 12 times).
- **Market, 12 matches with and 12 without:** number of products, quality and types unchanged. OS income is about 10% higher with the mod, as in earlier tests.
- **Bookkeeping:** no wrong payments, orders or unit prices.

Table: `research/headless/results/2026-12-24-names.txt`.

### Big companies copy what makes money

Ten-year matches from six worlds of 2000. The player starts unknown and gets a new processor about every three years. What the player keeps per match:

| | Cheap | Normal | Expensive | Matches per price |
|---|---|---|---|---|
| Copying, price cap (the mod now) | $63M | $54M | $46M | 18 |
| No copying, price cap | $78M | $62M | $33M | 18 |
| Copying, no cap | $70M | $53M | $122M | 54, 18, 54 |
| No copying, no cap | $68M | $47M | $147M | 18 |

The averages with 18 matches are uncertain by a fifth to a third, so most gaps mean little. Expensive against Cheap without the cap is clear (99%).

- **Copies appear:** about 5 per match, spread over the years. Mostly processors, then storage and memory. About one plan in five is dropped; why was not measured, but the likely reason is that the company had no room for a project for two years.
- **More makers:** 2.9 companies released a processor in the last five years, against 2.25 without copying.
- **Copies are real rivals:** same quality as other processors (0.70 against 0.69), and used in nearly as many products.
- **The leader is not smaller:** it still gets about 82% of what is paid for processors. Few computers are made each year, so one big customer decides.
- **No flood:** the same number of products, no type disappears, and the richest company is not richer.
- **The cap seemed necessary** in this test, but the test was unfair. See the second round below.
- **Bookkeeping:** payments, orders and unit prices of the 18 matches checked: 0 wrong.
- **Not tested:** the message on screen when somebody copies you.

Table: `research/headless/results/2026-12-24-copies.txt`.

**Second round, 24 December 2026: fair test, and copying by expected customers**

The table above favours Expensive: the test player got its processor from a rival, which then had none. Now the rival releases a new one at once. Companies also count what users pay, guess how many customers they can win from each maker, may price a new copy lower for two years, and bring out a new version when they are copied.

| What an unknown player keeps in ten years | Cheap | Normal | Expensive | Matches per price |
|---|---|---|---|---|
| Price cap | $69M | $28M | $21M | 18 |
| No cap | $41M | $51M | $59M | 36 |

- **With the cap, Cheap is the only good price** for an unknown company. **Without it no price is clearly best:** Expensive minus Normal is $8M (95% range -$20M to $32M), minus Cheap $18M (-$3M to $39M). At Cheap 80% of the matches had a sale, at Expensive 52%.
- **Copies:** about 16 per match, with 0.15 dropped plans. The rest of the market stays the same (products, games, quality, income).
- **Being copied hardly hurts a newcomer yet.** Their product is 4.6 years old (median) when the copy comes out, and companies stop choosing a product after five years.
- **Copies are rarely priced lower:** 0.65 times per match.
- An earlier finding, that established companies lose 16 points of their customers to a copy, did not come back in more matches.

**Third round, 24 December 2026: prices without the cap, and what a copy costs**

Ten-year matches with part orders on, before the lawsuits were added. What the player keeps with processors, in matches that exist for all three prices:

| Company | Cheap | Normal | Expensive | Matches per price |
|---|---|---|---|---|
| Unknown (0%) | $32M | $32M | $64M | 35 |
| Unknown (0%), with the test rule below | $54M | $17M | $68M | 36 |
| Famous (70%), with the test rule below | $56M | $46M | $44M | 36 |

- **Expensive earns an unknown company the most on average, but it is a gamble:** it sold something in about 55% of the matches, Cheap in about 75%. Half of the matches at Expensive brought $9M or less.
- **One customer decides:** a match with sales has two or three customers, and the biggest brings 85 to 92% of the money.
- **Those customers have hardly any other choice.** At Expensive most of the money came from computers for which rivals had no processor at all, or only one three or more years behind.
- **A big name does not make Expensive better** in these matches.
- **Tested and left out:** a rule that companies also look at older parts from makers they know when every modern part asks more than its maker's name supports. It applied about 4 times per match, and 0.4 times a company took an older part. Rivals' parts are usually too old for the project.
- **Being copied does not measurably hurt a newcomer.** In 72 matches a coin flip decided whether each planned copy was really made. Two to six years later 35% of the companies chose a copied newcomer, 33% one that was left alone (difference -6 to +9 points). For all companies 37% against 40% (-9 to +4).

Table: `research/headless/results/2026-12-24-prices-and-coin.txt`.

### New games, moving and open source

24 December 2026, test matches with an idle player. Raw output: `research/headless/results/2026-12-24-new-games.txt`.

- **New games start.** 24 of 24 with the final version, without errors. It takes 17 seconds on average instead of 9 (longest 25 against 11). The market then already has 900 to 1,150 deals.
- **Moving to another building keeps every deal.** Tested from a save and in a new game: no deal had to be made again.
- **Payments:** exact in all matches from saves (18,202 deals). In new games 70 of 38,547 are a little too low: products released in the last month before the start miss the fees from their first sales. In the first eight matches that was $97,000 of $25 billion. Not fixed.

| New games, 10 years, 24 with and 24 without | Without | With | 95% range of the change |
|---|---|---|---|
| Products | 541 | 545 | -2% to +4% |
| Quality | 0.71 | 0.71 | -4% to +3% |
| Income | $75.1B | $71.2B | -12% to +2% |
| Companies alive | 59.1 | 59.5 | -2% to +3% |
| Cash of AI companies | $14.7B | $14.2B | -15% to +8% |

No clear effect, but a few percent less income in new games cannot be ruled out. In matches from saves (12 pairs) income was 3% higher (range -7% to +12%).

**Open source.** 4 to 8 projects start in ten years and 3 or 4 run at a time. Free products, including old ones the game itself gives away, are 5% to 7% of all tool deals. Without open source that was 1% in new games. About one project in seven has no users in new games, and nearly half in matches from saves; those stop after two years. Most start because only one or two companies sell a tool, about one in ten because tools are expensive.

**Found and fixed on the way:**
- Projects never started at all: the code took the type setting `InHouse` for "never sold", but nearly every tool has it.
- With the first numbers all six places were always taken. Now at most four, and a gap has to last longer.
- In a new game, tools missed the fee for the first month of sales (3.5% of the fees from before the start).
- `payments.py` expected fees for sales from before the mod was on.

### Raise for regulars

24 December 2026, with the price cap by name off and faster copying on. Companies that are used to a maker can be asked more. Meaning and tables: [MONOPOLY.md](MONOPOLY.md), "First rule". In short: no clear effect on the market, all checked payments right, and a sole seller earns about 7% more (range +1% to +13%) with a fifth fewer customers.

### Monopoly lawsuit

24 December 2026, 396 matches. Meaning and tables: [MONOPOLY.md](MONOPOLY.md), "Second rule". In short: a sole seller who keeps raising is sued in two of three matches for about $11M, still earns more than at Normal, but no more than somebody who stops after the warning. No clear effect on the whole market, and all checked payments right.

## With and without the mod

24 December 2026, 468 test matches. All tables: `research/headless/results/2026-12-24-with-and-without.txt`. Every match with its rules is in `research/headless/archive`.

**How healthy is the market? About as healthy as before.**

| | Contracts mod, saved worlds of 2000 (72 + 72 matches) | Everything we built, new games from 1980 (24 + 24) | Everything we built, new games from 2000 (24 + 24) |
|---|---|---|---|
| New products a year | 50.1 to 49.1 (-4% to 0%) | 39.5 to 40.1 | **43.2 to 45.9** (+3% to +10%) |
| Quality | 0.71 to 0.70 (-1%) | 0.70 to 0.71 | 0.69 to 0.70 |
| Customers spend a year | $8.2B to $8.1B | $5.3B to $5.4B | $8.0B to $8.0B |
| Companies alive | 62 to 61 | 69 to 69 | **69 to 72** (+1 to +6) |
| Top 5 companies, share of sales | 67% to 66% | 60% to 62% | 64% to 63% |
| Paid to makers of parts and tools, of sales | **0.1% to 2.6%** | **0.1% to 3.5%** | **0.1% to 3.0%** |
| Cash of the median new AI company | $189M to $188M | $120M to $122M | **$156M to $127M** (-$51M to -$6M) |

Bold: more than chance. In brackets the 95% range. The first column has the packs on in both halves, so it shows the contracts mod alone. The tables compare about 25 figures each, so one or two "real" differences per table can be luck.

The lower cash of new companies in games from 2000 was seen again in 18 fresh worlds ($155M to $120M). It does not appear from 1980 or with the contracts mod alone. The cause is not known.

**How easy is it to make money?** The player gets a good new product every three years for ten years, with a weak name (30%), and does nothing else: no staff, marketing or support. 24 matches with and 24 without for each product.

| Cash gained, middle match | Without | With | Matches over $20M |
|---|---|---|---|
| Processor (parts, sold to computer makers) | $5M | $8M | 0 to 8 of 24 |
| Game | $9M | $8M | 4 to 5 of 24 |
| Office software | $3M | $6M | 2 to 0 of 24 |
| 2D editor (tool) | $2M | $2M | 0 to 0 of 24 |

- **Parts are the new way to get rich, and a gamble.** The best tenth of the processor matches made about $150M, the middle one $8M. The eight matches over $20M are more than chance (0.4%).
- **Selling to customers is as easy or hard as before.** What the player pays for tools does not show in the result.
- **Tools bring an unknown maker nothing extra** in these matches.

Limits: these matches show the market around a passive player, not how hard a real game with staff and marketing feels. Income of a product before the player got it belongs to its old maker, so only cash is compared.

### Packs 0.3.0 for the updated expansions

New games of 20 years: 6 with each combination from 1980 and from 2000, plus two with the light pack (`research/headless/results/2026-12-24-packs-0.3.0.txt`), and the 24 + 24 above. In the first 12 games with everything on, all 549 new computers had a maker for each of their five parts. The longest time without any new computer is 1.4 to 1.7 years on average, the same as without the packs; the worst of those 12 games had 4.6 years. Not looked at on screen: the part types in the design window.

## Business customers

24 December 2026, 843 test matches, compared with those of "With and without the mod". Tables: `research/headless/results/2026-12-24-business-customers.txt`. Design: [BUSINESS-CUSTOMERS.md](BUSINESS-CUSTOMERS.md).

**The market stays about as healthy, and business software earns about the same in total.**

| Final version | Saved worlds of 2000 (72 before, 36 now) | New games from 1980 (24, 12) | New games from 2000 (24, 12) |
|---|---|---|---|
| New products a year | 49.1 to 48.7 | 40.1 to 40.2 | 45.9 to 46.5 |
| Customers spend a year | $8.1B to $8.1B | $5.4B to $5.1B | $8.0B to $7.6B |
| Companies alive | 61 to 60 | 69 to 70 | 72 to 74 |
| Cash of the median new AI company | $188M to $180M | $122M to $106M | $127M to $137M |
| Products that earn under $1M | **1.1% to 2.4%** | **1.3% to 2.1%** | **0.9% to 1.8%** |

Bold: more than chance. What did change in the saved worlds:

- **Good products earn more ($66M to $73M in the middle), weak ones less ($17M to $13M).** Businesses compare before they sign.
- **Business software: $1.28B to $1.27B a year, with 5% fewer products** (17.2 to 16.4 a year). HR has fewer makers (3.5 to 2.9). No type disappeared and nobody went into debt.
- The leader of a type has slightly more of it (49% to 51%), and about two more of the old companies close in 20 years (28 to 30).
- 54,177 payments between companies checked in 24 of these matches: none wrong.

**As a player.** A good new product every three years for ten years, no staff or marketing, 12 matches each. Average cash gained:

| | In shops | Businesses, unknown | Businesses, famous |
|---|---|---|---|
| HR software | $3.3M | $5.9M | $11.7M |
| Groupware | $3.9M | $5.6M | **$35.6M** |

The shop matches used other random numbers and an unknown maker, so only the large difference is certain.

**Which price?** HR software, good business reputation (80%), average cash gained:

| | Cheap | Normal | Expensive |
|---|---|---|---|
| Unknown maker | $28M | $10M | $5M |
| Famous maker | $47M | $41M | $50M |

Cheap is the way in, and a famous maker can choose. Matches differ a lot, so this is a direction, not proof: none of these differences is more than chance on its own.

**What the tests changed**

- A name now makes a high price easier. Before that, Cheap was best for everybody.
- Businesses only consider products they have heard of. This hardly changed the income in the tests, but it gives marketing a purpose now that the shop is gone.
- Normal is 85% of what shops would have taken. Without that, contracts paid 19 to 25% more than the shops. Now it is 3% more in saved worlds and 2% less in new games.

**Good to know**

- Buying a business product from another company brings its running contracts along. In a first test this made the player about $49M in ten years, against $6M without them.
- A world from 1990 (12 matches) was only played before the "heard of" rule: healthy too.
- Seen on screen: the design button, the window, the customers in *Used in*, saving and loading. Not seen on screen: the message when a large customer signs or leaves, and a design followed all the way to release.


## The 13 new links

25 December 2026, packs 0.4.0, 248 test matches: new games of 20 years with an idle player. Tables: `research/headless/results/2026-12-25-links-0.4.0.txt`. The links and the reasons: [LINKS-PROPOSAL.md](LINKS-PROPOSAL.md).

All 16 proposed links were played first (24 games). Two surprises came up, and games without each suspect link showed the cause:

| Surprise | Cause | Done |
|---|---|---|
| From 1980, Office with networking fell from 77% to 23%, and other network parts with it | Groupware needed Antivirus, and only a quarter of the Antivirus products have networking | Link taken out: Office back to 66%, Helpdesk and Customer Manager fully back |
| From 2000, 31 computers in 20 years, against 38 with the old packs | The Graphics Card link: software links only 36, with Graphics Card 32. The Expansion Card link also acts as a required part | Both taken out |

The final set (Strict), against packs 0.3.1:

| In 20 years | 1980: before | 1980: after | 2000: before | 2000: after |
|---|---|---|---|---|
| Matches | 12 | 12 | 30 | 18 |
| Products a year | 41.9 | 42.0 | 46.3 | 46.1 |
| Product types made | 33 | 33 | 33 | 33 |
| Companies alive | 69 | 71 | 72 | 72 |
| Companies in debt | 0 | 0 | 0 | 0 |
| Computers released | 46 | 46 | 38 | **34** |
| Computer parts released | 123 | 123 | 121 | **107** |
| Business Suites made | 27 | 26 | 28 | 29 |
| Databases: paid by other companies | $26M | $119M | $424M | $316M |
| Developer Tools: paid by other companies | $31M | $77M | $59M | $245M |
| Power Supplies: paid by other companies | 0 | $204M | 0 | $217M |

- The light pack from 2000, 18 games each with old and new links: no difference outside chance. The first 6 games showed 11% less spending, but against Strict games; the fair comparison took that away.
- **Fewer computers and parts from 2000 (about 11%)** in the Strict games is outside chance. The cause is not found. The Power Supply link explains little: adding it changed computers by -2.4 and by -0.3 in two comparisons, both within chance. Parts were already 8% lower with only the software links. With the light pack, parts did not fall, and computers (38 to 35) stayed within chance. What computers earn in total did not fall.
- **From 1980, three optional network parts are rarer** in the years after networking arrives, because their tools have to be made first: Business Suite 69% to 43%, Game Engine 74% to 51%, Server Hosting 78% to 31%. From 2000 about eight in ten have them.
- Not tested: a player who makes these products, and the design screen with the new links. The packs are not installed in the real game.

## Six points of feedback (26 December 2026)

Test matches of the real game, and the windows looked at on screen.

**Is the market still healthy?** Idle player, 10 matches with the mod and 10 without, 6 starts from 2000, 5 years. Customers spend 5% less (range -0.74 to +0.04 $B, so chance is possible), products a year -3%, companies earn +6%. More products under $1M (3.1% against 2.0%, outside chance). Not compared with the version before these points. 12,652 payments checked, 0 wrong.

**Open source against Cheap** (players' own open source was removed from the mod later that day; the numbers are kept for the record). The player gets a recent product, business reputation 50%, 40 months, 4 starts, one match each. Income since then:

| Product | Cheap | Open source | Companies built on it: Cheap | Open source |
|---|---|---|---|---|
| 2D Editor | $8.2M | $3.8M | 16 | 15 |
| Video Game Engine | $1.2M | $1.8M | 4 | 6 |

So it is no free lunch, and it helps where few companies buy. The first version, with an add-on only, earned nothing in shops without users; paid support came after that. One match each is little: the direction is likely, the size is not.

**Leaders.** 75% speed on paper and 113% to 124% with software, as promised in the window. The fee is booked each month. Rules survive saving and loading.

**After removing players' own open source:** three matches (a game engine from 2000, leaders from 1990, a copy of the player's match of 26 December) run without errors of this mod; 1,217 payments checked, 0 wrong.


## Business markets: losers keep part of their shop sales (tried, not kept)

26 December 2026, 2 changes, 782 test matches. Tables: `research/headless/results/2026-12-26-shop-share.txt`. Why: [MATCH-REPORT-2026-12-26.md](MATCH-REPORT-2026-12-26.md). **Decision of the user, 26 December 2026: not kept.** It does not change who wins, and it adds an exception to a simple rule. The code (`ShopShare`, setting `BusShop`) was removed again; the exact source is in the match archive. `BusName` already existed and stays at 0.8.

| 20 years from 1980 | Old rules (24) | Keep 20% (12) | Keep 20%, fame 55% (12) | Keep 20%, fame 30% (24) |
|---|---|---|---|---|
| Business products older than a year that earned under $0.1M | 7.6% | 0.3% | 0% | 0% |
| Leader's share of contracts, 3 or more makers | 61% | 61% | 63% | 60% |
| Contracts at Expensive | 35% | 32% | 28% | 17% |

- **Keeping 20% of shop sales only softens losing.** In games of 6 years, products that earned almost nothing went from 5.8% to 0%.
- **Fame that helps less with price did not weaken leaders.** The first 12 matches suggested it (62% to 54%, without a shop share), but no later round showed it. It did halve the contracts at Expensive, and a famous player gained less there: $49M with the old rules, $15M with both changes, $31M with only the shop share. The ranges are wide.
- The shop share does not stop one strong product from winning most contracts. It only means that the others still earn something.
- One maker held every contract in about 2% of the markets with 3 or more makers after 20 years, so the market of the match of 26 December is an exception.


## Distribution platforms need software

26 December 2026, 156 test matches, rules on (`Platforms=1`) against off (`Platforms=0`). Tables: `research/headless/results/2026-12-26-platforms.txt`. `python platforms.py FOLDER ...` counts the platforms.

| Matches | Platforms at the end, off | On | Commission that goes to tools |
|---|---|---|---|
| 2000 to 2010, six worlds, 36 and 36 | 3.8 | 3.8 | 3.8% |
| 1990 to 2010, one world, 30 and 30 | 3.7 | 3.6 | about 3% |
| New game 1972 to 2000, 6 and 6 | 3.8 | 3.8 | 2.7% |
| New game 1972 to 1976 and to 1982, 6 and 6 | 4 | 4 | 2% to 3% |

- **Platforms stay.** No match ended with fewer than 2, with or without the rules. The game lets about 4 AI companies run one.
- **The market stays healthy.** In the worlds from 1990 and 2000, none of the 23 measures moved more than chance explains.
- The first 12 matches from 1990 had fewer platforms with the rules (3.5 against 3.9). It did not come back in 18 more with fresh seeds.
- The code was improved between batches (design window, picker). The rules for AI companies stayed the same.
- A player's platform was built in 1990 and in 2000, saved, loaded and played on for 5 years without errors. A copy of the player's match of 1987 ran for 5 years without errors.

### Payment fix

26 December 2026. In the test the player takes over the biggest AI platform for 12 months (`--make takeover:0.4` gives it servers for 40% of the demand), and the commission the mod counts is compared with what the game books. Tables: `research/headless/results/2026-12-26-platform-payments.txt`.

| Start, servers for | Before the fix | After the fix |
|---|---|---|
| 1990, all of the demand | 26% too low | 3% too high |
| 2000, all of the demand | 27% too low | 4% too high |
| 2000, 40% of the demand | 30% too low | 1% too high |

- **Two mistakes.** The first version ignored servers: without any, the game booked almost nothing and the mod counted $19M. And it started from what the maker kept after the store's cut, without add-ons and the payments of subscribers. The column "Before the fix" already has the server part.
- **The count now** is everything sold without a box, at full price, times the platform's cut and what its servers delivered. The reason for the last 1% to 4% was not looked for.
- **The market stays healthy.** 36 matches with the platform rules and 36 without, 2000 to 2010: none of the 23 measures moved more than chance, 3 or 4 platforms with the rules, and 3.7% of the commission goes to tools.
- A copy of Autosave 44 loads and plays 7 months without errors from the mod.

## Digital sales keep growing

26 December 2026, 24 matches with the growth (`Digital=1`) and 24 with the game's own table (`Digital=0`), six worlds, 2000 to 2030. Table: `research/headless/results/2026-12-26-digital.txt`.

- **Platforms:** 3 or 4 at the end of every match, with or without. They earn 29% more commission.
- **The market stays healthy.** Companies alive, releases, quality and what customers spend did not move more than chance.
- **AI companies get richer.** All their cash together is $26.5B against $20.0B, the median company has $176M against $149M.
- **Newcomers sell a smaller share,** 57% against 65%, but the median newcomer has more cash ($211M against $173M).
- **Weak products** (quality under 0.5) earn less: $14.0M against $17.6M for the median one.
- Six of the 23 measures moved more than chance. With 23 measures, about one would do that by itself.

## Publishers

26 December 2026. The player gets a product and a deal at 20% (`--make publish:plain`, `publish:free`, `publish:none`). Table: `research/headless/results/2026-12-26-publishers.txt`.

- **The share is exact.** $48,952 of $244,761 in licences, and $3,751,181 of $18,755,905 from businesses. Without customers it ends at 0. The part of the last month is paid a month later.
- **Free use works.** In 5 years one publisher built two games on the player's 2D editor and paid nothing.
- **What free use costs you** (2D editor, 5 years, same 20% cut in both): in one world licences were 22% to 39% lower, because the publisher was a big user. In three others there was no clear difference. A smaller cut of about 2 points saves less than that.
- **Saving and loading:** a match saved with a deal goes on paying the share, and does not take the deal for a new one. A copy of Autosave 44 plays 7 months without errors from the mod.
- **Deal window:** with Marketing, 2D editor: 19.2% became 17.1%. 23 publishers kept their offer. The box is gone for a game.
- **The rest of the market:** nothing changes for a match without a player's deal. By reading the code there is nothing it could change. In 6 matches each way (2000 to 2010) the cash of all AI companies moved more than chance ($15.7B against $13.4B), but not in 12 more with fresh seeds ($13.9B against $13.5B). There two other measures moved: old companies gone (16.7 against 14.3) and the median good product ($51M against $56M, the other way in the first set). Even two matches with the same rules and seed do not come out the same.

## Code mod without the Supply Chain packs, and the 2.0 beta (26 December 2026)

New games from 2000, two years, seeds 1 and 2, with and without the code mod. Software Inc. 1.8.42. The player owns a recent 2D Editor. Test matches, so windows were not tested here.

| | Base game only | Three expansions, no packs |
|---|---|---|
| Matches finished with the mod | 2 of 2 | 2 of 2 |
| Links at the start | 228 and 213 | 1,063 and 969 |
| Business markets | 0 | 9 |
| Platforms need | 2D Editor | Database and 2D Editor |
| Part orders | 0 | 0 |

Seen on screen in the base game match with seed 1: the player's 2D Editor is used in 4 products, 7 more are being built on it, and other companies paid $264,271 for it.

**2.0 beta (Beta 2, build 27551349): the code mod did not compile** on 26 December. The game changed `SimulatedCompany.BusinessSavy` (gone), `PerceivedValue` (other arguments) and the `SoftwareProduct` constructor. Ported the next day, see below.

## The code mod on the 2.0 beta (27 December 2026)

Software Inc. 2.0.8, base game only. The same source now compiles on 1.8.42 and 2.0.8. What differs is in `GameVersions.cs`. In 2.0 a company's business sense is a skill of its CEO.

New games from 2000, ten years, without the mod and with it:

| | 2.0, seeds 11 to 18 | 2.0, seeds 31 to 42 | 1.8.42, seeds 11 to 18 |
|---|---|---|---|
| Products a year | 9.99 / 9.69 | 9.70 / 9.88 | 7.90 / 8.11 |
| Copies sold, millions a year | 15.41 / 12.52 | 13.39 / 13.26 | 13.22 / 14.23 |
| Richest company, % of cash | 10.7 / 14.8 | 13.6 / 13.8 | 16.4 / 13.3 |
| Paid to other makers, % of sales | 0.10 / 0.43 | 0.11 / 0.52 | 0.14 / 0.69 |
| Free products a year | 0.01 / 0.39 | 0.00 / 0.38 | 0.38 / 0.65 |

With seeds 11 to 18 the mod seemed to cost sales and to make the richest company richer. Twelve fresh seeds did not show either, so nothing was changed for it.

- **The player as a supplier:** with a new 2D Editor every two years at Cheap, companies chose the player 6.3 times in ten years on 2.0 and 6.8 times on 1.8 (seeds 51 to 56).
- **Copying is rare in the base game:** 1 copy in 8 matches on 1.8 and none in 20 on 2.0. Even with `Nerve=50 Richest=30` there was none on either version, because hardly any product earns enough to be worth it. With `CopyYears=30` as well, 82 were planned and 71 started in three matches on 2.0, so the code itself works there.
- **Lawsuits:** rivals gave money back in normal play. The player was sued when they were the only seller and raised the price, once for $9.2M (went to court) and once for $18.1M (settled).
- **Also run on 2.0:** loading a save, moving to another plot, subsidiaries that use only our parts, project management, building a distribution platform, publisher deals with free use, and the player's own release.
- **Seen on screen:** Supply chain window (three views), Price for companies, the leader's rules, the tool list for platforms, the publisher's free use option and the subsidiary's parts setting, which is kept in the save. The Supply chain, price and subsidiary windows were also checked in dark mode.

**Not tested on 2.0:** any expansion, so no business markets. The normal versions of Software Expansion and Gaming Expansion do not load there. PapaGordon has separate "Unstable" versions for 2.0. Our packs Supply Chain and Supply Chain Strict do not load on 2.0 either.

## Extortion and competition (27 December 2026)

Extortion replaced "Raise for regulars" and is a plain price above Expensive. The goal: the fewer competitors, the more companies choose it, and the better it pays. All matches: six worlds from 2000, ten years, version 1.8.42. `research/headless/crowd.py` makes the first table.

Rivals' decisions by number of other makers (seeds 511 and 512, 12 matches; makers under a court order are left out). "Earns" is the mod's own forecast compared with Normal, not measured income.

| Other makers | Decisions | Cheap | Normal | Expensive | Extortion | Expensive earns | Extortion earns |
|---|---|---|---|---|---|---|---|
| none | 270 | 0% | 0% | 1% | 99% | 1.74 | 2.45 |
| 1 | 962 | 9% | 31% | 22% | 38% | 1.53 | 1.48 |
| 2 | 1406 | 16% | 41% | 26% | 18% | 1.08 | 0.72 |
| 3 to 4 | 2295 | 28% | 31% | 29% | 12% | 0.83 | 0.48 |
| 5 or more | 585 | 37% | 25% | 28% | 11% | 0.74 | 0.42 |

Before the change (seed 411, 6 matches) Extortion was chosen 18%, 35%, 29%, 34% and 25% of the time. What changed it: buyers mind a high price less when they have few makers to go to, a sole seller no longer needs three interested projects before raising its price, and other companies price all versions of a product together.

What a player with one 2D Editor every three years was paid by companies in ten years, measured. The range is the 95% range over the six worlds.

| Price | Only seller (12 matches each) | Against Normal | With rivals (6 matches each) | Against Normal |
|---|---|---|---|---|
| Normal | $106.7M | | $1.4M | |
| Expensive | $130.3M | +22% (-13 to +57) | $0.6M | -59% (-104 to -14) |
| Extortion | $135.5M | +27% (-7 to +61) | $0.4M | -68% (-116 to -20) |

- **As only seller the gain is likely but not certain:** the range includes zero. The player was also sued in 5 of 12 matches at Extortion ($4M to $32M) and in 8 of 12 at Expensive ($3M to $15M). Those claims are not taken off the table. Fewer companies stayed too: 22 uses against 42 at Normal.
- **Market with and without rivals using Extortion** (12 matches each): of 23 measures one moved, the newcomers' share of sales, up from 20% to 31% (+0.4 to +22). With this many measures that can be chance.
- **Payments:** 19,647 checked, 0 wrong.
- **On the 2.0 beta** (2.0.8, base game only, 6 matches of ten years, seeds 601 to 606): the same direction. Rivals chose Extortion in 91% of 100 decisions without another maker, 25% with one, 9% with two and 1% with three or four. The player's own income by price was not compared there.
- **Seen on screen on 2.0:** Supply chain window, Price for companies, payments after a month, the complaint, the lawsuit window ("settle or take it to court", about $30M) and the messages about volunteers. In save `TEST 3 Extortion` nobody else makes a 2D editor, and the forecast gives $45.0M for Extortion against $19.3M for Normal.

## The data packs with the updated expansions (27 December 2026)

Packs 0.4.0 rebuilt for Hardware 2.0.2, Software 1.0.1 and Gaming 1.0.2. The light pack was still called Supply Chain; it is now Supply Chain Links. 133 test matches on 1.8.42: new games from 2000 with an idle player, ten years (runs `pk4_*`, `pk4b_*`, `pk4d_*`), and five years for the player's own products (`pk4m_*`).

- **Every combination works:** expansions only, Supply Chain, Strict, and Strict with Hardware, ten games each with and ten without the code mod. No product type disappears and no company goes into debt.
- **The links are used.** With the code mod, 71% of new 2D Editors contain a Database, 94% of Game Engines Developer Tools, and 80% of Office Software Groupware. Without the packs all three are 0%.
- **The light pack without the code mod, 30 games against 30:** 5% more products (50.5 to 53.1 a year), more companies alive (71 to 74), and the median product earns less ($60M to $52M). Total spending by customers stays within chance (-0.84 to +0.10 on $7.9 billion a year). The first ten games showed 10% less spending; twenty fresh ones did not repeat it.
- **With the code mod, ten against ten:** only the income of good products moved outside chance ($89M to $71M). Not repeated.
- **Strict with Hardware releases fewer computer parts:** 57 against 67 in ten years without the code mod, 59 against 65 with it. Same as in the packs before.
- **The player can build with the new links:** 2D Editor, Game Engine, Business Suite, Server Hosting and Office Software, one match each, also ordered from a subsidiary, and with the player's own Database where one is needed.
- **New Game screen, on screen:** the packs can be ticked before or after the expansions, and even without them. The game combines mods in the order it loads them, not the order you tick them. For these packs that makes no difference: no expansion changes the same products, and the products that both contain are identical. It also accepts Supply Chain and Strict together; use only one.
- **Design window, on screen (game from 2010):** the new groups Asset Library (2D Editor) and Team Projects (Game Engine) are optional, and ticking them asks for the right tools. Expected interest of a plain 2D Editor rose from 11% to 37% with the library and two of its features. A tool can be used when its tech level is at least that of the group: at 2007 no database was new enough, at 2005 two were.
- **2.0 beta: the packs cannot load.** They carry Software Expansion's scripts for "Paid consultants" and "Guided support" and the 1.8 script of Office Software. These use the list `support.Tickets`, and 2.0 replaced that list with a counter. The normal Software Expansion fails on the same line.
- **Not tested:** a 1980 start with these versions, and releasing a product designed on screen.

## The links built into the code mod (27 December 2026)

`ProductLinks.cs` adds the links of the Supply Chain Links pack when a new game starts, without copied files. Test matches on 1.8.42 (runs `one_*`), new games with an idle player.

- **Same rules as the pack:** all features, prices, categories and company types in a save are identical. Only the order of four product types and one company type differs.
- **They stay in the save:** after ten more years the rules are unchanged, with the mod on or off.
- **Missing expansions:** Software Expansion alone gives 9 of the 11 links. Gaming Expansion alone and the base game give none, and start normally. Together with the Links pack, or with Strict and Hardware, it also starts.
- **The links are used** (46 matches of ten years): 70% of new 2D Editors contain a Database (3D Editors 72%, Audio Tools 73%), 91% of Game Engines Developer Tools and 89% of Office Software Groupware. Without links all are 0%.
- **Same market as with the pack.** In the first 46 against 46 matches customers seemed to spend 7% less with the built-in links. That was chance: 120 against 120 fresh matches gave $7.43 against $7.35 billion a year (+0.08, range -0.14 to +0.30; runs `ab_*`). Of 23 other measures three were just outside their range, all in favour of the built-in links or too small to matter.
- **1980 start, 4 matches of 25 years:** the first 2D Editors with an Asset Library came out between 1997 and 1999.
- **Payments:** about 1 in 1,000 is slightly too low, with and without links. These products came out in the month the game starts, and their first sales are not counted.
- **2.0 beta (2.0.8, base game):** compiles, loads and plays two years. The links themselves cannot be tested there, because the expansions do not load.
- **Not tested on screen:** the design window with the built-in links. It was seen with the pack, which has the same rules.

## The Hardware pack built into the code mod (28 December 2026)

`ComputerParts.cs` does what the Supply Chain Hardware pack does, when a new game starts and without copied files: it takes "Computer Part" of Hardware Expansion apart into nine product types, and computers need six of them. Test matches on 1.8.42 with Hardware 2.0.2 (runs `hw*`), idle player.

- **Same rules as the pack.** Every value of every product type and company type in a save was compared. Differences: the names of the mods, the name under which the translations of the features are stored (kept, so translated names stay), and a list on "Benchmark mode" that has no effect. The first version forgot that coolers only exist from 1990; fixed.
- **Same market as with the pack:** 20 against 20 new games from 2000, ten years. Of 128 numbers 4 were outside chance, as many as luck gives. 15 computers in ten years, the same as before. The 20 games with the code mod were played before the fix for coolers, which only matters before 1990.
- **It starts** with all three expansions, with Hardware Expansion alone, from 1980, and together with Strict and the Hardware pack (then it leaves the parts to the pack). `Hardware=0` switches it off.
- **The player can build a computer** from the best parts on sale, also ordered from a subsidiary, and save and load it in beta.
- **Part orders:** at Cheap 7 computers were supplied by order in 3 matches of five years, all paid exactly.
- **At Normal nobody picks the processor of an unknown player:** 0 orders in 9 matches of five years, 7 of them with a new top processor every year. With the pack no company picked it either in 3 matches; 2 computers there already had the part when the player got it. 3 of the 9 had a famous name (`Name=0.95`) and still got none. Only about one computer a year comes out, so this is a small sample.
- **Not tested:** anything on screen with the built-in parts, a real factory, and the 2.0 beta (it compiles there).

## Apps only on your own system (28 December 2026)

The player takes over the smallest or biggest maker of computer systems and releases a new system and a new app. In half of the matches the app runs only on the player's systems, in the other half on all. World, seed, quality and price are the same in both, so each match has its own control. 36 months, four worlds, seeds 1 to 4, Software Inc. 1.8.42 (runs `*-1_Exclusive*` in the archive, code of the last ones: `main3`).

**Exclusive minus everywhere, income of the player in $M** (16 pairs each):

| System | App | Predicted | Found | Better in |
|---|---|---|---|---|
| small, good | strong editor | +3 | +5.7 (range 1.9 to 9.5) | 12 of 16 |
| big, good | strong editor | +2 | +1.5 (-2.1 to 5.1) | 9 of 16 |
| small, poor | strong editor | -4 | -1.8 (-4.2 to 0.6) | 3 of 16 |
| big, poor | strong editor | -2 | -1.9 (-3.7 to -0.1) | 4 of 16 |
| small, good | weak editor | -1 | +0.4 (-0.9 to 1.7) | 11 of 16 |
| big, good | weak editor | 0 | -2.5 (-4.3 to -0.7) | 3 of 16 |
| small, good | $26 utility | not predicted | -1.8 (-4.3 to 0.7) | 5 of 16 |
| big, good | $26 utility | not predicted | -0.9 (-2.6 to 0.8) | 6 of 16 |

- **It sells systems:** +7% for a good system with a strong editor. Without the rule (8 pairs) a small system gained nothing.
- **Without the rule** the game sometimes rewards an exclusive app for no good reason: on a small system it meets fewer rivals, and the game does not count the people it cannot reach (+12.9, range 2.3 to 23.5). On a big system it lost 3.9 (1.7 to 6.1).
- **Raising the price of the system** (8 matches each, before the last two fixes): 1.1x, 1.25x and 1.5x bring in more and 2x collapses, with and without the rule. System income at 1.5x: 133 with, 121 without.
- **Ten years without a player** (12 pairs): no measurable change in the share of the biggest system, number of companies, products, income or cash. 0 to 11 exclusive apps at a time. Other companies had 5 chances to choose it and never did.

**Three faults the controls found, all fixed before the table above:** a rival app counted twice, so it never paid; an exclusive app on a small system sold far too much, because the rule looked at its share of the whole market; and one month with two million people who did not exist, after a rival app appeared overnight. The $26 utility earned up to $59M extra before the last fix.

### Second version: hold by size and fame, upgrades, and rivals who choose it (28 December 2026)

The table above belongs to the first version. These are the numbers of the rule as it is now (`Grip` 2, `Keep` 0.8, `Renew` 0.05, `Believers` 0.3). Folders `fix-*`, `grip2` and `m36` in the output, predictions in `research/monopoly/exclusive-predictions-3.txt`. Ranges are two standard errors.

**Exclusive minus everywhere, income of the player in $M** (12 pairs each, 36 months, seeds 5 to 7):

| App | Small system | Big system |
|---|---|---|
| strong editor, good system | **+7.3 +- 2.8** (of 109) | **+12.2 +- 4.7** (of 92) |
| strong editor, poor system | -1.1 +- 1.3 | +0.5 +- 1.7 |
| weak editor, good system | +0.3 +- 2.5 | +3.9 +- 3.9 |
| $26 utility, good system | -0.1 +- 1.8 | +2.3 +- 2.3 |

- **The hold against `Grip` = 0** (12 pairs, no upgrades): users after three years +15% for a small maker, +38% for a big famous one. Income only changes for the famous one at 1.85x the fair price (+18%). 1.75x is the best price for everybody.
- **Upgrades against `Renew` = 0:** big famous +9% income (+14.6 +- 5.5), small -1% (-0.7 +- 3.1). With 0.1 it is +19% and +3%.
- **Rivals in ten-year markets** (36 pairs, seeds 3 to 8): 1 to 7 chosen in each, 2.6 on average, 15 of 95 opened up again. Against the rule off: biggest computer system -1.5 +- 6.8 points, phone +7.8 +- 8.5, console -3.0 +- 7.3, companies +0.4 +- 1.3, new systems -1.5 +- 0.8 of 17.3.
- **Ordinary products in the same markets:** apps on several makers' systems +3.7% +- 8.6 copies each, systems of makers without an exclusive app +7.6% +- 9.4 income each. A loss of more than about 5% would have shown for the apps.
- **What rivals' exclusives cost a small maker of systems in ten years** (12 pairs): -0.4 +- 4.8 of 119, so nothing measurable.

**A fault the controls found:** a new system has no usual sales in its first month, and the rule multiplied its sales by four as soon as one held user wanted the next version. Any exclusive app, even a $26 utility, got 107,000 extra systems at launch. All runs with `Renew` above 0 before `fix-choice` are too high (`rivals4`, `renew`, `mild`, `mild-player`, `mild-hit`, `last`, `last-choice`, `last-weak`).

**Not tested:** exclusive apps of the player on consoles and phones, several exclusive apps at once, the messages on screen, saving and loading in the middle, and play on the 2.0 beta (it compiles there).

## Speed, and the release test (31 December 2026)

How much time the mod takes, measured in test matches on 1.8.42 (SA 2000 start, one copy at low priority). Before: the mod as it was uploaded on 30 December. After: with the daily work cut down.

| | Without the mod | Before | After |
|---|---|---|---|
| New game in 2000, until it can be played | 4.6 s (9 s with a window) | 17 s with a window | 6.2 s |
| 10 years | 4.6 s | 14.9 s | 6.8 s |
| 20 years | 10.4 s | 31.7 s | 14.0 s |
| 40 years | 18.9 s | 65.6 s | 34.2 s |

- The mod took about 90 ms per game day and now takes 15 to 25 ms, with a worst day under 0.1 s. It does not grow with the age of the save: after 40 years it watched 873 deals.
- Where the time went: a loop over every product for names that had nothing to remember (30 ms a day), price thinking that asked the expensive questions first (17 ms), and the copycat month that searched all products once per earner (22 ms a month).
- The mod now logs its own time when the game is saved: `work per day ... ms, at most ... ms`.
- The payments are unchanged: 1,610 deals checked after ten years, 0 wrong (`payments.py`), cost figures 0 wrong (`costs.py`), part orders 0 wrong (`orders.py`).
- `research/headless/everything.py` played 21 scenarios with this code and all passed. See `FEEDBACK.md`, "One test for everything".
- Not done: a comparison of market health over many matches with the new code. The changes only reorder work and should not change who buys what, but that was checked on single matches, not on hundreds.

## Is the market more alive than without the mod? (31 December 2026)

No new matches: `research/headless/alive.py` reads matches that were already in the archive. New games with an idle player and the three expansions, every match counted once. All tables: `research/headless/results/2026-12-31-alive.txt`.

| | Ten years from 2000: no mod (31) | Code mod (166) | Twenty years from 2000: no mod (35) | Mod of 24 December (30) |
|---|---|---|---|---|
| Better quality earns more (-1 to 1) | 0.36 | **0.48** | 0.36 | **0.49** |
| The worst quarter of products earns, against the middle one | 80% | **58%** | 70% | **54%** |
| The best quarter earns, against the middle one | 230% | **313%** | 180% | **239%** |
| The chosen tool or part is better than this share of its rivals | 50% | **58%** | 49% | **58%** |
| Best seller comes from another maker than two years before | 54% | **67%** | 52% | **56%** |
| Makers per market | 5.1 | **6.6** | 6.4 | 6.4 |
| Biggest maker's share of a market | 57% | **52%** | 48% | **51%** |
| Companies that earn from other companies | 0 | **27** | 0 | **28** |
| Companies with a tenth or more of their income from other companies | 0 | **6** | 0 | **9** |
| New products a year | 52.1 | **54.6** | 49.4 | **52.9** |
| Companies alive | 71.0 | **73.7** | 68.8 | **72.3** |
| Cash held by the five richest | 27% | **32%** | 34% | **37%** |
| Customers spend a year | $7.7B | **$7.2B** | $8.6B | $8.3B |

Bold: more than chance. Twenty years from 1980 (35 against 30) gives the same picture, except that the best seller changes as often as without the mod and there are slightly fewer makers per market (6.1 against 6.6).

- **Quality decides more.** Without the mod a poor product still earns most of what a middling one does, and companies pick their tools as if by coin. With the mod the poor product earns about half, the good one clearly more, and the better tool wins more customers. This is the same in all three comparisons.
- **There is a second way to earn.** About 27 of 72 companies are paid by other companies, and 6 to 9 live on it for a tenth or more.
- **The top changes at least as often,** and nothing dries up: products and companies are the same or slightly more.
- **Against the mod:** money piles up more at the top (the five richest hold 3 to 5 points more). Whether the biggest maker's share of a market goes down or up depends on the comparison. In the ten-year matches customers spent 7% less; in the twenty-year ones the difference is inside chance, and with computer parts (20 matches) it was $7.5B. Not explained.

**Limits.** The mod matches in this table are from 24 to 28 December; the code of 31 December is compared below. The player was idle in all of them, so they show the market around a player, not whether playing in it is fun. The table has 13 rows of 21 measured, so one or two differences can be luck; the ones named above came back in every comparison.

### The same with the code of 31 December, 30 matches against 30

New matches this time: ten years from 2000, the same 30 seeds with and without the mod, all three expansions, computer parts on, idle player. The vanilla half is close to the vanilla of 27 December (52.6 products a year, 71.8 companies, $8.0B), so the newer expansions did not move it.

| | No mod (30) | Code of 31 December (30) |
|---|---|---|
| Better quality earns more (-1 to 1) | 0.37 | **0.45** |
| The worst quarter of products earns, against the middle one | 80% | **61%** |
| The best quarter earns, against the middle one | 214% | **273%** |
| The chosen tool or part is better than this share of its rivals | 50% | **58%** |
| Best seller comes from another maker than two years before | 54% | **64%** |
| Tool makers that share a type (effective) | 2.2 | **3.0** |
| Companies that earn from other companies | 0 | **35** |
| Companies with a tenth or more of their income from other companies | 0 | **10** |
| Paid between companies, share of sales | 0% | **4.0%** |
| Biggest maker's share of a market | 57% | 56% |
| New products a year | 52.6 | 51.7 |
| Companies alive | 71.8 | 70.6 |
| Cash held by the five richest | 28% | **32%** |
| Customers spend a year | $8.0B | **$7.2B** |

- **Held:** quality decides more, the better tool wins, the top changes more often, and more companies live on other companies than in the older code (35 against 27).
- **Gone:** the small gain in products and companies. With today's code they are the same as without the mod. The biggest maker's share is also the same.
- **Confirmed against the mod:** customers spend 10% less, now in two separate sets of matches. It comes from three places: games ($1.70B to $1.28B a year), operating systems ($1.91B to $1.46B) and computers ($1.43B to $1.22B). Tools and business software earn more (accounting, databases, groupware, CRM, editors: up 15% to 40%). The cause is not looked into yet. Cash also still piles up more at the top.
- The mod has eight more product types (the computer parts), so the rows per market are not like for like and are left out here; they are in the results file.

One fault of the test runner showed up: with today's code the game stops writing its log at about 1 MB, which is the 13th match in a row, and the runner then threw away matches that had been played. The mod half was played again in rows of five.
