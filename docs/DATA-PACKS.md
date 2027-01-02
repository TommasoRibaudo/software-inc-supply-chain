# The data packs

Before the code mod could change products itself, the links between products were made as three data packs. The code mod now adds the same links when a new game starts, so players only need the code mod. The packs stay here as a fallback, for playing without the code mod, and for the mandatory links of **Strict**, which the code mod does not have.

## The three packs

The links of the first pack, **Supply Chain Links**, are also built into the code mod (`ProductLinks.cs`). So is the third pack, **Supply Chain Hardware** (`ComputerParts.cs`). The mod adds both itself when a new game starts, so players need one mod and no copied files. The packs stay here as a fallback and for playing without the code mod. Only the mandatory links of **Strict** are not in the code mod.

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

The build stops when the game would refuse the packs (`tools/check-packs.mjs`). The test matches do not notice that, because they switch packs on without the game's own check. If the game says "The selected mod is not compatible with the other mods selected", an expansion has probably updated: rebuild. Hardware 2.0.1 did this on 24 December 2026 with two new company types.

Since Hardware 2.0.0 all parts are kinds of one type, "Computer Part". The game can only require a whole type, so the Hardware pack removes that type and makes one type per kind, with the content copied from the expansion (`split` in `rules/links.json`). Because of that it also brings its own part companies. Version Control and Identity and Access Management no longer exist; their links went to databases, developer tools and testing tools, or were dropped. The packs for the older expansions are in `research/before-expansions-2.0`.

The packs contain copies of the expansions' feature lists, so without a rebuild, new upstream features would be hidden. `rules/links.json` is the only file to edit by hand. If an update renames or removes a product, the validator names the broken links. Try the result in test matches before installing: `run.py ... --data ../../dist --start NEW:2000` ([research/headless](../research/headless/README.md)); `requirements-map.html` shows every link.

Test results are in [RESULTS.md](RESULTS.md); design notes in [PLAN.md](PLAN.md).
