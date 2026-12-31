# Supply Chain

A data mod for Software Inc. that makes the products from **Hardware Expansion**, **Software Expansion** and **Gaming Expansion** depend on each other. A 2D Editor with a shared asset library needs a database; a game engine for whole teams needs developer tools and testing tools; a desktop computer needs a processor.

## The three packs

The links of the first pack, **Supply Chain Links**, are also built into the code mod below (`ProductLinks.cs`). So is the third pack, **Supply Chain Hardware** (`ComputerParts.cs`). The mod adds both itself when a new game starts, so players need one mod and no copied files. The packs stay here as a fallback and for playing without the code mod. Only the mandatory links of **Strict** are not in the code mod.

| Pack | What it links | Needs |
|---|---|---|
| **Supply Chain Links** | Optional feature groups only, so a missing tool never blocks a product | Software Expansion, Gaming Expansion |
| **Supply Chain Strict** | The same, plus links on mandatory groups: game engines and online cheats need developer tools; game backends, business suites, customer managers and helpdesks need a database. Use it **instead of** Supply Chain Links, not with it | Software Expansion, Gaming Expansion |
| **Supply Chain Hardware** | Every computer part is a product type of its own, and computers need a processor, motherboard, memory, drive, case and power supply. Mandatory. Works alongside either pack above | Hardware Expansion |

## What this repository leaves out

The built packs (`dist`) and the base game's own definitions (`research/base-game`) are not here, because they contain content from the expansions and from Software Inc. that is not ours to share. To build the packs you need the game and the three expansions:

1. Set `game` and `workshop` in `rules/links.json` to your own folders.
2. `node tools/extract-base.mjs "<game folder>" research/base-game`
3. Follow *Rebuilding* below.

Saved games and the archive of test matches are left out too. This is an unofficial fan project, not connected to the makers of the game or the expansions.

## Playing

1. New Game, then switch on the expansions and these packs. The order does not matter: the packs only change products that the expansions leave alone, and the products they share are exact copies (checked on the New Game screen on 27 December 2026).
2. It needs a new game. Existing saves keep the rules they were created with.
3. Leave Modern Softwares off. It replaces the same `Game` type as Gaming Expansion.

In a 1980 start, the database and other network links do nothing until the first operating system with networking ships (between 1990 and 1997 in test games). That is how the game works with or without this mod. Start in 2000 to have them from day one.

## Rebuilding (after one of the expansions updates)

The expansions update themselves through Steam. Version 0.4.0 of these packs (13 more links, see [LINKS-PROPOSAL.md](LINKS-PROPOSAL.md)) is built for Hardware 2.0.2, Software 1.0.1 and Gaming 1.0.2; each pack's `built-from.txt` says what it was built from.

    node tools/validate.mjs
    node tools/generate.mjs --install
    node tools/map.mjs

The build stops when the game would refuse the packs (`tools/check-packs.mjs`). The hidden matches do not notice that, because they switch packs on without the game's own check. If the game says "The selected mod is not compatible with the other mods selected", an expansion has probably updated: rebuild. Hardware 2.0.1 did this on 24 December 2026 with two new company types.

Since Hardware 2.0.0 all parts are kinds of one type, "Computer Part". The game can only require a whole type, so the Hardware pack removes that type and makes one type per kind, with the content copied from the expansion (`split` in `rules/links.json`). Because of that it also brings its own part companies. Version Control and Identity and Access Management no longer exist; their links went to databases, developer tools and testing tools, or were dropped. The packs for the older expansions are in `research/before-expansions-2.0`.

The packs contain copies of the expansions' feature lists, so without a rebuild, new upstream features would be hidden. `rules/links.json` is the only file to edit by hand. If an update renames or removes a product, the validator names the broken links. Try the result in hidden matches before installing: `run.py ... --data ../../dist --start NEW:2000` ([research/headless](research/headless/README.md)); `requirements-map.html` shows every link.

Test results are in [RESULTS.md](RESULTS.md); design notes in [PLAN.md](PLAN.md).

## Code mod (in progress)

`code-mod/Supply Chain Contracts` is a C# mod, steps 1 to 3 of [CONTRACTS.md](CONTRACTS.md):

- **Part orders**, a view of the Supply chain window: companies that build computers with your parts order them in batches. Accept or decline; accepted orders ship from your stock, and late ones cost a penalty.
- **Supply chain** window (chain button in the Market panel, next to Deals), with three views. *Who uses my products*: who builds on each product, units sold, paid last month and in total. Untick "Only my products" to see every company and its price. Products nobody uses yet are listed too, with the reason. Double-click a line to open the product, or the maker if it is not out yet.
- **What my products cost** (list at the top left of the same window): every product of yours and your subsidiaries, also those in development, with the commission of each sale in total (tools, publisher, stores, lead designer and other royalties), the cost per unit, what is left of the price, and what was paid. Select one to see who gets what. You never pay more than 99.9% commission: above that, the makers of your tools take less. Shops take 360% of the first payment of a subscription, once, so that is shown apart and does not count in the total of each monthly payment. The design window shows the total too, while you are still choosing. The profit in My Releases counts what your publisher takes, and not what your publisher paid. Past month and the charts on the product's page count what your tools take.
- **Part makers get paid** for every computer sold, at the generic part price. The computer maker already paid that price, but the money used to go to nobody.
- **Better parts and tools win more buyers.** AI companies now compare quality, licence fee and popularity among the options that are modern enough. The parts they pick make their product a little better or worse.
- **The same goes for your own products.** The design window shows the quality of each tool and the effect of all of them. Ideas for subsidiaries: [SUBSIDIARIES.md](SUBSIDIARIES.md).
- **Good parts cost more, weak ones less.** The list where you pick a part has a "Quality and price" column. Computer parts have a price per unit, tools ask a share of sales. Your own computer parts come at making cost. A tool you use for an update only costs its licence: the deals from the release stay. Companies differ: some want cheap parts, some the best, some stay with a supplier.
- **You set the price for other companies.** Select a product in My Releases and click *Price for companies*: Cheap, Normal, Expensive, Extortion (well above Expensive) or Not for sale. The window shows what they would pay, how many projects started in the past year would choose your product, and what you could earn. It counts for new projects only.
- **You also set it while designing.** The design screen has a *Price for companies* button for everything other companies can buy, with a forecast for the product you are designing.
- **Products of the expansions need each other.** The same links as in the Supply Chain Links pack, added when a new game starts. Links whose products are missing are skipped, so Software Expansion alone also works. The game stores them in the save. `[Links]` with a 0 in the settings file switches them off.
- **Computers are built from parts.** With Hardware Expansion every kind of part (processor, motherboard, memory, drive, case, power supply, graphics card, cooler, expansion card) is a product of its own, and a computer needs the first six. The same rules as the Supply Chain Hardware pack, made in memory from the installed expansion when a new game starts. `[Hardware]` with a 0 switches it off.
- **Distribution platforms need software.** A platform needs a Database and a 2D Editor, yours or somebody else's, and each gets a share of its commission. AI platforms choose theirs too, so they can become your customers.
- **Digital sales keep growing.** The game stops at 61% digital in 2021. With the mod it reaches 90% in 2026.
- **Publishers share in everything.** With a new deal a publisher also gets its cut of what companies and businesses pay for your product. Let it use the product for free, and it asks a smaller cut.
- **Businesses buy business software.** Server databases, corporate accounting, HR, ERP, CRM and the like are no longer sold in shops: *Price for companies* is their only price. Banks, hospitals and many small firms sign for three years at the price of that day, then compare everything again. *Supply chain* shows who your customers are, what they pay and until when. Small versions such as Desktop Database stay in shops. Design: [BUSINESS-CUSTOMERS.md](BUSINESS-CUSTOMERS.md).
- **Customers use your servers.** If your product has online features, large businesses that use it and products that other companies build on it add to its network load. *Who uses my products* shows how much each of them takes.
- **Own a market and squeeze it, and you end up in court.** When most new products are built with yours and you ask more than normal, companies start to complain. You get a warning; keep going and a customer sues you. Settle, or put your lawyers on it. Other companies get caught too, and may have to pay you back.
- **A famous name sells a weak product, once.** New business customers trust your name, but they first sign for a year at most. If the product disappoints, they leave and your name suffers. If it is better than expected, they stay and you become better known. The same goes for everyone else.
- Leaders fight for their markets. A company that dominates a business market works on the next version before the old one is outdated, and one that lost its market may come back for it. But it can only defend one market at a time.
- **Your name decides what you can ask.** Nobody pays a high price to a company they have never heard of. Start Cheap, win customers and fans, then raise your price. Other companies set their own prices by the same rules.
- **Licence** column in the product lists: Paid, Free, Open source or In-house.
- **Project management:** *Software and prices* sets the price for companies, whose tools the leader takes, on which operating systems products come out (everywhere it matters, our systems first, or only our systems), and the software the leader works with. Without software it is slower (75%).
- **Open source by volunteers:** when companies have had little choice of a tool for a year or more, or pay a lot for it, volunteers may start a free one. Anyone can build on it, you too, and it competes with yours. You can pay for it every month, from the actions of the product: it gets better sooner, for your rivals as well, and companies that need that type get to know your name.
- **Your subsidiaries can use your parts.** In a subsidiary's window, below Specialization: *free choice*, *prefer ours* or *only ours*. It counts for projects they start themselves. Products you order keep the parts you picked. The price is fixed when a project starts.

It works on Software Inc. 1.8.42 and on the 2.0 beta (tested on 2.0.8 with the base game only, see [RESULTS.md](RESULTS.md)). The data packs do not load on 2.0 yet.

To use it:

1. Copy the folder into `DLLMods` in the game folder. The game asks you to accept its agreement about code mods, and asks again whenever the files change.
2. Switch it on: main menu > Mods > Code mods, click the box in front of the name. It is off by default.

It works in existing saves. Payments count from the first time you load the save with the mod on, with no back pay. Products that were already out make a deal at that moment. In a new game the mod also works in the years the game simulates before the start, so starting takes longer. Payments for computer parts need Hardware Expansion and a game started with this version of the mod (or with the Hardware pack). Multiplayer is not supported: payments stop when another player is present.

Check the code without starting the game: `bash tools/check-code-mod.sh`. It also repeats the game's rewriting step, which rejects some correct code. Still load the mod once and look for "load errors" in the log. Test results are in [RESULTS.md](RESULTS.md).

## Licence

Copyright (C) 2026 TommasoRibaudo. The code and texts in this repository are free software under the [GNU General Public License](LICENSE), version 3 or any later version. You may use, change and share them. If you share a changed version, share its source under the same licence.

As an additional permission under section 7 of that licence, you may combine this code with Software Inc. and the libraries that come with it, and share the result. Those keep their own licences.

The licence does not cover content from Software Inc. or from the expansions by PapaGordon. That includes the packs you build with `tools/generate.mjs`, which contain copies of the expansions' files.
