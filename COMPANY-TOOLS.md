# Company tools: the software your own company runs on

> 26 December 2026: Project Management is built, but differently: it makes the leader of a project management task faster, not the designers. See `FEEDBACK.md`, point 6.

Status: research and design, 24 December 2026. Nothing here is built. It is a separate feature from [BUSINESS-CUSTOMERS.md](BUSINESS-CUSTOMERS.md) and does not need it.

"Checked" means read in the game's code (Beta 1.8.42) or measured in Autosave 41 (February 2004). "Guess" means it needs testing.

## Short answer

Worth trying, but **money cannot be the trade-off**. The player soon earns so much that every fee is small change. The choice has to be **which few tools your company uses**: you get one to three places, and there are six jobs to improve.

An earlier idea, up to 3% for each tool, does not work: nobody would notice it.

## What it means for the player (checked)

The player's company in the save: 19 people on the payroll, $592,000 in wages in the past year, $47.5M in sales, about $21M left after distribution and royalties.

| | A year |
|---|---|
| A tool that costs 5% of wages | $30,000, or 0.06% of sales |
| Programmers 5% faster, counted in wages | $9,000 to $14,000 |
| Programmers 5% faster, if it brings products out sooner | up to $335,000 to $511,000 |

(The last two assume programming is a third to a half of a project. The last one is a maximum: income does not simply follow speed.)

What follows from this:

1. **With a hit product, every tool is worth buying.** If you can have all of them, you buy all of them and never think about it again.
2. **At the start it is different.** Two founders with $94,000 and $3,100 of bills a month last 30 months. A tool of $500 a month makes that 26. There, a fee is a real choice.
3. **3% is invisible.** A job that is half of the project and 3% faster makes the project 1.5% faster. The game's own bonuses are much bigger: working near a best friend gives 25%.

## The rules

- **Places:** 1 at the start, 2 from 10 employees, 3 from 30 (guess). This is the trade-off. A company can only work well with a few systems at a time.
- **Effect:** up to 10% on one job (guess). A tool of average quality gives about half.
- **Age:** the effect fades when the tool falls behind in technology, so a choice does not last forever.
- **Switching:** a new tool does nothing for the first 3 months, while everyone learns it. So you do not swap tools for every project.
- **Price:** the maker's price for companies, growing with the number of employees. It matters at the start and is a small cost later.
- **Your own product is free**, also when it is in-house. Today an in-house HR program has no use at all (checked).
- **No tool, no penalty.** Who ignores this plays the game of today.

### The questions you get

- One place: faster programmers, or fewer bugs?
- Rent the best tool, or make your own? Your own is free, but takes months of your team's time and may be worse.
- Give the place to a tool you make yourself, although a rival has a better one for another job?
- Your tool is five years old. Lose three months to learn a new one?

## Which boost for which category

### The six jobs

| Job | Category | Boost | Evidence from the real world | In the game's code |
|---|---|---|---|---|
| Programming | Developer Tools | Programmers work faster | Fair. 69% of developers say they lose 8 or more hours a week to inefficiency; tools are one cause of several | Work speed (`Actor.Effectiveness`) |
| Bugs | Software Testing | Bugs are fixed faster | Fair. Automated testing is one of the practices DORA links to better delivery | Bug fixing is a separate step (`SoftwareAlpha.DoWork`) |
| Design | Project Management | Designers work faster | Weak. I found no solid number | Work speed |
| People | Human Resources Software | Staff are happier, so fewer leave | Weak. It helps when a company acts on it; the software alone does little | `Employee.AddMood`, `JobSatisfaction` |
| Customers | Customer Relationship Management | Support and marketing work faster | Good for the direction: in a study of 623 large firms, CRM and supply systems did more for performance than ERP | Work speed during those tasks |
| Servers | Network Management | Your servers can carry more | Weak. I found no solid number | `Server.Power`, `ServerGroup.Available` |

### The other categories

| Category | Why it has no place |
|---|---|
| Version Control, Build Automation | They do the same job as Developer Tools. Could later count as an alternative for that place |
| IT Service Management | The same job as CRM or Network Management |
| Groupware, Document Management | Real, but vague: "everybody a little faster" is always the best choice |
| Accounting, Enterprise Management | The game has accounting work, so a boost is possible. Better as a later seventh job: few players feel it |
| Business Intelligence | Would have to show better forecasts. The game already shows most numbers |
| Database, Identity, Middleware, Virtualization, Backup | You do not work with them directly; they are inside other products. Backup only makes sense if data can be lost, and losing work is not fun |
| Web Development, 2D, 3D and Audio tools, engines | Already chosen per product in the design screen. A second effect would count them twice |
| Office, Antivirus, System Utilities | Everyone needs them, so there is no choice |
| Operating systems, computers, monitors, input devices | The game has computers and add-ons on the desks, with their own effect on work |

## The UI: no new window

**Used in > What my products cost** gets one line at the top: **Running my company**. Select it and the lower list shows the six jobs. The columns are already there:

| Part or tool | Type | Made by | Terms |
|---|---|---|---|
| CodeBench 4 | Developer Tools | Lalf Digital | Programmers +7%, $1,900 a month |
| My HR 2 | Human Resources Software | You | Staff happier, free, learning until May |
| *Choose a tool* | Software Testing | - | Bugs fixed faster |
| *Choose a tool* | Project Management | - | Designers faster |
| *Choose a tool* | Customer Relationship Management | - | Support and marketing faster |
| *Choose a tool* | Network Management | - | Servers carry more |

(Invented names and numbers.)

- The line above the list says: "2 of 2 places used. A third one comes with 30 employees."
- **Double-click** opens the game's product list, which already has the mod's *Quality and price* column. Here it shows the effect: "+7%, $1,900 a month". The first entry is "None".
- **One message**, when a tool is so old that its effect is half gone. It opens the list.
- Nothing is added to the design screen, the staff windows or the main bar.

One doubt: this place is easy to miss. If players do not find it, a button in the game's staff window is the first thing to try.

## What it does to the rest of the game

- **You against the others.** AI companies have no simulated staff, so tools cannot help them. The player would get stronger and the game easier. Up to 10% on three jobs is the most I would allow.
- **Later in the game** it helps large companies more. The learning time and the ageing slow that down.
- **Difficulty:** the effect could be smaller on Hard, if tests show the game gets too easy.
- **The market:** one extra customer, so no visible effect. AI companies paying for tools belongs to business customers.
- **Your tools get a purpose.** A bad product that nobody buys may still be good enough for yourself.

## How to test it

Hidden matches are not enough here: they play with an idle player, and the test fills in the team's work. They cannot show whether a team feels faster.

| Test | Question | Passed when |
|---|---|---|
| 1. Prototype with one tool | Can a mod change work speed at all? | +10% is measured on one employee, stays after saving and loading, and disappears without the mod |
| 2. Same save, twice | What does a boost do to a real project? | Same team and design, with and without the tool, several runs each: the difference is clear and close to the plan |
| 3. Choices compared | Is there always one best tool? | In a calculation of 20 years for a small, middle and large company, no tool wins in all of them, and no job is never chosen |
| 4. Hidden matches | Does the market stay the same? | No difference outside chance, as with earlier features |
| 5. You play it | Is it fun? | You change a tool at least once because you want to, and can say why |

**Stop rule:** if test 3 or 5 fails after one round of changes, drop the feature. It is not needed for anything else.

Most important number to watch in test 5: how much earlier your first and second product come out. The start of the game is where a boost can break the difficulty.

## Technical notes

- `Actor.Effectiveness` is one number for each person, for all work, and the game works it out again from hunger, stress, temperature and friends (`GetStateInfluence`). The mod has to add its part after that, once, and only for people who do the right job at that moment.
- That number is also shown in the game's windows, so the boost will be visible there. The game's list of causes would not name the tool.
- Happiness works with a fixed list of thoughts from the game's files. An existing one, such as "I'm happy with my benefits", can be used, but its text would be wrong. A thought of our own needs checking.
- Not checked: whether the mod can change these numbers without problems. Test 1 is there for that.

## Order

Do this **after** the price button in the design screen and business customers. Those fix something that is wrong today; this adds something new. Test 1 is cheap and can be done at any moment.

## Sources

- Developers and lost time: [Atlassian and DX, 2024](https://www.atlassian.com/blog/developer/developer-experience-report-2024)
- Testing and delivery: [DORA capabilities, Google Cloud](https://docs.cloud.google.com/architecture/devops)
- CRM, supply systems and ERP: [Aral, Brynjolfsson and Wu, 2006](https://aisel.aisnet.org/icis2006/110)
- HR software: [case study, Emerald, 2025](https://www.emerald.com/insight/content/doi/10.1108/pr-09-2025-1088/full/html)
- Software costs per employee: [Zylo](https://zylo.com/news/2025-saas-management-index), [Vertice](https://www.vertice.one/blog/saas-spend-per-employee)

The searches gave summaries of these; the full studies were not read. Many figures on help desk and HR software come from the sellers themselves and were left out.
