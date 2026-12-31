# Play feedback

Notes from playing with the mod.

## Built and installed: news instead of notifications (30 December 2026)

- **Noticed (the player):** notifications about things that need no answer, for example that a system sells more because of an app that only runs on it.
- **Wanted (the player):** these belong in the news or in the details of a company.
- **Built:**
  - `Press.cs`: the game's own newspaper writes about exclusive apps and what they bring, copies, defended leads, free products of volunteers, large customers who change, stores and big new products with the tool they are built on, and companies that have to pay customers back. About everybody, not only the player. At most three stories a month, one of each kind, the biggest first and the player's own a bit earlier. No reminder.
  - `DetailsWindow.cs`: the button *Supply chain* in the window of a company shows what it builds on, what it pays, and the apps it keeps to its own systems with the people they win. The same for a product of the player, from the actions on its page, with what its parts did to its quality.
  - *Part orders* keeps orders that were delivered in full for a year.
- **Still a notification:** an order offer, a penalty, a cancelled order, a large customer who leaves you, complaints about your prices, money you get back, a company that copies you, a free rival of your product, the end of a project you paid for, and tools or support you can no longer pay.
- **Lead designers:** a message only comes when no system of ours can run the product, with the systems it goes to instead. What a project is built on is in its details.
- **Tested:** compiles for 1.8.42 and 2.0.8. Hidden matches on 1.8.42 from saves of 2000: 56 stories in 36 months (before big products had to be bigger to be news) and 27 in 18 months. The windows and the paper were opened and read out. Eight orders were delivered and listed as done. The quality of an own product and an exclusive app of the player were shown, also after saving and loading.
- **Tested after merging with "Release on":** three leader projects on 1.8.42 gave two messages, for the two that our system could not run. 180 months of news without errors.
- **Not tested:** how it looks on screen, and playing it on 2.0.

## Built and installed: the shop cut of subscriptions, and no more message about losing money (29 December 2026)

- **Noticed (the player):** with a subscription, the store cut is many times over 100%, and the message about losing on every sale always comes.
- **Why:** the game lets shops take 30% x 12 = 360% of a subscriber's first payment for a box, once. All later payments are made online. The mod counted the 360% as if it came off every payment. Worse, for a subscription the game keeps the number of subscribers in the list where it keeps boxes for other products (`GetUnitSales(false)`), so once a product was out, the mod treated all its subscribers as boxes.
- **It also changed payments:** the total went over the limit of 99.9%, so the makers of tools got less than agreed, or nothing.
- **Wanted (the player):** no message, and no text about how long somebody has to stay. Just the 360%, in the development screen and in *What my products cost*.
- **Built (`ProductCosts.cs`, `DesignCosts.cs`, `UsedInWindow.cs`):**
  - The message is gone, for every product.
  - *What my products cost*: Commission and Left per unit of a subscription are for each monthly payment. The stores' line says "360% once in shops, 19.2% online". Paid in total still holds all that shops really took.
  - Design window: the row Royalties also shows the total with tools and stores, in red from 99.5%, and its tooltip says who gets what and what you keep. For a subscription, Physical store cut shows "360%, once". Left alone for in-house software, platforms, subsidiaries and software that only businesses buy.
  - The 99.9% limit uses the monthly total.
- **Tested:** hidden matches with a rented game from 1990 and 2000. In all 16 months the stores took exactly 3.6 x the first payments for boxes plus 19% to 20% of the rest, and tools got their full 4.0% and 5.0%, also while shops took more than came in. The design window was read out for a game that is sold and one that is rented. The player's latest save loads and plays six months. `costs.py`: 0 wrong.
- **Not tested:** how the new texts look on screen, the design window with a publisher or lead designer, and the estimate for a subscription that was bought from another company.
- **Found on the way:** the mod did not compile for Beta 2 (2.0) any more, also because of older lines. Fixed on 30 December 2026: it compiles for 1.8.42 and 2.0.8 again. Hidden matches on 2.0.8 (base game): a rented game for eight months, the design window, and two years of play, all without errors. On 1.8.42 the same matches give the same numbers as before. Not tested on 2.0: the costs of a product with a publisher.
  - 2.0 counts units without a sign (`GetUnitSales`).
  - The publisher's press release at the end of the design, which 1.8 pays but does not book on the product, is not made in 2.0. So nothing is subtracted for it there (`GameVersions.LostPressRelease`).
  - Shops take the same 30% x 12 of a first payment in 2.0.

## Built and installed: every large business goes its own way (28 December 2026)

- **Noticed (the player):** all contracts with large businesses went up by the same amount to the same amount. The market should count, but it must not be the same for everyone.
- **Cause:** each of the ten large businesses had exactly 5% of its market. The player's three Cheap database contracts all went from about $3.2M to $4.4M a year.
- **Now:** each large business has its own size (0.45 to 2.2 times the usual one), grows or shrinks over years, and has good and bad years on top. Together they still spend half of the market, so the market decides the total and a business that grows takes a bigger part of it. Different in every match, and kept in the save.
- **Older saves:** nothing jumps. Everybody starts at the size of today, their ups and downs begin at once, and the difference in size comes in over 36 months.
- **Also follows it:** the load on your servers and the forecast in *Price for companies*. "They pay" there is the average large business.
- **Off:** `BusVary=0` in the mod's settings; higher than 1 makes them differ more.
- **Tested** outside the game, with the contracts of the player's save and 40 made-up matches: with the market held still, half of the customers change by more than about 17% during a three-year contract, one in ten by more than -34% or +52%. A month moves them 0.9% as a rule, 5.9% at most. The total stays the same to the cent, and saving and loading gives the same amounts.
- **Not tested:** in the game itself, and the balance over many matches.
- **Backup** of the mod and save from before this and the next change: `backups/real-mod-2026-12-28-before-business-sizes`.

## Built and installed: a tool in an update only costs its licence (28 December 2026)

- **Noticed (the player's question):** does a 2D editor used for an update cost commission? It should not, but it did after saving and loading.
- **Cause:** the game adds the tool of an update to the product's list of tools. When a save was loaded, the mod took it for a tool of a product from before the mod, and made it a late deal. With another editor than at the release, both were paid.
- **Now (the player's choice):** an update costs the development licence only. The deals made at the release stay as they are, also when the update uses another tool. The same goes for computer parts.
- **Damaged saves:** when loading, the second tool of a kind in a product of the player or a subsidiary becomes free. What it was paid stays paid and stays in the books. The log says how many (`from updates made free`).
- **Tested** outside the game, on the game's own classes: the old code adds the second editor when loading, the new code does not, and it frees one that was already there, once. Products of other companies are left alone.
- **Not tested:** in the game itself.
- **Limit:** for a product that was updated before the mod was first switched on, the first tool of each kind in the game's list counts as the one from the release.

## Built and installed: shop sales of business software (28 December 2026)

- **Noticed (the player):** Baby DB, a database with a publisher, showed $1,945,800 profit but -$870,554 for the past month.
- **Past month and the income chart** took the shops' cut off twice. The game's profit already leaves it out; the mod took it off again when it corrected the sales. Only the display was wrong. Months from before the fix keep their wrong bars.
- **The take-back of shop sales was skipped.** Business software earns from contracts only, but the mod asked for the full shop sales back, also the part the publisher had. The player never had that much, so it kept the shop sales and got the contracts too.
- **Now** the publisher and the lead designer give back their part of the shop sales first, and the player gives back only what it received. Both get their part of the contracts instead. What was kept before stays with the player.
- **The publisher keeps liking you:** the game's own function for the cut lowers the relationship when a cut goes back, about 0.24 a month here, so the refund is booked without it.
- **Deals without a share of licences** get the shop part back too, because those sales do not exist.
- **Not undone:** patents and frameworks of other companies on the shop sales that are taken back.
- **Tested** on copies of the player's save. Past month is the same as the cash of the product in every month: $180,312, $168,855, $246,688, up to $671,880 after a year. Before: about $1.1M a month, most of it from shops.
- **Backup** of the mod and save from before: `backups/real-mod-2026-12-28-before-shop-sales`.
- **Boxed copies:** the shop sales still use them up, so they stand for what the customers get. Without boxes the product gets fewer active users, and businesses choose partly by those (`Fame`). So Printing in a publisher deal helps to win contracts. Nothing was changed there.

## Built and installed: customers use your servers (28 December 2026)

- **Wanted (the player):** a product with network usage should use more when a big business gets it, or when another company builds on it. And it should be visible where you look for it.
- **Built (`NetworkLoad.cs`):** the game multiplies active users by what one user needs. Active users also decide sales and support, so what one user needs goes up instead. Servers, server windows and costs of the game follow by themselves.
  - Products built on yours: each of their active users counts for 25% of one of your own (`NetInside`). Distribution platforms too. What you build on it yourself does not count.
  - Large businesses: half the copies they would have bought during their contract (`NetBusiness`). It follows the size of the customer, not the price it pays. Small businesses are the active users that were already there.
  - `Network=0` switches it off.
- **Where you see it:** Supply chain, *Who uses my products*: a **Network load** column per company and customer, and a line with the total, split into own users, large businesses and products built on it.
- **Only your own products.** Products you bought never use your servers in the game, and other companies' products that you host in a deal keep the game's load.
- **Only products with an online feature** have network usage at all. In business software these are Hosted mailboxes (Groupware) and Customer portal (CRM), both from 2005. Databases have none.
- **Old products:** one that others still use keeps at least 100 users, or the game would switch its servers off.
- **Saves** hold the game's own figures, so nothing stays behind without the mod.
- **Tested** in hidden matches, with a need for servers given to the product by hand: Groupware with one large customer 167.1 on the servers against 4.5 with the feature off; a 2D Editor used in three games 132.3, of which 4 for its own users. Saved and loaded: the same load with the mod, the original figure without it. Both windows on screen.
- **Not tested:** a product that the player developed with such a feature, distribution platforms, servers that are too small, and the balance over many matches.
- **Installed** together with exclusive apps (`ConsumerHold.cs`, branch `consumer-hold`), which the real game already had. Both are merged now. Backup from before: `backups/real-mod-2026-12-28-before-network`.
- **Found on the way:** `Company.LocalPlayer` is true for every company; `IsLocalPlayer` is the right one. `BusinessCustomers.Settle` still uses the first, so for other companies the store's cut is not taken off. Not changed: the business prices were balanced with it.

## Built and installed: income without what tools take (28 December 2026)

- **Wanted (the player):** Past month in My Releases showed $408,830 for a month in which BIG Db kept $2,775. The mod charges the share of tools apart from the sale, so the game's list of income never saw it.
- **Corrected everywhere the player sees it:** Past month in My Releases and the balance of a marketing task (`LastDayLoss`), the income chart on the product's page (`RealProfit.Income`), and the Expenses chart there, which no longer holds what the publisher paid (`RealProfit.Costs`). Profit, Expenses and Finances were right already.
- **Left alone on purpose:** the game's own list of income (`GetCashflow`). Other companies value a product with it when they buy it, and look at it before they make an offer. So the price for a product does not know the share of tools yet.
- **Older saves:** this month and the last one are known. The months before are worked out from their income.
- **Tested** on copies of the player's save: March -$303 (Finances: -$297), April $2,775 (the same), then May played and loaded again. On screen: Past month, both charts, and Units unchanged. A new game from 2000 ran two years without errors.
- **Not tested:** the balance of a marketing task on screen, months of several days, and hardware.

## Built and installed: never more than 99.9% commission (28 December 2026)

- **Wanted (the player):** pay at most 99.9% commission instead of losing money on every sale.
- **Built (`ProductCosts.Lower`):** when all commission of a product of the player or a subsidiary passes 99.9%, the makers of its tools take less, each by the same proportion, until the total is 99.9%. The game takes the publisher's, stores' and other cuts itself, so those stay as they are. *What my products cost* shows the lower share next to the share asked for, and the payments use the same figure. `MostCommission` in the mod's settings changes the limit, 0 switches it off.
- **Tested:** three hidden months of the player's save, with and without the limit. BIG Db: 99.9% and $0.10 left per copy instead of 100.2% and a loss of $0.15; profit -$40,892 instead of -$44,307.
- **Limits:** parts paid per unit, printing and staff are not commission, so a product can still lose money through those. If the other cuts alone pass 99.9%, tools become free and the total stays above it. Stores are counted with the last month's mix of boxes and downloads, so a single day can end slightly above or below.
- **Not tested:** a project in development or a subsidiary's product above the limit.

## Built and installed: say exactly why a piece of software does not fit your design (28 December 2026)

- **Wanted (the player):** while choosing dependencies you do not see why a piece of software cannot be chosen. A tooltip on the "!" or "can't use" sign should say exactly why.
- **Built (`WhyNot.cs`):** the tooltip on the sign names the technology, and says what happens when you choose the software anyway:
  - Yellow "!": "Larchmotor 7 is too old: 2D from 1998, your design uses 2D from 2000. If you choose it, your design goes back to 2D from 1998 once all tools for it are chosen."
  - Red stop: "Synergy Thing 6 has no 3D. Your design needs it. If you choose it, 3D is switched off in your design."
- **Tested on screen** on a copy of the player's save, with game engines and operating systems. Both consequences were checked by choosing the software.
- **Not tested:** the red sign on a tool, and moving a finished product to another system.

## Built and installed: what a product pays in commission, in total (28 December 2026)

- **Wanted (the player):** a place in the Supply chain window to clearly see what a product pays IN TOTAL for commission, including distribution and publishing deals. Also while it is still in development, and it should tell you when you lose on sales.
- **Built (`ProductCosts.cs`, `UsedInWindow.cs`), in *What my products cost*:**
  - A **Commission** column: everything that goes to others from each sale, as a percentage of the price.
  - Select a product to see who gets it: makers of tools, publisher, shops and online stores, lead designer, patents, framework, partners. With the percentage, the amount per unit and the total paid.
  - **Left per unit** and **Paid in total** now count all of that. **Kept so far** is what the product brought in without everything in this view.
  - Products in development are at the top, with the deals agreed so far. Boxes and downloads are divided as in the whole market, because nothing is sold yet.
  - A line says what you keep or lose on each sale. A message warns once when a product, or one in development, costs more than its price.
- **What happened in the player's match (`Autosave 48.sav`, March 2002, BIG Db):** they did lose on every sale.

| Of $4,920,191 in sales | Share | Paid |
|---|---|---|
| Publisher (Wirk Solutions) | 51.5% | $2,532,422 |
| Shops and online stores | 28.8% | $1,416,924 |
| 2D editor (PowerStop Studio 2) | 14.9% | $732,576 |
| Lead designer | 5.0% | $246,010 |
| **Together** | **100.2%** | **$4,927,932** |

- **Why My Releases showed a profit of $1,669,581:** the game adds the publisher's cut to the cost chart but not to the product's loss (`SoftwareProduct.AddLoss`). It does count $820,911 that the publisher paid: $796,911 of marketing and copies, and $24,000 of press releases, which it books as development. The product really lost about $41,900.
- **Fixed (`RealProfit.cs`):** Profit in My Releases and Expenses on the product's page now count the publisher's cut and leave out what the publisher paid. On a copy of the save, a month later: sales $5,112,845, expenses $5,155,073, profit -$42,228. The same after saving and loading.
- **Limits of that fix:** press releases are worked out from what the publisher invested. If a deal had already ended before this version was installed, only the publisher's cut is known, not what it paid.
- **Tested:** on a copy of that save on screen (all figures match the save, the message appears), and in hidden matches with a publisher deal and with a computer in development: $371.34 left per unit was forecast, and it was the same after the release. `costs.py`: 0 wrong.
- **Limits:** for products of subsidiaries and bought ones the game keeps no books, so what they paid to stores and in royalties is worked out from all their sales. The view says so.
- **Not tested:** a warning for a project in development, products with a framework or partners, subscriptions, and the corrected profit of an archived product. Patents were seen on a project (0.4% on Audio), not on a product that is sold.

## Installed, not seen in the game yet: "saw how much products like your Processor earn", while mine earns nothing (26 December 2026)

- **Seen:** "NexusFeace Solutions saw how much products like your Processor earn and is making its own. It should be out in 2002." The player's processor hardly sells, so the message makes no sense to them.
- **Wanted:** nobody whose product earns as little as this one should get the message.
- **What really happened (game log and `Autosave 46.sav`, February 2002):** the copy was not about the player. NexusFeace copied Hise Ltd.

| Processor | Maker | Released | Units sold | Income |
|---|---|---|---|---|
| Axiom 403 | Hise Ltd. | July 2000 | 998,754 | $142.0M |
| COCK I | The player | May 2001 | 141 | $3,859 |

- **Why it appears (read in the code):** `Copycats.OnDay` tells the player when they are the one being copied, or when `_yearly` has any entry for them with that type. Any income above the making cost puts them in that list, so a few dollars are enough: the save had $6.85 for this player. How much they earn was never checked.
- **The text also misleads:** "products like your Processor" sounds as if the player's product is one of the successful ones. It does not name the company that was copied.
- **Built (`Copycats.cs`):**
  1. Somebody else is copied: the player is only told if they earn well with that type themselves. The measure is the one the copying companies use: what the player would earn in two years (`Pace` x `Years`) is more than a normal product earns in its life.
  2. The message names the company that was copied: "NexusFeace Solutions saw how much Hise Ltd. earns with its Processor and is making its own. It will compete with yours too."
  3. The player is the one being copied: the message is as it was.
- **Only the message changes.** Companies keep copying by the same rules, so the balance stays the same.
- **Tested:** the code check passes, also after the game's rewriting. The new rule was run outside the game on the figures in the save of this match: no message for the player, also if a normal product earned only $1M. A bit under the line gives no message, a bit over it does.
- **Not tested:** the message itself in the game.

## Built on 26 December 2026: from the match of 25 December

Points 1, 2, 4, 5 and 6 are in the project's copy of the mod, tested in hidden matches and looked at on screen (see `RESULTS.md`). **Installed in the real game on 26 December 2026.** The notes below are the analysis from before.

| Point | What it became |
|---|---|
| 1. Type | A Type column in the lower list, with the category behind it when it says something |
| 2. Open source panel | Gone. A Licence column (Paid, Free, Open source, In-house) in the game's product lists; support is an action of the product |
| 3. Own open source | **Removed.** Built and tested, but the player did not like it (26 December 2026). Do not build it again without asking. Volunteers still make free tools |
| 4. Icons | One button, "Supply chain", with its own picture of a chain. Used in, costs and Part orders are views of that window. Notifications use the same picture |
| 5. Project management | "Software and prices" in the project management window: price for companies, and Free choice / Prefer ours / Only ours. The details of a product say what the leader built on |
| 6. Its software | 75% speed on paper, up to 125% with good software, less when it is older than 3 years. One licence per 10 people a month; your own is free. Without the Software Expansion nothing changes |

Not tested: whether rules chosen for a new project management task stay after its OK button.

### 1. Used in: the lower list does not show the type of product

- **Seen:** under "Built on Print Studio" the Category column says "Default" on every row. You cannot tell what Paragraph, AdPro or Desk are.
- **Why (read in the code):** the lower list only has the category (`UsedInWindow.cs:156`, `BuyerCategory`), and many products have a single category called "Default". The upper list does show the type.
- **Proposal:** a Type column in the lower list, with the category behind it only when it says something: "Office Software", "Database Software (Desktop)". For projects in development too. Small.

### 2. Open source: a column in the software lists, no window of its own

- **Wanted:** no Open source panel, but a column in all software lists.
- **Opinion:** agree. Free or paid matters at the moment you choose a tool, and a separate window hides it.
- **Proposal:**
  - A "Licence" column with *Paid*, *Free* (old, nobody works on it any more) or *Open source* (gets new versions). In the game's product list, in the list where you pick a tool, and in Used in.
  - Supporting a project moves to the details of that product: amount, next version, what it does for your name.
  - The button at the bottom and the window go.
- **To solve:**
  - A project without a first version is not a product yet, so it is in no list. Its notification could carry the support choice, or you wait for version 1.
  - Somewhere you must still see what you pay each month: filter or sort on the column, or "you pay $5,000" in it.
- **What helps:** the game's own list code already contains something that reads its open source flag (`GUIListView`). Whether that is a ready-made column was not checked. That flag means "price is $0 and no subscription", so it would miss projects of ours that have a price. Check.

### 3. Players make their own open source software and sell add-ons for it

- **Opinion:** yes, as a business model with a real price: you give up sales to become the standard, and earn on what goes around it. It also answers a weakness from the match report: supporting a project now only pays if you sell the same type.
- **What the game already has (read in its files):**
  - A product with price $0 counts as open source. The game's text: "Release your product for free to gain popularity and put a strain on your competitors".
  - Add-ons exist: Office Software (content pack), Game (expansion pack), Operating System (joystick), and in Software Expansion Accounting, Developer Tools, Enterprise Management and Web Development. **Not databases or 2D editors.**
- **Probable conflict to fix first:** the mod's free products are those of the public domain (`SupplyLedger.IsFree`). Its payment rule uses the game's `HasToPay`, which does not look at the price. So companies probably still pay a share for a product the player gives away. Read in the code, not tried.
- **Real examples:**

| Example | What happened | For the game |
|---|---|---|
| MySQL | Free database, paid licences and support. Sun paid about $1B in 2008 | The closest to a database company |
| Red Hat | Linux is free, companies pay for support. IBM paid $34B in 2019 | Income from companies, not from copies |
| WordPress | Free core, paid plugins and hosting, also from others | Add-ons, and rivals can sell them too |
| Netscape | Opened its browser in 1998 when a free rival was winning; it became Mozilla | A way out for a losing product |
| Blender | Freed in 2002 after a collection of 100,000 euros; companies now pay into a fund | What the mod's support does today |
| Elasticsearch | Amazon sold it as a service. Elastic changed the licence in 2021, Amazon started its own copy (OpenSearch) | The risk: rivals earn on your work, and closing it again costs you |

- **Proposal, smallest first:**
  1. **Release as open source:** companies use it for nothing, and your name for that type grows with every product built on it. You earn nothing on copies or shares.
  2. **Earn on companies:** a "Professional" package or support contract that a small part of the users take, paid monthly like the contracts for business customers. Works for databases without a new add-on.
  3. **Real add-ons** with the game's own system, for tool types that have none yet (database, 2D editor). Needs changes in the packs, so a new game.
- **What keeps it a choice:**
  - Rivals build on it for nothing too, and may sell their own add-on.
  - Without new versions users leave, or volunteers take it over (a fork).
  - Going back to paid costs you name and starts a fork.
  - Best for an unknown company or a losing product; a famous leader should earn more by asking money.
- **To decide:** can AI companies do this too? (Better if they can.) Only for tools, as now, or for all software?
- **Period:** a 1980 game is early. The free software movement dates from 1983, the words "open source" from 1998. "Free software" before 1998 would be a nice detail.
- **To test:** hidden matches with a player that sells the same product paid, free, and free with a paid package. Free must not win always, nor never.

### 4. Bottom buttons: the icons are wrong and repeated

- **Seen:** *Used in* has the hardware icon, but the window is mostly about software. The same icon comes back elsewhere, which is confusing.
- **Why (read in the code):** all three buttons borrow a picture that the game already uses for something else. *Used in* has "Hardware", which many of the mod's notifications have too. *Open source* has "Software". *Part orders* has the box of the game's *Order copies* button, or "Hardware" if that is not found (`UsedInWindow.cs:83`, `OpenSourceWindow.cs:51`, `PartOrdersWindow.cs:52`). Not checked on screen which two look the same to the player.
- **Proposal:** every button its own picture of what you do there, not of a kind of product:

| Button | Picture |
|---|---|
| Used in | Links of a chain, or two connected boxes |
| Part orders | A computer part; hardware is right here, but only here |
| Open source | No button any more (see 2), so its icon goes too |
| Notifications | The icon of the window they are about |

- **Fewer buttons:** with 2 done, only *Used in* and *Part orders* are left. Part orders could also become a tab of *Used in*; then one button remains.
- **The name:** "Used in" does not say much on a button. "Supply chain" would fit better if both are in one window.
- **To check:** which icons the game has to choose from, and whether a mod can bring its own picture. Look at them small and next to the game's own buttons.

### 5. Project management (a leader develops for you): which software, and which price for companies

- **Raised:** how do *Price for companies*, the choice of software and the rest work when a project is run by project management?
- **Two situations:** you design a product and hand it to the leader, or the leader designs new ones by itself ("Auto development").
- **Today (read in the game's and the mod's code, not tried in a match):**

| | You design, the leader runs it | The leader designs it |
|---|---|---|
| Software it is built on | What you picked | The leader picks; the mod has no say |
| Price for companies | What you chose in the design screen | With "only sequels": the setting of the product before it. Otherwise it starts again at Cheap, or Normal once you are known. *Expensive* and *Not for sale* are then lost, without a message |
| Quality from the parts, and what you pay for them | Works as for your own projects | The same |

- **How the leader picks software:** the newest technology and the most features, plus a little chance. A licence may cost at most an equal part of a quarter of your money. Products under five years old seem to go first.
- **What it does not look at:** the quality that counts in the mod, the percentage of sales, and the price per computer part. So it can pick a tool that makes your product worse and takes a large share, and you only see it afterwards.
- **"Own licences"** makes the leader take yours nearly always, even a poor one. Products of your subsidiaries do not seem to count as your own.
- **Proposal:**
  1. **Price for companies** as a setting of the project management task: *Same as the last one* (default), Cheap, Normal, Expensive, Raise for regulars, Not for sale.
  2. **Software** as a setting too, in the words subsidiaries already have: *Free choice*, *Prefer ours*, *Only ours*. The leader then picks with the mod's own rules: quality against price. This would replace the game's "own licences" switch.
  3. **Maybe a limit:** "at most 5% of sales for tools". Then you decide the policy and the leader the product.
  4. **Show it:** a notification when a project starts, with the software, the total share and the price for companies, and a button to open it.
- **Keep it a choice:** a leader should pick well, not perfectly. A better Automation skill could mean better picks, so choosing yourself stays worth something.
- **To check:** whether the mod can change the software right after the leader makes the design, before the licences are paid; and room for two settings in the game's window.

### 5b. Project management: on which operating systems products come out (30 December 2026)

- **Raised:** "Only ours" under *Parts and tools* also decided the operating systems. Those are two different things: what a product is built with, and where it is sold.
- **Built and installed:** *Release on* in "Software and prices". Code: `LeaderSystems.cs`.
  - *Everywhere it matters* (default): the three biggest systems, as the game picks them.
  - *Our systems first*: ours always, the biggest others in the places that are left.
  - *Only our systems*: nobody else's. The leader does not port to others either.
- **The trade-off:** every system costs a month of work. Only ours is quicker to make and helps our system, but has fewer customers.
- Systems of subsidiaries count as ours. If none of ours can run the product, it goes to others and the player is told.
- Tasks from before with "Only ours" start with *Our systems first*, which is what they did.
- **Also fixed:** the first time the window opened after loading a game, it set the price and *Parts and tools* of that task back to the first line.
- **Tested in hidden matches:** all three choices for a database and a game, an own console that cannot run a database, parts and systems chosen the other way around, and loading a save.
- **Not tested:** that "Only our systems" stops automatic ports (the game started none in the test, reason unknown), how the window looks on screen, and version 2.0 beyond compiling.

### 6. Project management should run on project management software

- **Wanted:** to use project management in the development panel, your company uses a Project Management product.
- **Opinion:** yes. It is the clearest use of a tool in your own company: you see at once what it is for, and it gives a reason to make one yourself. It fits better than "designers work faster", which `COMPANY-TOOLS.md` gives this category now and calls weakly supported.
- **What helps (read in the code):** the leader fills an effectiveness bar, and mistakes start when it is too low. The tool can work on that bar.
- **Proposal:**
  - Each project management task has a tool, chosen in its own window: any product on the market, or your own for free (in-house too).
  - A better tool fills the bar faster, so one leader can carry more or makes fewer mistakes. An old one loses its effect.
  - You pay the maker each month, by the number of people in the teams of that task.
  - The settings of point 5 are in the same window.
- **Decided (26 December 2026): not required. Without a tool, project management is just slower**, with no limit on the number of projects. The reasons:
  - Required is clearest, but blocks the feature when nobody sells such software, or without the Software Expansion, which has this category.
- **Overlap:** it should replace the Project Management place in `COMPANY-TOOLS.md`, not come on top of it. This could be the first company tool to build, as a test of that whole plan.
- **Balance:** only the player has leaders, so AI companies gain nothing. The bonus must stay modest. In a rich company the monthly fee is small change; the real choice is between quality, age and making your own.

## Installed (26 December 2026)

The five points that were kept, the distribution platform and the tool picker fix are in the real game. Autosave 44 loads there. Backup of the mod and saves from before: `backups/2026-12-26 real game before install`.

**For later:** the tool picker says "free" when a share of sales is under 0.05%, although the licence is Paid (seen with FinalStop Studio). It should say "under 0.1%".

**Later the same day:** the payment fix, digital growth and publishers were installed too. Autosave 44 (February 1989) loads without errors from the mod. Backup from before: `backups/2026-12-26 real game before publishers`.

## New: the distribution platform needs software (26 December 2026)

**Built, tested in hidden matches and on screen, and installed in the real game on 26 December 2026.** Code: `Platforms.cs`. Numbers: RESULTS.md, "Distribution platforms need software".

- **Seen:** a distribution platform of your own asked for no software, so you could not use your own or somebody else's products for it.
- **Now:** its Platform group needs a Database and its Interface group a 2D Editor. Networking needs nothing. A tool is only asked for while somebody sells one.
- **Design window:** the game hides the tool list for a platform, so the mod moves it under the name. Tools are filled in, with quality and price, and can be changed.
- **Payment:** each tool gets a share of the platform's commission (about 0.4% to 3% each in the windows seen). Your own products are free. The mod works the commission out itself, and it is within 1% to 4% of the game's books.
- **Payment fix, installed on 26 December 2026:** the first version counted about 27% too little commission, because it started from what the maker kept after the store's cut. It also ignored servers: a platform of your own that could not deliver everything still paid its tools for all of it. A platform without tools, like Sbeam, pays nothing in both versions.
- **AI platforms** choose a database and an editor too, and choose again with each new version. They can become customers of yours, and *Used in* shows them.
- **Not included:** AI platforms do not get better or worse from their tools, and pay no licence fee up front. *What my products cost* does not list your own platform.
- `Platforms=0` in the mod's settings switches it off.

**Found on the way:** the new Licence column emptied the list where you pick a tool, for every product. Fixed in `Licences.cs`. The installed version does not have that column, so it never had the problem.

## New: digital sales keep growing after 2015 (26 December 2026)

**Built, tested in hidden matches, and installed in the real game on 26 December 2026.** The player chose this. Not tested: what it does to your own company after 2015. Code: `DigitalShift.cs`. Numbers: RESULTS.md, "Digital sales keep growing".

- **Seen:** the game has a fixed table of digital against shop sales for each year. It follows real life well until about 2014, then almost stops: 56% digital in 2015, 60% in 2020 and 61% from 2021 on, for good. In real life it was 74% in the US in 2016 and about 90% in the UK in 2022.
- **Now:** unchanged up to 2015, then 62% in 2016, 79% in 2020, 84% in 2022 and 90% from 2026 on.
- **What it does to a match:** platforms earn more. AI companies are richer after 2015.
- `Digital=0` in the mod's settings switches it off. If another mod or a new version of the game changes the table, the mod leaves it alone.

## New: publishers and the companies that use your product (26 December 2026)

**Built, tested in hidden matches and on screen, and installed in the real game on 26 December 2026.** Code: `Publishers.cs`. Numbers: RESULTS.md, "Publishers".

- **Asked:** does a publisher get its cut when other companies pay to use the product? No: the game gave it nothing of licences, and the mod did not change that. A publisher that used the product paid like anyone else.
- **Share of licences:** with a new deal the publisher also gets its percentage of what companies pay to build on the product, and of contracts with businesses. It counts for paying back what it invested. Deals from before stay as they were agreed.
- **Free use for publisher:** one more tick box in the game's own deal window, next to Funding, Marketing and Printing. The publisher and its companies build on the product for free, and the cut is 2% to 12% smaller (19.2% became 17.1% for a 2D editor), more for a type that many products are built on. Not alone: something else must be ticked too.
- **Who offers it:** only publishers that built on such software in the last 5 years. The offer says how many products. The box is not there for types nobody builds on (games), hardware, distribution platforms, and deals made after the release.
- **The price of it:** you lose what that publisher would have paid. With a publisher that uses it a lot, that is far more than the smaller cut saves.
- **Good relationship:** nothing new. The game already asks a smaller cut when a publisher likes you.
- **Not wanted by the player:** giving free use later as a favour. Do not build it without asking.
- `Publishers=0` in the mod's settings switches it off.

## New: filters, archived products and actions in the Supply chain window (26 December 2026)

Asked by the player. Installed on 26 December 2026. Tested on a copy of the save: on screen, and played to December 1989 with a reload in between. Not tested: the hidden box with a sequel.

- **Filters:** every column can be filtered with the game's own filter button. Numbers by range, types and companies by ticking, names and terms by typing. A filter stays on while the list refreshes.
- **Archived:** archived products are hidden in both lists of *Who uses my products* and in *What my products cost*. The switch **Archived** shows them, and the line above the lower list says how many are hidden. "Used in" still counts them. The sum at the top of the cost view still counts all products.
- **Actions:** *Price for companies* and *Archived* are below the first list now, in the look of the buttons below My Releases.
- **Subscription-based:** hidden in the design window for software that only companies buy, and switched off there. Contracts of businesses are paid every month in any case, so the box changed nothing for them.

## Status (24 December 2026)

About the notes of 24 December, further down.

Everything below is fixed in `code-mod/Supply Chain Contracts`. It has been tested in hidden matches of the real game (see `RESULTS.md`, "New games, moving and open source"). **The windows and texts have not been looked at yet, and it is not installed in the real game.**

| Feedback | What changes |
|---|---|
| Same percentage at every price | New "You ask" column next to "They pay", and an explanation: companies that do not know you will not pay more than about the Cheap price. Less than half a project shows as "fewer than 1" |
| Nothing to click in the notification | It has the game's own button that opens the product |
| Terms seemed to change in development | Terms are written down when the project starts, and used at release. Setting a price no longer records the name as 1 |
| Double-click in Used in | Works in all four lists. A project that is not out yet opens its maker |
| Percentage promised, never paid | The data survives a move to another building. Products without a deal get one when the save is loaded, without back pay |
| Price "-" for other companies | Shows their setting, or "Free" for the public domain |
| "Development licence" | Gone: "Free after release", or "Only needed in development" |
| Mod in the market simulation | Takes part once a month in the years before a new game |
| Open source projects | Volunteers fill gaps with free tools; new Open source window where you can support them |
| Product without customers missing in Used in | Listed, with the reason nobody picks it and the price button |
| Category of a database | Left as it is, by choice |

Still to test, on screen: does the text fit in the windows, do the buttons and double-clicks work, and does a copy of the real save load.

## Original notes

### Price for companies: same percentage at Cheap, Normal and Expensive (24 December 2026)

- **Seen:** the player released a database, WABiD (by their own account not a very good one). In *Price for companies*, "They pay" shows **0.4% to 0.9% of sales** for Cheap, Normal and Expensive alike.
- **Problem:** the choice looks as if it makes no difference to what companies pay.
- **Rest of the window at that moment:**

| Price | They pay | Would choose it | You could earn |
|---|---|---|---|
| Cheap | 0.4% to 0.9% of sales | 0 of 7 projects | $11,339 |
| Normal | 0.4% to 0.9% of sales | 0 of 7 projects | $0 |
| Expensive | 0.4% to 0.9% of sales | 0 of 7 projects | $0 |
| Not for sale | - | 0 of 7 projects | $0 |

- Name: Unknown (0%), 0 customers. Expensive needs 60%. Rivals ask 0.3% to 7.3% of sales. Business reputation low: about 17% of companies will deal with the player, or 58% at Cheap.
- Also visible in the same screenshot (not raised by the player): Cheap shows $11,339 while 0 of 7 projects would choose it.

### Notification that a company uses my product: add a way to open it (24 December 2026)

- **Seen:** a notification says that a company is using the player's product, but there is nothing to click.
- **Wanted:** a "View" action on the notification that opens the product, or the *Used in* window.

### Terms of a project in development seemed to change (24 December 2026)

- **Seen:** the terms for a company's product that was, and still is, in development seemed to go from **0.4% to 0.9% of sales**. The player is not completely sure.
- **Expected:** the README says the price is fixed when a project starts.
- **From reading the code (not reproduced, not fixed):** it can happen. The terms of a project in development are not stored; *Used in* works them out again at every refresh, and they are worked out once more at release (`UsedInWindow.BuyerTerms`, `SupplyLedger.cs:194`). Two things would roughly double them, which fits 0.4% to 0.9%:
  - a price change on the same day the project started (`CompanyPrices.Set` also records the name as 1, so the reduction for an unknown company is gone until the next daily update);
  - the project's number of tools going from 2 to 1, as the share is divided by it. Whether that happens during development was not checked.
- To narrow it down: the project's name, its start date, and whether the price was changed that day.

### Used in: double-click a product to open its details (24 December 2026)

- **Wanted:** double-clicking a product in either list of the *Used in* window (top and bottom) opens the details of that product or project.

### Bug: Used in promises a percentage that is never paid (24 December 2026)

- **Seen:** OpenAssets Studio 2 (BadDreet Productions) is built on WABiD. In development its terms showed 0.9% of sales. After release it says "Development licence", with 85,597 units sold and $0 paid.
- **What happened:** the mod was on from the start of this game (`test start.sav`: `TermsSince` January 2000). In July 2001 a building was loaded ("Loading game: Lazy Square ... .build" in the game log). Right after it the mod started from scratch: `TermsSince` became July 2001, and the price history in the save only starts in August 2001.
- **Why this product:** its project started on 1 June 2001, before the new start date. `SupplyLedger.AddLink` agrees terms only if `buyer.DevStart >= _since`, so its link was saved with a share of 0. `UsedInWindow.BuyerTerms` does not make that check and showed a percentage anyway.
- **An earlier version of this note was wrong:** it said the mod was switched on in July 2001.
- **Size:** 0.9% of its $3,068,617 sales so far would be about $27,600.
- **To fix:** keep the data when a building is loaded, and give projects that lost their deal one again. Not fixed yet.
- **Why the data is lost (read in the code, not reproduced):** the game has three load modes: Full, Building and Company. `PauseWindow.MoveCompany` packs the company up and loads it into the new building. `SupplyLedger.Serialize` and `Deserialize` ignore everything except Full, so the mod's data is not carried over. That covers agreed deals, prices for companies, payment totals, part orders and subsidiary settings.
- **Probably also the change from 0.4% to 0.9%** noted above: a lost Cheap setting falls back to Normal, and Cheap is half of Normal.

### Used in: the Price column is "-" for other companies' products (24 December 2026)

- **Seen:** with "Only my products" unticked, the Price column shows "-" for every product of another company. Only the player's own products show a price.
- **Why (read in the code):** `UsedInWindow.PartPrice` shows the setting only if `CompanyPrices.CanSet` is true, which means products of the player's group. Other companies do choose Cheap, Normal or Expensive too: their choices are in the save.
- **Idea:** show their setting as well, so the player can compare with rivals before choosing a price.
- **Related confusion:** "Development licence" was read as "they did not set a price". It means the product was started before the mod made deals, so only the game's own licence was paid. A clearer text or a tooltip would help.

### Design: no more "Development licence" products, and run the mod in the market simulation (24 December 2026)

- **Wanted:** "Development licence" should go. Either companies can still agree a percentage for products that already exist after the game has started, or the mod already works while the game simulates the market before the start. The player wants the simulation to include the mod in any case.
- **Today (from the game log and `test start.sav`):** the mod reports 0 links before "Market presim" and 538 after it, with 0 projects handled. `TermsSince` is the first day of play. So everything made during the simulation has a share of 0.
- **Proposal:**
  1. Run the mod during the simulation: choice of parts, prices, names and deals. New games then start with a working market.
  2. For games already running, and products that lost their deal: agree terms when the save is loaded, paid from then on, without back pay.
- **Label:** a poor tool can ask 0% (`TopShare * place * place`), and that also shows as "Development licence". It needs its own text, such as "Free after release".
- **To check:** whether the game lets a mod act during the simulation, how much longer starting a game takes (the simulation took 3.2 s for a 2000 start), and the balance: 20 years of payments change which companies are rich at the start. Test with hidden matches, many seeds.

### Idea: open source projects in the public domain (24 December 2026)

- **Wanted:** open source projects that appear in the public domain and fill gaps in the market, for example where companies charge too much or where few products are on sale.
- **What helps already (read in the code):** the game treats public domain products as free for everyone (`SoftwareProduct.HasToPay`), and the mod follows that rule.
- **What is missing:** products only get there when they are old, and companies only pick tools under five years old (`PartChoice.OnOffer`). So today's public domain products rarely fill a gap. Open source needs new releases.
- **Suggestions, not decided:**
  - Trigger: few makers of a type, or high prices, for some time. Not at once, and not always.
  - Trade-off: free, but usually behind on quality or technology, so paid tools keep a reason to exist.
  - It should also affect the player: a free rival if they charge too much, and a free tool when they need one.
  - Tools only. Computer parts have to be manufactured, so they cannot be free.
- **To work out:** who makes new versions, how good they get, whether the player can start or support one (for fans or a name, for example), and how the player hears about it.
- **Related:** "Big companies copy what makes money" in CONTRACTS.md, which is another answer to high prices. Test the two together.

### Used in: a product nobody uses yet is missing (24 December 2026)

- **Seen:** the player's second database, WABiD 2.0 (Database Server, October 2003), is in My Releases but not in *Used in*. The player expected to be able to sell it to other companies and could not see why it was missing or how to do it.
- **Why (code and autosave):** *Used in* lists a product only once a company uses it or is building with it. WABiD 2.0 has no customers yet.
- **Wanted:** list every product the player can sell to companies, with 0 customers, and say why none choose it.
- **What holds this one back, for the "why" text:** its technology is System 1999 and Network 1999, older than WABiD (2000 and 2001) and than what most projects that need a database ask for (2000 to 2001). Its licence during development costs $2,000, against $539 for WABiD and $406 for NorthTables 3. The category (Database Server or Desktop Database) plays no part in the choice.
- **Idea:** let the category matter, so that business software prefers a server database and small tools a desktop one.
- **Also:** the player looked for *Price for companies* in *Used in*, and could not set a price there because the product is not listed. Listing it would solve this too.
