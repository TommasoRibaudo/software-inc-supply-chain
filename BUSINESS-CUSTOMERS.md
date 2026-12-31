# Business customers: design

Status: built on 24 December 2026 (steps 1 and 2), test results in [RESULTS.md](RESULTS.md) under "Business customers". Not yet in the installed game. "Checked" means read in the game's or the mod's code, or measured in Autosave 41 (early 2004).

## In short

**Price for companies** gets a second kind of customer: businesses that use your product themselves. It only exists for products meant for businesses.

- Same window, same five choices: Cheap, Normal, Expensive, Extortion, Not for sale.
- They sign for a few years at the price of that day, the same rule as for companies that build with it.
- **No new windows.** One button in the design screen, customers in the *Used in* list.
- Consumer products do not change at all.

## The problem (checked)

The game sells everything to one crowd of people. The player's two databases earned $76.2M in shops and $1.9M from companies. HR, CRM and ERP earn nothing from companies, because no product is built on them.

## One rule: shop or business

Each product category is one or the other. No percentages, no mixed forms.

| | Shop | Business |
|---|---|---|
| Who buys it | People, as today | Businesses that use it |
| Companies that build with it | As today | As today |
| You choose | Shop price, plus Price for companies where it exists today | **Price for companies only** |

**Decided on 24 December 2026:** the older, small versions, such as Desktop Database, stay in shops. Small businesses buy them there too, at the shop price and without a contract: they are part of the crowd the game already has. Companies that build with them pay through Price for companies, as today.

Larger businesses only want the business versions. The business versions unlock later, so the business market grows with the years.

| Type | Stays in shops | Business |
|---|---|---|
| Database Software | Desktop Database | Database Server, Distributed Database |
| Version Control | Local Revision Control | Centralized, Distributed |
| Developer Tools | Programming Toolkit, IDE | Collaborative Development Platform |
| Accounting Software | Small Business Accounting | Corporate Accounting, Financial Consolidation |
| Customer Relationship Management | Contact Manager | Sales CRM, Customer Service Platform |
| Project Management | Project Planner | Team Project Platform, Portfolio Management |
| Document Management | Document Archive | Team Document Workspace, Records Management |
| Backup and Recovery | Desktop Backup | Server Backup, Disaster Recovery Platform |
| Virtualization Software | Workstation Virtualization | Server Virtualization, Container Platform |
| Build Automation | Build System | Continuous Integration Server, Delivery Platform |
| Software Testing | Test Toolkit | Test Automation Suite, Performance Testing Platform |
| Web Development Software | Web Authoring Tool, Content Management System | Web Application Platform |
| Human Resources, Enterprise Management, Business Intelligence, Groupware, Identity and Access Management, Integration Middleware, Network Management, IT Service Management | - | all |

Everything else stays as it is: games, operating systems, office, creative tools, computers, parts and the gaming tools.

## How the money works

Each business category has a yearly budget: **what its shop sales would have been**, measured over the last twelve months. Every customer has a part of it, times the price it signed for. Small businesses all have the same part. Since 28 December 2026 each large one has its own size and its own good and bad years; together they keep their half. So the *price* is fixed by the contract, while the amount follows the size of the market. Normal is 85% of what shops would have taken, because many contracts are Expensive; together they come to about the same money. Contracts that a save starts with pay exactly what the shops brought in. Businesses choose a product by the rule companies already use to pick a part:

- quality, price, your name, business reputation, and not too old;
- Cheap wins more businesses that each pay less, Expensive the other way round;
- **the better they know you, the less they mind a high price.** Without this rule Cheap was best for everyone, famous or not (tested);
- **they only consider what they have heard of.** Marketing makes a product known, and a known name does half of that work. Without either, about 5% of businesses come across it. The note in the window shows the share;
- Not for sale: no business gets it;
- a product may be old. Age counts against it, but businesses do not throw out software that works because nothing newer exists.

### Named customers

Half of the budget comes from ten larger customers per category, with a name. The other half comes from small businesses, who stay together as one line.

- Large customers are banks, hospitals, universities and the like, outside the game's own companies.
- They follow the rules below, nothing extra: they compare, sign, and choose again when the contract ends.
- Large ones care more about quality, your name and business reputation. Small businesses care more about price.

One choice covers both kinds of customer. Two separate prices would double the decisions without making them better.

## Contracts: the rule the mod already has

Today a company that builds with your product keeps the price of the day its project started. That is already a contract. Businesses that use your product follow the same rule:

| | Builds with it (today) | Uses it (new) |
|---|---|---|
| Signs when | its project starts | it chooses your product |
| Price | your choice on that day, then fixed | the same |
| Pays | share of sales, or per unit or batch | a yearly amount, monthly |
| Ends | when its product stops selling | after 3 years, then it chooses again |

- Each month, 1 in 36 businesses reaches the end of its contract and compares all products again. Staying with you gets the same small bonus that loyal companies give a supplier today.
- **This makes the price a real choice.** Cheap wins customers now, but you are tied to that price for three years. Expensive earns more from whoever signs, but the others are gone for three years.
- **Decided on 24 December 2026: a signed price stays fixed until the contract ends.** A new price counts at once for new customers, and for existing ones only when they renew. At that moment they compare all products again and may leave.
- *Extortion* is twice the usual price for everyone. With three or more other makers, businesses mind the part above Expensive three times as much. With fewer they mind it less, and a business with only one maker to go to minds any price only about a third as much. As with the other prices, a customer who has signed pays it from the next contract on.
- Not for sale stops new contracts, and the old ones run out.
- Nothing to sign or negotiate: Price for companies is your offer, and they take it or leave it. Accept and decline stay where they are useful, in Part orders.
- Income builds up slowly instead of peaking at release, and it is steadier. Small companies must be able to survive the first year.

## Where you see it

### 1. The design screen: one button

**Price for companies: Cheap** sits next to the shop price and opens the existing window. The button shows the current choice.

| What you design | Shop price | Button |
|---|---|---|
| Game, office software, anything in-house, contract work, add-on | as today | hidden |
| Desktop Database, processor, 2D Editor | as today | shown |
| Database Server, Corporate Accounting | **hidden** | **shown in its place: the only price you choose** |

- **Starting choice:** the predecessor's price for a sequel. Otherwise Cheap while your name is below 25%, else Normal. Today every new product starts at Normal (checked), also when nobody knows you.
- It counts from release, and you can change it at any time, as now.

### 2. The Price for companies window: same columns

| Price | You ask | They pay | Would choose it | You could earn |
|---|---|---|---|---|
| Cheap | 0.5% of sales, $2,000 a year | 0.5% of sales, $2,000 a year | 3 of 7 projects, 12% of businesses | $4.1M |

(Example, invented numbers.)

- A business product nobody builds with, such as HR, shows only the business half. A Desktop Database shows only the projects half, as today.
- "You could earn" adds both together.
- The note under the list says how long businesses sign, that the price is that of the day, and how many of them have heard of the product.
- Opened from the design screen, the note says: "An estimate, if the product turns out Good."

### 3. Used in: customers in the same list

The lower list starts with the customers. It already has every column they need:

| Product | Category | Company | Units sold | Paid last month | Paid in total | Terms |
|---|---|---|---|---|---|---|
| Uses it | Bank | Northfield Savings | - | $42,000 | $1.0M | $500,000 a year, until 2006 |
| Uses it | Hospital | Lakeside Hospital | - | $25,000 | $0.6M | $300,000 a year, until 2007 |
| Uses it | Small businesses | 1,240 of them | - | $210,000 | $4.1M | $1,700 to $2,500 a year |

(Invented numbers.) Below them come the products built on it, as today. HR, ERP and the like now appear in the upper list too, because they have a price.

### 4. Messages

Only when a large customer signs or leaves, with the reason ("found something newer"). It opens the product, like the message about companies that build with it.

## Left out on purpose

- Software your own company runs on. That is a separate feature: [COMPANY-TOOLS.md](COMPANY-TOOLS.md)
- A window for customers or contracts, and negotiations
- Separate prices for "build with" and "use"
- Mixed categories with a percentage from shops and a percentage from businesses

## Build order

| Step | Result | Done when |
|---|---|---|
| 1 | The button in the design screen | The choice survives saving and development, and counts from the day of release |
| 2 | Business categories: budget, contracts, window columns, named customers in Used in, hidden shop price | Income per type stays close to today, no type disappears, no extra bankruptcies |

Step 1 works on its own. The shop price is only hidden in step 2, because until then shops still bring in the money.

Step 2 needs many hidden matches: 13 of the 49 AI companies earn more than half of their income from the types in the table above (checked).

## Watch out when building

- **A project may have no product number yet** (checked), and prices are stored by product number. The choice must be kept with the project and moved over at release.
- **The hidden shop price still matters**: companies skip a product with an unfair shop price, and the development licence is 10 times that price. Fill in the game's default.
- **The forecast needs a finished product today** (`Choice.Ask`). For a design it uses the chosen features and technology and a typical team quality of 0.8, like the parts forecast already on that screen.
- **Price for companies is limited to types that others build with** (`CompanyPrices.CanSet`, checked). It has to include business categories.
- **The design screen has pages.** The button must sit on the page with the shop price.
- **Solved:** the shops keep running unseen, so AI companies stay interested in these categories. Each day the mod takes what the shops sold and pays the contracts instead. Users and support work stay as they were. Since 28 December 2026 large customers add server load, see [FEEDBACK.md](FEEDBACK.md).
