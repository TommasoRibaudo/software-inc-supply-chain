# Supply Chain (working title): a dependency mod for Software Inc.

Ties the products added by **Hardware Expansion**, **Software Expansion** and **Gaming Expansion** (all by PapaGordon) to each other, so that building one product means choosing another company's product to build it on.

Status: **M0 to M7 done (2026-12-23).** Results are in [RESULTS.md](RESULTS.md), how to play in [README.md](../README.md). Where testing changed the plan, the text below has been corrected.

**Gaming Expansion 1.0.0 (2026-12-23)** removed eight of the products the first version linked and renamed two. The gaming links were redesigned for it (pack version 0.2.0). Section 4 describes the new links; the matches in RESULTS.md up to that date used the old ones.

---

## 1. What the player will experience

You open a design document for a **2D Editor** and switch on the "Asset Library" feature group. The design document now shows two new tool slots: **Database Software** and **Version Control**. You pick a product for each from what is on the market (or your own), you pay its licence, and from then on:

- the feature group can't be more advanced than the tools you picked (tech level cap),
- your product's technology level is limited by those tools,
- the tool's maker earns licence income from you.

If you leave the group switched off, you need neither tool.

The same thing happens to AI companies, so a strong database vendor makes the whole business software market better, and a market with no database vendor makes it worse.

### The one design constraint that shapes everything

The game attaches a dependency to a **feature group** (one per specialization: System, 2D, 3D, Audio, Network, Hardware), not to an individual feature inside it. So "this single checkbox needs a database" is not possible with data files. "This group of features needs a database" is. The plan works with that: where a requirement should be optional, it goes on an optional group; where a type has no suitable group, the mod adds one.

Per-checkbox requirements would need a code mod (section 6, phase 3).

---

## 2. How dependencies work in the game (verified)

Source: `Assembly-CSharp.dll` in the install at `F:\SteamLibrary\steamapps\common\Software Inc`, read with the bundled Mono.Cecil. Method names are given so each point can be rechecked.

| # | Behaviour | Where |
|---|---|---|
| 1 | A feature group lists software **types** in `Dependencies`. It can't name a category, a feature, its own type, or Operating System. A name that doesn't exist is a load error. | `GameData.CheckForErrors` |
| 2 | For each needed type the player picks one product. The game pre-selects the best one, preferring products under 5 years old and falling back to older ones. | `DesignDocumentWindow.GenerateNeeds` |
| 3 | AI companies pick the best product that is under 5 years old, fairly priced, and not another company's in-house product. If the candidate is the player's product and another candidate was already found, it is accepted with a probability equal to the player's business reputation; with no earlier candidate it is always accepted. If nothing qualifies, the AI has no tool for that type. | `SimulatedCompany.ChooseNeeds` |
| 4 | **Tech cap.** The group's tech level can't exceed the chosen tool's tech level *in the same specialization*. | `SoftwareCategory.GetTechLimit` |
| 5 | **Same-specialization rule.** If the chosen tool has no tech level in that specialization, the player's feature card rejects it. A dependency from a Network group only works properly against a type that has a Network group. | `FeatureCard.CheckDeps` |
| 6 | **Tool quality has no effect** (corrected). `SoftwareType.MaxQuality` calculates a quality cap from the chosen tools, but nothing in the game calls it, and in the 2020 test save tool quality and product quality are unrelated. Only the tools' tech level matters (point 4). | `SoftwareType.MaxQuality`, no callers |
| 7 | **Missing tool, optional group.** The group is unavailable to the player and silently dropped from AI products. | `FeatureCard.CheckDeps`, `SoftwareType.FixUp` |
| 8 | **Missing tool, mandatory group.** The product can't be developed at all, by player or AI. | `SoftwareType.ForceIssue`, `ForceIssueBool` |
| 9 | Any mod can override any type, including types defined by other mods. But if an override includes `Features`, the original feature list is discarded and replaced. Several overrides of one type are merged by feature name. | `SoftwareType.Clone`, `SoftwareTypeOverride` |
| 10 | AI only makes types listed in a company type. `Force True` pushes a product out at game start "if possible". `Min` is a minimum number of companies, not products. | wiki Data_Modding, `CompanyType` |
| 11 | **Each mod is checked alone at load**, against the base game plus itself, never against other mods. Naming another mod's type in a company type, or in an override of a *base* type, rejects the whole mod. Overrides of types that aren't visible yet are skipped without error, so pure overrides of SE/GE/HE types load. Seen in game with `research/m0-test-mods`. | `ModPackage.Load`, `GameData.AllSoftwareTypes` |
| 12 | Mods are checked together when they are switched on for a new game. A mod that makes the enabled set invalid is refused, so the upstream mods must be switched on first. | `GUIListView.ToggleMod` |
| 13 | All type definitions are collected first, then all overrides are applied, whatever the load order. Between overrides (or duplicate definitions) of one type, the later-loaded mod wins. The `Mods` folder loads before the Workshop. | `GameData.AllSoftwareTypes`, `SoftwareType.Clone` |
| 14 | A save contains the full software type definitions and restores them. Mod changes don't reach existing saves. | `GameSettings.Deserialize`; type names and dependencies found inside a real save |
| 15 | **Network groups are unusable until an operating system with a Network group ships** (unlocks 1985; first seen between 1990 and 1997 in test games). Until then every type with a mandatory Network group, databases included, doesn't exist, with or without this mod. | test games |
| 16 | **A company type can force only one product**: the last `Force True` wins, and only if it is unlocked in the start year. Otherwise it is silently skipped. | `CompanyType`, `InitialReleases` |
| 17 | AI companies check for all required tools when a project **starts**, and abandon it if one is missing. | `SimulatedCompany.Simulate` |
| 18 | Licences are free for a company's own products and those of its parent, its subsidiaries and companies it owns 25% of. A product's saved tool list holds only paid tools. | `SoftwareProduct.HasToPay`, `Company.PayForLicenses` |
| 19 | An override that mentions a script must ship that script file, or the mod is rejected. | seen in game |

### Working around point 11

Ship a verbatim copy of every upstream type that is named, plus the types *those* depend on and their name generators. Tested in game: without the copies, test mods C and D are rejected; with them, C2 and E load.

- Tier 1 links need no copies. The guarantor company for Groupware needs Groupware, Identity and Access Management, and Database Software.
- Tier 2 needs copies of Database Software and Version Control, and for Office Software also Groupware and Identity and Access Management.
- Cost: if this mod loads after the upstream one, its copy replaces the upstream type, so copies go stale the same way feature lists do (E11). The generator must refresh them.

Points 7 and 8 are the answer to "what if nobody makes it": **the game never invents a fallback.** An optional group quietly disappears; a mandatory group blocks the product. The mod has to prevent that itself (section 5).

---

## 3. What exists today

Full listings are in `research/`. Summary:

- **Software Expansion** (21 types): already linked internally. Most business apps need Database Software for their Network group; Build Automation, Software Testing and Web Development need Developer Tools; and so on.
- **Gaming Expansion** 1.0.0 (five types: Video Game Engine, Online Game Backend, Anti-Cheat Software, Server Hosting, Competitive Hacks, plus a replacement `Game` type). Games need a Video Game Engine for 2D, and Online Game Backend plus Anti-Cheat for multiplayer. The surveys in `research/` describe the older 0.3.5.
- **Hardware Expansion** (13 types): no dependencies at all, in either direction. A Desktop Computer needs no Processor.

**No link crosses from one mod to another.** A game backend needs no database, a game engine needs no developer tools, nothing needs hardware. That gap is this mod.

Who makes the tools matters for edge cases. `Force True` seeds much less than it seems to (section 2, point 16): Software Expansion's company types effectively force only Identity and Access Management and Software Testing, and neither is unlocked in 1980. In the test games ordinary AI choice kept every market supplied anyway.

---

## 4. The dependency map

### Rules every link must pass

1. **Same specialization.** The target type has a group in the dependent group's specialization, and that group is mandatory on the target (so every product of the type qualifies).
2. **Unlock order.** The target type unlocks no later than the dependent group would otherwise become usable. Otherwise the link creates dead years.
3. **No cycles** through mandatory groups. A cycle there means neither product can ever ship.
4. **Seeded supply.** The target type has a company type that makes it with `Force True`, either upstream or added by this mod.
5. **Optional first.** A link goes on an optional group unless there is a strong reason and rule 4 is solid.

### Tier 1: optional groups, cross-mod (ship first)

All targets below have the matching group mandatory and are seeded at start.

| Product | Feature group (specialization) | New requirement | Why |
|---|---|---|---|
| GE Server Hosting | Hosted Server Infrastructure (Network) | Network Management, Database Software | Fleet monitoring and customer records |
| Accounting Software | Finance Exchange (Network) | Database Software | Brings it in line with the other business apps |
| Project Management | Project Collaboration (Network) | Database Software, Groupware | Shared plans and notifications |
| Virtualization Software | Virtual Infrastructure Network (Network) | Network Management | Virtual networks need monitoring |
| Web Development Software | Web Authoring Workspace (2D) | 2D Editor (base game) | Page design |

### Tier 2: new optional groups (the "2D editor needs a database" case)

The Video Game Engine and the base 2D Editor, 3D Editor and Audio Tool have no group that fits a database, so the mod adds one optional Network group to each, with three or four features of its own.

| Product | New group | Requires |
|---|---|---|
| Video Game Engine | Team Projects (Network): shared project history, shared test runs, simultaneous level editing | Version Control, Software Testing |
| 2D Editor | Asset Library (Network): shared asset library, version history, team review | Database Software, Version Control |
| 3D Editor | Render Pipeline (Network): asset database, network rendering, scene versioning | Database Software, Version Control |
| Audio Tool | Sound Library (Network): sample catalogue, shared projects | Database Software |
| Office Software | *(existing optional Network group, no new one needed)* | Groupware |

Overriding a base type means restating its whole feature list. The base definitions are available: `tools/extract-base.mjs` reads them from the game into `research/base-game/`. These overrides name Software Expansion types, so they need the copies described in section 2.

### Tier 3: mandatory groups (behind a setting, after Tier 1 is proven)

These block the product when supply fails, so they only ship with the safeguards in section 5.

| Product | Feature group | Requires | Risk |
|---|---|---|---|
| Online Game Backend | Session and State Services (System) | Database Software | If databases dry up, backends stop, then multiplayer games lose multiplayer |
| Video Game Engine | Runtime Architecture (System) | Developer Tools | If dev tools dry up, engines stop, then games lose their 2D graphics group |
| Online Game Backend | Game Service Network (Network) | Identity and Access Management | Same chain as above |
| Anti-Cheat Software | Fair Play Service Integration (Network) | Identity and Access Management | If it dries up, multiplayer games lose multiplayer |

### Tier 4: hardware (experimental)

| Product | Feature group | Requires |
|---|---|---|
| Desktop Computer | System Performance (Hardware) | Processor, Memory, Storage |
| Desktop Computer | Platform (System) | Motherboard |
| Desktop Computer | System Design (3D) | Computer Case |
| Portable Computer | Performance (Hardware) | Processor, Memory, Storage |
| ~~Virtualization Software~~ | ~~Isolation Engine~~ | Dropped: two packs can't override the same type, and the main pack already does |

Tested: hardware works as a licensed tool, and computers keep shipping. The Graphics Card link went away with XR Development in Gaming Expansion 1.0.0, so this pack no longer needs Gaming Expansion.

### Added in 0.4.0 (25 December 2026)

| Tier | Product | Feature group | Requires |
|---|---|---|---|
| 3 | Enterprise Management | Operations Engine | Database Software |
| 3 | Customer Relationship Management | Customer Engine | Database Software |
| 3 | IT Service Management | Service Operations | Database Software |
| 3 | GE Competitive Hacks | Advantage Profile Engine | Developer Tools |
| 4 | Personal Computer | Hardware | Power Supply |
| 1 | Enterprise Management | ERP Integration | Accounting Software, Customer Relationship Management |
| 1 | Customer Relationship Management | Customer Connectivity | Groupware |
| 1 | IT Service Management | Service Integration | Groupware, System Utilities |
| 1 | GE Server Hosting | Hosted Server Infrastructure | IT Service Management, Web Development Software |
| 2 | Video Game Engine | Team Projects | Project Management |

**Lesson for rule 1:** Antivirus has a Network group, but an optional one, and only a quarter of the products from 1980 have it. A link to it held Groupware back, and everything that needs Groupware. Rule 1 (the group must be mandatory on the target) is not checked by the validator as an error, so look at its warnings.

### Considered and rejected

| Link | Why not |
|---|---|
| GE Server Hosting needs Virtualization | Hosting unlocks 1995, Virtualization 1998. Three dead years. Only the "Virtual Server Hosting" category should need it, and the game can't make a dependency per category. |
| Enterprise Management needs Integration Middleware | Middleware unlocks 1990; the ERP Network group works from 1980 today. Would remove ten years of an existing feature. |
| Desktop Computer needs Graphics Card | Graphics Card unlocks 1981, Desktop 1980, group is mandatory. |
| Personal Computer, 3D graphics, needs Graphics Card | Tested 25 December 2026: fewer computers from 2000. Nearly all of them have 3D graphics. |
| Personal Computer, Networking, needs Expansion Card | Tested: all computers from 2000 have networking, so it acts as a required part. No matching component. |
| Groupware, Messaging Connectivity, needs Antivirus | Tested: networking comes years later in every product that needs Groupware. |
| Audio Tool needs Sound Card | The Sound Card's Audio group is optional and limited to one category, so most Expansion Card products would be rejected (rule 1). |
| Anything needs Operating System per group | The game forbids it. |
| 3D games need a Graphics Card | 3D games exist before the 3D Graphics Card category (1995), and it can't be made per category. |

---

## 5. Edge cases

"Blocks" means the product can't be made. "Degrades" means the group is dropped or capped.

| # | Situation | What the game does on its own | Mitigation |
|---|---|---|---|
| E1 | No product of the required type exists (not unlocked yet, no AI makes it, vendors went bankrupt) | Optional group: unavailable to the player, silently dropped for AI. Mandatory group: blocks player and AI. | Rules 2 and 4. Guarantor company (below). Watchdog in phase 3. |
| E2 | Products exist but all are over 5 years old | AI treats this as E1. The player can still pick the old one and gets an old tech cap. | Guarantor company keeps a release cadence. Measure it in the soak test. |
| E3 | The only product is another company's in-house tool | AI can't use it. | Seeded AI vendors don't lock tools in-house; no action unless the soak test shows otherwise. |
| E4 | The player owns the only product of a type | AI always accepts it, because the reputation roll only applies when there is another candidate (section 2, point 3). No stall. | Intended as gameplay at Tiers 1 and 2 (you can become the vendor everyone needs). Guarantor prevents a true monopoly at Tier 3. |
| E5 | The chosen tool lacks the group's specialization | Player's feature card rejects the tool. | Rule 1, enforced by the validator. |
| E6 | Tool vendors lag in tech | Everything downstream is capped at their level. | Intended. Keep chains short: no link deeper than three hops through mandatory groups. |
| E7 | Tool quality is poor | Nothing: tool quality has no effect in the game (section 2, point 6). | None. |
| E8 | Two types need each other | Through mandatory groups: neither can ever ship. Through optional groups: each ships without the group first, then both can add it. | Validator fails the build on mandatory cycles and warns on any cycle. |
| E9 | Required type unlocks later than the dependent | Dead years (see rejected list). | Rule 2, enforced by the validator. |
| E10 | One of the three mods is missing or disabled | An override of a missing type is ignored. A dependency on a missing type makes the game refuse to switch the mod on (section 2, point 12). | Ship the links as three separate packs, one per pair of mods, or generate only for mods that are installed. |
| E11 | PapaGordon updates a mod | The override carries a full copy of the old feature list, so new or changed upstream features silently vanish. | Generator records the upstream version it was built from; rerun on update. Phase 3 code mod removes the problem. |
| E12 | Another mod overrides the same type | Feature lists merge by name; on a clash the later-loaded mod wins (section 2, point 13). **Modern Softwares (installed here) overrides `Game` and `Operating System` and adds its own "Game Engine".** | Don't run Modern Softwares with Gaming Expansion. Document the conflict. |
| E13 | Loading an existing save | Nothing changes: the save keeps the types it was created with (section 2, point 14). | The mod needs a new game. Say so in the description. |
| E14 | Licence costs early in the game | Every new requirement is another licence to buy. | Tier 1 is opt-in per product (optional groups). Check 1980 start balance in testing. |
| E15 | Tool is discontinued mid-development or before an update | Updating a group's tech needs a current tool (`UpdateWindow.RefreshTooling`). | Same as E2. |
| E16 | `Force True` on a type that unlocks after the start year | Silently skipped (section 2, point 16). | Don't rely on it. |
| E17 | Hardware product as a required tool | Works like software: picked, licensed and paid for. | None needed. |

### Guarantor company

One new company type ships with the mod: "Infrastructure Vendors" (`Min 2`, `Max 3`), making Groupware, Identity and Access Management, Version Control and Database Software, with Database Software forced. It needs copies of the types it names (section 2, "Working around point 11"). Hardware got no guarantor; the existing hardware companies kept up in every test.

### Watchdog (phase 3, code)

Once a month, for each required type, count products an AI could actually pick (under 5 years, not someone else's in-house). If zero, remove that type from the affected groups' requirement lists and tell the player ("No database vendors on the market: requirement waived"). Restore it when a product appears. This is the only complete answer to "what if nobody makes it", and it needs code because data files can't change at runtime.

---

## 6. Technical plan

### Phase 1: data-only mod, built by a generator

The mod is a folder of TyD files, the same kind the three mods use. It can go on the Workshop.

```
software-inc-supply-chain/
  rules/links.json        single source of truth: product, group, required types, tier
  tools/generate.mjs      reads the installed mods, writes the mod
  tools/extract-base.mjs  extracts the base game's type definitions (done)
  tools/validate.mjs      enforces the five rules in section 4
  research/               surveys of the three mods, and the survey script
  dist/<pack name>/       generated output, copied into the game's Mods folder
    meta.tyd
    SoftwareTypes/<Type>.tyd      one override per touched type
    CompanyTypes/Infrastructure Vendors.tyd
    Localization/English/Software.tyd   (Tier 2 feature names)
```

Why a generator instead of hand-written files: an override that changes one `Dependencies` line still has to contain the type's entire feature list (section 2, point 9). Copying 20 feature lists by hand guarantees drift. The generator copies each list verbatim from the installed mod and changes only the dependency line, so rebuilding after an upstream update is one command.

Each generated file contains only `Name`, `Override True` and `Features`, so categories, add-ons, prices and manufacturing stay upstream's.

The validator runs before every build and fails on: unknown type, target missing the specialization or having it optional, unlock-order violation, mandatory cycle, unseeded target. It prints the full graph so the map in section 4 can be regenerated instead of maintained by hand.

`research/survey.js` already parses the mods' TyD well enough to produce the listings in `research/`; it is the starting point for both tools.

### Phase 2: tiers as selectable packs

Tier 1 and 2 are the main pack. Tier 3 is "Supply Chain Strict", a **replacement** for the main pack, because two packs that override the same type overwrite each other. Tier 4 is "Supply Chain Hardware", which overrides other types and can be added to either.

### Phase 3: code companion (only if phases 1 and 2 play well)

A small C# mod that:

- runs the watchdog,
- applies the links at load time by editing the loaded types directly, which removes the copied feature lists and with them E10 and E11,
- optionally adds per-feature requirements (a rule like "this checkbox needs a database" becomes a requirement on its group only while that checkbox is ticked).

Cost: the game compiles C# mods itself with an old compiler (C# 3, and it reportedly breaks on enums), and prebuilt DLL mods can't be uploaded to the Workshop. Whether editing loaded types at runtime survives save and load is untested.

---

## 7. Milestones

| # | Deliverable | Result |
|---|---|---|
| M0 | Answers to section 8, items 1 to 4 | Done |
| M1 | Generator and validator | Done. 27 links for Gaming Expansion 1.0.0 (32 before it), 0 errors, 10 warnings (Tier 3 and 4 types not forced at start) |
| M2 | All of Tier 1, plus the guarantor company | Done. Runs from 1980 and from 2000 |
| M3 | Soak test: 30 game years with the player idle | Done. Longest wait for a required type 3.6 years; linked groups are used |
| M4 | Tier 2 (new groups on base tools) | Done. The 2D Editor walkthrough in section 1 works |
| M5 | Tier 3 pack | Done, played together with Tier 4 to 2010. No stall |
| M6 | Tier 4 pack | Done. 50-year run, no stall |
| M7 | Decide on phase 3 | **Not needed for supply:** no modded match ever hit E1 or E2 for a type its links used. Remaining reasons to do it: per-checkbox requirements, and no rebuild after upstream updates |

---

## 8. Open questions

| # | Question | Answer | Basis |
|---|---|---|---|
| 1 | Can we get the base type definitions? | **Yes.** Plain TyD inside `resources.assets`. | `research/base-game/` |
| 2 | Does our override apply after the mod that defines the type? | **Yes.** | Seen in game |
| 3 | Can a hardware product be picked and licensed as a tool? | **Yes**, by the player and by AI companies. | Seen in game and in save data |
| 4 | What happens to existing saves? | **Nothing.** The mod needs a new game. | Code, plus a real save |
| 5 | `Force True` for late-unlocking types (E16) | **Silently skipped.** | Code |
| 6 | Does the tool picker hide other companies' in-house products (E3)? | **No.** What happens after picking one is untested. | Code |

Still open: how it plays with an active player (costs, balance, being a vendor), and Strict beyond 2020.

---

## 9. Decisions for you

1. **How strict by default?** Recommended: Tier 1 and 2 only (optional groups; nothing can ever block). Tier 3 and 4 as opt-in packs.
2. **Is group-level good enough?** Recommended: yes for now. It delivers the 2D editor scenario exactly as described. Per-checkbox requirements are phase 3.
3. **Hardware.** Recommended: keep it in the plan but last, since it has the most unknowns and the weakest supply.
4. **Modern Softwares** is installed and overrides the same `Game` type as Gaming Expansion. Recommended: disable it for any game using this mod.
