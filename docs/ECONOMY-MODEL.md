# A fun economy: our model

Status: first version complete on 28 December 2026. Rule 1 is built and tested in test matches, not yet in the real game. The rest is not built. The rules are the same for the player and all other companies.

Reason: in 108 test matches a poor server database that every business knew still earned $56M in under four years, and a mediocre one $96M (`research/headless/results/2026-12-28-database-too-easy.txt`, matches from the player's own save).

## Four things, four jobs (draft)

| | Its job |
|---|---|
| Interest | How much money there is in total |
| Features | Who can use the product at all |
| Fame | Who has heard of it, and what they expect |
| Quality | Who stays, and who pays more |

## Famous but weak: quick money, then a crash (decided on 28 December 2026)

Proposed rule: **new customers judge a product by its maker's name, customers who used it judge its real quality.**

- Worse than expected: they leave when their contract ends, and the maker's name suffers. The bigger the promise, the bigger the damage.
- Better than expected: they stay and talk, and the name grows.
- Contracts are not broken. First contracts already last 1 to 36 months, so customers leave bit by bit.
- The name also counts, for half, in other types of products (the mod's present rule), so the damage follows the maker there.

| | Unknown maker | Famous maker |
|---|---|---|
| Weak product | Few buy it, little damage | Sells well at first, then customers leave and the name drops |
| Very good product | Slow start, then grows | Market leader, may ask more |

Targets, compared with what a famous, very good product earns in four years:

| Famous maker, quality | Measured now | Target |
|---|---|---|
| Poor (under 0.55) | 26% | about 15%, most of it early |
| Mediocre (0.55 to 0.70) | 44% | about 25% |
| Good (0.70 to 0.85) | 69% | about 60% |

## Rescuing a weak product (decided on 28 December 2026)

| Why customers are unhappy | Can it be repaired? |
|---|---|
| Many bugs | Yes, by fixing them |
| Dated technology | Yes, by an update |
| Weak design or code | No. Only a better next product helps |

- A repair counts for everyone whose contract has not ended yet. Who has left compares again like everybody else.
- Continued support wins back a few fans, never all of them. Proposal: at most about a third of what the bad release cost.

Checked in the game's code:

- A product's real quality is a fixed number. Neither bug fixes nor updates change it, so it is the design and the code. Bugs and technology are kept separately, and an update changes both.
- An update also counts as a sign of life for the maker's fans in that category. Fans leave when nothing has come out for long.
- **Today businesses ignore all of this.** They look at the real quality and the time since the first release, so bugs cost nothing and an update gains nothing with them.

## Features: who can use it (decided on 28 December 2026)

**A large business refuses a product that lacks what it needs.** Small businesses do not mind, as long as the basics work and the price is right.

Checked in the game's data: this needs nothing invented. Every type of product has three areas that people are interested in, every category says how much each area counts, and every feature gives points in one or more areas. For a Database Server:

| Area | Counts for | Features, for example |
|---|---|---|
| Queries | 5 of 12 | Indexed queries, query language, query optimizer |
| Data safety | 5 of 12 | Transaction journal, recovery, encryption, failover |
| Administration | 2 of 12 | Report designer, import and export, scheduled copies |

Proposal:

- Each large business has one area it needs most, for example a bank data safety. How many need each area follows the game's own numbers.
- It refuses a product that is clearly weak in that area compared with the best one on sale. So somebody can always serve it.
- **Demands rise when rivals add more (decided on 28 December 2026).** They count when a contract ends, never during one.
- An update brings newer technology but no new features. For those it takes a new version.

## What a release does to a name (40% decided on 28 December 2026, the rest proposed)

| Famous maker releases | Its name |
|---|---|
| Poor (under 0.55) | loses about 40% |
| Mediocre (0.55 to 0.70) | loses about 15% |
| Good (0.70 to 0.85) | stays |
| Very good (over 0.85) | grows |

- Example: a name of 80% falls to 48% after a poor product. That is below the 60% that Expensive needs.
- The loss comes bit by bit, as disappointed customers leave. Continued support wins back at most about a third of it.
- An unknown maker loses little, because nobody expected much.
- Repairing the rest takes about two good or very good products.

## Interest: how much money there is (proposal)

Checked in the game's and the mod's code:

- Interest in an area already follows what is sold: products that sell well pull it their way, and it slowly returns to normal.
- The game's companies start products where the fewest are planned. They never look at who earns what.
- The mod's copycats do: now and then one of the ten richest companies copies something that earns a lot.

Proposal:

- **Money attracts rivals.** More companies than the ten richest look for good markets, the more so when customers there are badly served.
- **Rivals look for the gap:** they aim at the area where the present products are weakest.
- **Crowded markets calm down.** With many good makers fewer new ones come, and weak ones give up.
- Young markets are small and forgiving, old ones are large and demanding.
- **The first rivals arrive 1 to 2 years after a big success (decided on 28 December 2026).**

## Customers (draft)

| Customer | Cares most about | Cares less about |
|---|---|---|
| Large businesses | Quality, every feature they need | Price |
| Small businesses | Price, the basics working | Extra features |
| Companies building on it | Quality, up-to-date technology | Fame |
| People in shops | Fame and interest at launch, then quality | How complete it is |

## Build order

One rule at a time, each compared in test matches with the version before it, for the player and the other companies.

1. Famous but weak: new customers judge the name, customers who used it judge the real quality. The name falls or grows with it. **Built on 28 December 2026.**
2. Bugs, updates and support count for businesses.
3. Large businesses refuse what is weak in the area they need.
4. Rivals follow the money within 1 to 2 years and aim at the gap.

Watch in every step:

- the targets in the table above;
- that the other companies stay healthy and no market runs dry;
- that a new company can still get started;
- that a small, cheap product and a large, complete one can both pay off.

## Rule 1 as built

- Before they have used a product, businesses judge it half by its real quality and half by its maker's name (from 0.4 for an unknown maker to 0.9 for the most famous).
- The first contract for a new product lasts 1 to 12 months, later ones 3 years. This replaces "first contracts already last 1 to 36 months", which was only true for businesses that had nothing before.
- A disappointed customer usually leaves. All customers of a product together cost its maker up to 75% of its name; new fans from sales make up for part of that.
- Quality counts for more than before, and a satisfied customer no longer doubts whether to deal with its maker at all.
- Since 2 January 2027 no window says beforehand when a name promises more than the product delivers.

Results (`research/headless/results/2026-12-28-famous-but-weak.txt`), famous maker, player's own match, compared with quality 0.86: 0.38 earns 6%, 0.51 13%, 0.68 54%. The name fell from 80% to about 50% after the worst product.

To watch:

- A very good product of a famous maker now ends with 84% of the market in the player's match (48% without the rule). Rules 3 and 4 should push against this.
- Unknown makers are not helped yet: in new worlds a very good product earned $2M, against $5M without the rule (4 matches, wide spread). "Slow start, then grows" does not work there.

## Giants: rise, fall, come back (28 December 2026)

Wanted: giants may get big, become greedy, be sued, fall, and some come back. Unknown makers get no extra help: starting out should be hard.

Measured over 20 years (`research/headless/results/2026-12-28-do-giants-fall.txt`), other companies only: 69% of the giants fall, after about 6 years, and no market keeps one leader for 20 years. But 1 of 111 fallen giants came back. Most disappear or never try that market again.

Missing for the story: comebacks, and a court that also counts business customers (today it only counts companies that build with a product).

### Comebacks and defending leaders (built 28 December 2026, installed 29 December)

A company that once had half of a business market and fell below 30% may try again, up to three times, at least 4 years apart. A leader (40%) may replace a product older than 3 years. Both need money, room and business sense. Settings: `Comeback`, `Defence`, `DefendAfter`; 0 for the first two switches them off.

Result (`research/headless/results/2026-12-28-comebacks-and-vanilla.txt`): fallen companies that got back to half a market: 5 of 141 before, 14 of 138 with comebacks, 13 of 126 with both. Defending hardly matters: about one defence per market in 20 years, and the leader changes in 29% instead of 32% of the two-year steps. So lasting dominance was still missing.

### Leaders defend harder (29 December 2026, installed in the real game that day)

A leader now thinks about a new version after 1.5 years (`DefendAfter=18`), up to 25% a month (`Defence=0.25`), and keeps its next free project for it (`DefendFirst=1`). It plans one at a time, so a giant in several markets cannot defend them all at once.

Result (`research/headless/results/2026-12-29-leaders-defend-harder.txt`): markets with one leader for 12 years or more: 28 of 72, before 16, without defence 6. Only 2 of 72 kept one leader for all 20 years; two thirds of the companies that led still fall. Stronger still (`Defence=1 DefendAfter=12`) hardly makes reigns longer but freezes 7 of 72 markets.

To watch: a good product (quality 0.70 to 0.85) earns about $57M, in vanilla $172M.
