# Missing links: proposal and outcome

25 December 2026. Names are the ones you see in the game.

**Outcome: 13 of the 16 links are built (packs 0.4.0) and tested in hidden matches. They are not installed in the real game yet.** Three were taken out after testing:

| Taken out | Why |
|---|---|
| Computer (3D graphics) needs Graphics Card | Fewer computers from 2000: 36 fell to 32 in 20 years. Over 90% of those computers have 3D graphics, so it was not really optional |
| Computer (Networking) needs Expansion Card | Every computer from 2000 has networking, so this was a required part in disguise. It also has no matching component in the computer, so no price per unit |
| Groupware (Connections) needs Antivirus | Only a quarter of the Antivirus products in 1980 games have networking. Groupware waited for them, and Office, Project Management and others waited for Groupware: Office with networking fell from 77% to 23% |

Results: "The 13 new links" in [RESULTS.md](RESULTS.md). The rest of this page is the proposal as it was approved, so it still lists all 16.

Every product type was checked twice: **what do I need to build this**, and **where should this be used**.

## In short

- 16 new links, on 8 products.
- **5 are required**: without that tool you can't make the product.
- **11 sit on optional parts**: you choose whether the extra features are worth the tool.
- 7 products that no other product uses today get companies as buyers: Accounting, Customer Manager, Helpdesk, Project Management, Web Software, Antivirus and System Utilities. So do 3 computer parts: Graphics Card, Expansion Card and Power Supply.

## When is a link worth it?

1. It makes sense in real life, and preferably the game already names it. Helpdesk has a feature called "Email tickets", but needs no mail software.
2. It gives you a choice: a better tool or a cheaper one, buy it or make it yourself.
3. The tool exists before the product needs it.
4. Not everything needs everything. "Every program needs developer tools" is true, but it would only be a tax on all products.

## The new links

### Required (Supply Chain Strict only)

| Product | Part | Needs | Why |
|---|---|---|---|
| Business Suite | Stock and orders | Database | Stock, orders and staff have to be stored somewhere |
| Customer Manager | Customer records | Database | The product is a store of customers |
| Helpdesk | Ticket system | Database | The same for tickets |
| Online Cheats | Core part | Developer Tools | Reading a game's memory is debugger work |

### Optional parts (Supply Chain and Supply Chain Strict)

| Product | Part | Needs | Why |
|---|---|---|---|
| Business Suite | Data links | Accounting, Customer Manager | "Share business data with other systems": these are those systems |
| Customer Manager | Sharing | Groupware | It sends mail and shares address books |
| Helpdesk | Channels | Groupware, System Utilities | It has "Email tickets" and "Device scan" |
| Groupware | Connections | Antivirus | Internet mail is how viruses arrive |
| Game Engine | Team Projects | Project Management | A studio plans its work; developer and testing tools are already needed here |
| Server Hosting | Hosting Infrastructure | Helpdesk, Web Software | Customers rent through a website and ask for help |

### Computers (Supply Chain Hardware)

| Product | Part | Needs | Why |
|---|---|---|---|
| Computer | Hardware (required) | Power Supply | Every computer has one |
| Computer | 3D graphics | Graphics Card | It has a feature called "Graphics card", but needs none |
| Computer | Networking | Expansion Card | Modem and Wi-Fi were cards |

A computer without 3D graphics or networking stays cheaper and needs neither card.

## Every product, both ways

**Bold** is new. "Strict" means only in Supply Chain Strict.

### Tools for making things

| Product | What it needs | Where it is used |
|---|---|---|
| 2D Editor | Database (asset library) | Game, Audio Tool, Office Software, Antivirus and the screens of all business software. Enough |
| 3D Editor | Database (render pipeline) | Only Game. See "Doubtful" |
| Audio Tool | 2D Editor, Database (sound library) | Game, Office Software. Enough |
| Developer Tools | 2D Editor | Testing Tool, Web Software, Game Engine; **Online Cheats** (Strict) |
| Testing Tool | Developer Tools, 2D Editor | Game Engine. See "Doubtful" |
| Database | 2D Editor | 2D Editor, 3D Editor, Audio Tool, Accounting, Project Management, Web Software, Server Hosting, Game Backend (Strict), and the network parts of Business Suite, Customer Manager and Helpdesk; **now also the core of those three** (Strict) |
| Web Software | Developer Tools, 2D Editor, Database | Nobody today; **Server Hosting** |

### Business software

| Product | What it needs | Where it is used |
|---|---|---|
| Business Suite | 2D Editor, Database (Data links); **Database for the core** (Strict), **Accounting, Customer Manager** | Nobody, and that is right: it is the end product that businesses buy |
| Accounting | 2D Editor, Database (network part) | Nobody today; **Business Suite** |
| Customer Manager | 2D Editor, Database (Sharing); **Database for the core** (Strict), **Groupware** | Nobody today; **Business Suite** |
| Project Management | 2D Editor, Database, Groupware | Nobody today; **Game Engine** |
| Helpdesk | 2D Editor, Database (Channels); **Database for the core** (Strict), **Groupware, System Utilities** | Nobody today; **Server Hosting** |
| Groupware | 2D Editor; **Antivirus** | Office Software, Project Management; **Customer Manager, Helpdesk** |

### Programs for people

| Product | What it needs | Where it is used |
|---|---|---|
| Operating System | Nothing. A link here could stop the whole market, because all software needs an operating system first | Everything runs on it; the game handles that itself |
| Office Software | 2D Editor, Audio Tool, Groupware | Nobody: people buy it |
| Antivirus | 2D Editor | Nobody today; **Groupware** |
| System Utilities | 2D Editor | Nobody today; **Helpdesk** |

### Games

| Product | What it needs | Where it is used |
|---|---|---|
| Game | Game Engine, 2D Editor, 3D Editor, Audio Tool, Game Backend, Anti-Cheat. Complete | People buy it |
| Game Engine | Developer Tools, Testing Tool; **Project Management** | Game |
| Game Backend | Database (Strict) | Multiplayer games |
| Anti-Cheat | Nothing. It has no optional part to put a choice on | Multiplayer games |
| Server Hosting | Database; **Helpdesk, Web Software** | People rent it. Games can't need it: multiplayer starts in 1990, hosting in 1995 |
| Online Cheats | **Developer Tools** (Strict) | People buy it |

### Hardware

| Product | What it needs | Where it is used |
|---|---|---|
| Computer | Processor, Motherboard, Memory, Drive, Case; **Power Supply, Graphics Card, Expansion Card** | People buy it |
| Processor, Motherboard, Memory, Drive, Case | Nothing | Computer |
| Power Supply | Nothing | Nobody today; **Computer** |
| Graphics Card | Nothing. See "Doubtful" | Nobody today; **Computer with 3D graphics** |
| Expansion Card | Nothing | Nobody today; **Computer with networking** |
| Cooler | Nothing | People only. It exists from 1990, so requiring it would stop all computers before that |

### Left alone

- **Contract work** (Logistics Application, Website, Game Assets, Embedded System): you build it for a client at a fixed fee. A tool would only lower your fee.
- **Your own online store**: only you make one, so no market comes out of it. (Wrong: AI companies run platforms too. See FEEDBACK.md, 26 December 2026.)

## Doubtful: I would not do these now

| Link | For | Against |
|---|---|---|
| Graphics Card needs Memory | Real, and gives memory a second buyer | Another required part in a row; first see how the three new computer links do |
| Game Backend needs Testing Tool | A launch day needs load tests | If testing tools run out, multiplayer games lose their multiplayer |
| Game Engine needs 3D Editor | Gives 3D Editor a second buyer | Needs a new part with its own features, and games need the 3D Editor already |
| Computer sound needs Expansion Card | Sound cards were real | Sound cards start in 1987, so computers would lose sound before that |
| Self-service portals need Web Software | Real | Web Software starts in 1995, so older features would disappear for years |

## What it does to the game

- **Every tool costs a share of your sales**, or a price per unit for computer parts. The Business Suite with everything on goes from two tools to four. Making a tool yourself is free, so that is the reason to build a family of products.
- **Tools get more buyers**, so a small company can live from selling to other companies.
- **Risk: fewer products.** An AI company gives up a required product when no tool is for sale, and drops an optional part. In twelve games played with the current packs, every tool these links need was made often enough: 13 to 47 products of each in 20 years. The exception is Web Software in games from 1980, with 5, because it only starts in 1995.
- **Longer chains.** Helpdesk needs Groupware, which needs Antivirus. Those are optional parts, so the product itself never stops.
- It needs a new game.

## Building and testing (the plan, now done)

Checked with the build rules: all types and parts exist, the tools come in time, and there is no circle between required parts. Two things to change first: the build tool can't yet change a product that it also copies (Groupware, Helpdesk and others), and its own limit of three tools per part has to become four for the computer.

1. Build the 5 required and 11 optional links in one go.
2. Hidden matches: 12 new games from 1980 and 12 from 2000, against the same number without the new links.
3. Keep it when no type disappears, business software sells about as much, and products per year stay within a few percent. Take out single links that hurt.
