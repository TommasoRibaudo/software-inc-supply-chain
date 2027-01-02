# Automated test matches

These are test tools for the person who builds the mod. They are not part of the mod, and players do not need them.

Plays Software Inc. matches without a window, many at once, and turns each result into JSON. It runs the game's own simulation in a private copy of the game, so your saves, settings and Steam Cloud are not touched. Ten game years take about 5 seconds, or about 12 matches a minute with four copies.

Needs: Steam running, Python, about 2 GB of memory per copy and 1 GB of disk.

```powershell
cd research\headless
python run.py D:\sctest OUT --accept
```

Do this the first time and after every change to a code mod. It opens the copy with a window: answer Yes to the question about the code mod, then close it. After that nothing needs the screen:

```powershell
python run.py D:\sctest OUT --start "starts\SCTEST GE1S 1990.sav" --seeds 1 2 3 4 5 6
python compare.py OUT starts\GE1S-1990.json
python payments.py OUT starts\GE1S-1990.json
```

(`D:\sctest` is any empty folder for the copy.) If the game was updated or Steam is not running, `run.py` says so.

## Testing windows without the screen

`bench.py` tests the mod's windows in a loaded game without using your screen, mouse or keyboard. The `Test Bench` mod inside the game copy loads the save, presses buttons, selects lines, writes down texts and lists, and takes pictures. The game copy opens behind your other windows.

```powershell
python bench.py F:\sctest-save --accept
python bench.py F:\sctest-save "load:HW TEST" "click:Supply chain" "row:LightFast" "rows:Supply chain" "shot:window"
```

The first line is only needed after a change to a code mod: somebody has to answer Yes to the game's question. All steps are listed in `Test Bench/TestBench.cs`. New tests only need other steps and no new Yes.

## Every match is kept

`run.py` stores each match in `archive/` as soon as it has been read. There is no option to skip this, and nothing is played if the archive cannot be written. Copies of this project in other folders write to the same archive.

The archive is too big for this repository and holds content of the game and the expansions. What is here is its list: [results/all-matches.jsonl](results/all-matches.jsonl), one line per match with its rules, code version and key figures. `python archive.py index` writes it again; do that before a release.

For each run it keeps the full command and settings, the length, the exact source of both code mods, the installed versions of the expansions, the starting worlds and seeds, every end result and the important lines of the game's log. Add `--note "what this is for"`, so that you still understand it in a month.

```powershell
python archive.py                      # all runs
python archive.py find Court           # runs with these words in their settings or note
python archive.py get RUN FOLDER       # unpacks a run, so that every script here works on FOLDER
```

The matches played before 24 December 2026, 16:30 were imported from the temporary folders: 4,781 matches in 300 runs, without the copies that stood in several folders. Their settings come from the original commands. The exact mod code is known for only some of them; the others say `not recorded`. Matches whose files were already deleted by then are gone.

## Files

| File | What it does |
|---|---|
| `run.py` | Makes the copies, plays the matches, with and without the contracts mod |
| `everything.py` | Plays every scripted scenario below once with the current code and says which went wrong. Run it before a release |
| `expansion-check.py` | Tests the links between products when the expansions were updated. Made to run every day: it stops at once if nothing is new |
| `bench.py`, `Test Bench/` | Tests windows and buttons in a real game without the screen. Never install the mod in the real game |
| `Match Runner/` | Code mod that loads, plays and saves inside the copy. Never install it in the real game |
| `archive.py` | Lists, searches and unpacks the matches that were kept |
| `health.py` | How healthy the market is and how easy it is to earn, with the mod against without. `--player` for matches played with `--own` |
| `against.py` | Compares several batches at once, start world by start world; `--player` for the player's money, `--types` per kind of business software |
| `newgames.py` | The same for new games, which have no common start |
| `compare.py` | With the mod against without, with a 95% range |
| `payments.py` | Checks every part payment |
| `orders.py` | Checks every batch of parts, for matches played with `--own Processor:best:1 --set Orders=1` (accept and make everything) or `Orders=2` (accept, make nothing) |
| `costs.py` | Checks the figures of "What my products cost" |
| `choice.py` | Do better parts win more buyers? |
| `copies.py` | How many companies copy what earns a lot, and what that does to the market and the player, for matches played with `--set Copy=0` or `Copy=1` |
| `own.py` | What the player earns from a part, for matches played with `--own` |
| `prices.py` | Compares the player's four prices for companies |
| `lost.py` | Who wins the computer parts the player sells, and whether the winner was newer |
| `platforms.py` | Counts the distribution platforms and what they pay for software |
| `cash.py` | Who holds the AI companies' cash |
| `check.py` | Compares test matches with the ones played on screen |
| `read-save.cs` | Reads a save into JSON |
| `results/` | Output of the runs described in docs/RESULTS.md |
| `starts/` | Starting worlds: one from 1990, six from 2000 (Strict + Hardware) |

Two more options: `--set Effect=0.3` tries another balance number (`Worth`, `Effect`, `Fame`, `TopShare`, `PriceRise`, `Focus`, `Loyal`, `Fit`, see `PartChoice.cs`) without a new approval, and `--own "Video Game Engine:best:1"` hands the player the best recent product of a type, with that business reputation. A fourth number hands over a new one every so many days: `Processor:best:1:36` is a new generation every three years.

`--own "Database Software/Database Server:q0.75:0.56"` makes a new product of about that quality for the player instead of handing over an existing one. The real quality is in the log. `q0.75n0.8` also gives the player a name of 80%. Results: `results/2026-12-28-database-too-easy.txt`.

`--own "Groupware:online:1" --set NetBought=1` hands over the best product that needs servers, or gives the best one such a need, with a test server that is big enough. The log says what the servers carried before and after. Add `Network=0` to compare.

`--make "make:best:Desktop Computer"` (or `worst`) lets the player and a new subsidiary each build that product from the best or worst parts on sale. It also saves in beta and loads that again, and books 1000 sales to show what the player pays for the parts. Add `--own` to include a part the player owns.

`--make "make:best:Game:rent"` sells that product as a subscription instead, and logs for eight months what stores and tools took. `--make "design:Game"` opens the design window for a type and logs its table with costs, first sold and then as a subscription.

`--make subs:best:4 --set Supply=2` gives the player four companies and a recent part of every type, with a supply setting of 0, 1 or 2 for all of them. End it with `:computers` for computer makers, or `:order` to also order a game. Compare the folders with `supply.py`. `options.py` counts what the player can choose from, `variety.py` how evenly parts are used.

`--set Price=1` (0 normal, 1 cheap, 2 expensive, 3 not for sale) sets the price for companies of everything the player sells; add `Survey=1` to ask every running project each month about all prices. Its totals add up over the matches one copy plays. Give the player a good reputation with `--own Processor:best:1`, or few companies react.

Use a different seed for every match. Matches from the same start with seed 0 can replay much the same first months, which is what caused the false alarm about operating systems. A seed does not replay a match exactly: running the same seed twice gives two different matches, so read a seed as a match number.

Treat a surprising result as a question, not an answer. The tables compare about ten things at once, so now and then one looks real by luck. Repeat it with fresh seeds before believing it.

**New games before the run `medium` (27 December 2026, 22:37) mix two difficulties.** The first new game of each copy was played on Beginner and the others on Medium, because the game preselects Beginner while there are no saved games. On Beginner customers spend about 20% less on new products. Comparisons with the same number of copies and matches on both sides are not affected. Since then every new game is Medium.

Limits: the player does nothing in these matches, and windows and clicks are not tested. Those still need the real game.

New games and moving:

- **Expansions update by themselves.** On 24 December 2026, 15:22, Steam brought Hardware 2.0.0, Software 1.0.0 and Gaming 1.0.1, and new games changed with them. Packs 0.3.0 are made for these. New games from before and after that moment cannot be compared with each other. The saves in `starts/` carry the older products and packs with them.
- `--data ../../dist` plays new games with the packs in that folder in place of the installed ones, so packs can be tested before they are installed.
- `--first 6` uses game copies 6 and up, so that a second run can play next to a run that uses copies 0 to 5.
- `--packs "Software Expansion,Gaming Expansion"` chooses the data mods for new games.
- `--start NEW:2000` starts a real new game in that year, with the packs named in `PACKS` in `run.py`. This is the only way to test what the mod does in the years before the start.
- `--make move` plays the days, moves the company to an empty plot, and plays the same number of days again.
- `--make "auto:2D Editor"` makes three project management tasks with different rules, and logs what the leaders pick, how fast they work and what the software costs. With `--window` and `:show` at the end it stops 6 seconds at each window, for pictures.
- `--make store` lets the player open the design of a distribution platform (also twice), and builds, releases and runs one. With `--window` and `store:show` it waits 45 seconds at the window.
- `--make takeover:0.4` gives the player the biggest AI platform, with servers for 40% of what its customers want, and logs the commission the game books. Compare it with the `E` lines of `stores` in the result.
- `--make publish:plain` gives the player the product in `--own "2D Editor:best:0.8"` and a deal at 20% with the company that built most on such software. `publish:free` adds free use, `publish:none` makes no deal. The log says what the publisher got. `publish:window` logs the offers in the deal window (`:show` with `--window` waits for a picture).
- `--make exclusive:small:strong:good:only:1` gives the player the smallest (or `big`: the biggest) maker of computer systems with a new `good` or `poor` system and a `strong` or `weak` 2D editor. The editor runs on the player's systems `only`, or on `all`. The number is the price of the system, 1 is fair. Another product type can follow, for example `:System Utilities`. `--set Exclusive=0` is the control without the rule, `HoldLog=1` writes down every month. `hold-cells.py` plays many such cases on several game copies, `hold-compare.py` compares `only` with `all`, world by world and seed by seed.
- `--make court` lets the player take every monopoly lawsuit to court, `--make court:settle` settles, both with the real buttons. In all other matches where the player sells at Expensive or Raised, add `--set CourtPay=1` (pays at once) or `Court=0`: the lawsuit window stops the clock and nobody is there to click. `court.py FOLDER NAME ...` compares what the player keeps after the claims.
- `--make toggle` switches the contracts mod off and on during a match and logs what it would still charge. Play it with `--mod on`, then use the saves in the copy as `--start` with `--mod off --make toggle`: that loads them without the mod and switches it on afterwards.
- `--make broken` hands the contracts mod its save data back with four parts damaged, the way the game does when it loads a save. The log says what it could not read and what it read back, and the match plays on.
- `--set Survey=1` logs every January how many makers each kind of tool has and what they ask.
- `--set NewsLog=1` also writes every newspaper story of the mod to the log. Off by default, also for players: the stories are in the game's newspaper, and they fill the log.
- A game copy is started anew after every 8 matches (`ROW` in `run.py`). The game stops writing its log at about 1 MB, and a longer row once reached that. Whether the mod took part is read from each save, not from the log.
- `python linkuse.py 20 BEFORE AFTER` compares two sets of new games per product: how many are made, what they earn, what other companies pay for them, and which products are built with which. Use it after changing `rules/links.json`.

`--own "Database Software/Database Server:q0.4n0.8:0.56" --make price` opens "Price for companies" for that product with the real button and logs whether each text fits. With `--window` and `price:show` it stays open for 40 seconds.
