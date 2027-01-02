# Supply Chain Contracts

A mod for [Software Inc.](https://store.steampowered.com/app/362620/Software_Inc/) where software is built on other software, and whoever made the tool earns from every copy sold of what was built with it.

In the normal game you pay a small licence for a 2D editor while you develop, and that is the end of it. Here the maker of that editor gets a commission on your sales, and you get one on the sales of everybody who builds on yours. Rivals become your customers and your suppliers.

![Who uses my products](workshop/screenshot-1-who-uses-my-products.png)

## Install

1. Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866963830).
2. In the main menu, open Mods > Code mods and tick the box in front of *Supply Chain Contracts*. The game asks whether you trust it, and asks again after each update.
3. In a game, use the chain button in the Market panel, next to Deals.

It works with the base game alone. With PapaGordon's Software Expansion, Gaming Expansion and Hardware Expansion there are more tools to trade, business customers, and computers built from parts.

## What it changes

**The core**

- Tools and parts earn a share of the sales of every product built with them, for you and for every other company.
- Companies choose tools by quality, price and the maker's name, so a better tool wins more customers. The tools you choose make your own product a little better or worse.
- You set a *Price for companies* for each product: Cheap, Normal, Expensive, Extortion or Not for sale, with a forecast of who would still choose you.
- The *Supply chain* window shows who builds on your products, what your own products cost you, and orders for your computer parts.

**What follows from it**

- An unknown company has to start cheap. A known name can ask more.
- Own a market and overcharge it, and customers complain, then sue.
- High prices attract rivals: a rich company copies you, or volunteers release a free version.
- An app that only runs on your own operating system sells that system, and costs you the sales elsewhere.

**With the expansions**

- Businesses sign contracts for business software instead of buying it in shops.
- More products need each other: a 2D editor with a shared library runs on a database, a game engine needs developer tools.
- A computer needs a processor, motherboard, memory, drive, case and power supply, each made by somebody.

The full list, with the smaller changes, is on the Workshop page ([text](workshop/description.txt)).

## Switching a feature off

Close the game and open `3866963830Setting.txt` in the `DLLMods` folder of the game. Add the name of the feature between brackets, and a 0 on the next line:

    [Court]
    0

| Name | Feature |
|---|---|
| `Court` | Complaints and lawsuits |
| `Exclusive` | People switching systems for an app, and staying for it |
| `ExclusiveOthers` | Rivals keeping apps to their own systems |
| `Copy` | Rich companies copying what earns well |
| `Open` | Open source by volunteers |
| `Business` | Contracts with businesses |
| `Platforms` | Tools for distribution platforms |
| `Digital` | The extra growth in digital sales after 2015 |
| `Publishers` | The publisher's cut of what companies pay you, and free use |
| `Network` | Customers and products built on yours using your servers |
| `Links` | Products of the expansions needing each other (new games only) |
| `Hardware` | Computers built from parts (new games only) |
| `Presim` | The mod working in the years the game simulates before a new game. Off: a new game starts faster, and the first deals are made when it begins |

## Before you use it

- Made for Software Inc. 1.8.42. On the 2.0 beta it is experimental: base game only, no business contracts.
- Single player only. Payments stop while another player is in the game.
- It works in a save you already have. Keep a copy of the save. Payments count from the first load with the mod, with no back pay. The links between expansion products and the computer parts need a new game.
- Starting a new game takes a second or two longer, because the mod also works in the years the game simulates before the start. `Presim=0` switches that off.
- The texts are in English only.

## Will it slow my game down?

A little, and not more as the save gets older. The mod does its work once per game day: about 15 to 25 thousandths of a second on a mid-range PC, and under a tenth of a second on its worst day. It does nothing per frame. Measured without a window on Software Inc. 1.8.42:

| | Without the mod | With the mod |
|---|---|---|
| Starting a new game in 2000 | 4.6 s | 6.2 s |
| Playing 10 years at full speed | 4.6 s | about 7 s |
| Playing 40 years at full speed | 18.9 s | 34.2 s |

In a 40-year test match it kept watch over fewer than a thousand deals at a time. It writes its own time per day into the game's log when you save (`work per day ... ms`), so if your game feels slower you can look it up, and send it to me.

## Is it safe?

The mod comes as readable C# files that the game compiles on your computer. It does not go online, start other programs or touch your files. [SAFETY.md](SAFETY.md) says what it does and how to check that yourself.

**What runs on your computer:** only the `.cs` files in [code-mod/Supply Chain Contracts](code-mod/Supply%20Chain%20Contracts). That folder is the whole mod, and it is what the Workshop gives you. Everything else in this repository is what I used to build and test it: scripts in `research` and `tools` that start a private copy of the game, play test matches and delete the test saves afterwards. The mod never starts them, they are not on the Workshop, and you do not need them to play.

## How it was built and tested

I wrote this mod with a lot of help from an AI coding assistant (Claude Code), over about ten days in December 2026. I decided what the mod should do and played it; most of the code was typed by the assistant. You should know that before you trust it with a save.

What stands in for years of slow hand-tuning is testing:

- **Automated test matches.** The game's own simulation runs without a window in a private copy of the game, with and without the mod, from the same starting worlds. More than 11,000 matches are archived with their settings and the exact code they ran. They check that payments add up, that the market stays as healthy as without the mod, and what each rule does to it. Method: [research/headless](research/headless/README.md). Numbers: [docs/RESULTS.md](docs/RESULTS.md). The list of every match played, with its settings and outcome: [all-matches.jsonl](research/headless/results/all-matches.jsonl).
- **On screen.** Windows, buttons and texts are checked in the real game. What was noticed while playing, what was changed, and what was not tested is in [docs/FEEDBACK.md](docs/FEEDBACK.md).
- **Compiling.** `bash tools/check-code-mod.sh` compiles the mod the way the game does, for 1.8.42 and the 2.0 beta.

What this does not cover: nobody but me has played it for long. If something breaks or earns far too much, please [open an issue](https://github.com/TommasoRibaudo/software-inc-supply-chain/issues) with the name of the product and what you saw. The save and `output_log.txt` help a lot.

## For people who want to read or change it

| Folder | What is in it |
|---|---|
| [code-mod/Supply Chain Contracts](code-mod/Supply%20Chain%20Contracts) | The mod itself. `SupplyLedger.cs` is where it starts: it keeps the links between products and pays for them every day |
| [research/headless](research/headless) | The automated test matches and the scripts that read them. Test tools, not part of the mod |
| [tools](tools) | Compile check, and the tools that build the data packs |
| [docs](docs) | Design notes and test results, as they were written along the way |
| [workshop](workshop) | Texts and pictures of the Workshop page |

To try a change, copy the mod's folder into `DLLMods` in the game folder and switch it on.

Design notes worth starting with: [CONTRACTS.md](docs/CONTRACTS.md) (the plan for the code mod), [BUSINESS-CUSTOMERS.md](docs/BUSINESS-CUSTOMERS.md), [MONOPOLY.md](docs/MONOPOLY.md) and [ECONOMY-MODEL.md](docs/ECONOMY-MODEL.md).

The mod began as three data packs. The code mod now does what two of them did, so players do not need them. How to build them is in [docs/DATA-PACKS.md](docs/DATA-PACKS.md). The built packs and the base game's own files are not in this repository, because they contain content from the game and the expansions.

## Thanks

Software Expansion, Gaming Expansion and Hardware Expansion are by PapaGordon, who kindly allowed this mod to change some of their products. Those changes are mine, and so are their bugs: please report problems here, not on PapaGordon's pages.

This is an unofficial fan project, not connected to the makers of the game or of the expansions.

## Licence

Copyright (C) 2026 TommasoRibaudo. The code and texts in this repository are free software under the [GNU General Public License](LICENSE), version 3 or any later version. You may use, change and share them. If you share a changed version, share its source under the same licence.

As an additional permission under section 7 of that licence, you may combine this code with Software Inc. and the libraries that come with it, and share the result. Those keep their own licences.

The licence does not cover content from Software Inc. or from the expansions by PapaGordon. That includes the packs you build with `tools/generate.mjs`, which contain copies of the expansions' files.
