# Beta test checklist: Seels (The Reckless) & Fry (The Commander)

Branch: `feature/seelmiles-fry`. Everything compiles (`dotnet build`, 0 errors, and every localization key is present). **Nothing has been tested in game yet**, so this list is the first real playtest.

How to use it: tick a box once the item behaves as described. If it doesn't, write a short note under it. Items marked **⚠️ todo** are values I picked myself because the spec didn't give them (they're flagged with `//todo : ...` in the code too).

---

## 0. Setup & smoke test

- [ ] Re-export the `.pck` with Godot (new files: `localization/eng/enchantments.json` and `localization/eng/card_selection.json`), then build and launch.
- [ ] **Seels The Reckless** and **Fry The Commander** appear on character select (placeholder visuals: Silent for Seels, Regent for Fry).
- [ ] Both characters are male (he/him) in the texts.
- [ ] Seels: 75 HP, 3 energy, light blue (#add8e6) name, card backs and map drawing.
- [ ] Fry: 80 HP, 3 energy, red (#cc0000) name, card backs and map drawing.
- [ ] Card back colors look right (HSV in `SeelsTheRecklessCardPool.cs` / `FryTheCommanderCardPool.cs`; the shader may need tweaking like it did for Slal).
- [ ] Every new card, power, relic and potion shows the fallback art (`card.png` / `power.png` / `relic.png`). Real art can go in with the usual file names (e.g. `card_portraits/seels_blood_cage.png`, `powers/blood.png`, `relics/thorn_bracelet.png`).
- [ ] The Architect fight starts without missing-dialogue errors (the lines are placeholder `TODO` text).
- [ ] Fry's character-select description reads "todo: Write Character-select description".
- [ ] Hover tips work for the new keywords: Wounding, Erratic, Blood Bend X, Gamble X, Mana X, Request X, Refuse X, The Valkyrs.
- [ ] Card rewards and shops only offer each character's own non-Token cards. Multiplayer-only cards don't appear in single player.
- [ ] Ancient cards (Blood Prison, Gambling Addiction, Apocalypse Stroll, A Wizard Did It) are offered the same way as Shion's and Slal's.
- [ ] Neow's "upgrade starter relic" option (Touch of Orobas) turns Thorn Bracelet into Thorn Bracers and Fry's starter relic (TODO) into its upgraded version.

---

## 1. Seels The Reckless

Starting deck: 4 Strike, 4 Defend, 1 Blood Cage. Starter relic: Thorn Bracelet.

### 1.1 Core mechanics

**Blood**
- [ ] Losing HP from any source (enemy hit, self damage, Wounds…) with Thorn Bracelet gives exactly 2 Blood per HP-loss event, whatever the amount lost.
- [ ] Fully blocked hits don't give Blood.
- [ ] Blood stays between turns.

**Blood Bend X**
- [ ] Consumes ALL Blood. X = the Blood consumed (0 if you had none).
- [ ] The "(X+1)" upgrades add 1 on top of the consumed Blood.
- [ ] Thorn Bracelet gives +1 Blood after **every** Blood Bend card, even with X = 0.
- [ ] Splash Armor and Recall Blood do nothing when X = 0.
- [ ] Cerberus' Tip is used up by the **first** Blood Bend of the combat, even if X = 0 (literal reading of the spec).

**Gamble X**
- [ ] You choose min(X, cards in hand) cards. Statuses and Curses can be chosen.
- [ ] The chosen cards gain **Erratic** (for this combat only, not in the deck) and go on **top** of the Draw Pile.
- [ ] Cliff Dropper draws after a Gamble.
- [ ] Toss A Coin (multiplayer): the *other* player's cards are picked **at random** (no remote choice screen).

**Erratic**
- [ ] When drawn, the cost becomes a random value from 0 to 3. Big Numbers raises the max by 1 per stack.
- [ ] Erratic removes Unplayable: a Gambled Wound becomes playable and costs its random value.
- [ ] X-cost cards with Erratic keep their X cost.
- [ ] The randomized cost stays after the card leaves the hand, until the next draw re-rolls it.
- [ ] Spider Tea, Gambling Addiction and Excited Wait see the *randomized* cost.

**Wounding / Wounds**
- [ ] "Wounding" adds the Wound to your hand **before** the card's effect (so Pain Chock and Reckless Charge count it).
- [ ] Wounds that "lose Unplayable" (Jolting Pain, Burning Pain, Eye Opening Realization) can be played for 0 and trigger their enchantment (Adroit = Block, Sown = energy, Swift = draw).
- [ ] Enchanting a Wound that already has a *different* enchantment does nothing to that Wound.

**Slash (token)**
- [ ] 0 cost, 3 (5) damage to a random enemy, draw 1, Exhaust.
- [ ] With Untelegraph Attacks: hits = energy cost + 1 (a 0-cost Slash hits once, an Erratic 3-cost Slash hits 4 times).

**Glass X (new enchantment)**
- [ ] +X damage on the card's hits, and applies 1 Vulnerable once per play (to the target, or a random enemy for random-target Slashes).
- [ ] Shows in the enchantment slot with its tooltip.

**Magical Overload tracking**
- [ ] Each card gets counted once when it gains Erratic or an enchantment from Seels' effects (Gamble, Hold Breath, Lottery Ticket, Jolting/Burning Pain, Eye Opening Realization, Tornado Stance, Press the Attack…).

### 1.2 Cards

Values are base (upgraded). "X" is the Blood Bend / energy X.

#### Starter

- [ ] **Blood Cage** — Attack, 0 energy  
  Blood Bend X. Deal 4 damage. Apply X (upgraded: X+1) Vulnerable.
- [ ] **Strike** — Attack, 1 energy  
  Deal 6 (9) damage.
- [ ] **Defend** — Skill, 1 energy  
  Gain 5 (8) Block.

#### Ancient

- [ ] **Blood Prison** — Attack, 0 energy  
  Blood Bend X. Deal 6 damage to ALL enemies. Apply X (upgraded: X+1) Vulnerable to ALL enemies (upgraded: twice).
- [ ] **Gambling Addiction** — Skill, 2 (1) energy — Exhaust  
  Gamble 1. The next time you draw an Erratic card, gain Intangible equal to its randomized energy cost.

#### Common

- [ ] **An Opening** — Attack, 0 energy  
  Deal 3 (4) damage. If the enemy does not intend to attack, apply 1 (2) Vulnerable.
- [ ] **Belittle** — Attack, 2 energy  
  Deal 7 damage to a random enemy 3 (4) times. Gain 1 Vulnerable each time an enemy loses HP this way.
- [ ] **Bloody Execution** — Attack, 2 energy  
  Blood Bend X. Deal X damage. Deal 2 (3) additional damage for ALL your cards containing "Blood".
- [ ] **Card Dealing** — Attack, 1 energy  
  Draw a card for each enemy. Gamble that many cards. Deal 3 (6) damage to ALL enemies.
- [ ] **Drop Kick** — Attack, 1 energy — Wounding  
  Deal 5 damage. Draw 2 (3) cards.
- [ ] **Exsanguination** — Attack, 2 energy  
  Blood Bend X. Deal X damage. Triple X if it is equal to (upgraded: or more than)the number of other cards in your Hand.
- [ ] **Pain Chock** — Attack, 1 energy — Wounding  
  Deal damage to ALL enemies equal to the number of Wounds in your Hand.
- [ ] **Potentially Massive Blow** — Attack, 1 energy  
  Deal 10 (12) damage times the energy cost of this card. Double this damage if its cost is 2 or more.
- [ ] **Private Joke** — Attack, 0 energy  
  Draw 1 (2) cards. If you draw an Attack, a random enemy takes 3 damage. (upgraded: A random enemy takes 3 damage for each Attack drawn this way.)
- [ ] **Reckless Charge** — Attack, 1 energy — Wounding  
  Deal 5 (7) damage for each Wound in your Hand.
- [ ] **Violent Rush** — Attack, 2 energy  
  Deal 7 damage to ALL enemies. Add a Slash (upgraded: Slash+) into your Hand, Draw Pile and Discard Pile.
- [ ] **Blood Bath** — Skill, 2 energy  
  Blood Bend X. Gain 5 Block X (upgraded: X+1) times.
- [ ] **Blood Drop** — Skill, 0 energy — Wounding  
  Lose 2 HP. Gain 1 (2) energy.
- [ ] **Bypass** — Skill, 2 energy  
  Gain 11 Block. Add a Slash (upgraded: Slash+) into your Hand and Draw Pile.
- [ ] **Funny Dance** — Skill, X energy  
  Gain X Vulnerable. Gain 6 (8) Block X times. Next turn, gain 6 (8) Block X times.
- [ ] **Hematoma** — Skill, 1 energy — Wounding  
  Gain 7 (9) Block. Discard your Wounds and draw as many cards.
- [ ] **Improvised Acupuncture** — Skill, 0 energy  
  Lose 1 HP. Draw as many cards (upgraded: +1). Increase this card's HP loss by 1 this combat.
- [ ] **Jolting Pain** — Skill, 0 energy — Wounding  
  ALL Wounds in your Hand lose Unplayable and are enchanted with Adroit 4 (5).
- [ ] **Parry Attempt** — Skill, 1 energy  
  Gain 8 (10) Block times the energy cost of this card. Double this Block if its cost is 2 or more.
- [ ] **Wink** — Skill, 0 energy  
  Gain 4 (6) Block. Gamble 1.

#### Uncommon

- [ ] **Blood Punch** — Attack, 1 energy  
  Lose 1 HP. Deal 7 damage. This combat, increase this card's damage by 3 and HP loss by 1. Shuffle this card into your Draw Pile. (upgraded: Put this card on top of your Draw Pile.)
- [ ] **Body Strike** — Attack, 1 (0) energy  
  Deal 8 damage. Add a Wound into your Discard Pile for each HP the enemy lost.
- [ ] **High Reward** — Attack, 1 energy  
  Deal 10 (12) damage. If you are Vulnerable, hits 3 times.
- [ ] **Magical Overload** — Attack, 1 energy  
  Deal 5 (7) damage to a random enemy for each card you modified with a Keyword or an Enchantment this combat.
- [ ] **Palm Strike** — Attack, 1 (0) energy  
  Deal 10 damage. Gain Vulnerable equal to the damage Blocked.
- [ ] **Scratch** — Attack, 0 energy  
  Deal 3 (4) damage. Increase the damage of ALL Scratch cards by 1 (2) this combat. Add a copy of this card into your Draw Pile.
- [ ] **Steal Blood** — Attack, 1 energy  
  Lose 3 (2) HP. Deal 9 (11) damage. Whenever this enemy loses HP this turn, gain 1 Blood.
- [ ] **Strike First** — Attack, X energy — ⚠️ todo: upgrade not specified  
  Deal 1 damage, plus additional damage equal to the enemy's Vulnerable, X (upgraded: X+1) times. Double if you are Vulnerable. Double if the enemy intends to attack.
- [ ] **Aggravating Demeanor** — Power, 1 energy  
  Whenever you gain Vulnerable, gain Block next turn equal to your Vulnerable, up to 5 (10). Gain 2 (4) Vulnerable.
- [ ] **Bleed Instructions** — Power, 1 energy  
  If you lose HP at least once during your turn, draw 1 (2) additional cards at the start of your next turn.
- [ ] **Combo Meter** — Power, 2 (1) energy  
  Add a copy of the first Slash you play each turn into your Hand.
- [ ] **Dice Blessing** — Power, 2 (1) energy  
  At the start of your turn, draw 1 additional card and Gamble 1.
- [ ] **Invigorating Pain** — Power, 1 energy  
  Whenever you play a Wound, gain 3 (5) Vigor.
- [ ] **Joke and Run** — Power, 1 energy  
  Gain 3 Vulnerable. Gain 1 (2) Dexterity. Heal HP equal to your Vulnerable.
- [ ] **Laugh It Off** — Power, 1 energy  
  Whenever you gain Vulnerable, draw 1 (2) cards.
- [ ] **Savagery** — Power, 1 energy  
  You deal 10% more damage to Vulnerable enemies for each of your first 5 (8) Vulnerable.
- [ ] **Weird Flex** — Power, 1 energy  
  Whenever you draw a Wound, gain 2 (3) Strength until the end of your turn.
- [ ] **Big Target Sign** — Skill, 0 energy — +Retain when upgraded — multiplayer only  
  Gain Vulnerable equal to another player's. They lose their Vulnerable.
- [ ] **Blind Assault** — Skill, 1 energy  
  Transform 2 cards in your Hand into Corrupted Slashes (upgraded: Slashes+).
- [ ] **Concede First Blow** — Skill, 0 energy  
  Gain 2 Vulnerable. Next turn, gain 2 (3) energy and draw 2 additional cards.
- [ ] **Cool Bandages** — Skill, 1 energy  
  The next 3 Wounds are free to play and make ALL enemies lose 4 (6) HP when played.
- [ ] **Copy Kitty** — Skill, 1 (0) energy — multiplayer only  
  Play a copy of a random card another player played this turn.
- [ ] **Excited Wait** — Skill, 1 (0) energy  
  Gamble 1. The next time you draw an Erratic card, gain energy equal to its randomized energy cost.
- [ ] **Eye Opening Realization** — Skill, 1 energy — Wounding  
  ALL Wounds in your Hand lose Unplayable and are enchanted with Swift 2 (3).
- [ ] **Hold Breath** — Skill, 0 energy — Exhaust  
  Add Erratic to ALL cards in your Hand. Shuffle ALL your cards into your Draw Pile. Draw 3 (5) cards.
- [ ] **Humiliate** — Skill, 1 energy — Exhaust  
  Apply 2 (3) Vulnerable. This turn, the enemy loses Strength equal to their Vulnerable.
- [ ] **Illusion of Risk** — Skill, 1 energy  
  Double your Vulnerable. For the next 2 (3) turns, if you are Vulnerable, you take 75% reduced damage from Vulnerable enemies.
- [ ] **Open Wounds** — Skill, 0 energy  
  Draw 2 (3) cards. The next 2 times you lose HP, add a Wound into your Hand.
- [ ] **Pin Them Down** — Skill, 1 energy  
  Blood Bend X. Add X (upgraded: X+1) Inky Slashes into your Draw Pile.
- [ ] **Play on Words** — Skill, 0 energy  
  Gain 1 (2) Vulnerable. Apply 1 (2) Vulnerable to ALL enemies.
- [ ] **Press the Attack** — Skill, 1 energy  
  Add a Momentum 5 Slash (upgraded: Slash+) into your Hand. It loses Exhaust and gains Erratic.
- [ ] **Questionable Strategy** — Skill, 0 energy  
  Gain 5 Vulnerable. Gain Block equal to your Vulnerable (upgraded: twice).
- [ ] **Running Joke** — Skill, 1 (0) energy  
  Draw cards until you draw a non-Attack card. Apply Vulnerable equal to the number of cards drawn this way.
- [ ] **Smug Look** — Skill, 0 energy  
  Gain 2 Vulnerable. This turn (upgraded: for 2 turns), whenever you play a card, deal 2 damage to a random enemy.
- [ ] **Spectacular Break-in** — Skill, 1 energy  
  Blood Bend X. Add X (upgraded: X+1) Glass 2 Slashes into your Draw Pile.
- [ ] **Summon Wrath** — Skill, X energy  
  Lose X (upgraded: 1) HP. Put X random Slashes from your Draw or Discard Piles into your Hand and Upgrade them.
- [ ] **Toss A Coin** — Skill, 0 energy — multiplayer only  
  Another player Gambles 1 (2) random cards.
- [ ] **U-Turn** — Skill, 2 energy  
  Gain 6 (8) Block. Draw 4 (5) cards. Discard ALL cards drawn this way that do not cost 0.

#### Rare

- [ ] **Ace of Spade** — Attack, 1 energy — Retain, +Innate when upgraded  
  While this card is in your Hand, it grants you its energy cost as Strength and Dexterity. Deal 1 damage.
- [ ] **Finishing Explosion** — Attack, 2 energy  
  Deal 3 (4) damage to a random enemy for each Slash in your Exhaust Pile.
- [ ] **Payback Time** — Attack, 0 energy — TeamBlast — multiplayer only  
  Blood Bend X. Deal damage equal to the missing HP of ALL other players X times (upgraded: ALL players, including you).
- [ ] **Ultra Kill** — Attack, 6 energy  
  Lose 6 HP minus the energy cost of this card. Deal 30 (35) damage 2 times.
- [ ] **Beast Form** — Power, 3 energy  
  At the start of your turn, if you have more Vulnerable than Strength, gain 2 (3) Strength.
- [ ] **Big Numbers** — Power, 3 (2) energy  
  Gamble 2. Increase the maximum energy cost an Erratic card can have by 1.
- [ ] **Brutal Teachings** — Power, 2 (1) energy  
  Whenever you lose HP, gain 2 Dexterity until the end of your turn.
- [ ] **Cliff Dropper** — Power, 1 energy — +Innate when upgraded  
  Whenever you Gamble, draw 1 card.
- [ ] **Dark Powers** — Power, 2 (1) energy  
  The first time you play a Slash each turn, gain 1 energy and apply 1 Vulnerable to a random enemy.
- [ ] **Gambler's Luck** — Power, 1 energy  
  Whenever you draw a card during your turn, gain its energy cost as Block. Draw 1 (2) cards.
- [ ] **Live With The Pain** — Power, 1 energy  
  At the start of your turn, lose 2 HP and gain Block equal to the number of your non-Exhausted Wounds (upgraded: Wounds, including the Exhausted ones).
- [ ] **Recall Blood** — Power, 3 (2) energy  
  Whenever you Blood Bend X, ALL enemies lose X HP, and you gain X Vigor next turn.
- [ ] **Show Off** — Power, 2 energy — Wounding  
  Whenever a Wound is put into your Discard Pile, gain 2 (3) Block.
- [ ] **Splash Armor** — Power, 2 energy  
  Whenever you Blood Bend X, ALL players gain X Block, and Block is not removed at the start of their next turn (upgraded: next 2 turns).
- [ ] **Sweat and Tears** — Power, 2 energy  
  Every 4 energy you spend, gain 1 (2) Blood.
- [ ] **Untelegraph Attacks** — Power, 2 energy  
  Add 2 Slashes (upgraded: Slashes+) into your Hand. Gamble 2. ALL Slashes now hit a number of times equal to their energy cost +1.
- [ ] **Blood Mixing** — Skill, 1 energy — Exhaust, +Innate when upgraded  
  Lose 1 HP for each enemy. ALL enemies lose 1 HP and 1 Strength.
- [ ] **Burning Pain** — Skill, 1 (0) energy — Wounding  
  ALL Wounds in your Hand lose Unplayable and are enchanted with Sown.
- [ ] **Do This All Day** — Skill, 2 energy  
  Put ALL Slashes from your Exhaust Pile into your Discard Pile (upgraded: Draw Pile).
- [ ] **Echoes of Pain** — Skill, 2 (1) energy — Exhaust — ⚠️ todo: upgrade not specified  
  Shuffle a copy of ALL your enchanted Wounds into your Draw Pile. Draw cards until your Hand is full.
- [ ] **Go Crazy** — Skill, 2 energy  
  Fill your Hand with Slashes (upgraded: Slashes+).
- [ ] **Lure** — Skill, 1 energy — Exhaust, +Retain when upgraded  
  Gain 1 Intangible. Gain 5 Vulnerable.
- [ ] **Massive Defend** — Skill, 4 energy — Exhaust, +Retain when upgraded  
  Gain 40 Block.
- [ ] **Never Learn** — Skill, 1 energy — Exhaust, +Retain when upgraded  
  If you have more Vulnerable than HP, gain 4 Max HP.
- [ ] **Scarlet Shadow** — Skill, 0 energy — Exhaust  
  Blood Bend X. Gain X Blood 2 (3) times.
- [ ] **Shed The Pain** — Skill, 3 (2) energy — Exhaust  
  Exhaust ALL your enchanted Wounds. Heal 1 HP per card Exhausted this way.
- [ ] **Threatening Promise** — Skill, 1 energy  
  Apply 2 (3) Vulnerable. Add a Perfect Fit Slash (upgraded: Slash+) into your Discard Pile for each Vulnerable on the enemy. Repeat if you are Vulnerable.
- [ ] **Tornado Stance** — Skill, 1 energy  
  Add Replay to ALL your Slashes (upgraded: and Upgrade them). Gain 1 Vulnerable for each of your Slashes. Doesn't include the Exhausted ones.

#### Token

- [ ] **Slash** — Attack, 0 energy — Exhaust  
  Deal 3 (5) damage to a random enemy. Draw 1 cards.

### 1.3 Powers (in-combat status icons)

- [ ] **Blood** — You have X Blood, consumed by Blood Bend cards.
- [ ] **Vigor Next Turn** — At the start of your next turn, gain X Vigor.
- [ ] **Smug Look** — For the next X turns, whenever you play a card, deal 2 damage to a random enemy.
- [ ] **Splash Armor** — Whenever you Blood Bend X, ALL players gain X Block and X Blur.
- [ ] **Gambling Addiction** — The next X times you draw an Erratic card, gain Intangible equal to its randomized energy cost.
- [ ] **Excited Wait** — The next X times you draw an Erratic card, gain energy equal to its randomized energy cost.
- [ ] **Recall Blood** — Whenever you Blood Bend X, ALL enemies lose X HP, and you gain X Vigor next turn.
- [ ] **Show Off** — Whenever a Wound is put into your Discard Pile, gain X Block.
- [ ] **Beast Form** — At the start of your turn, if you have more Vulnerable than Strength, gain X Strength.
- [ ] **Brutal Teachings** — Whenever you lose HP, gain X Dexterity until the end of your turn.
- [ ] **Brutal Teachings** — Gains X Dexterity until the end of the turn.
- [ ] **Sweat and Tears** — Every 4 energy you spend, gain X Blood.
- [ ] **Live With The Pain** — At the start of your turn, X times: lose 2 HP and gain Block equal to the number of your non-Exhausted Wounds.
- [ ] **Live With The Pain+** — At the start of your turn, X times: lose 2 HP and gain Block equal to the number of your Wounds, including the Exhausted ones.
- [ ] **Cliff Dropper** — Whenever you Gamble, draw X cards.
- [ ] **Gambler's Luck** — Whenever you draw a card during your turn, gain its energy cost as Block.
- [ ] **Untelegraph Attacks** — ALL Slashes hit a number of times equal to their energy cost +X.
- [ ] **Big Numbers** — Erratic cards can cost up to X more energy.
- [ ] **Dark Powers** — The first X times you play a Slash each turn, gain 1 energy and apply 1 Vulnerable to a random enemy.
- [ ] **Invigorating Pain** — Whenever you play a Wound, gain X Vigor.
- [ ] **Aggravating Demeanor** — Whenever you gain Vulnerable, gain Block next turn equal to your Vulnerable, up to X.
- [ ] **Dice Blessing** — At the start of your turn, draw X additional cards and Gamble X.
- [ ] **Savagery** — You deal 10% more damage to Vulnerable enemies for each of your first X Vulnerable.
- [ ] **Combo Meter** — Add a copy of the first X Slashes you play each turn into your Hand.
- [ ] **Weird Flex** — Whenever you draw a Wound, gain X Strength until the end of your turn.
- [ ] **Weird Flex** — Gains X Strength until the end of the turn.
- [ ] **Laugh It Off** — Whenever you gain Vulnerable, draw X cards.
- [ ] **Bleed Instructions** — If you lose HP during your turn, draw X additional cards at the start of your next turn.
- [ ] **Illusion of Risk** — For the next X turns, if you are Vulnerable, you take 75% reduced damage from Vulnerable enemies.
- [ ] **Cool Bandages** — Your next X Wounds are free to play and make ALL enemies lose HpLoss HP when played.
- [ ] **Open Wounds** — The next X times you lose HP, add a Wound into your Hand.
- [ ] **Steal Blood** — Whenever this enemy loses HP this turn, the attacker gains X Blood.
- [ ] **Humiliate** — Loses X Strength until the end of the turn.

### 1.4 Relics

- [ ] **Thorn Bracelet** — Whenever you lose HP, gain 2 Blood. Whenever you play a Blood Bend card, gain 1 Blood after you consumed your Blood.
- [ ] **Thorn Bracers** — Whenever you play a Blood Bend card, lose 1 HP after it resolves. Whenever you lose HP, gain 1 Blood.
- [ ] **Red Fang** — Every 10 Blood you gain, heal 1 HP.
- [ ] **Megaphone** — While Vulnerable, you have 2 additional Dexterity.
- [ ] **Lottery Ticket** — At the start of each combat, choose up to 3 cards in your Draw Pile, add Erratic to them and randomize their energy cost. Gain 1 Vulnerable for each card modified.
- [ ] **Cerberus' Tip** — The first time you Blood Bend X each combat, heal X HP.
- [ ] **Driving License** — Whenever you create a card, shuffle a copy of that card into your Discard Pile.
- [ ] **Spider Tea** — The first time each turn you draw a card that costs 3 energy or more, gain 1 energy.
- [ ] **Crystal Garland** — At the start of each Elite or Boss fight, procure a Blood Potion.

- [ ] Red Fang's counter carries over between combats and survives save & quit (it's a `[SavedProperty]`).
- [ ] Lottery Ticket's choice screen opens before your first hand is drawn.

### 1.5 Potions

- [ ] **Fresh Lemonade** — Gamble 3. Draw 3 cards. Heal HP equal to the energy cost of the cards drawn this way.
- [ ] **Empty Bottle** — Add 2 upgraded Glass 2 Slashes into your Hand.
- [ ] **Elixir of Ferality** — Put ALL your Exhausted Slashes on top of your Draw Pile.

- [ ] Fresh Lemonade never shows up from random potion generation in combat (like Fruit Juice).

---

## 2. Fry The Commander

Starting deck: 4 Strike, 4 Defend, Refuge in Audacity, Ruin Walk. Starter relic: TODO (`FryRelicTodo1`). The Star counter is always visible, like the Regent's.

### 2.1 Core mechanics

**Stars**
- [ ] The starter relic gives Stars equal to your unspent energy when you end your turn. The upgraded relic gives +1, and 3 Stars at the start of each combat.
- [ ] Cards with a Star cost show it and spend Stars like the Regent's cards. Artistic License – Physics is X-Star.

**Bad Faith**
- [ ] Each round, the first X HP you would lose are absorbed. You gain the same amount of **Damage Debt** instead. The icon shows the remaining capacity.
- [ ] Capacity resets at the start of your turn.
- [ ] Works on any HP loss (enemy attacks, self damage such as Ramming Always Works or Implausible Deniability).

**Damage Debt**
- [ ] At the **end of your turn**, you lose HP equal to the debt, then it's removed.
- [ ] Paying the debt is **not** absorbed by Bad Faith again (no infinite loop).
- [ ] The orange forecast segment on the health bar shows the upcoming loss. It's hidden while Refuse is active.

**Refuse X**
- [ ] While Refuse is active, the end-of-turn Damage Debt payment is skipped and the debt keeps growing.
- [ ] Refuse ticks down by 1 at the end of each of your turns (so "Refuse 1" played this turn skips only this turn's payment).

**Mana X** (all Mana cards also have Retain) — replaced Cooldown X on 2026-12-01, see "Cooldown → Mana" at the bottom.

**Request X / Requested**
- [ ] Playing a Request card creates its own **Requested** counter (counters never merge). The hover shows the source card.
- [ ] The counter goes down at the start of each of your turns, and the effect triggers when it reaches 0 (Request 1 → next turn).
- [ ] "Decrease ALL Requested counters" (Just in Time, Call on Me, Scotty Time, TODO 14) triggers counters that reach 0 immediately.
- [ ] Removing the Earpiece and Discarded, Not Delivered remove counters **without** triggering them.
- [ ] Summon Bigger Fish lowers the Request of the first N Request cards each combat by 1 (Request 1 → immediate).
- [ ] TODO 15 (Dex per counter), TODO 17 (energy when a counter reaches 0) and Improvised Armour all interact correctly.

**The Valkyrs**
- [ ] Valkyr damage ignores **your** modifiers (Strength, Vigor, Bloody Handprint, Strike bonuses…) but still uses the **target's** (Vulnerable…). There's no summoned creature.
- [ ] Valkyr Block ignores Dexterity / Frail.
- [ ] TODO (`FryTodo19`)'s mark doubles Valkyr damage on that enemy for 1 turn.

### 2.2 Cards

Values are base (upgraded). "TODO" cards are the spec's unnamed rows (`FryTodoN` in code).

#### Starter

- [ ] **Ruin Walk** — Attack, 0 energy + 2 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 2. Deal 12 (16) damage to ALL enemies.
- [ ] **Strike** — Attack, 1 energy  
  Deal 6 (9) damage.
- [ ] **Defend** — Skill, 1 energy  
  Gain 5 (8) Block.
- [ ] **Refuge in Audacity** — Skill, 1 energy — ⚠️ todo: upgrade not specified  
  Gain 6 (9) Bad Faith. Lose half of your Damage Debt.

#### Ancient

- [ ] **Apocalypse Stroll** — Attack, 0 energy + 2 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 1. Deal 20 (26) damage. Deal 12 (16) damage to ALL enemies.
- [ ] **A Wizard Did It** — Power, 3 energy  
  Lose 3 (2) Max HP. At the start of each turn, gain 1 fewer 1 energy and play the top card of your Draw Pile.

#### Common

- [ ] **Desperation Attack** — Attack, 1 (0) energy — ⚠️ todo: choose cost; upgrade not specified  
  Deal damage equal to your Damage Debt. Triple if your Damage Debt is larger than or equal to your HP.
- [ ] **Fireballs** — Attack, 0 energy + 1 Stars  
  Cooldown 1. Deal 14 (17) damage. Deal 3 (6) damage to ALL other enemies.
- [ ] **Here We Go Again!** — Attack, 1 energy  
  Deal 8 (10) damage. Next turn, gain 1 (2) energy. Put this card on top of your Draw Pile.
- [ ] **Just in Time** — Attack, 0 energy — ⚠️ todo: choose cost; upgrade not specified  
  Deal 3 (6) damage. Decrease ALL your Requested counters by 1.
- [ ] **Ramming Always Works** — Attack, 1 energy — Exhaust, −Exhaust when upgraded  
  Remove the enemy's Block. Deal 2 damage. Apply 3 Vulnerable. Lose 2 HP.
- [ ] **Razor-Sharp Hand** — Attack, 1 energy — ⚠️ todo: choose cost; upgrade not specified  
  Deal 9 (12) damage. Lose Damage Debt equal to the unblocked damage dealt.
- [ ] **TODO (`FryTodo19`)** — Attack, 0 energy — Valkyrs — ⚠️ todo: choose cost; upgrade not specified  
  Deal 3 (6) damage. If this deals unblocked damage, The Valkyrs deal double damage to this enemy this turn.
- [ ] **TODO (`FryTodo21`)** — Attack, 2 energy  
  Deal 12 (14) damage. Apply 2 (3) Vulnerable.
- [ ] **TODO (`FryTodo22`)** — Attack, 2 energy  
  Deal 14 (16) damage. Apply 2 (3) Weak.
- [ ] **TODO (`FryTodo23`)** — Attack, 1 energy — ⚠️ todo: type not specified  
  Deal 8 (10) damage. Gain 1 (2) Dexterity this turn.
- [ ] **Blunt "No"** — Skill, 1 (0) energy  
  Refuse 1.
- [ ] **Boots of Toughness** — Skill, 1 energy  
  Gain 10 Block. Gain 3 (5) Bad Faith. Lose 2 (4) Damage Debt.
- [ ] **Call on Me** — Skill, 0 energy — ⚠️ todo: choose cost; upgrade not specified  
  Gain 4 (7) Block. If the enemy intends to attack, decrease ALL your Requested counters by 1.
- [ ] **Crosshair Aware** — Skill, 0 energy + 1 Stars  
  If the enemy intends to attack, gain 10 (13) Block.
- [ ] **Fake Texting** — Skill, 0 energy — Exhaust — ⚠️ todo: choose cost  
  Apply 2 Weak. (upgraded: Request 5. Add nothing into your Hand.)
- [ ] **Gratuitous English** — Skill, 1 energy — Request  
  Request 2 (1). Choose 2 cards in your Draw Pile to put into your Hand.
- [ ] **Implausible Deniability** — Skill, 1 (0) energy — ⚠️ todo: choose cost; upgrade not specified  
  Lose half of your Damage Debt. Take damage equal to your Damage Debt.
- [ ] **TODO (`FryTodo10`)** — Skill, 0 energy — ⚠️ todo: upgrade not specified  
  Gain 4 (6) Block. Discard any number of cards with Cooldown. Draw that many cards.
- [ ] **TODO (`FryTodo12`)** — Skill, 1 energy — Request, Valkyrs — ⚠️ todo: choose cost; upgrade not specified  
  Request 1. The Valkyrs deal 12 (16) damage to ALL enemies.
- [ ] **TODO (`FryTodo13`)** — Skill, 1 energy — Request, Valkyrs — ⚠️ todo: choose cost  
  Request 2. The Valkyrs grant 10 (12) Block and 10 (12) Block next turn.
- [ ] **TODO (`FryTodo24`)** — Skill, 1 energy — ⚠️ todo: type not specified; upgrade not specified  
  Gain 6 (9) Block. Next turn, gain 1 energy.
- [ ] **TODO (`FryTodo25`)** — Skill, 1 energy — ⚠️ todo: type not specified; upgrade not specified  
  Gain 6 (9) Block. Gain 4 Bad Faith.
- [ ] **TODO (`FryTodo26`)** — Skill, 1 energy — ⚠️ todo: type not specified; upgrade not specified  
  Gain 8 (11) Block. Discard 1 card.
- [ ] **TODO (`FryTodo6`)** — Skill, 1 (0) energy — Retain — ⚠️ todo: choose cost; type and rarity not specified; upgrade not specified  
  Remove the enemy's Block. Lose Damage Debt equal to the amount of Block removed.
- [ ] **Talking Is a Free Action** — Skill, 0 energy + 1 Stars  
  Choose 1 (2) cards in your Draw Pile to put on top of your Draw Pile.

#### Uncommon

- [ ] **Claw Strike** — Attack, 1 energy  
  Deal 8 (10) damage. Increase the damage of ALL Claw cards by 2 (3) this combat.
- [ ] **Getting the Boot** — Attack, 1 energy — Exhaust  
  Deal 8 (11) damage. The enemy loses 5 (7) Strength this turn.
- [ ] **Meteor-Summoning Attack** — Attack, 0 energy + 3 Stars  
  Cooldown 3. Deal 32 (42) damage.
- [ ] **No Kill like Overkill** — Attack, 0 energy + 4 Stars  
  Deal 42 (52) damage. The enemy loses 2 (3) Strength and 2 (3) Dexterity.
- [ ] **Nuke** — Attack, 3 energy — ⚠️ todo: upgrade not specified  
  Deal 30 (38) damage. Deal 1 damage to ALL other enemies.
- [ ] **Blatant Lies** — Power, 1 energy  
  At the start of your turn, gain 2 (3) Bad Faith.
- [ ] **Bloody Handprint** — Power, 1 energy  
  You deal 5 (10)% more damage per Damage Debt you have.
- [ ] **Improvised Armour** — Power, 1 (0) energy  
  The first Request card you play each turn, gain 10 Block.
- [ ] **Meditation Powerup** — Power, 1 energy — ⚠️ todo: choose cost  
  Whenever you Retain a card, gain 1 (2) Vigor.
- [ ] **Recycled Animation** — Power, 2 (1) energy  
  The first time you spend Stars each turn, gain 1 energy.
- [ ] **TODO (`FryTodo11`)** — Power, 1 energy — +Innate when upgraded  
  Whenever a card with Retain is put into your Discard Pile, draw 1 card and gain 4 Block.
- [ ] **TODO (`FryTodo15`)** — Power, 1 energy — ⚠️ todo: choose cost  
  Each of your Requested counters gives you 2 (3) Dexterity until it reaches 0.
- [ ] **Actually a Doombot** — Skill, 1 energy — multiplayer only  
  Another player gains Block equal to their HP (upgraded: Max HP).
- [ ] **Attack Pattern Alpha** — Skill, X energy — Request, Valkyrs  
  Request 2. The Valkyrs deal 9 (12) damage to a random enemy X times.
- [ ] **Bottomless Magazines** — Skill, 1 (0) energy — Request — ⚠️ todo: choose cost; upgrade not specified  
  Request 1. Draw cards until your Hand is full.
- [ ] **Calling Your Attacks** — Skill, 1 energy  
  Gain 9 (12) Vigor. Lose 1 Strength.
- [ ] **Chekhov's Gun** — Skill, 1 (0) energy — ⚠️ todo: upgrade not specified  
  Add Retain and Exhaust to a card in your Hand. Next turn, gain 1 energy.
- [ ] **Discarded, Not Delivered** — Skill, 0 energy  
  Remove a random Requested counter. Gain 2 (3) Dexterity.
- [ ] **Door Slam of Rage** — Skill, 1 energy  
  Gain 1 Vigor for each Attack in your Discard Pile. Add The Door Slams You (upgraded: The Door Slams You+) into your Hand.
- [ ] **Jet Pack** — Skill, 0 energy + 1 Stars — Retain  
  Gain 16 (20) Block. Add 3 Burns into your Draw Pile. Transform this card into Jettison Jetpack Attack and return it to your Hand.
- [ ] **Kinda Busy Here** — Skill, 1 energy — ⚠️ todo: choose cost; upgrade not specified  
  Gain 5 (7) Block for each Requested counter you have.
- [ ] **Mana Shield** — Skill, 0 energy + 2 Stars  
  Cooldown 2. Gain 15 (20) Block. Lose 1 Dexterity.
- [ ] **Perpetual-Motion Monster** — Skill, 0 energy + 2 Stars  
  Cooldown 2. Gain 3 (4) energy.
- [ ] **Punch Parry** — Skill, 1 energy  
  Lose 10 (20) Strength this turn. The enemy loses 10 (20) Strength this turn.
- [ ] **Retcon** — Skill, 2 (1) energy + 2 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 3. Remove ALL your Damage Debt.
- [ ] **Scotty Time** — Skill, 1 energy — Request — ⚠️ todo: choose cost; upgrade not specified  
  Gain 10 (13) Block. Request 1. Decrease ALL your Requested counters by 1.
- [ ] **Spikes of Villainy** — Skill, 1 energy  
  Gain 1 Thorns. Gain 1 (2) Strength. Next turn, gain 1 energy.
- [ ] **Spin to Deflect Stuff** — Skill, 0 energy  
  Lose 3 (2) Strength this turn. Discard your Hand. Gain 4 (6) Block for each card discarded. Draw 4 cards.
- [ ] **Sucking-In Lines** — Skill, 1 (0) energy  
  Gain Stars equal to the enemy's Strength.
- [ ] **TODO (`FryTodo14`)** — Skill, 0 energy — +Retain when upgraded — ⚠️ todo: choose cost; upgrade not specified  
  Reduce ALL your Requested counters by 1.
- [ ] **TODO (`FryTodo18`)** — Skill, 0 energy — +Innate when upgraded  
  Exhaust a card. Choose 2 cards in your Draw Pile to put on top of your Draw Pile.
- [ ] **TODO (`FryTodo2`)** — Skill, 0 energy — multiplayer only  
  Another player puts up to 2 (3) random cards from their Hand on top of their Draw Pile.
- [ ] **TODO (`FryTodo20`)** — Skill, 1 (0) energy — Exhaust  
  If the enemy intends to attack, gain Bad Faith equal to its full attack power.
- [ ] **TODO (`FryTodo3`)** — Skill, 0 energy + 1 (0) Stars  
  ALL players gain 1 energy and gain 1 (2) energy next turn.
- [ ] **TODO (`FryTodo5`)** — Skill, 1 energy  
  Exhaust 1 (2) cards in your Hand. Gain Stars equal to their energy cost.
- [ ] **TODO (`FryTodo7`)** — Skill, 1 energy  
  Gain 15 (18) Block. Lose 1 Dexterity.
- [ ] **Tactical Rock–Paper–Scissors** — Skill, 0 energy — Exhaust  
  If the enemy intends to attack, gain 1 (2) Dexterity. If it intends to defend, gain 1 (2) Strength. If it intends neither, gain 1 (2) energy next turn.

#### Rare

- [ ] **Break Meter** — Attack, 0 energy + 5 Stars  
  Deal 52 (62) damage. Apply 3 Vulnerable.
- [ ] **Infinity +1 Sword** — Attack, 0 energy + 9 Stars  
  Can only be played if you have 9 or more Attacks in your Discard Pile. Deal 52 (63) damage 2 times.
- [ ] **Magic Missile Storm** — Attack, 1 energy + 2 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 1. Deal 8 (11) damage. After being played, this card is free to play until it is discarded.
- [ ] **You Nuke 'Em** — Attack, 1 energy + 3 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 1. Deal 20 (26) damage to ALL enemies.
- [ ] **Decoy Trial** — Power, 2 (1) energy — multiplayer only  
  Whenever you gain Bad Faith, Refuse or lose Damage Debt from a card, ALL other players benefit from it too.
- [ ] **Hyper-Destructive Bouncing Ball** — Power, 2 (1) energy — ⚠️ todo: upgrade not specified  
  At the start of your turn, deal 3 damage to a random enemy 1 time and increase the number of hits by 2.
- [ ] **Rule of Cool** — Power, 1 energy  
  Whenever you attack an enemy and it has less HP than (upgraded: twice)the amount of energy and Stars you spent this turn, it dies.
- [ ] **Summon Bigger Fish** — Power, 1 (0) energy  
  The first time a Request card is played each combat, decrease its Request by 1.
- [ ] **TODO (`FryTodo1`)** — Power, 3 (2) energy — multiplayer only  
  Whenever any other player ends their turn, gain Stars equal to their remaining energy, and ALL players gain the same amount of Block next turn.
- [ ] **TODO (`FryTodo17`)** — Power, 2 (1) energy  
  Whenever one of your Requested counters reaches 0, gain 1 energy.
- [ ] **TODO (`FryTodo4`)** — Power, 2 energy  
  Whenever an enemy breaks your Block, gain 1 (2) Strength.
- [ ] **TODO (`FryTodo8`)** — Power, 2 (1) energy  
  If you play 4 or less cards in a turn, gain 1 energy next turn.
- [ ] **Ultimate Form** — Power, 3 energy  
  Refuse 2 (3). Gain 40 Bad Faith. After 2 (3) turns, lose ALL Bad Faith.
- [ ] **Artistic License – Physics** — Skill, 0 energy + X Stars — Exhaust  
  Gain X (upgraded: X+1) 1 energy 2 times.
- [ ] **BFS** — Skill, 0 energy + 3 Stars  
  Cooldown 2. Forge 15 (20). Put Sovereign Blade from ANYWHERE into your Hand.
- [ ] **Bare-Handed Blade Block** — Skill, 2 energy — Exhaust, −Exhaust when upgraded  
  Gain Block equal to your HP. Block is not removed at the start of your next turn.
- [ ] **Blocking Stops All Damage** — Skill, 2 energy — Exhaust  
  If you have Block, you can't lose HP until your next turn. Lose 5 (3) Dexterity.
- [ ] **Cape Swish** — Skill, X energy — Request  
  Request X. Deal 8 (10) damage to ALL enemies and gain 4 (5) Strength this turn. Repeat X times.
- [ ] **Casting A Shadow** — Skill, 1 energy — ⚠️ todo: upgrade not specified  
  Cooldown 3 (2). Channel 1 Dark.
- [ ] **Expendable Clone** — Skill, 0 energy + 2 Stars — Request  
  Request 3 (2). Remove your Damage Debt. Lose ALL Weak, Frail and Vulnerable.
- [ ] **Friendly Ghost** — Skill, 1 energy + 2 Stars  
  Cooldown 2. Summon 14 (18).
- [ ] **Heal Thyself** — Skill, 1 (0) energy + 2 Stars  
  Heal 3 HP for each card in your Hand. Discard your Hand.
- [ ] **Last Chance Hit Point** — Skill, 2 energy — Exhaust, +Retain when upgraded — ⚠️ todo: choose cost  
  Until your next turn, gain Hardened Shell equal to your HP minus 1. Refuse 1.
- [ ] **Mecha Expansion Pack** — Skill, 0 energy — TeamBlast, Request — multiplayer only, ⚠️ todo: Shrink amount not specified  
  Request 2 (1). Apply 3 Shrink to ALL enemies. ALL players gain 7 Strength and 7 Dexterity for 3 turns.
- [ ] **Mid-Season Upgrade** — Skill, 0 energy + 2 Stars — ⚠️ todo: upgrade not specified  
  Cooldown 3 (2). Double your Strength.
- [ ] **Punch Catch** — Skill, 2 energy  
  Gain 20 (30) Block. If the enemy intends to attack, it gains Imbalanced for 1 turn.
- [ ] **Removing the Earpiece** — Skill, 0 energy — Exhaust  
  Gain 2 (3) Strength per Requested counter. Remove ALL your Requested counters.
- [ ] **TODO (`FryTodo16`)** — Skill, 2 energy — Request, Valkyrs — ⚠️ todo: choose cost; upgrade not specified  
  Request 3. ALL enemies lose 5 Strength this turn. The Valkyrs deal 33 (40) damage to ALL enemies.
- [ ] **TODO (`FryTodo9`)** — Skill, 3 (2) energy — Exhaust  
  Refuse 1. Take an extra turn after this one. End your turn.
- [ ] **What Were You Thinking?** — Skill, 1 energy — Request, Valkyrs — ⚠️ todo: choose cost; upgrade not specified  
  Request 5, minus 1 for each 10 Damage Debt you have. The Valkyrs deal 20 (26) damage to ALL enemies. Apply 3 Weak to ALL enemies.

#### Token

- [ ] **Jettison Jetpack Attack** — Attack, 0 energy — Retain, Exhaust — ⚠️ todo: upgrade not specified  
  Deal 15 (20) damage. If you keep this card in your Hand for 2 turns, transform it into Jet Pack.
- [ ] **The Door Slams You** — Attack, 0 energy — Ethereal, Exhaust  
  Deal 6 (10) damage. Deal additional damage equal to your Vigor.
- [ ] **All for Nothing** — Skill, 0 energy — Ethereal, Exhaust  
  Does nothing.

### 2.3 Powers (in-combat status icons)

- [ ] **Bad Faith** — This turn, the next X HP you should lose are not lost. You gain Damage Debt instead.
- [ ] **Damage Debt** — At the end of your turn, lose X HP, then this is removed.
- [ ] **Refuse** — For the next X turns, your Damage Debt does not trigger.
- [ ] **Requested** — In X turns, the requested effect triggers.
- [ ] **Decoy Trial** — Whenever you gain Bad Faith, Refuse or lose Damage Debt from a card, ALL other players benefit from it too.
- [ ] **Summon Bigger Fish** — The next X times a Request card is played this combat, decrease its Request by 1.
- [ ] **A Wizard Did It** — At the start of each turn, gain X fewer energy and play the top X cards of your Draw Pile.
- [ ] **Ultimate Form** — In X turns, lose ALL Bad Faith.
- [ ] **Mecha Expansion Pack** — Grants 7 Strength and 7 Dexterity for X more turns.
- [ ] **TODO (`FRY_TODO1_POWER`)** — Whenever any other player ends their turn, gain Stars equal to their remaining energy, and ALL players gain the same amount of Block next turn.
- [ ] **TODO (`FRY_TODO4_POWER`)** — Whenever an enemy breaks your Block, gain X Strength.
- [ ] **Recycled Animation** — The first X times you spend Stars each turn, gain 1 energy.
- [ ] **Bloody Handprint** — You deal X% more damage per Damage Debt you have.
- [ ] **Blatant Lies** — At the start of your turn, gain X Bad Faith.
- [ ] **Meditation Powerup** — Whenever you Retain a card, gain X Vigor.
- [ ] **TODO (`FRY_TODO8_POWER`)** — If you play 4 or less cards in a turn, gain X energy next turn.
- [ ] **Extra Turn** — Take X extra turns after this one.
- [ ] **TODO (`FRY_TODO11_POWER`)** — Whenever a card with Retain is put into your Discard Pile, draw X cards and gain Block Block per card.
- [ ] **TODO (`FRY_TODO15_POWER`)** — Each of your Requested counters gives you X Dexterity.
- [ ] **TODO (`FRY_TODO17_POWER`)** — Whenever one of your Requested counters reaches 0, gain X energy.
- [ ] **Improvised Armour** — The first X Request cards you play each turn, gain 10 Block.
- [ ] **Rule of Cool** — Whenever you attack an enemy with less HP than X (energy and Stars spent this turn times the number of stacks), it dies.
- [ ] **Hyper-Destructive Bouncing Ball** — At the start of your turn, deal 3 damage to a random enemy X times, then increase the number of hits by 2.
- [ ] **Valkyr Mark** — For X turns, the Valkyrs deal double damage to this creature.
- [ ] **Fleeting Shell** — Until your next turn, you can't lose more than X more HP this turn.
- [ ] **Punch Parry** — Loses X Strength until the end of the turn.
- [ ] **Getting the Boot** — Loses X Strength until the end of the turn.
- [ ] **Spin to Deflect Stuff** — Loses X Strength until the end of the turn.
- [ ] **TODO (`FRY_TODO16_STRENGTH_DOWN`)** — Loses X Strength until the end of the turn.
- [ ] **Cape Swish** — Gains X Strength until the end of the turn.
- [ ] **TODO (`FRY_TODO23_DEXTERITY`)** — Gains X Dexterity until the end of the turn.

### 2.4 Relics

- [ ] **TODO (`FryRelicTodo1`)** — Whenever you end your turn, gain Stars equal to your remaining energy.
- [ ] **TODO (`FryRelicTodo2`)** — Whenever you end your turn, gain Stars equal to your remaining energy +1. Start each combat with 3 Stars.
- [ ] **TODO (`FryRelicTodo3`)** — The first time you gain Damage Debt each combat, Refuse 1.

- [ ] TODO (`FryRelicTodo3`) only triggers once per combat (it glows until it has).

---

## 3. Decisions I made that you may want to change

Spec interpretations:
- [ ] **Seels' deck** is 4 Strike, 4 Defend, 1 Blood Cage (9 cards).
- [ ] **Blood** only comes from relics and cards, never automatically.
- [ ] **Bad Faith** absorbs *all* HP loss, not only attack damage. **Damage Debt** is a Buff (so Artifact can't block it).
- [ ] **Strike First**: the spec gives it an X cost but never uses X. I made it **hit X times** (X+1 upgraded).
- [ ] **Pain Chock**: name kept as written. Typos fixed: "Concede First Blow", "Questionable Strategy", "U-Turn".
- [ ] **Toss A Coin** and **TODO 2**: the other player's cards are picked at random (no remote choice screen).
- [ ] **Copy Kitty** plays a fresh copy of the card (upgraded if the original was). Targeted cards pick a random target.
- [ ] **Smug Look** damage doesn't stack when you play it twice (the duration does).
- [ ] **Live With The Pain**: each stack makes you lose 2 HP separately. The upgraded card applies a separate "Live With The Pain+" power that counts Exhausted Wounds.
- [ ] **Last Chance Hit Point** and **Blocking Stops All Damage**: the Hardened Shell only lasts **until your next turn** (custom "Fleeting Shell" power, which also allows a cap of 0).
- [ ] **Ultimate Form** removes Bad Faith at the start of your turn, 2 (3) turns later.
- [ ] **Mecha Expansion Pack**: Shrink amount 3 ⚠️, plus +7 Strength/Dexterity that is removed after 3 turns.
- [ ] **Friendly Ghost** summons Osty for Fry. **Casting A Shadow** adds an orb slot if Fry has none (base game behaviour).
- [ ] **Claw Strike** also buffs the Defect's base-game Claw (via reflection).
- [ ] **TODO 9** (extra turn) uses the base game's extra-turn hook, the same one Pael's Eye uses.
- [ ] **Ultimate Form** carries the Slal "Form" tag, so Genie's Advice reduces its cost.

Content I skipped (incomplete in the spec):
- [ ] Seels' 5 incomplete rows: the Nimble Blood Bend, "Choose 1 of 2 colorless", "Draw X cards…", and the Vulnerable→Strength power. (Final Showdown: added in section 15.)
- [ ] Fry: "No Endor Holocaust" and "Slap-On-The-Wrist" (no effect), the 5 relics with no effect, and all Fry potions.

## 4. Placeholders to fill in later

- [ ] Real names for every "TODO" card and relic (search for `FryTodo` / `FryRelicTodo`).
- [ ] Every `//todo : choose cost`, `//todo : upgrade not specified` and `//todo : type not specified` in `ShionTheBruiserCode/Cards/` (listed as ⚠️ above).
- [ ] Art: character visuals and scenes, card portraits, power, relic and potion icons, energy counter, map marker, character-select portraits.
- [ ] Architect dialogue lines (`ancients.json`) and Fry's character-select description (`characters.json`).

---


## 5. Slal: "To change-2" pass

- [ ] Re-export the `.pck` with MegaDot (new scene: `scenes/fx/memory_bulbs.tscn` + `memory_bulbs.gd`; MegaDot will generate their `.uid` files), then build and launch.

### 5.1 Cards

- [ ] **Draft Phase** no longer has Always Novel.
- [ ] **Favourite Bucket**: 1 cost. Slimy. Gain 11 Block, gain 2 Weak, ignore your Vulnerable until your next turn. Exhaust. Upgrade: loses Exhaust (no more Retain or double Block).
- [ ] **Logic Shift**: 0 cost, no target. Always Novel. Choose a card in your Discard Pile to put into your Hand, then discard 1 card. Exhaust. Upgrade: loses Exhaust. Works with an empty Discard Pile and with an empty Hand.
- [ ] **Sparrow Form**: the first X non-free cards you create each turn become free to play. The cost stays at 0 until the card is played, even if it was created in the Draw/Discard Pile.
- [ ] Sparrow Form's icon counts down the triggers left this turn and resets at the start of your turn. Playing a second Sparrow Form raises it.
- [ ] Sparrow Form ignores 0-cost, X-cost and Unplayable cards. It also ignores cards from **Splash**, **Genie Form** and **Creativity Unbound**, which are created already free.
- [ ] **Creativity Unbound**: Always Novel (kept Exhaust and its cost/upgrade). Adds Genie, Television or Sparrow Form, free this turn. Those three are **no longer Goofball Token Powers** (Surprise Shapeshift, Hat Tip etc. never create them).
- [ ] **Trash Disposal** and **Enthusiastic Wave** have Always Novel (Trash Disposal still draws 1).
- [ ] **Instant Mattress**: another player gains 4 Block and ignores Vulnerable until your next turn, and you gain 4 Block. Upgraded: targets ALL players, 6 Block each, all ignore Vulnerable. The old damage redirect and Dexterity are gone.
- [ ] **Ignore Vulnerable** (new power): an enemy attack on a Vulnerable player with it does normal damage, also with Paper Phrog / Cruelty / Debilitate. Removed at the start of your next turn.
- [ ] **Slime Form**: upgrade now reduces the cost to 1 (Block per Slimed stays 3).
- [ ] **Share Secrets** is a Skill: apply 15 Confusion, add a Fresh Idea (+ if upgraded) to Draw Pile, Hand and Discard Pile. No damage.
- [ ] **Surprise Shapeshift** applies Confusion *before* dealing damage, so it can execute with its own hit.
- [ ] **Water** (was Emerald Power: Cyan): 4 cost, upgrade reduces it by 2 (no more Retain). Still gets 1 cheaper when drawn.
- [ ] Epoch 3 (**Mimickery**) unlocks **Absorption** instead of **Cartoonish Mimickery**. Cartoonish Mimickery is available from the start.

### 5.2 Keywords

- [ ] **Novel** tooltip: "When played, gain 1 Random. Identical cards lose Novel this fight, including future copies. Can't be played by Memory."
- [ ] **Always Novel** tooltip: "Novel. This keyword is not removed after being played."
- [ ] **Memory** text says non-Rare, and Memory no longer plays **Rare** cards (still skips Novel, Unplayable and Exhaust cards). Also with Continuity Thread's choice screen.

### 5.3 Visuals

- [ ] **Confusion execute**: when an attack doesn't kill a Confused enemy but Confusion executes it, a green puff of smoke appears and the enemy flies right and slightly up, spinning clockwise (almost one full turn) until it leaves the screen. There's no normal death animation.
- [ ] Spin-off: spins around its own center (not its feet). Works for big/small enemies and flipped ones. The death sound still plays, and the combat ends normally if it was the last enemy.
- [ ] Spin-off: enemies that revive or prevent death (e.g. multi-phase bosses) don't fly away. Attacks that kill without the Confusion execute play the normal death.
- [ ] **Memory bulbs**: one light bulb per stack of Memory (incl. Memory this turn) over the head of any player who has it. Colors cycle red, green, blue, yellow, purple, white.
- [ ] Bulbs orbit slowly and never go below the neck. Back ones are smaller and darker. They grow in/shrink out when Memory changes and disappear on death.
- [ ] During a Memory proc, the bulbs hop one after the other, one per card played. Television Form replays don't make them hop.
- [ ] Bulbs are positioned well on Slal and on other characters who got Memory (e.g. Tabula Rasa). Size/orbit values are exported in `memory_bulbs.gd` if they need tuning.

### 5.4 Decisions I made

- [ ] "Ignore Vulnerable this turn" lasts **until your next turn** (so it covers the enemy turn), as a new **Ignore Vulnerable** buff.
- [ ] Sparrow Form makes cards free **until played** (not only this turn). The spec just says "free to play".
- [ ] The old **Instant Mattress**, **Instant Mattress Dexterity**, **Favourite Bucket** and **Logic Shift Strength Down** powers stay in the code but nothing applies them anymore.

## 6. Crunch rework

- [ ] **Crunch** at 3+ Vigor (Galvanised 3): applies 1 Weak and 1 Vulnerable (2 each upgraded). It doesn't consume Vigor and goes to the discard pile (no more return to Hand).
- [ ] At 9+ Vigor (Galvanised 9): also applies 1 Debilitate (2 upgraded).
- [ ] Under 3 Vigor: Exhausts and draws 1 card, with no debuffs. It glows gold at 3+ Vigor and red otherwise.
- [ ] Spirit Break / Defensive turn Crunch off (Exhaust + draw). Fell Dragon always gives the full Galvanised 9 effect.
- [ ] A Galvanised Crunch locks Defensive cards for the turn, like other Galvanised triggers.
- [ ] Critical Draw 10% still works.
- [ ] **Shield Breaker**: the Vulnerable-on-Attack effect now triggers at **Galvanised 9** (was 15). Card and power text say 9.

## 7. Slal: "Change Pending" pass

- [ ] Re-export the `.pck` with MegaDot (renamed images: `powers/flashback.png`, `card_portraits/slal_cartoonish_mimicry.png` + `big/` versions; edited `memory_bulbs.gd` and `shion_auras.gd`; new `Powers/SlalFirstPlaysEachTurnPower.cs` needs its `.uid`), then build and launch.
- [ ] Drop a bowling sound at `ShionTheBruiser/audio/sfx/confusion_bowling.mp3` (nothing plays until it exists).

### 7.1 Memory / Flashback rework

- [ ] **Flashback** (was Short-Term Memory, renamed class/ID/icon): at the end of your turn, plays X random non-Rare cards without Exhaust (still skips Novel/Unplayable) from the Discard Pile, then is removed.
- [ ] **Memory**: at the start of your turn, gain X Flashback. Gaining Memory also gives that much Flashback right away (not written on cards).
- [ ] Cards played by Flashback apply X more Confusion, X = your **Memory** (no bonus with Flashback alone).
- [ ] Random reaching 10 still gives 1 Memory (so +1 Flashback right away too).
- [ ] **Novel** tooltip: "Can't be played by Flashback". **Continuity Thread** picks the cards Flashback plays (still Exhausts them).
- [ ] Bulbs now count **Flashback**, are twice as big, and keep their size when Slal shrinks with HP (only the orbit follows the body). They vanish at end of turn and come back with Memory's Flashback.

### 7.2 Cards

- [ ] **Anglerfish Form**: no longer stacks. A second copy only gives its Slippery; Weak → always 1 Vulnerable.
- [ ] **Anvil Gag**: Gain 1 Memory, deal 14 (20) damage, Weak = Random, +4 (+5) damage per Flashback gain this combat. Retain upgrade removed. The damage shown in Hand includes the Flashback from its own Memory.
- [ ] **Apple Juice Stocks**: first Slimed from Hand each turn grants 1 energy; no extra play anymore.
- [ ] **Bell Memory**: 6 damage twice, gain 1 Flashback.
- [ ] **Bold Announcement**: applies 6 Confusion **before** the 1 damage to ALL (can execute), gain 1 Flashback per enemy.
- [ ] **Break Continuity**: now a 2-cost **Power** (Ancient). Whenever you play a Novel card: Free Shapeshift once, gain 1 Frail and 1 Disintegration (base game power). Upgrade: Innate. Old effect gone.
- [ ] **Bumper Form**: the first time you play a Power each turn, a random card in Hand that costs energy costs 1 less this turn. Upgrade still -1 cost.
- [ ] **Burst of Laughter**: Gain 1 Weak, gain 1 (2) energy. No more double-Confusion effect.
- [ ] **Cartoonish Mimicry** (renamed class/ID/portrait): Exhaust a card in Hand. Costs 0 / X / Unplayable → 1 Slippery, else Mimic its cost (skippable). Keeps Exhaust; upgrade still removes it.
- [ ] **Cartoony Dodge**: Always Novel, targets an enemy: 6 Confusion, 4 Block per Flashback, lose all Flashback. Upgrade -1 cost still flagged `//todo : upgrade not specified`.
- [ ] **Chaotic Clone**: play a random Slimed from Hand (if any), then choose to Mimic 2 or Shapeshift (always). No Block anymore.
- [ ] **Continuity Thread**: text only (Flashback).
- [ ] **Dangerous Ideas**: 1 cost. Whenever you create a card, a random enemy gains 3 (5) Confusion (no more Innate).
- [ ] **Distraction**: Shapeshift. Exhaust. (Upgraded token when upgraded.)
- [ ] **Emergency Shapeshift**: Exhaust up to 3 cards in Hand, Free Shapeshift for each. Keeps Exhaust and the upgraded-tokens upgrade.
- [ ] **Favourite Bucket**: 2 cost. 10 (14) Block + 3 (4) per Slimed in Hand, then plays those Slimed, then Ignore Vulnerable until your next turn. No Slimy, no Weak, no Exhaust.
- [ ] **Funny Gag**: +4 damage per Flashback gain.
- [ ] **Hat Tip**: whenever you play a card with Shapeshift or Mimic, Free Shapeshift once.
- [ ] **Kickstart Event**: the first 3 (5) Novel cards each turn grant 1 energy. Stays 2 cost when upgraded.
- [ ] **Logic Shift**: 1 cost, upgrade → 0 cost (keeps Exhaust now).
- [ ] **Plot Twist**: 3 Confusion, choose to Mimic 2 or Shapeshift. Keeps Exhaust.
- [ ] **Proof Reading**: 0 cost. Gain 1 energy and draw 1 per Flashback, lose all Flashback. Exhaust (upgrade: no Exhaust).
- [ ] **Slide Form**: 2 cost (1 upgraded). The first 2 Novel cards each turn draw 1 card.
- [ ] **Slime Appetite**: 1 cost (0 upgraded). Start of turn: add 1 Slimed to Hand.
- [ ] **Slime Form**: 1 cost (0 upgraded). Whenever you create a Status card, gain 4 Block.
- [ ] **Slime Rain**: damage shown in Hand includes the 3 Slimed its Very Slimy makes before the hit.
- [ ] **Sparrow Form**: text now says "free to play this combat" (behaviour was already like that).
- [ ] **Squeaky Squirrel Form**: the first time you play a Power each turn, draw 1 card. Upgrade → 0 cost. Still says "Pouic!".
- [ ] **Surprise Shapeshift**: 5 Confusion, 5 damage, Shapeshift (into Hand now, not Draw Pile). Upgrade keeps +1/+1 and Shapeshifts twice.
- [ ] **Wait a Second**: Gain 1 Weak and X (X+1) Flashback. Retain Hand. Exhaust.

### 7.3 Keywords, relic, text

- [ ] New hover tips: **Shapeshift**, **Free Shapeshift**, **Mimic X**, **Goofball Token Powers** (lists the 6 forms). Shapeshift gives different tokens when it gives several.
- [ ] **Champagne**: needs a Status, a Common, an Uncommon and a Rare each turn for its 1 Slippery.
- [ ] **Aroma of Chaos** line: cyan (`[aqua]`) and wavy.

### 7.4 Visuals and sounds

- [ ] **Confusion execute** plays the bowling sound (once the file is there).
- [ ] **Slime Hammer**: Bludgeon's bonk + heavy attack sound.
- [ ] **Dice Shotgun**: Dagger Spray's flurry, impacts and sound.
- [ ] **Slime Strikes**: Gunk Up's goop + its blunt sound. **Slime Hug**: Gunk Up's goop on the target (no sound).
- [ ] **Burlesque Wind-Up**: Shion's blue flames (Spirit Break's) on whoever plays it, until the turn ends with no Vigor or until the Vigor it gave is used up.

### 7.5 Decisions I made

- [ ] Hat Tip only triggers on cards tagged Shapeshift/Mimic: Distraction, Surprise Shapeshift, Plot Twist, Chaotic Clone, Cartoonish Mimicry and Emergency Shapeshift (not Break Continuity or Hat Tip itself).
- [ ] "Choose to Mimic 2 or Shapeshift" stays a single screen: 2 other-character cards + 1 Goofball Token Power (skippable).
- [ ] Favourite Bucket's "This turn, ignore your Vulnerable" uses the existing Ignore Vulnerable buff (lasts until your next turn).
- [ ] "First X per turn" powers (Bumper, Squeaky Squirrel, Kickstart, Slide, Apple Juice) count each card once, even if it's played several times (Echo Form…). Their icon shows X, not a countdown.
- [ ] Bold Announcement's Flashback counts as one Flashback gain for Funny Gag / Anvil Gag, whatever the number of enemies.
- [ ] Old **Burst of Laughter**, **Blank Mind** (Memory Blocked) and **Slal On Power Played** base code is kept but nothing uses it anymore.

### 7.6 Left out

- [ ] **Sunken Treasure** "écrit en wavey": the mod has no Slal text for that event. Tell me which line.
- [ ] **Elaborate Flourish** (suggested illustration): no image was in the spec.
- [ ] The **Mimickery** epoch keeps its name and ID (renaming the ID would reset its unlock in saves). Rename only its title if wanted.

## 8. Grey Chaos Emerald rework

- [ ] **Grey Chaos Emerald** (and the combo Chaos Emeralds): after each fight, one random card in your Deck gets **Glam**, with the enchant animation. Hovering the relic shows Glam's tooltip.
- [ ] Only cards Glam can go on are picked: no Status/Curse, no Unplayable, and no card that already has an Enchantment.
- [ ] The old effect is gone: no card choice at the start of combat, and no card removed from your Deck after combat.

## 9. Team Blast duplicates

- [ ] With 2+ copies of the same Team Blast, a player only gets **one** Ethereal copy of it per turn once the gauge is full (the upgraded one if any copy is upgraded). Different Team Blasts still each give a copy.
- [ ] Each duplicate (copies after the first, per player and per card) makes the **whole team** fill the gauge 20% faster: 2 copies = +20%, 3 copies = +40%, and two players each with 2 copies = +40%.
- [ ] Gauge hover tip says "Filling X% faster" when there's a bonus.
- [ ] Upgraded and unupgraded copies of the same card count as duplicates.

## 10. Crit lines

- [ ] The old "Crit!!" bubble is gone. Crits on characters with no lines (Fry, Seels, Slal) only show the damage number.
- [ ] Ironclad, Silent, Defect, Regent, Necrobinder and Shion say a random crit line about **10%** of the time per crit that deals unblocked damage.
- [ ] While Shion is **Berserk**, she uses her red Berserk lines instead of her normal ones.
- [ ] Text effects look right: shake on "WEAK!!", "MORE", "YES!!"; jitter on "BLEED"; bold italic on the second "HARDER!!!". The long Defect hex line fits in the bubble.
- [ ] Multiplayer: every player sees the same line at the same time.

## 11. Berserk hurry-up ping

- [ ] Co-op: when Shion is **Berserk** and alive, her end-turn "hurry up" ping says "You're such a tease..." in red, not "Everything okay?".
- [ ] Out of Berserk, or dead, she uses her normal alive/dead lines.
- [ ] The other players see the Berserk line too.

## 12. Shion VFX

- [ ] Images are new: run a Godot export (Publish) once so they get imported, or the effects won't load.
- [ ] **Come What May**: Shion plays her Cast animation, with full screen white speedlines behind her (bursting from the bottom center of the screen) for about 0.9s. The lines look like they're running: frames swap and mirror at random, zoom outward, and dashes race outward along the lines.
- [ ] **Spirit Burst** autoplays: yellow lightning (cycling 3 frames) crosses the whole screen horizontally behind Shion, at her body's height, while each card autoplays. Chained autoplays keep the same lightning without flickering; it fades out after the last one.
- [ ] The lightning always spans the whole screen width, including in fullscreen / other resolutions and during camera shake.
- [ ] Hits from cards Spirit Burst autoplayed show a flurry of golden slashes on each target, instead of Hellraiser's VFX.
- [ ] **Energy Attacks**: when the ki blast lands, an explosion (flash, golden ring, fireball, smoke) plays on the target, on top of the existing ki burst. Check it isn't too much on multi-hit cards (Energy Volley).
- [ ] Multiplayer: every player sees these effects.

## 13. Come What May rework

- [ ] Playing it gives **9 Stars**. Text: "Gain 9 ★".
- [ ] At the start of each turn: lose 1 HP, gain 1 Energy, **1 Star**, and draw 1 card. Two stacks → 2 of each (HP loss scales too).
- [ ] Power tooltip shows the Star gain with the stack count.
- [ ] As **Shion**, the star counter (next to the energy orb) shows the blue icon instead of the gold star, with no rotating star layers. It still dims at 0 Stars and flashes when gaining Stars.
- [ ] As another character (e.g. Regent, or anyone via Thorn Ring), the star counter is unchanged.
- [ ] Transform distribution (hidden from the player): over a few plays, roughly 40% Colorless, 20% vanilla characters, 30% this mod's other characters (Slal, Seels, Fry, Shion if you aren't Shion), 10% other mods' characters. Never your own character's cards.
- [ ] With no other character mods installed, the "other mods" 10% is dropped and the rest scales up (≈44/22/33). No crash.
- [ ] Multiplayer: the transformed cards match on every client (no desync).

**Decisions I made**
- HP loss stays and scales with stacks (confirmed).
- The blue icon is only on Shion's star counter. Card/power text keeps the vanilla star glyph (confirmed).
- "9 Stars" is written as "9 ★" rather than 9 star glyphs in a row.
- The weights are per transformed card: each card first rolls a category, then a card from it. Empty categories are skipped.
- "Your own character" is excluded from every category, so a non-Shion player using Come What May can get Shion cards in the 30% bucket.

## 14. "First X times each turn" countdown

- [ ] The power icon number shows how many triggers are **left this turn**, goes down by 1 on each trigger, and goes back to full at the start of your turn.
- [ ] **Apple Juice Stocks**: goes down only on Slimed played from Hand (not auto-played ones).
- [ ] **Slide Form** / **Kickstart Event**: goes down on Novel cards.
- [ ] **Bumper Form** / **Squeaky Squirrel Form**: goes down on Powers. Echo Form-style repeats count once.
- [ ] **Sword Form**: goes down on Attacks.
- [ ] **Octopus Form**: goes down once per enemy affected (an AoE card can use several at once).
- [ ] **Box of Nails Form**: goes down when you're hit by an attack. It refills at the start of **each** side's turn (unchanged behavior), so it's full when the enemy turn starts.
- [ ] **Sparrow Form**: unchanged (it already counted down).
- [ ] Stacking a power mid-turn raises the number by the added amount.
- [ ] The hover text still shows the full X ("The first 2 Attacks..."), not the remaining count.

**Decisions I made**
- The countdown is only on the icon. The description keeps the full amount.
- At 0 the icon shows 0 (same as Sparrow Form already did); the power isn't hidden.

## 15. Seels card art + Final Showdown

- [ ] Re-export the `.pck` with MegaDot (93 new images: `card_portraits/seels_*.png` + `big/` versions; MegaDot will generate their `.import` files), then build and launch.
- [ ] Every Seels card shows its art (no fallback `card.png`), both in hand and in the big inspect view.
- [ ] **Blood Prison** and **Gambling Addiction** (Ancient) use the tall ancient frame art. Check Blood Prison's crop: the source is wide, so only the center is kept.
- [ ] **Final Showdown** (Rare Skill, cost 1 ⚠️): applies 3 (5) Vulnerable, **then** 10 Artifact to the enemy.
- [ ] You gain Strength and Demise equal to the enemy's **total** Vulnerable (including Vulnerable they already had).
- [ ] Draws 3 (5) cards.
- [ ] Preview: when aiming at an enemy, the card shows "(Gain X Strength and Demise)". It shows only the enemy's current Vulnerable if they already have Artifact (the new Vulnerable gets blocked).
- [ ] Demise ticks on you at end of turn.
- [ ] Final Showdown appears in Seels' card rewards.

**Decisions I made**
- The 10 Artifact goes on the enemy (confirmed), after the Vulnerable, so it doesn't block it.
- Cost 1 (confirmed), still flagged `//todo : choose cost`.
- Strength/Demise reads the enemy's total Vulnerable after applying (confirmed). Nothing is gained if it's 0.
- Uses the base game's `DemisePower` (the one from Powdered Demise).

## 16. Seels in-combat previews

- [ ] Build and launch (code + localization only, no `.pck` re-export needed).
- [ ] **Strike First**: while aiming, shows "(Deal N damage M times)". N doubles when you're Vulnerable and again when the enemy intends to attack; M = your energy (+1 upgraded). With no target it shows only "(Hits M times)".
- [ ] **Blood Cage** / **Blood Prison**: "(Apply N Vulnerable)" = your Blood (+1 upgraded); Prison+ says "twice".
- [ ] **Blood Bath**: "(Gain N Block)" = (Blood (+1)) × Block, with Dexterity applied to each gain.
- [ ] **Bloody Execution**: the preview now includes your Blood ("Deal N damage" instead of "N + X").
- [ ] **Exsanguination**: "(Deal N damage)" = your Blood, tripled when the condition is met (matches the gold glow).
- [ ] **Payback Time** (multiplayer): the preview no longer breaks. Shows "(Deal N damage M times)", M = your Blood. Upgraded: N already counts your Blood Bend heal.
- [ ] **Scarlet Shadow**: "(Gain N Blood)" = Blood × 2 (3).
- [ ] **Spectacular Break-In** / **Pin Them Down**: "(Add N Slashes)" = Blood (+1).
- [ ] **Funny Dance**: "(Gain X Vulnerable and N Block)" for this turn's Block.
- [ ] **Summon Wrath**: "(Lose X HP and get N Slashes)"; upgraded: "(Get N Slashes)". N is capped by the Slashes in your Draw + Discard piles.
- [ ] **High Reward**: "(Hits 1/3 times)" depending on whether you're Vulnerable.
- [ ] **Ultra Kill**: "(Lose N HP)" = 6 − current cost (changes when Erratic rerolls it, never below 0).
- [ ] **Slash**: "(Hits N times)" only shows when Untelegraph Attacks makes it hit more than once.
- [ ] **Go Crazy**: "(Add N Slashes)" = free Hand slots (this card doesn't count).
- [ ] **Echoes of Pain**: "(Shuffle N Wounds)" and "(Draw N cards)".
- [ ] **Hematoma**: "(Draw N cards)" = Wounds in Hand + the one it adds.
- [ ] **Pain Chock**: the preview now counts the Wound it adds first (it used to show 1 less than it dealt).
- [ ] **Reckless Charge** / **Pain Chock** / **Hematoma** with a full Hand: the added Wound isn't counted if it can't fit.
- [ ] **Big Target Sign** (multiplayer): aiming at an ally shows "(Gain N Vulnerable)".
- [ ] **Do This All Day**: "(Move N Slashes)".
- [ ] **Improvised Acupuncture**: "(Draw N cards)" grows with the HP loss each play.

**Decisions I made**
- Blood Bend X is now resolved in previews (current Blood), the same way X-cost cards show current energy.
- No previews on Powers, or where the number depends on random draws or on how much damage gets through (Belittle, Body Strike, Palm Strike, Private Joke, Running Joke, Copy Kitty).
- An Opening and Never Learn have no number to show (they already glow gold when their condition is met), so they didn't get preview text.

## Team Blast: Rest Site reset + Elite/Boss multipliers

- [ ] Fill the gauge partway, enter a **Rest Site**: the gauge is back to 0 in the next combat.
- [ ] Same in multiplayer: every player's gauge reads 0 after the Rest Site (no desync).
- [ ] The gauge tooltip now says it empties at Rest Sites.
- [ ] **Elite** and **Boss** fights fill the gauge exactly like normal fights for now (`EliteMultiplier` / `BossMultiplier` = 1x in `TeamBlastSingleton`).

**Decisions I made**
- The reset happens on entering the Rest Site, whichever option is picked.
- The Elite/Boss multipliers stack with the per-Team-Blast charge bonus (they multiply each other). They aren't in the tooltip while they're 1x.

## 17. Shion flavour VFX

- [ ] Re-export the `.pck` with MegaDot (13 new scenes + scripts and 2 shaders in `scenes/fx/`; MegaDot will generate their `.uid` files), then build and launch. If any effect is missing, check MegaDot's output for GDScript errors first: I couldn't run the scripts.
- [ ] **Berserk Form**: Nightmare's smoky vignette, tinted crimson, fades in around the screen edges while Shion has Berserk Form, and stays. It fades out when the power goes away and is gone after combat.
- [ ] Berserk Form (multiplayer): only the player whose Shion has it sees the vignette.
- [ ] **Team Blast**: confetti falls from the top of the screen on every player's screen, then clears (about 5s max).
- [ ] **Borrow Technique**: Spirit Burst's lightning crosses the screen once (one loop), then fades.
- [ ] **Codependency**: salmon-pink glow behind the creature that has it, and a pink light on their body (players).
- [ ] **Come What May**: tears fall from both sides of Shion's head now and then while she has the power. Only on Shion. ⚠️ Eye positions are guessed from her bounds; tweak in `CreatureFxController.RefreshPowerEffects`.
- [ ] **Competitive Spirit**: a red 💢 pops on Shion's head each time it gives Strength.
- [ ] **Pout**: same 💢 on Shion when played.
- [ ] **Crunch** (Galvanised branch): Fur Coat's bite on the enemy.
- [ ] **Defensive**: a pale honeycomb barrier in front of Shion while she has Defensive. Cells pop in from the center, shimmer, and scatter when it ends.
- [ ] **Hyper Guard**: the same barrier, azure, with thicker edges and a second inner layer. Both can show at once.
- [ ] **Dragon Roar**: purple shockwave arcs from Shion's mouth towards the enemies, plus a medium screen shake.
- [ ] **Dragonsong**: white notes with a black outline orbit Shion, one per point of reduction (= min(unique buffs, Dragonsong)). Shapes are random (quarter, eighth, beamed, sixteenth). The count follows buffs gained/lost.
- [ ] Dragonsong: all notes flash red when a hit's damage is reduced.
- [ ] **Dragon Pulse**: translucent purple wind streaks and a ring gust out of Shion.
- [ ] **Dragon Smash**: Shion strikes once (no damage), the enemy flies to an upper corner, then bounces off screen edges, spinning fast. Each collision = one damage instance with a hit VFX and a small shake. The last hit slams it back in its place, upright.
- [ ] Dragon Smash: X = 1 → launch, then straight back down for the only hit. Enemy dies mid-flight → it snaps back home afterwards. Health bar/intent stay in place (only the body flies).
- [ ] Dragon Smash in Instant fast mode: no flying; the hits play normally.
- [ ] **Eleventh Hour**: Shion turns black and white and animates at 20% speed while she has it; back to normal when it ends.
- [ ] **Extreme Speed**: same on the enemy (works on Spine enemies).
- [ ] **Energy Bomb**: when the blasts land, for a split second the background goes white and every creature is a white silhouette with a black outline, then a white flash fades. ⚠️ Check the white backdrop is behind the creatures (it goes in `BackCombatVfxContainer`).
- [ ] **Energy Bind**: purple fiery aura flares on the enemy, holds ~1.6s, then sinks and flickers out.
- [ ] **Energy Burst**: same, on Shion.
- [ ] **Energy Volley**: more hits = faster blasts and animation (+15% per extra hit, up to 3x). Each hit pushes the enemy back a little; it slides back at the end.
- [ ] **Flow Charge**: orange particles drift up around Shion while she has the power. Berserk Flow Charge: orange fiery aura (like Energy Burst) when played.
- [ ] **Improvise**: a light bulb pops above Shion's head, lights up, shakes and explodes into shards.
- [ ] **Lurking Intensity**: red particles drift up around Shion while she has the power.
- [ ] **Nap**: 4 Zs rise from Shion's head and float off screen. Her animations are 20% slower until the last Z is gone.
- [ ] **Eepy**: Zs keep rising and she stays 20% slower until her next turn starts.
- [ ] Slowdowns stack sensibly: Eleventh Hour + Nap → the slower one (20%) wins; multi-hit attacks still speed up each loop.
- [ ] **Monster Spell**: 50% chance Shion says a line when played, depending on the enemy it was copied from. Berserk → only the red Berserk lines.
- [ ] Monster Spell lines: try one enemy per group (e.g. Nibbit, Leaf Slime, Bowlbug, Axebot, The Lost, a Ruby Raider, a Cultist, and an unlisted one like a Gremlin → "Other"). `[jitter]`/`[shake]` render.
- [ ] Monster Spell (multiplayer): every client shows the same line or none, no desync.

**Decisions I made**
- Dragon Roar: Piercing Wail has no VFX in the base game (only the Cast animation), so it's a programmatic purple shockwave + screen shake (confirmed).
- Black and white is on the affected creature's body only, not the whole screen (confirmed).
- Lurking Intensity / Flow Charge particles last as long as the power (confirmed).
- Berserk Form's vignette is local only, like Nightmare (confirmed). Nightmare's hands VFX aren't used, only the edge vignette.
- Energy Bind / Energy Burst / Berserk Flow Charge reuse Shion's aura spritesheets: Fell Dragon's (purple) and the Crit/Vigor one (orange).
- Defensive's barrier is pale lavender (no colour was given); Hyper Guard's is azure.
- Dragon Smash's bounce spots are random (cosmetic RNG, not the run's). The original blunt hit VFX now plays at each collision instead of at the start of each hit.
- Energy Bomb's impact frame plays once per attack, not once per enemy hit.
- Monster Spell: while Berserk, only Berserk lines; otherwise only normal lines (same as the crit lines). Typos in the sheet fixed ("(jiter)…(/juter)", the stray "(" after "under your skin!"). Kaiser Crab = its Crusher and Rocket halves. The sheet listed Stabbot twice; I put **Zapbot** in the Machine group (`//todo : check Zapbot's group`). Unlisted enemies (Gremlins, Byrdpip, Architect, Wriggler, Torch Head Amalgam, The Adversary…) use "Other".
- Monster Spell always uses the same two shared RNG rolls, even when the line is skipped, so clients in different languages can't desync.

## 18. Slal: Change Pending B

- [ ] Re-export the `.pck` with MegaDot (`scenes/fx/shion_auras.gd` changed), then build and launch.

**Random / Memory / Confusion**
- [ ] **Random**: Confusion applied by Slal's cards gets +current Random (1–10) on **each** application. Hover a Confusion card with e.g. 4 Random: `{Confusion}` shows the boosted value in green.
- [ ] Random's tooltip shows the current bonus ("increased by X").
- [ ] Confusion from **powers** is NOT boosted: Pinwheel Form, Pirate Parrot Form, Random Blast, Dangerous Ideas, Conclusion. Random Blast's card text doesn't show the bonus either.
- [ ] **Memory** still adds its Confusion on Flashback plays, on top of Random. Its text is unchanged.
- [ ] Computed previews include Random (and Memory on Flashback plays): Frontflip and a Half, Crypted Lore, Slime Hug, Elaborate Flourish, Cartoony Dodge.
- [ ] Multi-application cards: Share Secrets (twice), False-Con Punch (each hit), Elaborate Flourish (each repeat), Cartoony Dodge (once per Flashback) all get the bonus each time.

**Keywords**
- [ ] New hover tips **Shapeshift+** and **Free Shapeshift+** (upgraded Goofball Token Power) appear on Distraction+ and Emergency Shapeshift+.

**Cards**
- [ ] **Chaotic Clone**: gain 6 Block; plays a random Slimed; **only if it did**, Mimic 2 / Shapeshift choice. Upgraded text: "...or Shapeshift and upgrade that card."
- [ ] Chaotic Clone / **Plot Twist** played by **Flashback**: no choice screen, always Shapeshift (upgraded token if the card is upgraded). Also with Continuity Thread.
- [ ] **Burlesque Wind-Up**: Always Novel instead of Exhaust. Its blue aura is ~30% bigger and 30% transparent (the light on the body is unchanged).
- [ ] **Emergency Shapeshift**: first two sentences on one line; upgraded says "Free Shapeshift+".
- [ ] **Distraction**: Shapeshift; glows gold while you're Weak, and the token is then free this turn. Upgraded: Shapeshift+ / Free Shapeshift+.
- [ ] **Plot Twist**: Self-target, gain 1 Flashback, Mimic 2 or Shapeshift. No Exhaust, no Confusion anymore. Flashback can now play it.
- [ ] **Proof Reading**: draw 1 (2) cards even with 0 Flashback, then gain 1 energy per Flashback, lose all Flashback. Keeps Always Novel and Exhaust (upgrade no longer removes Exhaust).
- [ ] **Frontflip and a Half**: gain 2 Weak, now Exhausts.
- [ ] **Wait a Second**: X Weak to ALL enemies (preview shows X), gain Flashback = different cards in Hand (upgraded: all cards), preview excludes itself. No more self Weak / Retain Hand.
- [ ] **Wall of Text**: no longer Always Novel; upgraded = triple Block (keeps Exhaust).
- [ ] **Cartoony Dodge**: Always Novel, targets ALL enemies, gain 8 Block, apply 4 Confusion to ALL enemies per Flashback (preview = total per enemy). No longer loses Flashback.
- [ ] **Funny Gag**: Bludgeon's heavy blunt hit VFX + heavy attack sound.
- [ ] **Favourite Bucket**: gain 2 Weak, 14 (18) Block, 3 Free Status, ignore Vulnerable until next turn. No Slimed effects anymore.
- [ ] **Fresh Idea**: always choose the card to Transform; upgraded gains Retain.
- [ ] **Enthusiastic Wave**: gives Fresh Idea+ (not Steady Fresh Idea); upgraded 2 to ALL players.
- [ ] **Surprise Shapeshift**: now a **Skill** (check the frame/portrait looks fine), apply 2 (3) Confusion, gain 1 Flashback, Shapeshift (twice). No damage.
- [ ] **Share Secrets**: apply 7 Confusion twice.
- [ ] **Crypted Lore**: Stun threshold 40.
- [ ] **False-Con Punch**: gain 2 Weak, then 2 Confusion per different card in Hand.
- [ ] **Sarcophagus Form**: whenever you gain Weak, gain 3 (5) Plating now and 1 energy next turn. No more damage reduction. Plating gives Block at end of turn and decays.
- [ ] **Slime Strikes**: Slimy's Slimed is added before the hits; 1 hit + 1 per Slimed in Hand (min 2 with room in Hand). Preview "Hits X times". Upgrade: 5 damage only.
- [ ] **Slime It Off**: text now "Gain X Free Status" with its hover tip.
- [ ] **Pinwheel Form**: 2 (1) cost. Each Shapeshift/Mimic → 4 Confusion to ALL enemies + gain the created card's energy/star cost (unmodified, so Free Shapeshift still refunds 1; upgraded tokens cost 0 → nothing).
- [ ] Pinwheel Form: Emergency Shapeshift with 3 cards = 3 triggers; Surprise Shapeshift+ = 2; skipped Mimic still applies Confusion but gives no energy. Hat Tip / Break Continuity Shapeshifts also trigger it.
- [ ] Pinwheel Form + a Mimic'd Regent card with a star cost: gain the stars.
- [ ] **Puzzling Tip**: also gain 2 Weak (at the end).
- [ ] **Pinball Move**: already fixed in d4f630c (one multi-hit attack, Vigor on every hit). Just re-check.

**Decisions I made**
- Random adds its current amount per application; Memory keeps its bonus too (confirmed). "Directly applied by cards" = the Confusion has the owner's card as source; powers now pass no card source (Pirate Parrot Form was changed for this).
- Kept the name Cartoony Dodge (confirmed). Surprise Shapeshift → Skill (confirmed). Plot Twist loses Exhaust, Proof Reading keeps Always Novel (confirmed).
- "Free Shapeshift+" in the sheet didn't say "upgraded"; I made it upgraded, like Shapeshift+.
- "Upgrade that card" = the offered cards are upgraded (same as before, only the wording changed).
- Wall of Text: upgrade is now triple Block instead of removing Exhaust, so both versions Exhaust. Slime Strikes: upgrade is now +1 damage only (no more shuffle into the Draw Pile).
- Fresh Idea: "Transform a card" read as a choice (the old base version picked randomly).
- Favourite Bucket: the sheet says "This turn, ignore your Vulnerable", but Vulnerable only matters on the enemy turn, so it still lasts until your next turn and the text says so. No upgrade given → kept +4 Block.
- Cartoony Dodge: one 4-Confusion application per Flashback (so Random applies each time). Its upgrade (-1 cost, `//todo : upgrade not specified`) is unchanged.
- Pinwheel Form: X-cost created cards give nothing. Removed the old "spread to all enemies" mechanic and the `IsApplyingToAllEnemies` flag that only it used.
- Burlesque aura: "bigger" = 1.3x (`AURA_SCALES` in `shion_auras.gd`), 70% opacity on the flames only.
- Funny Gag: Bludgeon's hit VFX and sound, without the Ironclad heavy attacker animation.
- Puzzling Tip: the Weak comes after the Colorless card ("Also").

## 19. Seels Team-Ups, vanilla & generic Team Blasts, Power Core

- [ ] Re-export the `.pck` with MegaDot (17 new card portraits + `big/` versions, `relics/power_core.png` + `big/` + a placeholder outline; MegaDot will generate their `.import` files), then build and launch.
- [ ] Shion's Team-Ups still work exactly as before (their base class was split into `TeamUpCard` → `ShionTeamUpCard` / `SeelsTeamUpCard`): play one, the partner gets the Ethereal copy, the "Team-Up: (Class)" line and the partner text are right.

**Seels Team-Ups** (2 players: Seels + the named class; only offered when that class is in the run)
- [ ] **Scratchin' Pals** (anyone, 1): 2 (3) Slashes into Seels' and the partner's Hand, Draw Pile and Discard Pile. Exhausts.
- [ ] **Blowout Blast** (Shion): Seels' card costs 0, Shion's copy costs **X**. When Shion plays it: Seels Blood Bends, Shion deals 14 damage (Seels' X + Shion's X) times. Upgraded: +1 to each X. Previews: Seels' card shows "Your X", Shion's copy shows the total hits. Exhausts.
- [ ] **Goopy Blood** (Slal, 2 → 1): Slal creating a Slimed → Seels +1 Strength. Seels creating a Wound → Slal +2 Random. Enemy-added Slimed/Wounds don't count.
- [ ] **Mismatched Magic** (Fry, 1): Fry spends Stars → Seels loses 1 Blood, heals 2 (nothing without Blood). Seels Blood Bends → Fry loses 3 Stars, Argues 10 (pays Damage Debt first; nothing under 3 Stars). Both players get a Mismatched Magic power (Fry's flashes on the Stars → Argue).
- [ ] **Stormblood** (Ironclad, 3 → 2): each attack hit by Seels or the Ironclad on a Vulnerable enemy → Seels +1 Blood. Ironclad's Attacks deal + Seels' Blood (check the damage preview on Ironclad's cards).
- [ ] **Bloody Daggers** (Silent, 2, upgrade Innate): Shivs the Silent creates show a "Blood Bend X" line + hover tip and deal +X (X = Silent's Blood, shown in the damage preview); after the Shiv is played the Silent Blood Bends (heals X), and Seels gains X Blood. The Silent gains 1 Blood per Skill played.
- [ ] **Royal Mage** (Regent, 2): Seels and the Regent each get a red **Blood Inklet** (Inklet model, facing the enemies) with 10% (20%) of their own Max HP and 1 Slippery. Check: tint, facing, position next to its owner. Hovering it shows its HP bar, powers and hover tips (on a teammate's Inklet the bar only shows on hover, like their Osty).
- [ ] Blood Inklet takes the owner's **unblocked attack** damage, before Osty (test with a Necrobinder ally: give Seels an Osty via Osty's Bestie, then Royal Mage). Playing Royal Mage again adds Max HP + Slippery to the living Inklet; once it dies, a new one is summoned.
- [ ] **Osty's Bestie** (Necrobinder, 3, upgrade Retain): the Necrobinder's Osty Max HP doubles, then Seels Summons his own Osty with that much Max HP. Check a non-Necrobinder Osty looks and behaves fine (size, position, taking hits). Nothing happens if the Necrobinder's Osty is dead.
- [ ] **Bloody Blitz** (Defect, 2 → 1): Seels and the Defect draw 3, those cost 1 less this turn, then the drawn ones that don't cost 0 (and X-cost ones) are discarded.

**Team Blasts** (start set aside, come from the gauge like the others)
- [ ] They show up in rewards for their character (Ironclad, Silent, Regent, Necrobinder, Defect) and the generic ones as Colorless Rares, in multiplayer only.
- [ ] **Bitter End** (Ironclad): 1 (2) Vulnerable to ALL enemies; per enemy, every player gets 1 (2) random Attacks from their Draw Pile into their Hand, and their highest cost Attack costs 0 this turn.
- [ ] **Bladestorm** (Silent): every player's Hand fills up with Shivs (Shivs+ when upgraded).
- [ ] **Uncontested Reign** (Regent): Forge 10 + ALL players' Strength (upgraded: everyone's, enemies included; negative Strength lowers it), preview shows the total. Then the Sovereign Blade is played on the target, wherever it was (Hand, Draw, Discard). With no Sovereign Blade yet, Forge creates one first.
- [ ] **Legion of Death** (Necrobinder): the target gains Doom equal to the unblocked attack damage it takes, this turn (upgraded: this turn and next). The debuff shows on the enemy and disappears on time.
- [ ] **Happy Fleet** (Defect): the other players (upgraded: everyone, Defect included) gain as many Orb Slots as the Defect has and Channel copies of its Orbs. Check non-Defects' orb UI.
- [ ] **Cacophony**: ALL players +3 (5) Energy and +3 (5) Stars.
- [ ] **Good Pals**: ALL players +10 (20) Block, heal 10.
- [ ] **Dragon Cheer** (Shion's Team Blast) no longer gives Block. Base text: "ALL players gain 20% Critical Hit chance, and 10% more while Berserk." Upgraded text starts with the Regen line.
- [ ] **All Out Attack**: 30 (50) damage, with every other player's Strength/Vigor/relic damage modifiers (and Shion's crit chance) applied. Check the damage preview.

**Relics**
- [ ] **Friendship Bracelet** now also adds a random Curse to your Deck (even if you skip the card).
- [ ] **Power Core** (new Neow relic, multiplayer): choose 1 of 3 Team Blasts: your character's own (if it has one) + generic ones; no other character's. Then a random Curse. Shion's own is Dragon Cheer, Slal's Random Blast, Seels' Payback Time, Fry's Mecha Expansion Pack.
- [ ] Neow: Friendship Bracelet and Power Core share her first slot (1 in 8; when both are possible, one at random). Both now use Neow's "cursed" closing line.

**Decisions I made**
- Blood Inklet HP uses each owner's own Max HP (confirmed). Bloody Daggers' Blood Bend X = +X damage (confirmed). Power Core shares Bracelet's slot (confirmed). Uncontested Reign rewritten as you asked.
- Blowout Blast: the partner's copy becomes X-cost when it's created; Seels Blood Bends when the partner plays it, and the partner deals the damage.
- Bloody Daggers: "gain the Blood they used" = **Seels** gains it (same wording as "gain 1 Strength" on Goopy Blood). The Shiv's bonus uses the Silent's Blood at hit time, and the Blood Bend happens right after the Shiv resolves.
- Stormblood: Blood is gained per **hit** on a Vulnerable enemy (like Hyper Offense's per-hit crits); the bonus damage only applies to the partner's Attack cards.
- Mismatched Magic: once per Star spend (not per Star); with several stacks it converts up to that many times. No upgrade in the sheet → none (`//todo : upgrade not specified`).
- Bitter End: the "free" Attack is per enemy (1 per enemy, even when upgraded) and skips Attacks that already cost 0; Attacks are picked at random from the Draw Pile.
- Bloody Blitz: X-cost cards don't get the reduction and count as "not 0", so they're discarded.
- Legion of Death: counts unblocked attack damage only; it wears off at the end of the players' turn.
- Power Core can't be skipped (you pay the Curse either way). Friendship Bracelet keeps its skip.
- The new powers have no icons yet (default power icon); they're listed in `MISSING_IMAGES.tsv`. Power Core's outline is a copy of its icon for now.

## Team Blast: lock fix (Random Blast duplicates)

- [ ] With 2+ Random Blasts in the deck, fill the gauge: only **one** Random Blast copy in hand per turn, and never a second one while a copy is still in Hand/Draw/Discard (e.g. Retained).
- [ ] Play Random Blast: every other Team Blast (yours and the other players', in Hand, Draw and Discard) is **Exhausted** right away.
- [ ] Gauge orange (locked): no Team Blast shows up again for the rest of the combat, even through clones/gifts (Wall of Text, Reverse Beam, Random Portal…).

## 20. Slal: Change Pending C

- [ ] Build and launch. No scene or `.pck` changes in this pass, so no re-export is needed.

**Free Shapeshift removed / no more Colorless**
- [ ] No card, power or hover tip says "Free Shapeshift" or "Free Shapeshift+" any more. Goofball Token Powers are never made free by Slal's effects.
- [ ] **Emergency Shapeshift**: Exhaust up to 3 cards, then **Shapeshift** (upgraded: Shapeshift+) once per card. The Goofball powers are no longer free, and they cost 0 anyway.
- [ ] Slal never creates Colorless cards: Mimic, Plot Twist, Puzzling Tip, Genie Form wishes, etc. only offer character cards. Mood Shift no longer gives a power.
- [ ] Colorless cards still show up in Slal's shop like they do for everyone else.

**Memory / Creative Flow**
- [ ] **Memory** text: "At the start of your turn, gain X Flashback. When you gain 1 Memory, also gain 1 Flashback." plus the old Confusion line, which is kept. The mechanics are unchanged.
- [ ] **Creative Flow**: all cards (and created ones) gain Novel. At combat start, gain **1 Memory**, which also gives 1 Flashback right away. With turn 1's start-of-turn Flashback, that's 2 Flashback on turn 1. No more starting Random, and no Random on Novel plays.

**Cards**
- [ ] **Blooper**: also gain 1 Weak (hover tip present).
- [ ] **Proof Reading**: draw until you draw a Novel card (shuffles the Discard Pile in if needed; stops when the Hand is full or there are no cards left). Then gain 1 energy per Flashback and lose all Flashback. Base: Exhaust and **not** Always Novel. Upgraded: no Exhaust, gains Always Novel.
- [ ] **All Goofball / Creativity Unbound Forms cost 0**: Bumper, Ventilator, Squeaky Squirrel, Sword, Octopus, Box of Nails, Television, Sparrow, Genie, Walking Encyclopedia, Pinwheel.
- [ ] **Upgraded Forms double their stacks**: Squeaky Squirrel 2 times, Television 2 cards, Sparrow 2 cards, Genie 2 wishes (2 cards right away on play), Pinwheel 8 Confusion, Walking Encyclopedia 2 Random. Check the green upgrade preview.
- [ ] **Bumper Form**: upgrade is now "first **2** times" (it used to be -1 cost).
- [ ] **Ventilator Form**: "The first 1 (2) time(s) you play a Power each turn, ALL enemies lose 1 Strength this turn." The power counts down its triggers each turn and resets next turn.
- [ ] **Walking Encyclopedia Form** and **Pinwheel Form** are now Tokens: gone from Slal's card rewards and shops, and never random-generated. They come from Creativity Unbound and Flo's Brew.
- [ ] **Creativity Unbound**: Always Novel, no Exhaust. Adds 1 random power out of Genie, Pinwheel, Sparrow, Television and Walking Encyclopedia Form (all 5 hover tips). Not the same one twice in a row. Not made free (they're 0-cost).
- [ ] **Flo's Brew** can still offer the 5 Creativity Unbound Forms.
- [ ] **Distraction**: Shapeshift. If you're Weak, Shapeshift again (2 different Goofball powers). Upgraded: both are Shapeshift+. It glows gold while you're Weak.
- [ ] **Hat Tip**: whenever you play a Shapeshift/Mimic card, **Shapeshift** (once per stack).
- [ ] **Break Continuity**: whenever you play a Novel card, **Shapeshift** (once per stack), gain 1 Frail and 1 Disintegration.
- [ ] **Puzzling Tip**: gain 2 Weak, apply 5 Confusion (+Random), choose to Mimic 2 or Shapeshift. Upgraded: the offered cards are upgraded. Played by Flashback: always Shapeshifts. It now triggers Hat Tip.
- [ ] **Slime Rain**: +2 damage per Slimed created (it was +1). Upgraded: **10** base damage, still +2 per Slimed. Check the in-hand preview and that the bonus survives downgrade.
- [ ] **Mood Shift**: only "Put a Power from your Draw Pile into your Hand". Exhaust (upgraded: no Exhaust).

**Decisions I made**
- Creative Flow loses its Random parts (confirmed). Memory keeps its Confusion bonus (confirmed). Ventilator's base is "first 1 time" (confirmed). Slime Rain+ = 10 base damage (confirmed). Creativity Unbound loses Exhaust (confirmed). Emergency Shapeshift → plain Shapeshift (confirmed). Proof Reading reshuffles (confirmed).
- Squeaky Squirrel, Television, Sparrow, Genie, Pinwheel and Walking Encyclopedia Forms: the upgrade now doubles their stacks, replacing the old -1 cost (confirmed).
- Distraction checks Weak before the first Shapeshift.
- The Mood Shift **power** was deleted, along with its loc and its `MISSING_IMAGES.tsv` row. The card stays.
- Flo's Brew now uses the shared Creativity Unbound list, so Pinwheel and Walking Encyclopedia stay pickable after becoming Tokens.
- Page 2 of the sheet ("Ideas, ne pas implémenter encore") was not implemented.

## 21. Seels: Change Pending D

- [ ] Build and launch. No scene or `.pck` changes in this pass, so no re-export is needed.

**New status: Gloat X**
- [ ] **Gloat X**: if you take unblocked attack damage, gain X energy and draw X more cards next turn (Energy Next Turn + Draw Cards Next Turn). It triggers once and is then removed.
- [ ] Gloat that never triggers wears off when the enemy turn ends. Fully blocked hits, non-attack damage and self HP loss don't trigger it.
- [ ] The Gloat hover tip appears on Concede First Blow, Lure, Palm Strike, Play on Words and Smug Look.

**Cards**
- [ ] **Aggravating Demeanor**: whenever you apply Vulnerable (to an enemy), gain that much **Vigor next turn**, multiplied by the stacks: 2 copies = twice as much. Self-Vulnerable doesn't count. Upgraded: 0-cost.
- [ ] **Beast Form**: gain 6 (9) Strength. Still a Form Power, cost 3.
- [ ] **Belittle**: 7 damage ×3 (×4) to random enemies. After the attack, each enemy that lost HP loses 2 (3) Strength this turn, once per enemy even if hit several times. Vigor boosts the hits.
- [ ] **Big Target Sign**: X-cost, no longer multiplayer-only, hits ALL enemies. They lose 2X Strength this turn and you gain 4X Tainted (base game). Check the in-combat preview. Upgraded: Retain.
- [ ] **Concede First Blow**: Gloat 2 (3). Exhaust.
- [ ] **Final Showdown**: no more 10 Artifact. Apply 3 (5) Vulnerable, gain Strength + Demise equal to the enemy's Vulnerable, draw 3 (5).
- [ ] **Funny Dance**: now targets an enemy and applies X Vulnerable to it. Block X times now and next turn are unchanged.
- [ ] **High Reward**: hits 3 times if you lost HP this turn (glows gold). Check that HP loss from Blood/self-damage counts.
- [ ] **Illusion of Risk**: 0-cost. Gamble 2 (3), draw 2 (3), then return to your Hand costing 1 more this turn. Make sure the +1 survives the move back to the Hand and resets next turn.
- [ ] **Joke and Run**: 2-cost Power. Gain 1 (2) Dexterity, gain 2 energy, lose 3 Strength this turn.
- [ ] **Laugh It Off**: whenever you lose HP, add 1 (2) Slash(es) into your Hand.
- [ ] **Lure**: 2-cost (upgraded 1-cost). Gain 1 Intangible, Gloat 3. Exhaust. No more Retain upgrade.
- [ ] **Never Learn**: checks **Blood** > HP (glows gold when true). Upgraded: Retain.
- [ ] **Palm Strike**: deal 10, Gloat 1.
- [ ] **Play on Words**: 1-cost. Gloat 1 (2), apply 1 (2) Vulnerable to ALL enemies.
- [ ] **Questionable Strategy**: 2-cost. Fill your Hand with Wounds (preview shows how many), gain 20 (28) Block.
- [ ] **Savagery**: whenever you play an Attack, gain 2 Strength this turn. Upgraded: 0-cost.
- [ ] **Smug Look**: 1-cost (upgraded 0). Gloat 2, then this turn, every card played deals 2 to a random enemy. The "for 2 turns" upgrade is gone.
- [ ] **Strike First**: 0-cost (no longer X). Deal 5 (7). If the target intends to attack, gain 3 (4) Strength this turn. It glows gold if any enemy intends to attack.
- [ ] **Threatening Promise**: no more "repeat if you are Vulnerable". One Perfect Fit Slash (Slash+) per Vulnerable on the enemy.
- [ ] **Tornado Stance**: now 2-cost. The rest is unchanged.
- [ ] **Splash Armor**: multiplayer only (gone from solo rewards).
- [ ] **Untelegraph Attacks**: singleplayer only (gone from MP rewards).
- [ ] **Blood Bath**: also adds X Slashes into the Discard Pile. X is the Blood consumed (the upgrade's +1 only affects the Block).
- [ ] **Bloody Execution**: Blood Bend X, then add 2 Slashes (Slashes+) enchanted **Sharp X** to the Hand and 2 to the Draw Pile. If X = 0, the Slashes have no Sharp. It no longer deals damage and needs no target.
- [ ] **Reckless Charge**: Wounding. 9 (11) damage per Wound in your Hand, plus that many Slashes into the Discard Pile.
- [ ] **Pain Chock**: Wounding. 7 (9) damage to ALL, +3 (+4) per Wound in your Hand (the preview counts its own Wound). No more Replay upgrade.
- [ ] **Open Wounds**: Wounding, draw 1, **Replay 1 (2)**. Check that Replay shows in hand **and** in the card library/compendium, and survives save/load.
- [ ] **Break Continuity (Slal)**: the upgrade now gives Retain instead of Innate.

**Visuals**
- [ ] **Seels card frame** is now a deep, saturated gold (about `#d4ab17`; was `#c8a85a`, too gray, and before that `#f1c232`, too bright), and so are the small deck-list card icons. Check that it stands out against gray and isn't glaring. The shader numbers are estimated, so the in-game colour may be slightly off.
- [ ] **Gloat** power has no icon yet (added to `MISSING_IMAGES.tsv`). The new temporary Strength powers (Belittle, Big Target Sign, Joke and Run, Savagery, Strike First) use the wrapper's default display, like Humiliate.

**Decisions I made**
- Gloat = "if you take unblocked attack damage, gain X energy and draw X cards next turn" (confirmed). It triggers once, lasts through the enemy turn and then wears off.
- Aggravating Demeanor: stacks multiply the Vigor (confirmed). Following the Vigor rule (VigorNextTurn for hooks), the Vigor arrives as **Vigor next turn**, because Vulnerable can be applied mid-attack. Only Vulnerable applied to *other* creatures counts.
- Tainted = base-game TaintedPower (confirmed). Sharp = base-game Sharp enchantment (confirmed).
- Kept the current values the sheet doesn't mention: Joke and Run stays a Power, Final Showdown keeps 5 Vulnerable / 5 draw upgraded, Laugh It Off upgrade = 2 Slashes, Big Target Sign upgrade = Retain, Never Learn upgrade = Retain, Palm Strike upgrade = -1 cost, Threatening Promise upgrade = +1 Vulnerable / Slash+, Tornado Stance still upgrades the Slashes.
- Play on Words: the upgrade raises both Gloat and Vulnerable by 1, like the old version raised both of its values.
- Bloody Execution stays an Attack card (no type change in the sheet), but targets no one.
- Deleted the now-unused **Beast Form**, **Open Wounds** and **Illusion of Risk** powers, with their loc and their `MISSING_IMAGES.tsv` rows. The cards stay.
- Page 2 of the sheet ("Ideas, ne pas implémenter encore") was not implemented.

## Companions: Abby & Edge outside of combat

Shown for any player who owns the relic (Abby = Abby the Absol, Edge = Edge the Chao). Positions are constants at the top of `Visuals/CompanionVisuals.cs`; Edge's bobbing and proc time are exports in `scenes/companions/edge_chao.gd`.

**Edge**
- [ ] **Combat**: floats gently at Shion's top left, first Sonic Chao sprite (with his ponpon).
- [ ] **Edge the Chao procs** (Vigor spent): switches to the fourth sprite with a "!" in place of his ponpon for about 1.2 s, then goes back. Several procs in a row keep the "!" up.
- [ ] Edge disappears when Shion dies.
- [ ] **Merchant**: second sprite, flipped (looking away from Shion), "?" in place of the ponpon. The "?" itself must not be mirrored.
- [ ] **Rest site**: last sprite, heart in place of the ponpon, a bit left of and lower than his combat spot. Check he actually sits on the log, in all 3 acts.
- [ ] Edge still floats up and down at the merchant and the rest site.
- [ ] Pixel art stays crisp (no blur).

**Abby**
- [ ] **Merchant**: just in front of Shion, drawn over her legs.
- [ ] **Rest site**: lying by Shion's side, drawn over her lower body.
- [ ] **Multiplayer**: companions follow their owner, including the darker back row at the merchant and the mirrored rest site spots (2nd and 4th players).

## 22. Seels: Epochs

**Setup**
- [ ] Open the project in MegaDot so it imports the 16 new images in `images/timeline/seels/` (8 portraits + 8 `_packed` thumbnails), then re-export the pck.
- [ ] On the first main menu load, the log line `[Epochs] Validated N epochs: 0 problem(s)` shows no error (missing keys, art, or two epochs on the same slot).

**Unlocks** (each epoch appears on the timeline once Seels is unlocked)
- [ ] **Finally!**: play a run with Slal. Unlocks Seels (same epoch as before, so saves that already had Seels keep him). Column of Grand Strategy.
- [ ] **Bo-riiiing!**: beat Act 1 with Seels. Column of Shion's New Challenges.
- [ ] **Hold On...**: defeat 15 Elites with Seels. Column of Darv.
- [ ] **Wait For Me, Guys!**: beat Act 2 with Seels. Column of Life and Death.
- [ ] **Well, This Blows.**: beat Act 3 with Seels. Column of The Daily (7th row, the column scrolls).
- [ ] **Ragtag Pals**: defeat 15 Bosses with Seels. Column of Shion's If One Doesn't Cut it...
- [ ] **Condensed Might**: win a run as Seels holding the Red Chaos Emerald (solo or combo). Same column as Ragtag Pals.
- [ ] **Roll With The Punches**: win a run on Ascension 1 with Seels. A new column after If One Doesn't Cut it... (the base game's empty "The End" era, year 3,000).

**Visuals**
- [ ] The timeline thumbnails are center crops of the art. Check that none cuts off the important part (I made them automatically).
- [ ] Text effects: `(shake)` became `[shake]`, like the combat messages. Check "UNACCEPTABLY BORING" and "I love it." shake, and the jitter words jitter.
- [ ] The new "The End" column shows its icon, name and year, and the timeline line reaches it.

**Decisions I made**
- No epoch unlocks anything yet. Each one has a placeholder `unlockText` "TODO" in `epochs.json`. When you add Cards/Relics/Potions (3 of one kind) to an epoch, delete its `unlockText` line.
- Kept the class `SeelsUnlockEpoch` for Finally! (ID unchanged) so it doesn't re-lock Seels for testers.
- Chapter order follows the sheet's row order (Chapter # was empty).
- "(purple and yellow)we" is written as a purple "w" and a gold "e". "(azure)" uses `[aqua]`.
- Condensed Might = win as Seels with the Red Emerald (confirmed). Red is shared with the Ironclad, but only Seels' runs count.

## 23. Change Pending E (Seels, Spirit Burst, Cosmo cards, Frontflip and a Half, Blood)

- [ ] Build and launch. No scene, image or `.pck` changes in this pass, so no re-export is needed.

**Wounds**
- [ ] **Eye Opening Realization**: Wounding. ALL your Wounds (in every pile, at the time you play it) lose Unplayable and cost **1**. Wounds in your Hand get Swift 3 (4). A Wound created later is still Unplayable.
- [ ] **Jolting Pain**: same, with Adroit 7 (9).
- [ ] **Burning Pain**: same, but the Wounds cost **0**, and the ones in your Hand get Sown.
- [ ] Playing one of these after another sets the Wound cost again (Burning Pain then Jolting Pain = Wounds cost 1).
- [ ] Echoes of Pain copies keep the cost of the Wound they copy.

**Seels cards**
- [ ] **Big Numbers**: 4-cost (3). At the start of each turn, gain 2 energy (on top of your normal energy, not wiped by the reset). Erratic max cost +1. Two copies = 4 energy and +2. No more Gamble.
- [ ] **Funny Dance**: X-cost. Apply X Vulnerable, Gloat X. Exhaust. Upgraded: no Exhaust. Check the in-combat preview.
- [ ] **Body Strike**: Wounding (a Wound in your Hand first). 14 damage. If the enemy lost HP, 1 more Wound in your Discard Pile (just 1, no longer 1 per HP).
- [ ] **Open Wounds**: X-cost. Gain X energy, draw X (X+1) cards, add X Wounds to your Discard Pile. No more Wounding or Replay. Check the preview.
- [ ] **Bloody Execution**: is now a Skill.
- [ ] **Parry Attempt**: one Block gain of 6 + 4 × this card's cost (7 + 5×). Gain Blur equal to the cost. Check with Erratic costs (0-cost = 6 Block, no Blur).
- [ ] **Wink**: also applies Weak equal to this card's cost to ALL enemies (0 at base cost, so it needs Erratic).
- [ ] **Exsanguination**: 1-cost. Blood Bend X, deal X + X × Attacks played this turn (itself included) × this card's cost. Exhaust. Upgraded: no Exhaust. Example: 5 Blood, 2nd Attack of the turn, cost 1 = 5 + 5×2×1 = 15. Check the preview shows the Attack count and the damage.
- [ ] **Aggravating Demeanor**: when your Gloat triggers (you take unblocked attack damage), immediately gain Blur equal to the Gloat energy and 5 (8) Block. Two copies = 10 Block, same Blur. No more Vulnerable → Vigor. Upgrade is now +3 Block, not -1 cost.
- [ ] **Joke and Run**: Gloat 2. Gain 1 (2) Dexterity and 1 Blur. No more energy or Strength loss.
- [ ] **Gambler's Luck**: draws during your turn give 3 (5) × the card's cost as Block. The starting Hand draw doesn't count anymore. No more Draw on play.
- [ ] **Laugh it Off**: at the end of your turn, Gloat 1 (2). It adds to Gloat played during the turn.
- [ ] **Card Dealing**: the damage now happens first, then the draw and Gamble.
- [ ] **Hematoma**: discards ALL Status cards in your Hand (not just Wounds) and draws as many.
- [ ] **Live With The Pain**: 2-cost (1). Counts ALL your Wounds, Exhausted ones included, upgraded or not.
- [ ] **Summon Wrath**: 0-cost (no longer X). Lose HP equal to its cost, add 2 Slashes (Slashes+) to your Hand, then it costs 1 more this combat and is shuffled into your Draw Pile (not discarded). Play it several times in one combat: 0, 1, 2… HP.
- [ ] **Big Target Sign**: multiplayer-only again. It must not show up in single player rewards.
- [ ] **Sweat and Tears**: every 4 Attacks you play, gain 1 (2) Blood. Each copy is a separate power icon with its own countdown, like Orbit. Replays don't count.
- [ ] **Echoes of Pain**: 1-cost (0).
- [ ] **Massive Defend**: also gain 1 Blur.
- [ ] **Shed The Pain**: 2-cost (1). Exhausts ALL your Wounds (enchanted or not). Heals 1 HP per *enchanted* Wound Exhausted. Check the preview.

**Other characters**
- [ ] **Spirit Burst**: no more auto-play. While active, your Strikes and Energy cards cost 0, and every Energy card you play draws 1 card. The countdown and the No Block / No Heal at the end still work.
- [ ] Spirit Burst visuals: Strikes and Energy cards played during it still show the lightning and the Spirit Burst strike effect (it used to be on auto-played cards). Check it looks fine on played cards.
- [ ] **Frontflip and a Half** (Slal): is now a Skill.
- [ ] **Cosmo's Kindness / Determination / Guidance**: all three are Skills (Guidance was a Power) and Exhaust.

**Blood**
- [ ] **Unspent Blood carries over**: win a combat with some Blood, and you get it back at the start of your first turn of the next combat.
- [ ] Spent Blood (Blood Bend) doesn't carry over. 0 Blood at the end = 0 next combat.
- [ ] Save and quit between two combats, then continue: the Blood still comes back.
- [ ] **Red Fang**: the Blood you get back doesn't count again for its counter.
- [ ] **Multiplayer**: each player gets their own Blood back. No desync on the first turn.

**Decisions I made**
- Thorn Bracers already does "gain 1 Blood after you consumed your Blood" when you play a Blood Bend card. No change.
- "Make ALL your Wounds playable" = every Wound you have when you play the card, in every pile. Wounds created later stay Unplayable (confirmed).
- Exsanguination counts itself as an Attack played this turn (confirmed). Only the first play of a series counts (not replays), like Pinball Move.
- Gambler's Luck no longer draws on play (confirmed).
- Blood carry-over is on (confirmed). It's saved when you win, so it doesn't apply to losing a fight.
- Kept the current values the sheet doesn't mention: Body Strike upgrade = -1 cost, Laugh it Off upgrade = Gloat +1, Joke and Run upgrade = +1 Dexterity, Sweat and Tears upgrade = +1 Blood, Bloody Execution / Frontflip keep their costs and upgrades.
- Big Numbers: each copy gives 2 energy per turn.
- Aggravating Demeanor: the Block stacks, but the Blur is always the Gloat energy (not multiplied by copies).
- Card Dealing counts the enemies before the damage, so an enemy it kills still gives you a card.
- Summon Wrath is shuffled into a random spot of the Draw Pile.
- Parry Attempt gives the 6 Block and the extra Block as one Block gain, so Dexterity only applies once.
- Spirit Burst: X-cost Strikes or Energy cards aren't made free (that would break their X). Energy cards draw on every play, replays included.
- Deleted the unused **Live With The Pain+** and **Joke and Run** Strength-down powers, with their loc. Also deleted Spirit Burst's "tired" message (it was only for the auto-play cap).
- Page 2 "Ideas (ne pas implémenter encore)" was not implemented.

## Random Blast: flying icons

- [ ] While Random Blast is active, every card played (by anyone) throws a random buff/debuff icon out of Slal, spinning, towards the enemies (between straight ahead and ~35° up), until it leaves the screen.
- [ ] The Random Blast play itself doesn't throw one (same as the Confusion proc).
- [ ] Icons vary (any power of the game, including modded ones), and each player sees their own random icons (visual only, no desync).

## Team Blast intro

- [ ] Playing any Team Blast (vanilla, Colorless, Shion/Seels/Fry/Slal) first makes a gentle light burst out of every living player of the team, expanding and fading out.
- [ ] Light colors: blue for Silent / Defect / Slal, red for Ironclad / Fry / Shion, yellow for Regent / Seels / Necrobinder (other characters: soft white).
- [ ] 0.5s later the Dramatic Entrance full-screen effect plays, right as the lights finish fading, then the Team Blast resolves.
- [ ] Only plays once per Team Blast (not on replays), on every client, and is skipped with Instant fast mode.

## 24. Seels: Ancients & party interactions (+ Shion ↔ Seels)

**Setup**
- [ ] Re-export the .pck (ancients.json changed) and rebuild. Let MegaDot generate the `.uid` for the new `SeelsPartyDialogues.cs`.
- [ ] Note: the build currently fails on `Variables/PatchUpVar.cs(43)` (`DynamicVar._owner` is protected). The error was already on HEAD before this pass.

**Seels with ancients** (one-time dialogues show on Seels' 1st, 2nd, 5th, 8th, 11th… visit, like Shion's; repeating ones join the random pool once that visit is reached)
- [ ] Neow: first visit "come closer…" → "Wow, big fish!"; repeatables "rise… annoying mage", "Big oof…", "This time, for sure!"; one-time "It happened twice..." and "i kept the blood you collected…".
- [ ] Orobas: "Blonde thing!!" intro; repeatables (blood spells, "Ooh, the shinies!", marvelling narration).
- [ ] Pael: hemomancer intro with the mini-Pael narration; repeatables (dragon blood).
- [ ] Tezcatara: "chip off the old block" intro; repeatable "crimson lake"; one-time pyromancy line.
- [ ] Nonupeipe: "What is this stench?" intro; repeatables.
- [ ] Tanx: "SMELL OF A TRUE WARRIOR" intro; repeatables, including the playfight.
- [ ] Vakuu: "Imagine seeing someone already familiar…" intro; repeatable "pathetic"; one-time "I'm done taking your contracts" speech (7 lines, last one wavy).
- [ ] Darv: "[purple]punk[/purple]" intro; repeatables (steal from the Architect, "nice junk").
- [ ] Line speakers look right: narration lines sit on the side of whoever the sheet says (Tezcatara's cackle on Tezcatara's side, Seels' narrations on Seels').

**Seels party dialogues at Neow (multiplayer)**
- [ ] Ironclad, Silent, Defect, Regent, Necrobinder: the first one-time dialogue plays first, then the repeatables join. Necrobinder's 2nd one-time dialogue ("Always amazing how friendship…") only shows once the first one has been seen.
- [ ] Silent's "bonks Seels' head" and Defect's "Loading 'Dreamer Manifest'…" lines show on the partner's side, with the partner's icon and colour.
- [ ] STS1 (Ironclad + Silent + Defect): "Hell, yeah! NOW, it's a party!"
- [ ] STS2 (Regent + Necrobinder): Regent opens, Necrobinder says "Hard pass.", and the right speaker shows on every line.
- [ ] Any Dreamer (Slal / Fry / Shion): the 3 repeatable lines.
- [ ] Seels + Seels: the player/partner lines alternate correctly.
- [ ] Seels + Shion: Shion opens ("Oh, damn!…"), then the postcard shout shakes.

**Shion party dialogues with Seels (new group)**
- [ ] Shion + Seels: Seels opens with "Hey, girl!"; repeatables "Race ya to the top!", "good company… folly", "insane bloodlust", "came home more often", "[gold]he[/gold] nags me".
- [ ] The second one-time dialogue ("Tsk.... this is gonna take some time") only shows after the first one has been seen, and ends on Shion's italic "(side-eye)".
- [ ] Shion's old Dreamers group still shows with Seels too (both groups are in the random pool).

**Decisions I made**
- Default visit spacing for one-time ancient dialogues (confirmed). "It happened twice..." shows on Seels' 8th Neow visit.
- Button labels the sheet doesn't give are contextual (confirmed): Approach, Rejoice, Reconsider, Answer, Show off, Greet, Playfight, Stay silent, Listen. Everything else is "Continue". Party dialogues use the existing "Continue".
- Tag mapping: (wavey) → [sine], (shake) → [jitter], (italic) → [i], (purple)/(red) → same colour, (yellow) → [gold] (there's no yellow tag). Narration uses the same small italic style as Shion's. All of Pael's lines use [thinky_dots], like his other lines.
- Typo fixes: "trinks" → "trinkets", "vigoriously" → "vigorously", "TRANSDIMENSONAL" → "TRANSDIMENSIONAL", "welp" → "whelp", and added a period to Nonupeipe's "…reward might. Come.".
- The sheet has no Architect lines and no "other modded character" group for Seels, so the Architect TODO placeholders stay and nothing was added for modded characters.

## 25. Change Pending F (Seels rework, Maim, Slal bits)

**Setup**
- [ ] Rebuild, re-export the .pck (new/changed card portraits) and let MegaDot generate the `.uid` files for: `SeelsMutilate.cs`, `MaimHelper.cs`, `MaimDescriptionPatch.cs`, `MaimSingleton.cs`, `BurningPain.cs`, `EchoesOfPain.cs`, `ScarletShadow.cs`, `NeverLearnStrength.cs`, plus the `.import` for `seels_mutilate.png`.

**Maim X (new keyword)**
- [ ] Cards with Maim show "Maim X." at the top of their text, under Wounding/Retain lines, with a hover tip.
- [ ] Every hit that makes an enemy lose HP: that enemy loses X Strength this turn (shown as a "Maim" debuff) and you gain X Blood. Belittle 3 hits on enemies with no Block = 3 triggers.
- [ ] Blocked hits (no HP lost) don't trigger it. A hit that kills still gives the Blood.
- [ ] Non-attack HP loss counts: Steal Blood and Big Target Sign ("ALL enemies lose 2 HP") trigger Maim per enemy.
- [ ] Maim added to a card (Go Crazy, Steal Blood) shows in green and stacks with the card's own Maim. Copies of that card keep it.

**Blood Bend on replays**
- [ ] A replayed Blood Bend card (Echoes of Pain, Tornado Stance's Replay, etc.) reuses the X of its first play, doesn't consume Blood gained in between, heals X again and triggers Burning Pain / Splash Armor / Recall Blood / Thorn Bracers again.

**Seels cards**
- [ ] **Mutilate** (new, Basic, 3 cost): Maim 2, deal 27 damage, Gloat 1. Upgraded: 33 damage, Gloat 2. It's in the starter deck (10 cards now).
- [ ] **Scarlet Shadow**: after playing it, at the end of combat you Blood Bend (heal), so that Blood isn't carried over to the next fight.
- [ ] **Exsanguination**: Blood Bend X, deal 8 + 5X damage, doubled against a Vulnerable enemy. The aimed damage preview shows the doubling. Exhaust (upgrade: no Exhaust).
- [ ] **Bloody Execution**: now an Attack. Maim 2, 12 damage + 4 per Vulnerable on the target (upgrade 15 / 5). The aimed preview includes the bonus.
- [ ] **Funny Dance**: 2X Vulnerable to ALL enemies, Gloat X.
- [ ] **Body Strike**: Maim 1 added.
- [ ] **Summon Wrath**: lose 2 HP, put 2 random Attacks from Draw Pile into Hand (upgraded: upgrades them), HP loss +1 each play this combat. It now goes to the Discard Pile and its cost stays 0.
- [ ] **Ultra Kill**, **Strike First**: Maim 3 / Maim 1 added.
- [ ] **Burning Pain**: now a 2-cost Power. Blood Bending with 2+ Blood gives 2 (3) Strength.
- [ ] **Echoes of Pain**: the next card with Maim is played one extra time (High Reward counts even without the HP-loss condition). Exhaust. 1 cost (0 upgraded).
- [ ] **Go Crazy**: adds Maim 1 to ALL your Slashes (not the Exhausted ones).
- [ ] **Never Learn**: Max HP check first, then Blood Bend X, gain X Strength this turn (with preview).
- [ ] **Scratch**: 1 damage, +2 per play (upgraded 2 / +3).
- [ ] **Steal Blood**: Maim 2, enemy loses 2 HP; if it did, choose an Attack in Hand to get Maim 1 + Upgrade (upgraded: ALL Attacks in Hand, no choice).
- [ ] **High Reward**: if you lost HP this turn, hits 3 times with Maim 3. Otherwise no Maim.
- [ ] **Big Target Sign**: Maim 2, ALL enemies lose 2 HP (also at X = 0), gain 4X Tainted.
- [ ] **Copy Kitty**: 2 cost (1 upgraded). Plays a copy of every card the ally played this turn (in order, replays not counted), and the copies are Exhausted.
- [ ] **Toss A Coin** (multiplayer): the targeted ally gets their own selection screen, picks any number of cards to Gamble (0 allowed), then draws 1. Upgrade: Retain. **Check for desyncs / soft-locks here: it's another player choosing during Seels' card.**
- [ ] **Brutal Teachings**: now an Attack. Maim 2, 20 damage, +10 damage each play this combat, Gloat 2.
- [ ] **Tornado Stance**: now Ancient (new tall portrait), Retain. Adds Replay to Slashes + Vulnerable per Slash. At the start of each turn while in Hand, adds 1 (2) Slash into the Discard Pile.
- [ ] **Splash Armor**: X Block twice + 1 (2) Blur to ALL players.
- [ ] **Savagery**: upgrade is now 3 Strength instead of 0 cost.
- [ ] **Show Off**: also triggers when a Wound is Exhausted.
- [ ] **Weird Flex**: whenever you play a Wound, gain 1 (2) Strength and 1 (2) Dexterity (permanent).
- [ ] **Invigorating Pain**: played Wounds are Exhausted, give 3 (5) Vigor and draw 1.
- [ ] **Hematoma**: plays ALL Status cards in Hand (Wounds/Burns included, even Unplayable ones), then draws that many. The Wounds go back to being Unplayable afterwards.
- [ ] **Combo Meter**: now a 1-cost Ethereal Skill (0 upgraded). Stacks the Combo Meter power, then goes back into the Draw Pile.
- [ ] **Shed The Pain**: Blood (instead of Heal) per enchanted Wound, then Gloat 2.
- [ ] **Blood Punch**: Maim 1, +5 damage per play, goes into the Draw Pile (on top when upgraded).
- [ ] **Blood Cage**: now a Skill. Blood Bend X, 4 Block X+1 times, X (X+1) Vulnerable.
- [ ] **Blood Prison**: now a Skill that still deals 14 (20) normal damage to ALL enemies + X (X+1) Vulnerable (twice upgraded).
- [ ] **Blood Bath**: 6 Block X (X+1) times + 2 Blur, no more Slashes.
- [ ] **Gambling Addiction**: now 0-cost Rare (normal portrait). Ethereal, gain 1 energy, lose 3 (1) HP. Every Gamble pulls it from Draw/Discard into your Hand (never from the Exhaust Pile). When it's Exhausted (Ethereal included), deals 5 x Gambles this combat to ALL enemies.
- [ ] **Belittle**: Maim 2 (3), 7 damage x3 (x4), no more Strength part.
- [ ] **Recall Blood**: 2 cost (1 upgraded).
- [ ] **Pin Them Down**: Gloat 2, 1 Inky Slash into Hand + 2 per energy cost into Draw Pile (Slash+ when upgraded). Try it with an Erratic cost.
- [ ] **Spectacular Break-In**: Wounding, 1 Glass 2 Slash (Slash+) into Hand per Wound in Hand (counts the new Wound).

**Other**
- [ ] **Sarcophagus Form** (Slal): Confusion you apply to a Weak enemy gets +6 (+9). It shows in card previews and can't loop.
- [ ] **Slime Potion**: Transform any number of Hand cards into Slimed (0 allowed), gain 6 Free Status.
- [ ] **Thorn Bracelet**: after a card that Blood Bent finishes resolving, lose 1 HP (which gives 1 Blood back).
- [ ] **Fresh Lemonade**: Gamble any number, draw that many, heal per energy cost drawn.
- [ ] **Megaphone**: every Gloat applied to you (cards, Laugh It Off...) applies 1 Vulnerable to ALL enemies.
- [ ] **Lottery Ticket**: every play of an Erratic card gives 1 energy (no more start-of-combat choice).

**Thorn Bracelet / Thorn Bracers swap**
- [ ] Seels starts with Thorn Bracelet: lose HP → 2 Blood, each Blood Bend card → +1 Blood after consuming.
- [ ] Upgrading it (Touch of Orobas) gives Thorn Bracers: lose 1 HP after each Blood Bend card resolves, lose HP → 1 Blood.

**Visuals**
- [ ] Mutilate portrait (Seras punch crop) looks right, small + big.
- [ ] Tornado Stance tall Ancient crop (face centered), Gambling Addiction recropped to the normal format.
- [ ] New powers without icons (Burning Pain, Echoes of Pain, Scarlet Shadow) added to MISSING_IMAGES.tsv. Removed rows for the deleted Brutal Teachings / Gambling Addiction / Steal Blood powers.

**Decisions I made**
- Maim triggers once per hit (confirmed). Blood Bend replays reuse X and count as full Blood Bends (confirmed). Page 3 skipped (confirmed). Gambling Addiction upgrade = lose 1 HP (confirmed). Mutilate added to the starter deck (confirmed). Blood Prison deals normal damage as a Skill (confirmed). Summon Wrath drops the cost increase and the return into the Draw Pile (confirmed). Toss A Coin: the ally chooses (confirmed).
- The "Maim X." line is always at the top of the card. On Blood Punch it shows before "Lose 1 HP" (the sheet has it after).
- High Reward always shows the Maim hover tip, but its Maim only applies while it's played with the HP-loss condition.
- Kept the current values the sheet doesn't give: Echoes of Pain keeps Exhaust; Go Crazy keeps 2 cost and has no upgrade (flagged `//todo : upgrade not specified`); Bloody Execution / Brutal Teachings keep their costs; Blood Cage keeps the X+1 Vulnerable upgrade; Splash Armor/Combo Meter keep their stacking powers.
- Scarlet Shadow's end-of-combat Blood Bend happens before Blood carry-over is saved, so that Blood is healed, not carried.
- Exsanguination's x2 and Bloody Execution's Vulnerable bonus are damage modifiers, so they show in the aimed preview and stack with Vulnerable's own 50%.
- Hematoma lifts Unplayable only for the forced play. Invigorating Pain sends played Wounds to the Exhaust Pile.
- Thorn Bracers (upgraded Thorn Bracelet) doesn't get the new HP loss.
- Lottery Ticket and Thorn Bracelet trigger on every play (replays included), like the Spirit Burst decision.
- Sarcophagus Form is an additive bonus to Confusion applied (no second application, so no infinite loop).
- Deleted the now-unused powers with their loc: Brutal Teachings, Brutal Teachings Dexterity, Gambling Addiction, Steal Blood, Big Target Sign Strength Down, Weird Flex Strength. Belittle Strength Down was renamed to Maim Strength Down.
- Removed `GambleRandomly` (Toss A Coin was its only user) and added `GambleAnyNumber`.

## Character naming: "Name, the Class"

- [ ] Character select shows Shion, the Bruiser / Slal, the Goofball / Seels, the Reckless / Fry, the Commander.
- [ ] Team-Up lines read "Team-Up: Bruiser / Goofball / Reckless / Commander".
- [ ] Colorful Philosophers offers "Bruiser / Goofball / Reckless / Commander cards" (unchanged).
- [ ] Orobas's Sea Glass for one of our characters says "See 15 cards from The Bruiser" (etc.), and still uses its custom title (Tough Glass...).
- [ ] Custom-run card modifiers are "Bruiser Cards", "Goofball Cards", "Reckless Cards", "Commander Cards".
- [ ] Timeline story columns are titled Bruiser / Goofball / Reckless / Commander. Epoch conditions say "with the Bruiser" etc.; unlock pop-ups use the full name.
- [ ] Shion Berserk Form says "random Bruiser and Colorless Attacks".
- [ ] Run history death text and singleplayer power owner names show the full name ("Shion, the Bruiser was consumed by...").
- [ ] Ancient and other dialogue text is unchanged.

**Decisions I made**
- The run history can't show only the first name without code: the game uses the same `title` key for character select and run history. It shows the full name.
- Sea Glass names a character from `title`, so a small patch (`SeaGlassClassNamePatch`) swaps in `SEA_GLASS.(Character).character` from relics.json ("The Bruiser", matching the base game's "The Ironclad").
- Epoch conditions follow the base game's "with the [red]Ironclad[/red]" style. Slal's epoch name color changed from gold to aqua to match his other text.

## Mutilate trashed

- [ ] Seels starts with 9 cards: 4 Strike, 4 Defend, Blood Cage. No Mutilate.
- [ ] Mutilate never shows up in card rewards, shops or random card generation.
- [ ] Maim still works on every other Maim card and its debuff is still titled "Maim" (the power keeps Mutilate as its internal source card).

**Decisions I made**
- Trashed, not deleted (confirmed): class, loc and portraits are kept, moved to the Token pool like Anchor Throw.
- Starter deck goes down to 9 cards, nothing replaces it (confirmed).

## 26. Change Pending G (Seels numbers & Gloat pass, Slal bits)

**Setup**
- [ ] Rebuild, re-export the .pck and let MegaDot regenerate the `.import` files for the renamed `seels_running_jokester.png` (normal + `big/`). `SeelsRunningJokester.cs.uid` keeps the old uid.

**Seels**
- [ ] Gambling Addiction and Belittle already matched the sheet, so nothing changed.
- [ ] Exsanguination: 1 cost. Blood Bend X. Deal 4 + 3X damage, doubled against Vulnerable. Exhaust (upgrade removes Exhaust). The in-combat preview matches.
- [ ] Blood Cage: Skill. Blood Bend X. Gain 4 Block **once** (no longer X+1 times). Apply X Vulnerable (X+1 upgraded). The preview only shows the Vulnerable amount now.
- [ ] Never Learn: 3 cost. Gains 4 Max HP if Blood > HP, then Blood Bend X and gain X **permanent** Strength (it stays at end of turn). Exhaust, Retain when upgraded.
- [ ] Bloody Execution: 3 cost. Maim 2. 20 damage + 3 per Vulnerable (upgraded: 25 + 4).
- [ ] Body Strike: Wounding. 14 damage. Gloat 1. No Maim and no extra Wound in the Discard Pile any more. Upgrade still -1 cost.
- [ ] Steal Blood: Maim 2. The enemy loses 2 HP, then **always** (even if blocked or the HP loss is prevented) a random Attack in Hand gets Maim 1 and is upgraded, with no selection screen. Upgraded: ALL Attacks in Hand.
- [ ] Running Joke is now "Running Jokester" (class/ID renamed, portrait still shows). Draws until a non-Attack, applies that much Vulnerable, then Gloat 1. Slal's Running Joke is unchanged.
- [ ] Spectacular Break-in: Wounding. Adds 1 Glass 2 Slash (Slash+) to Hand, then 1 more **on top of the Draw Pile** for each Wound in Hand. The preview shows the Draw Pile count.
- [ ] Improvised Acupuncture: starts at lose 2 HP / draw 2 (upgraded: lose 1 HP / draw 2). Still +1 HP loss each play this combat.
- [ ] Blood Mixing: 2 cost. Per enemy: gain 1 Max HP, then lose 1 HP. ALL enemies lose 1 HP and 1 Strength. Exhaust, Innate when upgraded. The preview shows the Max HP and HP totals.
- [ ] Scratch: 8 damage, all Scratches +1 (upgraded: 11, +2). Copies still go into the Draw Pile, and buffs survive downgrade.
- [ ] Concede First Blow: 1 cost. Innate. Gloat 3. Exhaust. Upgrade adds Retain (no longer +1 Gloat).
- [ ] Smug Look and Pin Them Down: Gloat 1.
- [ ] Brutal Teachings: no Gloat any more (text, hover tip and effect).

**Slal**
- [ ] Pinball Move: Slal plays her attack animation, flies spinning to the top of the screen, then for each hit she bounces off a screen edge (not before the first hit) and slams into that hit's random enemy (blunt VFX + small shake). She flies back home at the end. Check with 0 hits (nothing happens), 1 hit, many hits, a target dying mid-sequence, and fast mode.
- [ ] Slime Form: 2 cost (1 upgraded).

**Decisions I made**
- Never Learn's Strength is permanent (confirmed). The now-unused `NeverLearnStrength` power and its loc are deleted.
- Steal Blood: no "if it did" condition, and the upgrade still hits ALL Attacks (confirmed). Picks use `CombatCardSelection` RNG. The unused selection prompt loc is removed.
- Improvised Acupuncture upgrade = starts at 1 HP loss **and** keeps the +1 draw (confirmed).
- Pinball Move: Slal is the ball (confirmed). Each hit's target is read through a `WithHitVfxNode` callback that adds no node.
- "Joke" > "Jokester" read as renaming Seels' card to "Running Jokester", so it no longer shares Slal's card name. Gloat 1 goes at the end of the text.
- Kept the current values the sheet doesn't give: Blood Cage keeps the X+1 Vulnerable upgrade, Body Strike keeps -1 cost, Spectacular Break-in upgrades its Slashes, Scratch keeps 0 cost, Blood Mixing keeps Innate on upgrade.
- The "Ideas (ne pas implémenter encore)" rows were skipped.

## Character select transitions

Start a run with each character (normal speed, not Instant fast mode) and watch the wipe into the run. Also check multiplayer, Custom Run and Daily, which use the same transition.
- [ ] Shion: punch impact on the left (flash, shockwave, impact frame, cracks, shake), then on the right, a short beat, then three dragon claw gashes sweep right → left and rip open until the screen is black.
- [ ] Slal: azure blue slime pours from the top with round drips, drags the screen down, and leaves darkness behind it.
- [ ] Seels: 12 slashes from all directions, each with a quick white blade streak, lay black strokes over the screen (later ones wider). Each slash bleeds 3 black droplets that run down, until everything is covered.
- [ ] Fry: a blurry hand shadow sharpens as it lands, grabs and shoves the screen back, crumples it into its fist, then pulls away downward.
- [ ] Each one ends fully black, with no flash of the old screen before the run fades in.
- [ ] The transition shows the character select screen as you left it (UI, panels, character art), not just the blurred backdrop behind it.
- [ ] Sounds: Shion plays Punch Construct's double punch, Slal plays Slimed Berserker's slime, Seels plays the Silent wipe, Fry plays Osty's attack. Check that each one fits the 0.8s transition and isn't too loud next to the music.
- [ ] A vanilla character's transition still looks and sounds the same.

**Decisions I made**
- Hooked up through BaseLib's `CustomCharacterSelectTransitionPath`, with one shader material per character in `ShionTheBruiser/materials/transitions/`. The effects are procedural shaders (`ShionTheBruiser/shaders/transitions/`), so they need no art.
- The game plays the transition in a fixed 0.8s and fades its own black overlay in on top (quadratic ease-in), so the effects are front-loaded. Phase timings are shader uniforms if they need retuning.
- Godot copies the screen only once per frame, for the first shader that reads it, and the menus' blurred backdrops read it first. `Patches/CharacterTransitionScreenCapturePatch.cs` adds a `BackBufferCopy` right before the transition rect, visible only during our fade-outs, so the transition captures the full current screen.
- Sounds: vanilla only has `wipe_ironclad` and `wipe_silent` (Defect, Necrobinder and Regent all reuse Ironclad's), so the old placeholder `wipe_defect` and `wipe_regent` played nothing. Seels gets Silent's. The others use enemy/companion sounds that match their effect better: Punch Construct double punch (Shion), Slimed Berserker slime (Slal), Osty attack (Fry).

## Character select skin

Open the character select screen (singleplayer, then multiplayer) and click through every character, then do it again with a gamepad.
- [ ] Shion, Slal, Seels and Fry: the info panel sits on a plain semi-transparent dark backing with rounded corners. The name is white with a black outline (no checkered plate), and "THE BRUISER" / "THE GOOFBALL" / "THE RECKLESS" / "THE COMMANDER" sits above it in gold on a dark chip. It's easy to read.
- [ ] The name is just the first name ("Shion", not "Shion, the Bruiser"). Check it also reads right elsewhere: compendium, run history, multiplayer lobby, Sea Glass (still "The Bruiser").
- [ ] HP and Gold sit in a column at the right of the name (HP on top), on black chips with a gold line, centred on the name area. They don't overlap the name or the class name, and there's a small gap before the description.
- [ ] The starting relic icon has no badge behind it and is vertically centred on its name + description, with faint gold lines above and below its row.
- [ ] Shion shows 6 playstyle coins (Berserk, Galvanised, Defensive, Dragon, Energy, Critical) and Slal 4 (Slimy, Memory, Weak, Forms), with the right icons, in rows of 3. Seels and Fry show none yet.
- [ ] Under the relic row, the backing narrows to the width of the coin grid, and neither the coins nor the backing reach the ascension selector or its text.
- [ ] Hovering a coin highlights it and shows a tooltip above the coin grid (gold title, thin line, then the description). It goes away when the mouse leaves, and never covers the ascension selector or the character buttons.
- [ ] The frame fits the panel for every character (long descriptions and the coin row included) and doesn't cover the character buttons at the bottom.
- [ ] Gamepad: up from any character button goes to the first coin of the bottom row, up/down moves between rows, left/right runs through the coins with the tooltip following, down from the bottom row goes back to the selected character. Pressing confirm on a coin embarks normally and doesn't leave focus stuck.
- [ ] After pressing Embark in multiplayer (waiting for others), the coins can't be focused or hovered. Unready brings them back.
- [ ] A locked character keeps the frame and plate but shows no class name and no coins.
- [ ] Switching to a vanilla character or Random gives back the vanilla panel exactly (gold name, fuzzy dark backdrop, HP/Gold row, relic icon position). Back out and re-enter the screen: still clean.
- [ ] The character buttons and the banner at the bottom are unchanged.

**Decisions I made**
- Built on the D mockup, then toned down: the red checkered frame became a plain semi-transparent backing, and the checkered name plate, tooltip title and relic badge were dropped. The class name in D was dark text straight on the gold checkers, so it now sits on a dark chip in gold text, for contrast.
- Everything is drawn in code on top of the vanilla panel (`Patches/CharacterSelectSkinPatch.cs`) and undone on the next selection, so no art is needed.
- Uses the game's own fonts. The pixel font from the mockup (Silkscreen) isn't bundled; ask if you want it.
- The tooltip is our own (styled like the mockup), not the game's hover tip.
- New strings: `(character).className`, `(character).playstyle.(KEY).title/description` in characters.json, `SHIONTHEBRUISER-CHARACTER_SELECT.playstyles` in main_menu_ui.json. `title` and `titleObject` are now just the first name. Strings that only name the class ("Bruiser Cards", Sea Glass) and the epoch unlock texts that spell out "Shion, the Bruiser" were left as they are.
- Seels and Fry get the skin but no playstyle row until their playstyles are given (`Playstyles` in their character class).

## 27. Change Pending H (Seels card pass, Go Crazy, Gamble tag, Slal Slime cards)

**Setup**
- [ ] Rebuild, re-export the .pck (cards.json and powers.json changed) and let MegaDot generate the `.uid` files for `SeelsFinalRush.cs`, `GoCrazyPatches.cs`, `BeastForm.cs`, `GoCrazy.cs` and `NeverLearn.cs`. `BeastFormStrength.cs.uid` is the old `SavageryStrength` uid, renamed.

**Seels**
- [ ] Beast Form: 3 cost Power, Ethereal. Whenever you play an Attack, gain 2 (3) Strength this turn (the Strength wears off at end of turn).
- [ ] Savagery: 2 cost. The first time (2 times upgraded) you play an Attack each turn, a random card in your Hand becomes free this turn. The power's number counts down the uses left this turn and refills next turn. It picks cards that cost something first (not X-cost); with an empty Hand nothing happens but the use is spent.
- [ ] Blind Assault: 2 cost (1 upgraded). Makes plain Corrupted Slashes (no longer Slashes+ when upgraded).
- [ ] Blood Bath: Blood Bend X, gain 6X Block (6 + 6X upgraded) in **one** gain, so Dexterity applies once. Gain 2 Blur. Check the in-combat preview matches.
- [ ] Blood Cage: now Exhausts.
- [ ] Blood Prison: Blood Bend X. Gain 4 Block and X (X+1) Plating. Apply X (X+1) Vulnerable to ALL enemies. Exhaust. Plating gives Block at end of turn and goes down by 1 each turn.
- [ ] Blood Punch: Lose 3 (2) HP. Deal 7 damage, +3 for each time you lost HP this combat (this card's own HP loss counts). Goes back into the Draw Pile at a random spot. Preview damage = what it deals. Check with Buffer/Intangible blocking the HP loss.
- [ ] Burning Pain: Uncommon Skill, 2 cost (1 upgraded), Wounding. The next Blood Bend X gives X Strength and uses the charge, even with 0 Blood. Two copies = next 2 Blood Bends.
- [ ] Combo Meter: upgrade now draws 1 card (cost stays 1).
- [ ] Final Rush (new Rare, 2 cost): 2 damage to a random enemy per Slash in the Exhaust Pile, then adds Finishing Explosion to your Hand. Exhaust (upgrade removes Exhaust). Shows up in rewards; has no art (listed in MISSING_IMAGES).
- [ ] Finishing Explosion: now a 0-cost token (not in rewards). 4 damage to ALL enemies + 2 (4 upgraded) per Slash in the Exhaust Pile. Exhaust.
- [ ] Gambling Addiction: 1-cost Event card (no longer in rewards), Exhaust, Eternal, no upgrade. Deals damage = the energy it was played for (0 if free) to a random enemy, once per Erratic card you have. If it's in your Hand at end of turn, Gamble your whole Hand, Gambling Addiction included. Try two copies in Hand.
- [ ] Go Crazy: Ancient 3-cost Power (Innate upgraded). Once per turn, a card you can't afford is playable: you spend all your energy and lose HP equal to the missing energy. Check: the card glows as playable, the counter goes to 0 after one use and refills next turn, X-cost cards and star costs aren't affected, two copies give 2 uses, and it works in multiplayer for the right player.
- [ ] Magical Overload: enchanted Slashes created by Blind Assault, Press the Attack, Pin Them Down, Spectacular Break-in and Threatening Promise now count as modified cards (they didn't before).
- [ ] Never Learn: 3 cost Power (Retain upgraded). When Gloat's energy arrives at the start of your turn, gain that much Strength (×2 with two copies). No longer Blood Bends or gives Max HP.
- [ ] Private Joke: wording now "deal 3 damage to a random enemy".
- [ ] Scarlet Shadow: Double (Triple) your Blood, no Blood Bend on play. Still Blood Bends at end of combat and Exhausts. Preview shows the Blood gained.
- [ ] Sweat and Tears: Whenever you Blood Bend (even with 0 Blood, and replays count), gain 1 (2) energy. Copies stack into one power now.
- [ ] Tornado Stance: Rare (no longer Ancient).
- [ ] U-Turn: also discards drawn X-cost cards and Unplayable cards (Curses, Statuses), like Scrape.
- [ ] Blood Bend + Chemical X: Blood Bend X gets +2 (Blood Bath, Blood Cage, Blood Prison, etc. and their previews), and Burning Pain counts it too. The heal stays at the Blood actually consumed. Chemical X doesn't flash for these.
- [ ] Gamble tag added to Card Dealing, Wink, Cliff Dropper, Dice Blessing, Excited Wait, Illusion of Risk and Toss A Coin (nothing uses it yet).
- [ ] Big Numbers: the power's number now shows the highest cost an Erratic card can reach (3 + stacks).

**Slal**
- [ ] Slime Hammer: Very Slimy. 10 damage + 2 per Slimy card you have. Exhaust (upgrade removes Exhaust instead of raising the bonus).
- [ ] Slime Form: whenever you play a Slimy or Very Slimy card, gain 4 Block (no longer on creating Statuses). Cost unchanged (2, 1 upgraded).

**Decisions I made**
- Finishing Explosion upgrade = per-Slash bonus 2 → 4; Gambling Addiction damage = its own cost per Erratic card; Go Crazy HP = missing energy; Burning Pain charge is used up even at 0 Blood (all confirmed).
- Savagery's old effect moved to Beast Form: the power is now `BeastForm`, its temporary Strength `BeastFormStrength` (renamed from `SavageryStrength`, loc key renamed too). `Savagery` is the new free-card power.
- Kept current values the sheet doesn't give: Burning Pain stays 2 cost, Savagery upgrade +1 trigger, Sweat and Tears upgrade +1 energy, Never Learn 3 cost with Retain upgrade, Scarlet Shadow 0 cost, Slime Hammer 2 cost, Blood Prison 0 cost.
- Blind Assault: the sheet's upgrade "1-cost" replaces the old Slashes+ upgrade.
- Blood Prison: X+1 applies to both Plating and Vulnerable. It no longer deals damage.
- Gambling Addiction: Gambles itself too, so it keeps coming back on top of your Draw Pile (Erratic). Damage ignores Strength. `//todo : upgrade not specified`, so it can't be upgraded.
- Go Crazy is done with two Harmony patches (`GoCrazyPatches.cs`): one makes the card affordable, the other notes the missing energy before it's spent; the power takes the HP once the energy is spent.
- Never Learn's Strength comes at the start of your turn, together with Gloat's energy (not when Gloat triggers).
- Cursed Dice doesn't exist yet, so only the tag was added.
- New power icons not made: Beast Form, Savagery (new effect), Go Crazy, Never Learn added/updated in MISSING_IMAGES.tsv, plus the Final Rush portrait.
- The "Ideas (ne pas implémenter encore)" rows were skipped.

## 28. Star Rod (Shion's Tanx relic)
- [ ] Tanx offers Star Rod to Shion about 3 times in 10, in place of one of his 3 weapons. Shows in the Relic Collection and the `ancient` console command.
- [ ] Icon, outline and big icon look right (made from star_rod.png: trimmed, fitted to 256×256, white silhouette outline).
- [ ] Galvanised Attacks (Energy Ball, Energy Jolt, Energy Wave, Energy Volley, Flood, Break Down) apply one random effect after resolving: 1 Weak, 1 Vulnerable, 6 Confusion, 6 Doom or 3 Poison. One roll per play, given to every enemy the Attack hit that's still alive.
- [ ] Doesn't trigger on non-Galvanised plays, under Spirit Break / Defensive, or from Energy Strike ("if not Galvanised"). Fell Dragon makes it always trigger.
- [ ] Shield Breaker replays each roll separately when Galvanised.
- [ ] Confusion from Star Rod isn't boosted by Slal's Random (no card source).
- [ ] MP: no desync when it triggers (roll uses the Niche RNG, only in AfterCardPlayed).

**Decisions I made**
- "Galvanised Attack" = an Attack whose own Galvanised effect triggered on that play. Shield Breaker's Galvanised 9 doesn't make every Attack count. Cards now pass themselves to `ShionMechanicsHelper.TriggerGalvanised(card, threshold)` so the relic knows.
- Effects are applied to the enemies the Attack hit, after it resolves (so the debuff doesn't boost that Attack's own damage).

## 29. Relic List pass (missing relics + flavour texts)
- [ ] Rebuild and re-export the pck (new relics + relics.json changes).
- [ ] Cursed Dice: grant it with the console. Gambling Addiction is added to your Deck when you pick it up.
- [ ] Cursed Dice: every combat card reward shows 1 extra card, a Gamble card from Seels' pool (Wink, Card Dealing, Dice Blessing...), and it doesn't repeat a card already in the reward. Also works when a non-Seels character holds it. No extra card on non-combat rewards (events, shops).
- [ ] Whimsical Hat: grant it with the console. 2 Dazed are shuffled into your Draw Pile at the start of combat.
- [ ] Whimsical Hat: at the end of your turn, a random Ethereal card in your Hand is played for free. Nothing happens if there isn't one. Dazed (Unplayable) is never picked.
- [ ] MP: no desync from Whimsical Hat's pick (Shuffle RNG, end-of-turn only) or Cursed Dice's rewards.
- [ ] Neither relic drops from chests, shops or elites (Event rarity, EventRelicPool). Both show in the Relic Collection.
- [ ] Flavour texts now show for every Slal and Seels relic (Creative Spark through Crystal Garland). Creative Spark's flavour is no longer a copy of its effect.
- [ ] Both new relics use the placeholder icon (rows added to MISSING_IMAGES.tsv).

**Decisions I made**
- "The Gambler" event doesn't exist in the mod or the base game, so Cursed Dice is in the event pool and can't be found yet. Same for Whimsical Hat, which has no source listed (both confirmed).
- Whimsical Hat's autoplay is free, like Stampede (confirmed). "Daze" = the base game's Dazed.
- Cursed Dice's extra card follows Lasting Candy, but on every combat reward: Common/Uncommon/Rare Seels cards with the Gamble tag, using the reward's normal rarity odds (confirmed).
- Flavour texts were copied as written, except "suprisingly" → "surprisingly" (Genie's Advice) and a stray space in "apples !" (Apple Sauce). Keyboard Key's missing letters ("hrder", "t some point", "hve") look like a joke about a broken key, so I left them.
- Not touched: the 6 Fry rows with no name or effect, the reviewer notes (shop relic suggestions, "remove or Boss" on Training Manual, Shell Bell / Souvenir Picture remarks), and effect-text differences. All other relics on the sheet already existed and their flavours already matched.

## 30. Special Events pass (Ninja Trial, Team Battle, The Gambler, Monster Soul)
- [ ] Open the project in MegaDot so the 4 new images in `ShionTheBruiser/images/events/` get imported, then rebuild and re-export the pck.
- [ ] Console tip: `event` with the event id (`SHIONTHEBRUISER-THE_GAMBLER`, `SHIONTHEBRUISER-MONSTER_SOUL`, `SHIONTHEBRUISER-TEAM_BATTLE`, vanilla `TRIAL`) to jump straight in.

**The Trial: Ninja (new defendant in the vanilla event)**
- [ ] Accepting the Trial rolls the Ninja about 1 time in 4. Merchant, Noble and Nondescript still show up, equally often.
- [ ] Visuals: the vanilla "trial started" portrait, with the panini drawn where vanilla's defendants stand. Check size and position (`NinjaTrialPatch.CreateDefendant`: position 568,700, scale 0.6).
- [ ] Innocent: Doubt is added to your Deck, then you pick 1 card to Upgrade. The result page starts with "IT IS DECIDED" (vanilla adds it).
- [ ] Guilty: the option flashes as damaging. You take 8 damage (hit sound plays), then get 2 relics among Kusarigama / Nunchaku / Kunai / Shuriken you don't own. With 3 of them owned: the last one + 1 truly random. With all 4: 2 truly random.
- [ ] Reject → Accept still leads to the trials (Ninja included).

**Team Battle (multiplayer only, Hive or Glory)**
- [ ] Never shows in solo, nor in Act 1. Shows the vanilla "collaborative event, vote" line.
- [ ] Fight them as a team: everyone gets a card reward of Team Blast cards (their own class's + generic Colorless ones), and Clumsy.
- [ ] Fight your counterpart one on one: everyone gets a Rare card reward from their own pool, and Injury.
- [ ] Fight your teammate's counterpart: only offered when the team has at least 2 different classes. Everyone gets 2 card rewards from their teammates' classes (mixed when there are several), never from their own class.
- [ ] MP: same 2 or 3 options on every client, no desync after the vote.

**The Gambler (any act, after Seels' Asc 2 is unlocked)**
- [ ] Only appears once Seels' "Roll With The Punches" epoch is revealed (by anyone in the run), and only when every player has 120+ Gold.
- [ ] Do not play: pick a card, it's Transformed into Shame (Eternal cards can't be picked). Leaves the event.
- [ ] Play once: pays 40 Gold, rolls a new curse. The first roll never gives Shame; no curse repeats until all 13 have shown, then it starts over. First and later plays have different text; the man's line names the curse.
- [ ] After a roll, "Do not play" transforms into the rolled curse. When Great Fortunes is rolled, it becomes "Celebrate": adds Great Fortunes, then leaves.
- [ ] Below 40 Gold, "Play once" turns into the locked "Broke" option.
- [ ] Play until you win: lose ALL your Gold, get the Cursed Dice (and its Gambling Addiction). Leaves the event.
- [ ] Portrait looks right (Eggman on the left, text readable on the right).

**Great Fortunes (new Seels curse)**
- [ ] Curse frame. Unplayable, Innate, Sly, Exhaust, Retain, Eternal. Starts each combat in your Hand and stays there.
- [ ] Discarding it auto-plays it (Sly), which Exhausts it: +150 Gold.
- [ ] Exhausting it any other way: +150 Gold. Transforming it in combat: +150 Gold.
- [ ] Can't be removed or transformed out of your Deck (Eternal). Never rolled by random-curse effects (Neow's Bones, Sere Talon, Cursed Run).
- [ ] MP: no desync from the gold (paid inside the transform/exhaust command).

**Monster Soul (any act, after Shion's Asc 2 is unlocked)**
- [ ] Only appears once Shion's "If One Doesn't Cut It..." epoch is revealed (by anyone in the run).
- [ ] Hold onto the Crystal: lose 10 Max HP (option flashes red at 10 Max HP or less), Monstermancy added to your Deck.
- [ ] Smash the Crystal: heal to full, Regret added to your Deck.
- [ ] The outcome text changes for Shion / another Dreamer (Slal, Fry, Seels) / a vanilla character.

**Decisions I made**
- "Asc 2" gates = Asc 2 unlocked = the existing "win a run in Ascension 1" epochs (confirmed). In MP it counts if anyone in the run has it, like vanilla's event unlocks.
- Great Fortunes is Unplayable like every curse (your list had no cost). Sly + Exhaust is what pays out when discarded. It sits in the vanilla curse pool (for the curse frame) but opts out of random curse generation. Text: "If this card is Transformed or Exhausted, gain 150 Gold."
- Team Blast reward = cards with the Team Blast keyword (confirmed). Rare reward = your own class's pool. No real combat happens in Team Battle (the text tells how the fight went).
- Gambler's "Do not play": you pick the card (confirmed). Its outcome text says the current curse ("Doubt for the quitter it is, then…") instead of always "Shame".
- Events use one portrait each, as in vanilla: your images placed on the left of a dark 2560×1200 backdrop (the event screen's size), with a coloured glow. The Ninja uses vanilla's Trial portrait and the panini as the defendant sprite. `CustomVfxPath` in BaseLib does nothing, so no event uses it.
- Text: colour tags mapped (shake → jitter, wavey → sine). Small fixes: "developped" → "developed", "upperhand" → "upper hand", "Low and behold" → "Lo and behold", "weakness lie" → "weaknesses lie", "rel to leave" → "relieved to leave", "a dice" kept. "(Collaborative choice.)" dropped since vanilla shows its own vote line.
- Author Trial skipped, as asked.

## Master Artisan Cleat rework

- [ ] At the start of each combat (turn 1, before the opening draw), 1 random Rare Colourless card is added to your Hand.
- [ ] That card costs 0 for the whole combat, including after being shuffled back and redrawn.
- [ ] No more pickup card-selection screen when obtaining the relic.

**Decisions I made**
- Rarity unchanged (Rare). X-cost cards (if any Rare Colourless has one) are not made free, matching the mod's other "free" helpers.

## 31. Cosmo, Mother of (re)Animation (new ancient + Warm Embrace epoch)
- [ ] Open the project in MegaDot so the new images in `ShionTheBruiser/images/ancients/` and the scene `ShionTheBruiser/scenes/ancients/cosmo.tscn` get imported, then rebuild and re-export the pck.
- [ ] Console tip: `ancient SHIONTHEBRUISER-COSMO` (or `event SHIONTHEBRUISER-COSMO`) to jump straight in.

**Warm Embrace (epoch)**
- [ ] Its slot appears in the Invitation7 column (row 5, under Fry's), opened by Shion's "The Call". On a save where The Call is already revealed, the slot should still show up after a restart (the save fixer adds missing child slots).
- [ ] Obtained at the end of any run once 2 Chaos Emeralds are unlocked in the save. Text, unlock info ("Unlock 2 Chaos Emeralds") and unlock text ("Cosmo will sometimes welcome you…") look right. The story tab reads "Dreamers". The portrait is the placeholder for now.

**When Cosmo shows up (instead of Neow)**
- [ ] Never before Warm Embrace is revealed, never in custom/daily runs with modifiers, never in Acts 2 or 3.
- [ ] Solo: shows up every run after a run where that character held a Chaos Emerald (win or loss), and only then. Neow comes back after a run without one.
- [ ] MP: shows up when anyone in the party has Warm Embrace, every other run (Cosmo, Neow, Cosmo…), following the host's profile. Every player sees the same ancient. No desync.
- [ ] Like Neow, she heals you to full on entering (heal VFX plays). The map's start node and the run history show her icon.

**Visuals**
- [ ] Warm backdrop with Cosmo on the left (scene: Figure at 156,100, 768×1020). Check her size and position next to the dialogue and options, at 16:9 and at a wider/narrower window. Nothing should overlap the option buttons.
- [ ] Her dialogue bubbles are leaf green and use her icon. The name banner reads "Cosmo, Mother of (re)Animation".
- [ ] The source art has the artist's credit ("Cosmo the Seedrian from Sonic X, fanart by AlexiSonicKST") under her feet. Decide whether to keep it.

**Options (3 relics)**
- [ ] Solo: 1 cursed relic (last) + 2 non-cursed. Never a "MP only" relic.
- [ ] MP: 1 "MP only" relic + 1 cursed relic (unless the MP one is cursed: Power Core, Chaos Ring, Poem of Gratitude) + non-cursed for the rest. Never a "Solo only" relic.
- [ ] Festive Ribbons and Secret Key never show up together. Picking a cursed relic shows the "Be careful with that one" closing text.
- [ ] Power Core and Friendship Bracelet no longer appear at Neow. Master Emerald Shard Pendant no longer drops as a Shion Rare relic (only from Cosmo).

**Relics**
- [ ] Power Core / Friendship Bracelet (MP): unchanged effects (pick a Team Blast / Team-Up, then a random Curse).
- [ ] Master Emerald Shard Pendant: Lull still works at rest sites, for any character.
- [ ] Sailing Ship (MP): gaining Max HP (e.g. a Strawberry) gives every other living player the same; losing Max HP takes it from them. Two players with a Sailing Ship: no infinite loop (mirrored changes don't mirror again).
- [ ] Checkpoint (solo): from any later map point of the act, the last Rest Site you visited also lights up as travelable. Going back uses it up (relic greys out); the map then continues from that Rest Site. Check the save/reload after going back, and that it doesn't break the map (spec note: "tell me if it completely breaks everything").
- [ ] Comfy Cape: Rest heals 30% + 20% of Max HP. Being Mended by someone also gets the +20%.
- [ ] Super Bulldozurator Puzzlitowersonic: after Smithing, a random other upgradable card is also Upgraded (shown).
- [ ] Peace Promise (cursed): on pickup, 3 basic Strikes are Transformed (screen shows them). Each Attack you play gives "Peace Promise" −3 Strength until end of turn (stacks per Attack, all restored at end of turn).
- [ ] Chaos Ring (MP, cursed): only offered if you unlocked (in your save) the emerald of another player's character that you don't hold. On pickup: that Chaos Emerald + 2 of that character's basic Defends. Check every client agrees on whether it's offered (no desync).
- [ ] Leaf Robe (MP): after you Mend someone, you heal 15% of your Max HP.
- [ ] Invisible Notebook (cursed): all your cards (hand, deck, rewards, shop) show no description. At 0 HP once: survive and heal to 50% Max HP, then the relic is spent.
- [ ] Force Cursor: opening a Treasure chest also gives a 3-card reward. Check in MP: only the owner gets it.
- [ ] Immortal Rose: your next 3 card rewards each have one card Enchanted with Sown (counter 3 → 0, then greyed out).
- [ ] Lucky Glove: your card rewards show the Reroll button until you use it once. The rerolled cards are Upgraded. After that, no more Reroll buttons (even on other rewards of the same screen, once reopened).
- [ ] Lemonade Bottles (MP): the other players get 100 Gold. Pop Corn (MP): the other players get 5 Max HP.
- [ ] Poem of Gratitude (MP, cursed): every player (you included) gets a random relic. Your first Elite combat afterwards gives you no relic (the others still get theirs).
- [ ] Planet Egg: choose 1 of 3 starting cards of other unlocked characters (no Strikes/Defends), e.g. Bash, Neutralize, Zap…
- [ ] Festive Ribbons (solo, cursed): all Defends Upgraded on pickup. The first Treasure chest is empty, the next ones are normal.
- [ ] Souvenir Seed: every player gets one random basic card Enchanted with Sown.
- [ ] Watering Can: the first Smith of an unenchanted card Enchants it with Sown (relic then greys out). Smithing an already-enchanted card doesn't use it.
- [ ] Santa Hat: the next Curse that would be added to your Deck isn't (relic flashes and greys out). Test with Power Core's Curse or an event Curse.
- [ ] Flo's Fridge: a random potion on pickup. On entering each Boss room: +1 potion slot (kept for the run) and a random potion.
- [ ] Secret Key (solo): after the mid-act Treasure chest, the other chests of that row are travelable once. Taking one uses the relic.

**Dialogue (eng only)**
- [ ] First ever visit (any character): the 6-line intro (2 narration lines, then "Coucou !"…).
- [ ] Any character: repeatable lines ("You can't give up now!" / "{character name}! Stay determined!", "I believe in you!", "If only there was a peaceful way…"). Solo after holding an emerald: "I can't bring you back the emerald you found last time…".
- [ ] Shion: 15 dialogues from the sheet. Seels: 14. One-time ones play at visits 1, 2, 5, 8… (default spacing). Repeatable ones join the pool from their slot.
- [ ] Conditional ones (Solo / MP without other Dreamers / MP with all the other Dreamers / MP with another mod's character) play once their condition holds, even after their slot. One-time ones play only once (saved in `shionthebruiser_cosmo.json`).

**Decisions I made**
- Spawn (your answer): solo = had an emerald last run with that character; MP = alternate with Neow per the host's profile, if anyone has Warm Embrace. Emerald unlocks and the host's "Cosmo next" flag are added to the unlock data every lobby already sends, so all clients decide the same thing without new network messages. These extras aren't in the run save: a reloaded MP run sees them as empty (on every client alike). That only matters if you reload while Cosmo's options are still up.
- Warm Embrace's slot is opened by Shion's "The Call" (the Dreamers' story starts with the first Dreamer). Row 5 of Invitation7, the first free row in Condensed Might's column.
- Option order: regular gifts first, then the MP-only one, the cursed one last (like Neow). The filler relics never include a second MP-only relic. "Friendship Bracelet" isn't in the cursed pool on the sheet, so it gets a cursed option next to it even though it adds a Curse.
- Chaos Ring gate (your answer): you must have unlocked the emerald of a partner's character and not hold it. The emerald is the solo one. The 2 Defends are the first basic Defend of that character's starting deck.
- Checkpoint and Secret Key add extra travelable map points. Checkpoint goes back to the last Rest Site of the current act. Secret Key opens the unvisited chests of the same row.
- Lucky Glove reuses the vanilla Reroll button (the Driftwood one). One use for the whole run.
- Flo's Fridge: the Boss-room slot is permanent (your answer). It triggers on entering the Boss room.
- Comfy Cape: +20% of Max HP, rounded down. Leaf Robe: 15%, rounded down (min 1).
- Peace Promise's −3 Strength is a BaseLib temporary-down power (default temp-down icon), so no new power icon.
- Conditional dialogues (your answer): a conditional one-time dialogue waits for its condition but not for its visit slot. It still waits for the unconditional one-time dialogues before it.
- Names: "Super Bulldozurator Puzzlitowersonic" is the sheet's name; its note says the full name is still to be fetched. "Master Shard Pendant" keeps its existing title, "Master Emerald Shard Pendant".
- Text: "{Class}" in Cosmo's line = the character's name. Small fixes: "revives you.." → "...", "english" → "English", "here's some something" → "here's something", "pretty stronger" → "pretty strong", "that one version of Fry I meant" → "I met", "Don't sweat it" got a period. I wrote the event page texts (opening, closing, cursed closing) and the button labels; the sheet didn't have them.
- Cosmo's art: your image with a soft warm halo, on a generated warm backdrop (amber glow, light rays, floating motes, darker on the right for readability). Map icon (160px) and dialogue/run-history icon (128px) come from your dialog icon, with white outlines.
- Not done: the epoch sheet's second, untitled row ("Unlock seven Chaos Emeralds") has no title or effect yet. Force Cursor's "the cursor changes to open chests" note is cosmetic and skipped.

## Event-only cards (Monstermancy, Gambling Addiction)

- [ ] **Monstermancy** never appears in card rewards, shops, random generation or transforms. You only get it from Monster Soul ("Hold onto the Crystal").
- [ ] **Gambling Addiction** never appears in card rewards (Cursed Dice's extra Gamble card included). You only get it from Cursed Dice (The Gambler event).
- [ ] Monstermancy still shows Shion's purple frame, with the Event rarity banner.

## 32. Change Pending I-1 pass (Seels rework, Blood display, Cosmo's Rulebook, Slal tweaks)
- [ ] Open the project in MegaDot so `seels_hack.png` (both sizes) and `scenes/fx/blood_wisps.tscn` get imported, then rebuild and re-export the pck.

**Blood**
- [ ] Blood is capped by missing HP. At full HP, Thorn Bracelet / Maim / Shed the Pain give no Blood. With 5 missing HP and 3 Blood, gaining 4 Blood only gives 2.
- [ ] Healing removes the Blood above the cap (heal potion, Red Fang, Reaper-style heals…). Blood Bend still heals X normally (its Blood is spent first).
- [ ] Carried-over Blood is capped when it comes back at the start of the next combat (e.g. after resting at a campfire).
- [ ] No Blood icon in the power row. Instead, a dark scarlet segment fills the missing-HP part of the health bar right after the current HP, and the amount shows in scarlet just right of the bar. Also on the small MP health bars. Hovering Seels still shows Blood's hover tip.
- [ ] Scarlet wisps circle Seels: one per Blood up to 10, then they grow with more Blood (up to 2.5x at 35+). They fade out when Blood is spent.
- [ ] Red Fang only counts Blood actually gained (not the part lost to the cap).
- [ ] Maim on the killing blow still grants Blood (fixed in commit 4f433c9 "Seels: Maim: Earn blood if lethal"). Check this build is after it. Remember the cap: no Blood at full HP.

**Seels cards**
- [ ] Beast Form+: costs 2. Strength stays 2.
- [ ] Blood Bath: Exhaust.
- [ ] Eye Opening Realization: costs 0.
- [ ] Blood Drop: Starter rarity. Seels' starting deck is now 4 Strike, 4 Defend, Blood Cage, Blood Drop. It no longer shows up in rewards.
- [ ] Cool Bandages (Common): gain 6 (8) Block, next 3 (5) Wounds are free and make ALL enemies lose 4 HP. Playing it twice stacks the Wounds count (3 + 3 = 6).
- [ ] Hack (new, Uncommon, 0 cost, targets an enemy): add 1 (2) Slash into your Hand, Blood Bend X, the enemy loses X Strength and you gain X Strength this turn. Exhaust. Preview shows X in combat. New art.
- [ ] Hematoma (follow-up rework): gain 7 (9) Block, then pick any number of cards in your Hand (0 is fine). Each is Transformed into a Wound enchanted with Swift 1. Those Wounds are playable and cost 0 until the end of the turn, then go back to Unplayable. Other Wounds are unaffected. Two Hematomas in one turn both work. No Wounding anymore.
- [ ] Gambling Addiction+: costs 0. Note: its damage equals the energy it was played for, so at 0 cost it deals 0 unless Erratic/Gamble raises its cost.
- [ ] Bloody Execution (Rare, no Maim anymore): only playable when it would kill. It only glows when at least one enemy is killable, and you can only aim at enemies it would kill (damage after Strength/Vulnerable/bonus, minus the enemy's Block, ≥ its HP). Upgrade: 25 damage, +4 per Vulnerable.
- [ ] Shed the Pain: Uncommon.
- [ ] Do This All Day: puts a copy of ALL Slashes from the Exhaust Pile into the Draw Pile (originals stay exhausted). Upgraded: the copies are upgraded.
- [ ] Strike First (Common): 5 (6) damage, 2 (3) Strength this turn if the enemy intends to attack.
- [ ] Summon Wrath: after playing it, your next Attack this turn has its base damage multiplied by the number of identical cards you have (all piles, upgraded/enchanted copies included, the played card counts) and costs that many HP when played. Test the 3 sheet examples:
  - [ ] Finishing Explosion with 1 copy → lose 1 HP, normal damage.
  - [ ] Strike with 4 Strikes total (one Erratic) → 6 × 4 = 24 damage, lose 4 HP.
  - [ ] Glass 2 Slash+ with 1 Strength, 6 Slashes in total → 7 × 6 = 42 + 1 = 43 damage, lose 6 HP.
- [ ] Summon Wrath: while active, every Attack in your Hand shows its multiplied damage and a "Summon Wrath: lose X HP." line. It wears off at the end of your turn. Multi-hit Attacks multiply every hit; the HP is lost once, before the Attack resolves. Upgraded: no Exhaust.

**Cosmo's Rulebook / Cosmo's Plea**
- [ ] Cosmo's Rulebook is in Cosmo's non-cursed pool (solo and MP). Upon pickup, a Cosmo's Plea is added to your Deck (with the card preview).
- [ ] Cosmo's Plea (Ancient, 1 cost): gain 10 (14) Block, ALL Attacks in your Hand go on top of your Draw Pile. Exhaust. Upgraded: Retain. You get a thought bubble: "Maybe violence is not the issue here." Works for every character.

**Slal**
- [ ] Octopus Form: no Dexterity anymore.
- [ ] Volatile Form: triggers on Tokens and Statuses only (no more Curses). A Token that Exhausts itself when played triggers once, not twice. A Token/Status Exhausted by something else (or by Ethereal) still triggers.
- [ ] Plot Twist: Exhaust. Burst of Laughter: Exhaust.
- [ ] Running Joke: no longer Slimy (no Slimed added when played).

**Decisions I made**
- Your answers: full Blood rework; Blood Drop added to the starting deck (10 cards); Rulebook is just part of Cosmo's non-cursed pool; Bloody Execution drops Maim, Volatile Form drops Curses, Hematoma plays the Wounds in your Hand only, Beast Form+ only costs 2.
- Blood: I read "Main cards" as Maim cards and left "gained by losing HP" to Thorn Bracelet, as before. Blood gained above the cap is simply lost.
- Blood health-bar look: a flat dark scarlet segment plus the number right of the bar. Wisps are drawn in code (no art): glowing red flames with short trails. Past 10 Blood they grow by 6% per Blood, up to 2.5x.
- Bloody Execution's "would kill" check uses the previewed damage minus Block. It ignores crits and HP-loss effects like Intangible, because some of those roll RNG and can't be used for a preview.
- Summon Wrath: the multiplier applies after the card's enchantment and before Strength, which matches the sheet's 43 example. Playing Summon Wrath twice affects your next 2 Attacks (one each), not one Attack twice. Free extra plays of the same Attack (e.g. Echo Form-style replays) keep the multiplier but the HP is only lost once.
- Cool Bandages: the HP loss no longer upgrades (always 4), so stacking an upgraded and a normal copy just adds the Wounds counts.
- Cosmo's Rulebook flavor text is your sheet note, lightly reworded. The art is still missing (MISSING_IMAGES.tsv), as are Cosmo's Plea's art and the Summon Wrath power icon. Hack's two Strength powers use BaseLib's default temporary icons.
- Cosmo's Plea's line is a thought bubble (your note), using the game's ThinkCmd, so it is purely visual.
- Hematoma follow-up: your new text has no Wounding, so I removed it. The upgrade still gives +2 Block. A Wound you pick is still replaced by a new Swift 1 Wound. The "free this turn" part is a hidden power that ends at end of turn, so nothing on the cards has to be undone.
- Not done: the "Ideas (ne pas implémenter encore)" section.

## Seels playstyles

- [ ] Seels' character select panel shows 5 playstyle coins, in rows of 2: Blood Bend (Blood icon), Gamble (Gambler's Luck icon), Slash (Combo Meter icon), Wounds (Bleed Instructions icon), Gloat (Gloat icon).
- [ ] Hovering each coin shows its title and description as given. The panel backing grows to fit the 3 rows. Fry still shows no playstyles.

**Decisions I made**
- Icons are the big icons of the matching Seels powers. Keys in characters.json: BLOOD_BEND, GAMBLE, SLASH, WOUNDS, GLOAT.

## 33. Change Pending J pass (Seels tweaks, Untelegraph Attacks rework, Slal tweaks, gag VFX)
- [ ] Open the project in MegaDot so `scenes/fx/falling_gag.tscn` and `scenes/fx/whirl.tscn` (and their scripts) get imported, then rebuild and re-export the pck.

**Seels**
- [ ] Combo Meter: copies the first 0-cost Attack you play each turn (any Attack, not only Slashes). "0-cost" = no energy paid for that play: a 0-cost card, an Erratic card rolled at 0, an X-cost played for 0 and free/autoplayed Attacks all count. A 1-cost Strike doesn't. Upgrade still draws 1.
- [ ] Shed The Pain: costs 1 (0 upgraded), no Exhaust. Gain 1 energy per enchanted Wound Exhausted (preview shows the energy). Gloat 2.
- [ ] Invigorating Pain: played Wounds now go to the Discard Pile (no auto-Exhaust). Triggers (3 (5) Vigor + draw 1) when you play a Wound, and when a Wound is Exhausted from your Hand (e.g. Shed The Pain: once per Wound in your Hand, not for Wounds in the Draw/Discard Pile). A Wound that is played and then Exhausts only triggers once.
- [ ] Untelegraph Attacks: costs 4 (3 upgraded), only applies the power (no more Slashes/Gamble). Still single-player only.
  - [ ] ALL your Attacks hit (energy paid + 1) times: Strike 2, Twin Strike 2, Whirlwind at 0 → 1, at 2 → 3, a free/autoplayed Strike → 1.
  - [ ] Each Attack you play gains Erratic (cost randomized when drawn again).
  - [ ] Attacks in your Hand show "Untelegraph Attacks: hits N times." while it's active.
  - [ ] Slash no longer has its own Untelegraph line (the shared one replaces it).
- [ ] Threatening Promise: against an enemy with Artifact, the "Slashes added" preview no longer counts the Vulnerable that Artifact blocks.
- [ ] Bleed Instructions: the power icon flashes each time you lose HP during your turn. Playing it after you already lost HP this turn still gives the draw next turn (icon flashes when played).
- [ ] Spectacular Break-in: costs 2.
- [ ] Pin Them Down: costs 2 (so 4 Inky Slashes go into the Draw Pile).
- [ ] Steal Blood: the Attacks that get Maim are no longer upgraded.
- [ ] Never Learn+: costs 2, no Retain.

**Slal**
- [ ] Elaborate Flourish: Slal whirls on herself (flips like a spinning top, colorful streaks) before the Confusion is applied.
- [ ] Peace Promise: Transforms your 3 basic Strikes into an Attack, a Skill and a Power (one each). Playing an Attack makes you lose 2 Strength this turn.
- [ ] Random: reaching 10 gives 1 Memory only (no more Strength).
- [ ] Proof Reading (new version): costs 1 (0 upgraded), Always Novel, no Exhaust. Mimic 3, then gain 1 Strength per Flashback (preview shows it) and lose ALL Flashback. The old version is kept commented out at the bottom of `SlalProofReading.cs` (with its old loc line).
- [ ] TD Fact: no Exhaust, Always Novel.
- [ ] Anvil Gag: a black anvil falls from above the screen onto the target's head, squashes it, little stars spin, then it fades. The damage lands with it.
- [ ] Funny Gag: a flower pot falls onto the target's head and shatters (shards, dirt, the flower flips away). The damage lands with it.
- [ ] Cosmo: "Ironclad! Stay determined!" (no "The" before the class name).

**Decisions I made**
- Your answers: Blood Drop unchanged; "energy cost" = energy actually paid (X for X-cost, 0 for free/autoplay); gag VFX drawn in code; Shed The Pain and Proof Reading lose Exhaust; Never Learn+ only costs 2; Invigorating Pain no longer Exhausts.
- Untelegraph Attacks overwrites the hit count of each attack command the card makes (other hit-count bonuses are overwritten too). Damage that isn't an attack command (HP loss like Steal Blood's) isn't multiplied. An Attack that's already Erratic doesn't flash the power again.
- Combo Meter's copy is a fresh copy (upgraded if the original was), like before: no enchantment, and its cost isn't the Erratic roll.
- Invigorating Pain's Exhaust trigger uses Vigor directly. If a Wound gets Exhausted from your Hand in the middle of an attack's hits, that Vigor might not be counted for that attack (rare, not seen in our cards).
- Peace Promise falls back to any card if your pool has no card of the needed type (it never fails).
- The anvil and flower pot are drawn in code, so no art is needed. Gags trigger Slal's Cast animation instead of the attack lunge.
- Elaborate Flourish art: you sent a screenshot in chat, which I can't save to disk. It's listed in MISSING_IMAGES.tsv.
- Not done: the "Ideas (ne pas implémenter encore)" section and page 2.

## Emerald Powers: Water & Ivy

- [ ] **Water** (was Emerald Power: Cyan) and **Ivy** (was Double Down) now have the **Emerald Power** keyword: when you play one, it Exhausts ALL your other Emerald Powers (Vision included), wherever they are. Both still Exhaust themselves.
- [ ] Cyan / Green Chaos Emerald tooltips show the new names and the Emerald Power keyword.
- [ ] Portraits still show (files renamed to `emerald_power_water.png` / `emerald_power_ivy.png`; MegaDot needs to reimport them).

## 34. Act 4: Strife
- [ ] Open the project in MegaDot so the new files get imported, then rebuild and re-export the pck: `audio/music/*.mp3`, `audio/sfx/s3k_6a.wav`, `images/relics/super_form.png`, `images/ui/ring.png`, `images/powers/ring_bounty.png` (+ big), `images/map/strife_architect_boss*.png`, `scenes/ancients/strife_shrine.tscn`, `scenes/encounters/strife_architect.tscn`, and the edited `scenes/fx/shion_auras.gd`.
- [ ] Quick way to test: get a combo "Chaos Emeralds" relic on every player (Seek with all 7 unlocked, or the `relic` console command), then reach the Act 3 Architect.

**Unlock and cutscene (end of Act 3)**
- [ ] Without a combo Emerald on every player, the Act 3 Architect ends the run as usual.
- [ ] With one on every player (solo and MP): the Architect's dialogue and strike play as usual, then everything but the players fades to black. The players lie "dead" with their health bars and relics still shown.
- [ ] MP: the "Waiting for other players..." overlay is hidden during the Emeralds cutscene.
- [ ] Shion vs. the Act 3 Architect: her 20 hits are energy blasts like her Energy cards (Energy animation, a blast per hit, damage number when it lands). Same damage split as before.
- [ ] "All Clear" starts and loops. After 2 s, the 7 Emeralds come out of your own character and spin around them.
- [ ] One by one, each player gets every Chaos Emerald relic they don't have yet (the combo one and any from Chaos Ring aren't duplicated). The matching gem pulses.
- [ ] The gems converge into your character, the screen flashes gently to white, S3K_6A plays, and everyone gets **Super Form**. Then Act 4 starts.
- [ ] MP: all clients stay in sync through the cutscene (no desync and the same relics for everyone).

**Act 4 map**
- [ ] The act is named Strife. A single path: shadowed Chaos Emeralds node → Merchant → Rest Site → the Architect. Glory's map and rest site art.
- [ ] The first node's map icon is a dark silhouette of the Grey Chaos Emeralds. Entering it fully heals you (even with Weary Traveler / high Ascension) and gives 100 Gold. There's no dialogue and no choice, only Proceed.
- [ ] "All Clear" keeps playing in Act 4 outside of fights (no FMOD act music or ambience on the map, the shop or the rest site).
- [ ] Save, quit and continue in Act 4: the run comes back with 4 acts, Super Form, the Ring icon and the music.
- [ ] Fixed: entering Act 4's Rest Site crashed ("Unexpected act"), and Act 4 saves couldn't be loaded. The Rest Site now uses Glory's campfire animation, and the save from that crash should load again.
- [ ] Fixed (MP): every Act 4 fight would have crashed on HP scaling. Act 4 now uses Act 3's multiplayer HP scaling.
- [ ] Fixed: the Architect's intro and ending showed raw loc keys. They now show the real lines and button labels.
- [ ] Fixed: at 0 Rings the music went silent instead of playing Egg Panicky. Every music switch (All Clear → Egg Reverie → Egg Panicky → back) should now play.
- [ ] While he has summons, the Architect leans back (smaller, up and to the right, behind them) and his summons stay to his left: you can hover him without a summon in the way. He stands back up when his last summon dies, and the others close the gap.
- [ ] Summon placement: each summoned encounter keeps its own original layout (Gardeners, Knights, Decimillipede segments, The Kin… where they normally stand). When a line summons two encounters, the one with more creatures stands back (up, right, a bit smaller) and the other a step forward (down, left, drawn on top). Knights are behind Infested Prism. In each encounter the leftmost is on top. Wrigglers and other mid-fight spawns join their encounter's layout. The Architect leans back while he has summons.
- [ ] Fixed: a huge hit (more than 999,999) made the Architect "die" visually (his sprite vanished while he kept acting). A hit now never takes him below 1 HP, and the full damage still counts for his damage counter, Field Experiment and Make Your Point.
- [ ] Fixed: the Architect's summons were drawn above the pause menu. They're stacked by draw order now; the pause menu covers them.
- [ ] Fixed: killing the last Decimillipede segment made the Architect (and Entomancer, if alive) vanish. Only the segments fade out now.
- [ ] Debuffs on the Architect (Make Your Point, Strength down, etc.) are no longer copied to his summons. Only his own Strength/Vigor buffs are shared: summons that join later get the Strength his buffs gave him (not his debuffed total) and his current Vigor.
- [ ] No music at all once he's "defeated" (from his "ENOUGH!!!" to the end of the run).
- [ ] Kaiser Crab is never summoned (it crashed: its body is part of its own boss background). If no other Act 2 boss is left unfought, he falls back to an already-fought one.
- [ ] Fixed: Smithing (or any option that puts the fire out) at Act 4's Rest Site crashed the game. The campfire's FMOD "going out" sound is now skipped in Act 4 (its sound bank isn't loaded there).
- [ ] The Architect's last speech bubble fades away as the Emeralds cutscene starts.
- [ ] After the Emeralds converge, the screen fades to white and stays white until Act 4's map is up, then fades out.
- [ ] Music loops: All Clear plays to 0:53, then back to 0:00. Egg Reverie plays to 2:52, then back to 0:03. Egg Panicky plays to 1:14, then back to 0:01. No gap or click at the jump.

**Super Form**
- [ ] The top bar's Gold icon becomes the Ring while you hold Super Form.
- [ ] At the start of each fight you get the Super Form power. Unblocked damage takes Rings (Gold) instead of HP, 1 per point, until you run out. Damage you deal to yourself isn't absorbed.
- [ ] A yellow segment fills the health bar from the left (Rings / Max HP, full when Rings ≥ Max HP), and updates when your Rings change.
- [ ] Rings > 0: Super Saiyan-like aura: a soft yellow glow behind the body and a yellow light that brightens the character and their surroundings plus the power-up's gold flame columns cut down to their base around the feet (fading out above roughly a third of the body), and sparkles in front (no thin vertical light lines), kept on steadily (no pulsing). Fades in/out over 0.3 s, follows you if you move (Frontliner / Full Nelson). Check the light doesn't spill onto UI or look too strong next to other players. Plus yellow particles rising around you (like Lurking Intensity's red ones), rare blue electric sparks (drawn in code, not Berserk's) and "Egg Reverie" music (loops). Check that other players' Inflame / Demon Form flames are still red. Open the project in MegaDot once so `super_form_sparks.tscn/.gd` get imported.
- [ ] Rings = 0: no aura, no glow/light, no yellow particles, red electric sparks, occasional sweat drops, and "Egg Panicky" music (loops). It switches back when you get Rings again.
- [ ] When an enemy dies: all your Emerald Powers in Hand, Discard and Exhaust go to random spots in the Draw Pile.
- [ ] Team Blast + Super Form: after a Team Blast was played, killing an enemy unlocks the gauge and sets it back to 0 for the whole team, so it can fill and give Team Blasts again in the same fight. If the Team Blast itself kills, the reset happens once it finishes (the other copies are still Exhausted, no chaining). In MP the gauge stays the same for everyone.

**The Architect (Act 4 boss)**
- [ ] Map boss node: placeholder icon (Grey Chaos Emeralds). Entering it plays the intro lines one bubble at a time (Continue), in his victory room:
  - [ ] Random greeting (3), random second line (3), "Unless….", "Those gems…", "Fine, then, Ironclad." (Shion/Slal/Seels/Fry: "Fine, then, “Bruiser”. Or was it “Shion”?"), "I'll give you a modicum of time.", then the character's threat (Ironclad, Silent, Defect, Regent, Necrobinder, Shion, Slal, Seels with purple Blight, Fry, others). Then Fight.
- [ ] MP: the intro lines play by themselves (one bubble after another, timed by length) and the only button is Fight, so there's a single vote instead of one per line. Solo still has one Continue per line.
- [ ] His health bar is hidden; instead "Damage: N" counts all damage he took this fight. He never dies from damage, Doom, etc.
- [ ] Field Experiment: damage he takes is split evenly between his living summons (the remainder goes to random ones, 1 each).
- [ ] Make Your Point: unblocked damage to him lowers his Strength by that much (not his summons') until the end of his turn. The icon shows the current reduction.
- [ ] Growing Impatience (10): after playing 10 cards in a turn, your turn ends and you can't play anything else (autoplays included). Each player is counted separately; a card replayed several times in a row counts once. MP: you're marked as done and can't play more, and the turn ends once your partner ends theirs. Its number goes down by 1 at the end of each buff cycle.
- [ ] Growing Impatience indicator: right of your energy counter, a clock (drawn in code) then the number of cards you can still play this turn (starts at 10, the 10th card ends your turn). It counts down with each card played, resets each turn, pops when it changes, and turns red on the last 2. The clock's hand sweeps as the turn runs out. Hovering it shows Growing Impatience's tooltip. Only shown in the Architect fight.
- [ ] Open the project in MegaDot once so `scenes/fx/impatience_clock.tscn` / `.gd` get imported.
- [ ] Turn 1 he summons Bygone Effigy + Byrdonis. While summons are alive he cycles: +1 Strength, +10 Block, +5 Vigor, heal 10%, Intensify, +2 Strength, +12 Block, +7 Vigor, heal 12%, Impatience. Then it repeats with every value one tier higher (each Intensify adds a tier).
- [ ] Strength and Vigor go on him and are copied to every summon, including ones that arrive later (they get his current amount when they join). Block and Heal go straight to the summons.
- [ ] When his last summon dies, his intent changes right away:
  - [ ] After 2 summons since his last big attack: unknown intent → he says a random line (Puny. / Weak. / … / I can't be bothered.) → then attacks every player for the party's combined Max HP (his Strength and Vigor count).
  - [ ] Otherwise: summon intent → the next line of the cycle: Act 1 boss not fought this run → Phrog Parasite + Skulking Colony → Act 1 boss → Phantasmal Gardeners + Terror Eel → Act 2 boss → Decimillipede + Entomancer → Act 2 boss → Infested Prisms + Knights → Act 3 boss → Mecha Knight + Soul Nexus → Act 3 boss.
  - [ ] After the whole cycle and the last big attack: unknown intent → "ENOUGH!!!" (shaking) → "Enough…" (wavy) → he is "defeated" and the fight ends.
- [ ] The 2 bosses of the same act are different, and neither is a boss you fought this run (Double Boss Act 3: falls back to the other bosses).
- [ ] Summons spread out in front of him and don't overlap the players. Phrog's Wrigglers, Gardeners, Decimillipede segments, Knights, The Kin, Queen, Kaiser Crab… spawn and act without errors.
- [ ] Ring Bounty on every summon (Elites 50, Bosses 100, things they spawn mid-fight 0): when it dies, every player gains that many Rings. At the end of each of its turns it drops by its turns alive (−1, −2, −3…).

**Ending and scores**
- [ ] After the fight: empty rewards → Proceed → "The fool implementing this mod hasn't gotten to this part, yet." / "You will know your fate soon enough." / "No congratulations from me, for now, I'm afraid." → Proceed.
- [ ] The run ends as a win: "Victory!" banner, "PLACEHOLDER / Ironclad probably won. I think." + damage dealt, and confetti falling over the screen.
- [ ] Once the Architect was defeated once: run history shows "Damage dealt to the Architect: N (Best: M)" under the quote of every Act 4 run, and the Chaos Emeralds menu lists the best damage per character and mode (Solo / Multiplayer). Saved per profile.
- [ ] Dying in the Architect fight: the death message reads "The Ironclad didn't measure up to the Architect's design." (game over screen and run history).
- [ ] Dying in Act 4 is a loss (the Act 3 win no longer counts). The damage you dealt is still recorded.

**Decisions I made**
- Your answers: new Emerald relics only for missing colors; Super Form states are Rings > 0 vs Rings = 0; his Strength/Vigor are mirrored onto summons (Block/Heal go to them directly); Field Experiment splits evenly; Ring Bounty Elites 50 / Bosses 100, set per monster in `Strife/StrifeConfig.cs` (`BountyByMonster`); his 8 big-attack lines; the big attack hits every player for the full combined Max HP; unfought bosses come from the act you visited.
- The unlock check is "every player holds a combo Chaos Emerald relic". Seek only gives combo relics when all 7 are unlocked in that player's save, so this covers both conditions. It only reads run state, so it's MP-safe and survives save/load.
- The summon cycle lists *encounters* (Bygone Effigy Elite, Knights Elite, etc.), so each line summons the whole Elite group (4 Gardeners, 3 Knights, Decimillipede's 3 segments). The list, buff values, Intensify step, card limit and bounties are all in `StrifeConfig.cs`.
- "Monte la puissance de tous les effets de buffs suivants": each Intensify adds one tier to every later buff (Strength +1, Block +2, Vigor +2, Heal +2% per tier). This gives exactly your second-half values, then keeps growing on the next loops.
- Creatures spawned mid-fight by a summon (Wrigglers etc.) get a Ring Bounty of 0 (`SpawnedBounty`, flagged `//todo : choose bounty`).
- Growing Impatience: the 10th card (at Limit 10) ends your turn (changed from "more than 10" after testing). Autoplayed cards count. Minimum Limit 1.
- The "defeated" Architect has no death animation, so he flinches and the fight ends.
- No line was given for Intensify, so he doesn't say anything there.
- The Architect's boss map icon and Super Form's relic outline are placeholders (listed in MISSING_IMAGES.tsv). So are the power icons for Field Experiment, Make Your Point, Growing Impatience and Super Form. Ring Bounty uses ring.png, as you asked.
- Placeholders "TODO": Super Form flavor, the shrine's epithet and its unused dialogue keys (required by the loc checker).
- Music is played through BaseLib's ModAudio, looping in code (the .import files can stay `loop=false`). The cutscene and all of Act 4 mute the game's FMOD act music.
- The damage score is the total damage the Architect took (whole party), saved under your character and mode.

## 35. Seels Architect dialogue + Act 4 co-op pings

**Setup**
- [ ] Re-export the .pck (localization changed: `ancients.json`, `characters.json`).

**Seels vs. the Act 3 Architect** (one dialogue per run, in order, like Shion's)
- [ ] 1st time: Architect "And what do we have here?" → [Answer] → Seels "Yeah, don't mind me…" → "… Excuse you?" → "What, want to be a problem? Sure!" → [Fight] → both attack.
- [ ] 2nd time: Seels "Ah-ha! Gotcha now!" → "You have a poor concept of stealth…" → "Eh? Aw, crapbask-" → [Uh-oh] → the Architect attacks.
- [ ] 3rd time: "I'll give you that: your magic is actually interesting." → "However, it has one major flaw." → [Ask] → "Oh, yeah? What is that?" → "It's wielded by an idiot." → "Grrr…! I'll SHOW YOU…!" → [Fight] → both attack.

**Act 4 Architect fight: "hurry up" end-turn pings (multiplayer)**
- [ ] "Enemies up" = at least one of his summons is alive. "Architect up" = none are alive.
- [ ] Shion: "The final push! Come on, everyone!" / "An opening! ATTACK!". Berserk: "OUT OF THE WAY, WORMS!" / "I promised, didn't I? I promised I would come for you…", **in red**. Dead: "Keep… pushing, guys…" / "You can… do this…. Please…".
- [ ] Seels: "Heads up, there's still some mooks to take care of!" / "Ooh, there's the big bad! I call dibs!". Dead: "Ow… bummer…" / "Yeah… whatever…".
- [ ] Ironclad: "Make quick work of these." / "LET ME DEAL THE FINAL BLOW!!". Dead: "…".
- [ ] Silent: "…!" / "!!!!". Dead: "…" / "…!!!".
- [ ] Defect: "*supportive beeps*" / "*excited beeps*". Dead: "…".
- [ ] Regent: "Dispatch his minions, minions!" / "I shall strike him down myself!". Dead: "…".
- [ ] Necrobinder: "These don't matter… Kill them fast." / "Let Osty strangle his life away!". Dead: "…".
- [ ] Slal, Fry and other mods' characters keep their normal pings in this fight. Outside Act 4, Shion's Berserk ping ("You're such a tease...") still works.

**Decisions I made**
- Your answers: Shion's struck-through "Architect up – Dead" line is kept; Ironclad's line fixed to "LET ME DEAL THE FINAL BLOW!!".
- Button labels: [Answer], [Uh-oh], [Ask]; "Continue" / "Fight" for the rest.
- Ping lines live in `characters.json` as `SHIONTHEBRUISER-STRIFE_PING.{CHARACTER}.{enemiesUp|architectUp}[Berserk|Dead]` and are picked in `Patches/BerserkEndTurnPingPatch.cs`. A missing key falls back to the normal ping, so you can add Slal/Fry lines later without touching code.

## 36. Act 4 Architect: Field Experiment immunity, new buff cycle, Make Your Point DPS checks

**Setup**
- [ ] Re-export the .pck (localization changed: `powers.json`).

**Field Experiment**
- [ ] While any summon is alive (Test Subject between phases counts too), you can't target the Architect, AoE skips him, and nothing damages him. His damage counter doesn't go up.
- [ ] Once they're all dead he can be targeted again.

**Buff cycle** (goes to him + every living summon for Strength/Vigor; Block/Plating/Heal go to summons only; later summons still copy his Strength and Vigor)
- [ ] 1st loop: +2 Strength → 20 Block → +7 Vigor → heal 5% Max HP → Intensify.
- [ ] 2nd loop: +4 Strength → 20 Block + 10 Plating → +14 Vigor → heal 10% → Growing Impatience −1 card.
- [ ] Later loops keep doubling: 8 Str / 20 Block + 20 Plating / 28 Vigor / 20% heal, then 40%, and the heal stops at 50%.

**Make Your Point (DPS check)**
- [ ] After 2 summon lines are dead: his line (unknown intent), then his health bar shows up (real red bar with numbers, the "Damage" counter is hidden) and his intent is the attack.
- [ ] Bar = 300 × players (dead players count) × (1 + 0.2 × attack turns so far). 400 base at Ascension 8+.
- [ ] 1st check: 100 damage (150 at Ascension 9+), plus his Strength/Vigor. If you don't empty the bar he attacks again next turn for 150, then 225 (compounding ×1.5). The bar keeps its damage between those turns.
- [ ] Each attack he makes adds +20% damage and +1 hit to later checks (total split between hits). Example: after 1 attack, the next check is 120 as 60×2 with a 360 HP bar (solo).
- [ ] Emptying the bar: Stunned intent right away, the bar is replaced by the damage counter, he skips his turn, then summons the next line. After the last line's check: "defeated".
- [ ] Damage dealt during the check still counts toward the score.
- [ ] Multiplayer: bar, intent, and stun timing match on every client.

**Decisions I made**
- Your answers: doubling per Intensify (Block stays 20, Plating +10 per tier), Strength/Vigor on him too (so they add to his attack), the total is split between hits, the bar persists and a stun skips his turn.
- "Each time this happens" = each attack turn he actually made. That same counter drives the bar's Cycles, the +20% damage, and the +1 hit, and only for **later** checks.
- The consecutive +50% compounds (100 → 150 → 225). The +20% per attack is additive (1 + 0.2n), like the bar formula. Both are tunables in `StrifeConfig`.
- His line turn (unknown intent) before the check is kept. Damage dealt to him on that turn only goes to the score.
- Make Your Point no longer touches Strength. It's now an info-only buff icon that flashes when a check starts and when it's broken.
- The old "attack for the party's combined Max HP" is gone.

## 37. Change Pending K: Pin Them Down, Combo Meter, Strike First, Seels crit line, Slal rest anim

**Setup**
- [ ] Re-export the .pck (Slal rest scene and localization changed).

**Cards**
- [ ] Pin Them Down (2 cost): Gloat 2. Adds 1 Inky Slash to your Hand and 1 more to your Draw Pile per energy it costs (2 at base cost). Upgraded: 2 per energy (4 at base cost), and the Slashes are Slash+. The in-combat preview follows cost changes.
- [ ] Combo Meter: the copy keeps the original Attack's Enchantment and amount (for example an Inky Slash gives an Inky copy). It still copies the upgrade.
- [ ] Strike First: no Maim keyword and no Blood tooltip. Damage and Strength are the same as before.

**Visuals / text**
- [ ] Seels can say "*dabs*" as a crit line (5th line in the random pool).
- [ ] Slal rest site: each of the 4 frames lasts 3s (12s loop instead of 1s).

**Decisions I made**
- Your answers: keep Slash+ on the upgrade, 3s per frame, copy only the Enchantment for Combo Meter.
- Combo Meter: if the copy can't take the enchantment, it's just skipped (same check as Slal's copy helper). Copying it doesn't count as a modification for Magical Overload.

## 38. New Team-Ups: Arrow Rain → Impromptu Lesson

**Setup**
- [ ] Re-export the .pck (10 new card portraits + big versions, localization changed: `cards.json`, `powers.json`, `card_keywords.json`).
- [ ] The Fool cards (Arrow Rain, Aim Assist, Fool-ow Up Attack, Cruel Shot, Impromptu Lesson) only exist in the **beta** build. Check the main build still loads and shows the other 5.

**Fool Team Blast**
- [ ] Arrow Rain (Fool pool): every other living player gets an Aim Assist in their Hand. Upgraded: Aim Assist+ and they gain 1 Energy.
- [ ] Aim Assist (X cost): the Fool who used Arrow Rain gains 10X Aim (12X upgraded), then Aim Assist Exhausts. The text shows their name in combat, plus the Aim it would give now. Can't be played if that Fool is dead.

**Team-Ups**
- [ ] Fool-ow Up Attack (Shion → Fool, 1 cost, 0 upgraded, Exhaust): the next time the Fool Shoots an Arrow, Shion throws an energy blast at that enemy with the base damage of the card that shot it. Only once, then the power goes away. If the Arrow's target died first, the blast goes to a random enemy.
  - [ ] The blast counts as an Energy Attack: Energy Damage Up and Spikes Gloves boost it.
- [ ] Cruel Shot (Seels → Fool, 3 cost): the Fool Shoots an Arrow for 30 damage, Maim 30: Seels applies it (enemy loses 30 Strength this turn) and Seels gains the 1 Blood, not the Fool. If Seels is dead, the Maim still applies but nobody gains Blood. Does nothing without an available Arrow (glows red). Upgraded: no Exhaust.
- [ ] Double Down (Ironclad → anyone, 1 cost, Exhaust): both players get One-Two Punch 1 (2 upgraded): their next Attack(s) this turn are played twice.
- [ ] Vicious Strike (Silent → anyone, 1 cost): the partner deals 6 (9) damage with both players' modifiers (Strength, Vigor, crit…), then applies Poison equal to the HP lost. Fully blocked = no Poison.
- [ ] Royal Scheme (Regent → anyone, 0 cost, Exhaust, upgraded Retain): the partner's Hand fills with random Colorless cards. For the rest of the turn, each Colorless card they play gives the Regent a copy costing 0 for the combat.
- [ ] Expy (Necrobinder → anyone, 2 cost, 1 upgraded, Exhaust): the partner Summons an Osty with the Necrobinder's Osty's current HP. Card preview shows that HP in combat.
  - [ ] At the start of the next player turn, the copy goes away. If it survived, the Necrobinder Summons its remaining HP.
  - [ ] Partner who already has an Osty (another Necrobinder): the copy only adds Max HP, and only that Max HP is taken back.
- [ ] CONNECT (Defect → anyone, 2 cost, Ethereal; upgraded not Ethereal): each Orb the Defect Evokes is Channeled by the partner too. Each Power the partner plays gives the Defect 1 Focus.
- [ ] Impromptu Lesson (Fool → anyone, 2 cost, 1 upgraded):
  - [ ] Partner's Strikes also Shoot an Arrow at the same enemy (random if it died) for the Strike's base damage. A non-Fool partner gets an Arrow slot (arrow UI shows up). No Arrow available = no extra shot.
  - [ ] Partner's Defends give them Aim equal to the base Block.
  - [ ] The Fool gains Aim equal to the unblocked damage of the partner's Arrows.
- [ ] Each Team-Up shows the right "Team-Up: Class" line on both sides (Fool → "Fool"), and only shows up in loot with the right classes in the run.

**Visuals**
- [ ] The 10 portraits look right (center-cropped to the card ratio). Vicious Strike, Expy and Impromptu Lesson art was small (~400px wide), so the big versions are upscaled and may look soft.
- [ ] No power icons yet for Fool-ow Up Attack, Royal Scheme, Expy, CONNECT and Impromptu Lesson (listed in `MISSING_IMAGES.tsv`).

**Decisions I made**
- Your answers: Cruel Shot deals 30. Impromptu Lesson's Arrow is an extra shot, and the partner gets a slot if needed. Expy's remaining HP goes to the Necrobinder. Vicious Strike's Poison = HP lost.
- "Base damage" = the card's Damage value before modifiers (or its calculated damage for cards like Perfected Strike). "Base Block" works the same way.
- Fool-ow Up's blast comes from a hidden Energy-tagged token owned by Shion ("Fool-ow Up Blast", same art). It's never put in a pile, so it doesn't count as a played card (no Maid Outfit or Spirit Burst trigger).
- Cruel Shot has no Shoot tag: otherwise Seels would get an Arrow slot just for holding it. Cards can now name who gets credit for their Maim (`IMaimCredited` in `MaimHelper.cs`). Only Cruel Shot uses it.
- Expy copies the Osty's **current** HP, and killing the copy can count as an Osty death for other effects.
- CONNECT: the CONNECT copy the partner plays doesn't give Focus itself.
- Royal Scheme counts any Colorless card the partner plays this turn (not only the ones it made). X-cost copies keep X.
- Double Down uses the game's One-Two Punch power (the "see One-Two Punch" note).
- Dual Strike and Vicious Strike now share the "both players' modifiers" code (`Helper/TeamUpAttackHelper.cs`). Dual Strike should play exactly as before.
- Aim Assist: Exhaust (added on request).

## 39. Fry pass (Al notes): names, costs, relics, Team-Ups, card art

**Setup**
- [ ] Re-export the .pck (109 new Fry card portraits + big versions; localization changed: `cards.json`, `powers.json`, `relics.json`, `orbs.json`, `monsters.json`).
- [ ] Old saves/runs holding Fry's renamed cards or relics may lose them (the IDs changed, e.g. `FRY_TODO1` → `FRY_ALL_YOUR_POWERS_COMBINED`).
- [ ] Sacred Bow and Arrows only exists in the **beta** build. Check the main build still loads and shows the other 9 Fry Team-Ups.

**Renames (the cards' effects are unchanged)**
- [ ] The 26 TODO cards show their names: All Your Powers Combined, Stealth Mentor, Big Good, Turns Red, Regenerating Mana, Defend Command, Fast as Lightning, No-Sell, Unbelievably Impatient, Fission Mailed, Salt the Earth, Praetorian Guard, Time Master, Out-Gambitted, Curb-Stomp Battle, Right on the Tick, Master of All, Double Tap, Mana Drain, Crippling the Competition, I Will Tear Your Arms Off, Multi-Melee Master, Affably Evil, Combat Pragmatist, Faux Affably Evil. Their powers are renamed too.
- [ ] Nuke is now Slap-On-The-Wrist Nuke.
- [ ] No Endor Holocaust (was TODO 6) is **trashed**: it never shows up in rewards, shops or random generation.

**Cost changes**
- [ ] Energy: Razor-Sharp Hand 2, Just in Time 2, Call on Me 1, Kinda Busy Here 2, Scotty Time 2, What Were You Thinking? 2, Mecha Expansion Pack 2, Time Master 2, Out-Gambitted 2.
- [ ] Now cost Stars: Implausible Deniability 0+3★, Bottomless Magazines 0+1★, Last Chance Hit Point 0+5★, Curb-Stomp Battle 0+5★, Casting A Shadow 0+1★, Fake Texting 0+1★, Rule of Cool 1+1★, Summon Bigger Fish 1+2★, Salt the Earth 1+1★, Praetorian Guard 1+1★.
- [ ] Attack Pattern Alpha costs **X Stars** now (like Artistic License), not X energy.

**Relics**
- [ ] Starter relics are called Battleworn Cape / Pristine Cape, and the common is called Old Medal. All three have flavour text.
- [ ] Leaf Bracer (Uncommon): spending Stars gives 1 Block per Star spent.
- [ ] Strategies Manual (Uncommon): each Non-Native card played gives 1 Strength.
- [ ] Stock Valkyr Frame (Rare): unblocked Attack damage makes the Valkyrs hit the same enemy for 25% of it (rounded down, so hits under 4 damage give nothing). Valkyr damage doesn't trigger it again.
- [ ] Inhibitor Ring (Rare): the first time you reach 10+ Stars in a combat, gain 10 more. Grey once used.
- [ ] Broken Clockwatch (Rare): every time any of your Requested counters ticks down (start of turn, Just in Time, Scotty Time…), gain 1 Vigor. Several counters = several Vigor.
- [ ] Old Wand (Shop): every Request waits 2 more turns (a Request 0 becomes Request 2), then triggers twice.

**Team-Ups (Fry → partner)**
- [ ] Powerful and Helpless (Shion, 1): Shion's Patch Ups do nothing (she plays her hit animation), she can't revive (Lizard Tail, Fairy… ignored), and deals +50% Attack damage (+100% upgraded). Fry's Requests give 2 (4) Strength + Dexterity instead of their effect, including immediate ones.
- [ ] Our Mages Are Different (Seels, 2 → 1): after Seels plays a card that Blood Bent X ≥ 1, it comes back to her Hand with Cooldown and Retain, costs 0 for X turns, and does nothing if played during that time (then goes to the Discard). Fry gains 1 Star whenever he loses HP.
- [ ] Made of Explodium (Slal, 2 → 1, Exhaust): next HP loss for each player gives that much Flashback, with an Inferno-style explosion.
- [ ] Decapitation Strike (anyone, 2 → 1): partner deals 9 + Fry's Stars + their own unique buffs. Both players' modifiers apply. The preview shows the total on the partner's copy. Has the Strike tag.
- [ ] Draw Sword, Draw Blood (Ironclad, 1): Ironclad's Attacks deal +1 (+2) and give Fry 1 (2) Star(s) each.
- [ ] Perfect Poison (Silent, 2 → 1, Exhaust): each player's next Attack applies Poison equal to its unblocked damage (each hit).
- [ ] Spell Blade (Regent, 1, Innate upgraded): Fry Forges half of each Regent Forge (rounded down). Fry's Sovereign Blade costs 1 less, and each time he plays it, the Regent gets an Ethereal copy.
- [ ] SkeleBot 9000 (Necrobinder, 3, Retain upgraded, Exhaust): both players get a grey, flipped Punch Construct (20 HP) that takes attack damage for them (before Osty). At end of turn it hits the frontmost enemy once per Attacking intent and gives its owner Block once per Blocking intent. A Necrobinder Summon of X adds X Blocking intents, and Fry spending X Stars adds X Attacking intents. It goes back to 1/1 each turn.
- [ ] Remote Body (Defect, 1, no Exhaust upgraded): both players Channel a Shipping Orb (Fry gets an orb slot). +1 Charge per completed Request or other Orb Evoked; at 5 it Evokes itself → next turn: draw 5, gain 5 energy and 5 Stars.
- [ ] Sacred Bow and Arrows (Fool, beta): Fry pays X Stars, and the Fool's copy costs 3 energy and Shoots X Arrows for 10 (14) each. It stops when the Fool runs out of Arrows.
- [ ] Each Team-Up shows "Team-Up: <class>" on both sides and only shows up in loot when the partner's class is in the run.

**Visuals**
- [ ] Fry's card portraits look right. They're center-cropped to the card ratio, and most source images were under 1000px wide, so the big versions are upscaled (Blatant Lies and Fission Mailed are the smallest).
- [ ] No art for Perfect Poison or No Endor Holocaust. There are no icons yet for the 6 new relics, the Team-Up powers or the Shipping Orb (all listed in `MISSING_IMAGES.tsv`).
- [ ] VFX not done: Shion's enemy-style death with Powerful and Helpless, Fry's glitch effect on completed Requests, Our Mages' blue-blood Stars effect, Perfect Poison's green hit tint, Spell Blade's blue flame. Made of Explodium's explosion IS done.

**Decisions I made**
- Your answers: No Endor Holocaust is renamed + trashed. Star-only costs are 0 energy + Stars. Fake Texting is unchanged. All 10 Team-Ups are in.
- "Prestine Cape" is spelled **Pristine Cape**. I also fixed sheet typos in the flavour text ("loosing", "despondant").
- Salt the Earth's art comes from `scorched_earth.png`.
- Corrupted Punch Construct: 5 damage per Attacking intent and 5 Block per Blocking intent (`//todo` in `CorruptedPunchConstructPower`). Remote Body costs 1 (`//todo : choose cost`).
- Our Mages Are Different: X = the Blood actually Bent. X = 0 gives no Cooldown. Exhausting Blood Bend cards don't come back.
- Recycled Animation is left as "the first time you spend Stars each turn" (the sheet's "first #1# Stars" reads the same at 1).
- Stealth Mentor still picks the cards at random (the sheet doesn't say who chooses).

## 40. Chaos Emeralds rework, Emerald wheel (Super Form), Architect Rings

**Setup**
- [ ] Re-export the `.pck` with MegaDot: new `scenes/fx/emerald_wheel.tscn` + `.gd`, 16 icons in `images/ui/emerald_wheel/`, 8 new portraits (`card_portraits/emerald_power_{slow,avatar,bullet,extra}.png` + `big/`), and replaced Ivy / Water portraits. New `.cs` files need their `.uid` (EmeraldPowerCard, EmeraldPowerSlow/Avatar/Bullet/Extra, Powers/EmeraldPowers, Strife/EmeraldWheel). Build both branches, then launch.

**Chaos Emeralds (outside Act 4: the card goes into the Draw Pile at the start of each combat)**
- [ ] Purple → Vision: 1 (2) Intangible + Counter Strategy 2 (4).
- [ ] Cyan → Water: unchanged effect (copies every Power you played), now free. The draw cost reduction and the upgrade are gone.
- [ ] Green → Ivy: this turn (upgraded: this turn and next), the debuffs you apply to others are doubled (negative Strength/Dexterity too).
- [ ] Yellow → Slow: every enemy takes +50% (+100%) Attack damage this turn, +10% per card played after it. Gone at the end of your turn.
- [ ] Blue → Avatar: the next Power card you play is played 3 (5) more times.
- [ ] Red → Bullet: this turn, your Attack damage ×2 (×3).
- [ ] Grey (also Necrobinder / other characters) → Extra: 2 (3) Free Attack, Free Skill and Free Power.
- [ ] Yellow / Blue / Red / Grey lost their old effects (first card free + merchant, extra energy, Vulnerable Block, Glam). Loading an old save with a Yellow Emerald still works.
- [ ] Emerald Power keyword: the card costs 0 even with cost-raising effects, it's Retained at the end of turn (it shows "Retain"), and it Exhausts when played (Vision too, though it's a Power). Playing one no longer exhausts the other Emerald Powers.

**Emerald wheel (Act 4, Super Form)**
- [ ] With Super Form, no Emerald Power is added to the Draw Pile at the start of the fight.
- [ ] A button with your own Chaos Emeralds icon sits above the draw pile button (it follows it when the pile slides in / out), only during fights with Super Form. It no longer covers the Crit display. Hover shows its tooltip.
- [ ] Clicking it opens the wheel: Super Form at the top, then Water, Vision, Ivy, Avatar, Slow, Bullet, Extra clockwise. Hovering a section shows the card; for a greyed-out one, the "already used" / "you don't have it" box sits right of the card (not behind it).
- [ ] Picking a power adds it to your hand and greys it out for the fight. Clicking outside the ring / right click closes it.
- [ ] Killing an enemy makes ONE used power (random) available again. The button dims once nothing is left.
- [ ] Super Form section: turns off the Ring protection (you lose HP instead of Rings), the aura / particles / sparks and the yellow Ring segment on the health bar. Picking it again turns everything back on. The icon shows the on/off state.
- [ ] Gamepad: the button can be focused and selected; in the wheel, the left stick points at a section, D-pad left/right steps around (up = top, down = bottom), confirm picks, back closes.
- [ ] Multiplayer: picks and toggles by one player show up for the others (card in their hand, aura off) with no desync. A pick made during the enemy turn waits for the next player turn.

**Architect (Act 4)**
- [ ] Damaging the Architect gives the attacker that many Rings (pets / Osty: their owner). Blocked damage and hits while he's protected give nothing.
- [ ] His summons have no Ring Bounty at all.
- [ ] Multiplayer only: he has Balance in All Things. When he himself kills a player (not a summon's kill), he gains 100 Strength. Solo: no such power.
- [ ] Doom on him stays through phases (summons → check → summons) until it triggers. When it empties a check's bar, that Doom is used up and doesn't break the next check by itself.

**Visuals**
- [ ] New portraits look right (center-cropped to the card ratio). The Ivy beta portrait is still the old art.
- [ ] Ivy / Avatar / Bullet / Balance in All Things use the default power icon (listed in `MISSING_IMAGES.tsv`).

**Decisions I made**
- Your answers: an enemy death refreshes one random used wheel power; the "exhaust all other Emerald Powers" rule is gone; Doom is used up only when it triggers; the new cards are Skills (Vision stays a Power).
- "Loses Strength when damaged" was already gone since the DPS-check rework (Make Your Point's old effect), so only the Rings part was added.
- Rings to the attacker = the unblocked damage he suffered (same number as his score, before his 1 HP cap). Multi-hit attacks give Rings per hit.
- Slow is a separate "Slow" power (shows the % directly, like the base game's), so it doesn't stay on enemies after your turn. The Slow card itself doesn't count toward the +10%.
- Bullet stacks additively if two are played the same turn (×2 then ×4).
- Extra's Free Skill can be used up by another Emerald Power (they're Skills).
- The wheel closes after each pick, including the Super Form toggle. Ring protection turned off still keeps the Super Form music.
- The Ring Bounty tunables were removed from `StrifeConfig`; the `RingBounty` power is kept, unused.

## OverDrive / Hyper Guard art / Fae Return (2026-11-26)

**OverDrive (was Dark Arts)**
- [ ] Card and power are named OverDrive; card text, power tooltip and the aura still work (aura key renamed to `overdrive`).
- [ ] New OverDrive and Hyper Guard portraits show (normal + big). Beta-art portraits are unchanged.
- [ ] Open the project in MegaDot once so the renamed / replaced images get reimported before exporting.

**Fae Return**
- [ ] Costs 2.
- [ ] Counts a gift when an ally's card adds cards to your piles (hand, draw, discard, exhaust, play) — including modded cards that use a plain add (e.g. Team Blast-style copies) and vanilla generated cards (Pal Armor, Largesse...). One gift per ally card play, however many cards it gave.
- [ ] Counts a card whose ownership is transferred to you by another player.
- [ ] Doesn't count cards you create for yourself, even during an ally's card play (e.g. your own power reacting to their card).

**Decisions I made**
- Renamed the classes/IDs too (`ShionOverdrive` / `Overdrive`, IDs `SHION_OVERDRIVE` / `OVERDRIVE`) — old saves holding Dark Arts lose that card.
- Gift tracking moved to a combat singleton (`CardGiftSingleton`) that watches cards entering combat piles, since many card adds never reach the combat history.

**Emerald Slow → base game Slow**
- [ ] Emerald Power Slow applies the base game's Slow (its icon and tooltip), starting at 50% (100% upgraded) right after the card is played, then +10% per card.
- [ ] It ends at the end of your turn: Slow disappears from enemies that had no other Slow.
- [ ] On Bygone Effigy (native Slow) or an enemy under Extreme Speed: the % is added to their Slow, the damage bonus is one shared % (no more double-multiplying), and their Slow stays after your turn.
- [ ] Extreme Speed's Slow still ends on schedule when it runs out, even if Emerald Slow was played on top.
- [ ] With Ivy active, it starts at 100% (200% upgraded). Artifact blocks it (one charge).
- [ ] Multiplayer: the Slow % matches on every client.

## 41. "Change Pending L" pass (Al notes, 2026-11-27)

**Setup**
- [ ] Open the project in MegaDot once so the new/replaced portraits get imported (Slal: Elaborate Flourish new; Anvil Gag, Funny Gag, Fresh Idea replaced. Fry: Draw Aggro, Anything You Can Do, its 6 new tokens, No Endor Holocaust), then re-export the pck.
- [ ] Both DLLs built (live + beta refs).

**Seels**
- [ ] Combo Meter is Rare, Recall Blood is Uncommon.
- [ ] Finishing Explosion costs 1 and is in the token pool (can show up from random token generation). Final Rush costs 1.
- [ ] Pin Them Down+ still adds plain Slashes (not Slash+), in hand and draw pile.
- [ ] Gambling Addiction: Erratic (cost randomized on draw, even if nothing else made you Erratic this fight). Deals 1 damage to ALL. On draw: +1 damage per Erratic card you own and draws 1 more card. Ending the turn with it in hand Gambles your Hand. Eternal; upgrade = 0-cost and loses Eternal. No longer Exhausts.

**Slal**
- [ ] Enthusiastic Wave+: 1 Fresh Idea+ to ALL players (was 2).
- [ ] Slal vs Shrinking Beetle: Shrink halves Slal's HP-based size instead of snapping to 0.5, and when Shrink ends he goes back to his HP-based size (not 1.0).

**Fry: keywords and statuses**
- [ ] Argue X: loses up to X Damage Debt, the rest of X becomes Bad Faith. Hover tip shows on every Argue card.
- [ ] Command: lasts the whole fight, adds X to each Valkyr damage instance and Valkyr Block grant.
- [ ] Request X, Y and Z: one Requested counter per number, each triggers the effect. Request keyword text updated.
- [ ] Decoy Trial now shares Argue and Refuse only (Bad Faith / Damage Debt from other sources no longer shared).
- [ ] Summon Bigger Fish (0 + 2 Stars, Uncommon): gain 2 (3) Command whenever a Requested counter reaches 0.
- [ ] Double Tap: Valkyr Mark lasts the whole fight (no more turn countdown), always applied.

**Fry: cards** (each matches the sheet's new text/cost/upgrade)
- [ ] Refuge in Audacity, Desperation Attack, Just in Time, Double Tap, Crippling the Competition (now a Skill), Boots of Toughness, Call on Me, Crosshair Aware (+ Retain), Fake Texting (always Requests; upgrade loses Exhaust), All for Nothing (+ gains 1 energy), Gratuitous English, Implausible Deniability, Talking Is a Free Action, Unbelievably Impatient (Cooldown or Retain), Salt the Earth, Praetorian Guard, Combat Pragmatist, Bottomless Magazines, Claw Strike (Common), No Kill like Overkill, Slap-On-The-Wrist Nuke, Blatant Lies, Attack Pattern Alpha, Calling Your Attacks, Discarded Not Delivered, Multi-Melee Master, Kinda Busy Here, Punch Parry, Retcon, Scotty Time, Sucking-In Lines (now an Attack), Mana Drain, You Nuke 'Em, Hyper-Destructive Bouncing Ball, Rule of Cool (anyone on your side attacking counts), Ultimate Form, Turns Red (3/4), Blocking Stops All Damage, What Were You Thinking?, No-Sell (solo only), Curb-Stomp Battle, No Endor Holocaust (back: Request 10, deal 100), Decoy Trial, Mecha Expansion Pack, Actually a Doombot, Apocalypse Stroll (1 Star), Fireballs (Rare).
- [ ] New Draw Aggro (Common) shows in rewards.
- [ ] I Will Tear Your Arms Off no longer appears in rewards/shops/random generation.
- [ ] Anything You Can Do (MP): pick another player, then pick a card; both of you get it (upgraded if the card is). Options = the characters present (Regent BFS, Defect Casting a Shadow, Slal Narrative Shapeshifting, Seels Signature Laugh, Ironclad Comeback Mechanic, Silent Diagonal Speed Boost, Necrobinder Friendly Ghost, Shion Heal Thyself, Fry I Can Do Better) + The Münchausen always.
- [ ] Each of those 10 tokens: cost 1, its Cooldown, its effect and upgrade.

**Fry relics**
- [ ] Leaf Bracer: Block per Star gained. Strategies Manual: +1 Strength this turn per Request card. Stock Valkyr Frame: first card each combat free; first card bought at each merchant free. Inhibitor Ring: +1 energy whenever you spend Stars. Old Wand: Glam on a random deck card after Elite fights (Requests no longer delayed/doubled).

**Cosmo / events**
- [ ] Chaos Ring's added Defends are Eternal, still Eternal after save & reload.
- [ ] Halloween Party (MP, cursed): choose another player's basic Attack, it's Eternal (survives reload), and you get that player's starting relic. Never offered alongside Planet Egg.
- [ ] The Gambler: each "Play once" (40 Gold) gives +1 Max HP. Celebrate text says "quick to leave".

**Rings / Emerald Powers / Act 4 shrine**
- [ ] Rings are a buff (old Ring icon), no longer Gold. They absorb unblocked damage 1:1 for anyone (no Super Form needed); with Super Form, the wheel's top section still turns that off/on.
- [ ] Winning a fight turns leftover Rings into Gold. Rings don't carry over.
- [ ] Top bar shows a Ring counter next to Gold during fights (and while you hold Super Form).
- [ ] Ring health bar segment shows for any player whose Rings protect them. Super Form aura/music follow the Rings buff.
- [ ] Architect damage and Ring Bounty give Rings (the buff).
- [ ] Every Emerald Power: +10 Rings, removes the previous Emerald Power effect, Retained, costs its listed energy (Vision 1), free when picked from the Super Form wheel.
- [ ] Water / Vision / Ivy / Slow / Avatar / Bullet / Extra lasting effects work as on the sheet (Extra's Replay sticks to the card for the fight).
- [ ] Act 4 shrine: full heal, then choose Placeholder A (50 Rings at the start of the next fight), B (pick 1 of 3 upgraded Rares, skippable) or C (random Rare relic + empty potion slots filled with Rare potions). No more 100 Gold.

**Decisions I made**
- Your answers: Argue = lose X Damage Debt, rest as Bad Faith. Command lasts the fight. Broken Clockwatch kept as is (sheet text duplicated Old Wand). Emerald costs as listed, Vision 1, free from the wheel. Rings last one fight and become Gold.
- Rings protect without Super Form. Super Form only adds the on/off toggle.
- Yellow Emerald (Slow) counts energy from `PlayerCmd.GainEnergy` (cards, Energy Next Turn...) but not the turn's energy reset.
- Ivy's Weak (upgraded only) triggers once per Attack command on each enemy hit. Bullet heals 1 per Vulnerable enemy hit per attack.
- Old Wand enchants a random eligible card (no choice). Stock Valkyr Frame's free card is per merchant visit.
- Gambling Addiction stays a Skill; its damage is now normal (powered) damage.
- Boots of Toughness+ = Argue 5 (`//todo`: sheet upgrade text is stale). Kinda Busy Here+ = 6 Block per counter (`//todo`). Hyper-Destructive Bouncing Ball+ = 1 more starting hit (`//todo`; it's 0 energy now). Bottomless Magazines+ = Retain (`//todo`).
- No Endor Holocaust hits a random enemy if the chosen one died before the Request triggers.
- Mecha Expansion Pack's 7 Strength / 7 Dexterity are permanent, once per counter (3 counters). Shrink still 3 (`//todo`).
- The Gambler's Max HP only comes from "Play once" (not "Play until you win").
- Shrine choices are relics named "Placeholder A/B/C" with the default relic art (A uses the Ring icon). New cards/relic/power without art are in `MISSING_IMAGES.tsv`.
- I overwrote the existing Anvil Gag / Funny Gag / Fresh Idea portraits with the new art (old ones are in git).

## 42. Emerald Passive / Burst rework + harder Architect (2026-11-27)

**Setup**
- [ ] Both DLLs built (live + beta refs). No new images (no pck re-export needed for this pass).

**Emerald passives** (each held Chaos Emerald, solo or combo, applies its passive at the start of every fight, Super Form or not; visible as a power with its wheel icon)
- [ ] Water: the first Power you play from your Hand each fight is played an additional time (then the passive is gone for the fight). Emerald Powers and autoplays don't count.
- [ ] Vision: each enemy attack that hits you (multi-hit = once) gives +1 card at the start of your next turn (Draw Cards Next Turn).
- [ ] Ivy: per hit of your Attacks, blocked damage applies 1 Weak, unblocked damage applies 1 Poison (both on a partly blocked hit).
- [ ] Slow: each energy gain during your turn (cards, Energy Next Turn...) draws 1 card. Not the turn's energy reset, not on the enemy turn.
- [ ] Avatar: end of turn, +1 energy next turn per card in Hand (unchanged).
- [ ] Bullet: heal 1 per Vulnerable enemy you attack (unchanged).
- [ ] Extra: the first card you play from your Hand each turn is played an additional time. Emerald Powers are skipped and don't use it up.

**Emerald Powers = Bursts** (costs unchanged; +10 Rings; Retained; free and added to Hand from the wheel vs the Architect)
- [ ] Playing an emerald's card turns ONLY that emerald's passive off: its tooltip shows "Turns off at the start of your next turn" in red, and it's removed at the start of your next turn (still works until then, e.g. Avatar at end of this turn).
- [ ] Playing an Emerald Power no longer removes the other emerald effects.
- [ ] Water: plays copies of the first 3 (5) different Powers you played this fight (Emerald Powers excluded). In-combat preview "(Copies N)".
- [ ] Vision: 1 (2) Intangible, Counter the next 1 (2) hindrance(s). No more extra draw.
- [ ] Ivy: Ivy Burst power, this turn debuffs you apply to enemies are doubled (tripled), incl. the Ivy passive's Weak/Poison. Debuffs on yourself aren't.
- [ ] Slow: Slow Burst, this turn (this turn and next) gain Rings equal to the unblocked damage you (or your pets/Osty) deal. Stacks with the Architect's own Rings.
- [ ] Avatar: gain 1 (2) energy. The next card you play costs all your energy (cost shows your current energy in Hand), and is played X more times (X = energy spent). An X-cost card stays X and also gets the X replays. Paying 0 = no replay, still used up.
- [ ] Bullet: Bullet Burst, this turn your Attacks deal +20% (30%) per different visible debuff on the target (shows in damage previews).
- [ ] Extra: draw until your Hand is full ("(Draw N)" preview), then every card in Hand is free this turn. Upgrade: 3 → 2 cost.
- [ ] Relic tooltips: passive text + "add X to your Draw Pile; playing it turns this off from your next turn on". Emerald Power keyword text updated.
- [ ] MP: two players with emeralds, both use bursts/passives, no desync (esp. Avatar burst and Extra/Water extra plays).

**The Architect (harder)**
- [ ] Make Your Point attack: 150 total (225 at Ascension 9), was 100/150.
- [ ] Check health bar: 450 base (600 at Ascension 8), was 300/400, × players × (1 + 0.5 × extra players) → solo ×1, 2p ×3, 3p ×6, 4p ×10, then +20% per attack he made.
- [ ] Every summon gets Perfected Design (borrowed Ring Bounty icon): double damage dealt, half damage taken.
- [ ] Buff cycle: Strength, Intensify, Block, Vigor, Intensify, Strength, Heal, Intensify, Vigor, Impatience (3 Intensify per 10 instead of 1). His buffs start one tier up (first Strength = 4, Plating from the first Block).

**Decisions I made**
- Your answers: "initial damage" = the damage he deals; a Burst only turns off its own emerald's passive; spec value upgrades replace the -1 cost upgrades, Extra upgrades 3 → 2 cost; Vision counts each enemy attack.
- Passives are visible powers applied by the relics (wheel icons reused). Bursts with a lasting part are their own powers reusing the same icon (the intended images).
- Water passive is once per fight ("each fight"); Extra's is once per turn. Both skip Emerald Powers so a Burst is never doubled, and only count plays from the Hand.
- Water Burst: "unique" = different card names; counts Powers you played from anywhere (autoplays too), in order.
- Ivy Burst doubles debuff amounts you apply to enemies only. Slow Burst counts unblocked damage. Bullet Burst counts visible debuff types only.
- Avatar Burst's "becomes X-cost": it costs exactly your current energy (cards can't become true X-cost), so the card's own numbers don't scale with X; it's the Replay X that does.
- Extra Burst: "your hand" = the cards in Hand after the draw.
- Architect numbers (all in `Strife/StrifeConfig.cs`): CheckAttackDamage 150/225, CheckHpBase 450/600, CheckHpPerExtraPlayer 0.5, StartingTier 1, new BuffCycle, PerfectedDesignDamageDealt 2 / Taken 0.5. Easy to crank further.

## Our Mages Are Different rework (2026-11-27)

- [ ] Partner plays an Exhaust Blood Bend card with Blood ≥ 1 (Hack, Blood Bath, Blood Cage, Blood Prison, Exsanguination, Scarlet Shadow, Blowout Blast): it isn't Exhausted. It comes back to Hand with Retain, free, Cooldown X (gray art, clock shows X).
- [ ] Same with 0 Blood (X = 0): it goes to the Discard Pile instead of being Exhausted, with no Cooldown.
- [ ] Playing it while on Cooldown does nothing and sends it to the Discard Pile, not the Exhaust Pile.
- [ ] Blood Bend cards without Exhaust (Payback Time, upgraded Exsanguination) no longer get Cooldown.
- [ ] Cards Exhausted by something else (e.g. Team Blast) still Exhaust.
- [ ] Replayed cards (e.g. Double Tap style) only come back once, after the last play.

**Decisions I made**
- "Lose Exhaust" is checked when the card is played, so the card text still shows Exhaust. Only cards that actually Blood Bent are affected (no keyword marks Blood Bend cards before they're played).
- The old version only fired on cards headed to the Discard Pile, but it checked that pile before the card had left the Play pile, so it probably never worked.

## 43. Emerald Powers effect change (2026-11-27)

Setup: re-export the pck (no new images; the Bullet Burst power was deleted, the other Burst powers keep the wheel icons).

**Water (Cyan)**
- [ ] Card costs 3 (upgraded 2).
- [ ] Passive: the first Power you play from your Hand each turn adds an Ethereal copy of itself to your Hand. Resets every turn. Emerald Powers don't trigger it.
- [ ] Burst: plays a copy of every Power you played this fight (duplicates count, Replays don't, Emerald Powers skipped), then ends your turn. The in-combat "(Copies N)" preview matches.

**Vision (Purple)**
- [ ] Passive: enemy Attack damage you take is 3 lower, and the enemy intents show the lower number. Burst unchanged.

**Ivy (Green)**
- [ ] Passive: each Skill you play applies 1 Poison to a random enemy (a Replayed Skill triggers it once per play). Burst unchanged.

**Avatar (Blue)**
- [ ] Burst: gain 1 (2) energy, then choose a card in your Hand. While in Hand it costs all your energy, and it's played X more times (X = energy spent).
- [ ] The chosen card stays X-cost over turns (also after being discarded and redrawn) until you play it, then goes back to normal. Using the Burst twice keeps both cards.

**Bullet (Red)**
- [ ] Burst: Stun ALL enemies. Costs 2 (upgraded 1).

**Slow (Yellow)**
- [ ] Passive: unblocked Attack damage you deal gives Rings equal to half of it, rounded down per hit (a 5-damage hit gives 2).
- [ ] Burst: this turn, Rings equal to the damage you deal, blocked damage included (upgraded: twice). Pets count. Lasts this turn only.

**Extra (Grey)**
- [ ] Passive: at the end of your turn, a random card in your Discard Pile that has no Replay gains Replay 1 for the rest of the fight. It runs before your Hand is discarded.
- [ ] Burst: plays a copy of every card you played this turn (Emerald Powers skipped). The "(Copies N)" preview matches. Still costs 3 (upgraded 2).

**Decisions I made**
- Your answers: Avatar keeps its energy gain (+1 when upgraded), and the X-cost lasts until the card is played. Water and Bullet upgrade to -1 cost. Slow's Burst counts all damage.
- Slow's passive rounds down per hit and only counts your own Attacks. The Burst also counts pets, as before.
- Vision's -3 is applied before multipliers like Vulnerable (it's an additive modifier), so a 10-damage hit with Vulnerable deals (10-3)×1.5 = 10.
- Water and Extra Bursts auto-play generated copies (random targets), like the old Water Burst. Their copies count as played cards for other effects.
- Extra passive: "without Replay" = Base Replay 0. Curses and Statuses can be picked too.
- Deleted the old Slow energy patch and the Bullet Burst power (both unused now).

## 44. Valkyrs, Request forecast, Fry health bar, Architect rework (2026-11-28)

Setup: re-export the pck in MegaDot. New images to import: `images/valkyrs/*.png` (7 Valkyrs), `images/sprites/seels/character_seels_die.png`; replaced: `card_portraits/shion_hyper_guard.png` and `big/shion_hyper_guard.png`. The beta-art portrait wasn't touched.

**Art**
- [ ] Hyper Guard's card shows the new art (center-cropped to the portrait's shape; check nothing important got cut on the sides).
- [ ] Seels' death plays the new 6-frame animation (blood draining, collapse) and holds on the last frame.

**Health bar**
- [ ] Bad Faith: a red "+X" right above the Block icon (also when there's no Block). X = what's left of it this turn; it drops as hits get absorbed, and comes back next turn.
- [ ] Damage Debt: a "-X" right of the health bar, flashing red ⇄ orange. With Seels' Blood shown, it sits after the Blood number without overlapping. It's hidden while Refuse is active (like the pulsing HP segment).
- [ ] Both power icons are still in the buff row (hover tips).

**Request forecast**
- [ ] Requested no longer shows in the buff row.
- [ ] Left of the screen (below the multiplayer player list in MP), a "Requests" panel lists pending Requests, soonest first: turns left, character icon, then intent icon + amount for each effect. Rows with the same turn count and player are merged. The soonest row is highlighted.
- [ ] Two players on the same character: their name shows next to the icon.
- [ ] Shows 3 rows by default, the rest scrolls (mouse wheel). Clicking the header shows up to 7 rows; again to shrink.
- [ ] Controller: the header can be focused; select toggles the size, up/down scroll the list. Check that focusing it doesn't break hand / end turn navigation.
- [ ] Hovering a row shows the Requests' cards. Hovering the header shows a short explanation.
- [ ] Valkyr amounts (Salt the Earth, Curb Stomp, Attack Pattern Alpha, What Were You Thinking, Praetorian Guard) include Command, and update when Command changes.
- [ ] The panel hides when there are no Requests, and doesn't overlap the player, relics or draw pile at 16:9 and 16:10.
- [ ] Position (fixed 2026-11-28, it was at the bottom of the screen): just under the relic bar in solo, under the player rows in MP, never below the energy counter. With many relics / 4 players, it shows fewer rows instead of going down ("▼ N" in the header).
- [ ] Request cards played by another character (Shion / Seels / Slal / a vanilla character, e.g. from a random card effect): the row shows that character's icon, the Valkyr still comes, Command is 0 so Valkyr amounts are the card's base values. Only Seels and Shion have Valkyr lines. A character from another mod with no top-bar icon shows its initial instead.
- [ ] MP: another player's Requests show in your list with their icon, and their Valkyr comes when theirs resolve.

**Valkyrs**
- [ ] Attack Requests (Cape Swish, Salt the Earth, Curb Stomp, Attack Pattern Alpha, What Were You Thinking, No Endor Holocaust): Red or Yellow flash in left of the enemies, fly above them, then the attack hits.
- [ ] Block (Praetorian Guard): Green or White appear behind the player, the player glows in their colour, then the Block.
- [ ] Support (Bottomless Magazines, Expendable Clone, Mecha Expansion Pack, Scotty Time, Fake Texting, Gratuitous English): Violet or Blue behind the player, glow, then the effect.
- [ ] Appear / leave with a beam in their colour and a snap-in/out (the "instant transmission").
- [ ] Request 0 (immediate) and Requests ticked down by Scotty Time / Right on the Tick also bring a Valkyr.
- [ ] Powerful and Helpless: no Valkyr (the effect is replaced).
- [ ] ~20% of the time, with Seels or Shion as the Request's owner, an exchange plays (Valkyr bubble + character bubble). Shion uses the Berserk lines while Berserk. Seels: Noire "galpal" line solo only, Blue "HANDLE them" line MP only. Shion: Yellow MP lines MP only.
- [ ] MP: both clients see the same Valkyr and the same line (no desync).

**Architect (Act 4)**
- [ ] Act 4 transition: the cutscene still plays, Super Form is given, but no missing emerald relics anymore.
- [ ] Fight start: the 7 emeralds circle above the Architect; the Emerald wheel button flashes; no emerald passive is on and every wheel section is unavailable (own combo emerald included).
- [ ] Turn 1: he summons an unfought boss (order: 2 of the visited Act 1, 2 of the other Act 1, 2 of Act 2, 1 of Act 3). One emerald leaves the circle; the boss gets Emerald Bearer (emerald icon) and that emerald's challenge is on.
- [ ] Then he alternates buff / elite summon (one elite at a time, next to the boss), gaining 30 Block × players each time.
- [ ] His health bar is shown the whole summon phase (10× the old DPS-check bar). While anything he summoned is alive he takes 25% damage (and gives 25% of the Rings).
- [ ] Beating the boss: every player gets that emerald (solo relic if they didn't have it), its passive turns on right away, its wheel section opens, the button flashes, the challenge goes away.
- [ ] Emptying his bar: all summons vanish (a boss still carrying its emerald gives it back), he says a line and is stunned. His bar comes back (DPS-check size) and he attacks every turn, harder each time, until it's emptied again.
- [ ] Then the next boss right away (his debuffs are cleared). After the 7th boss's DPS check, he's defeated.
- [ ] Try emptying his bar with an AoE that also hits his summons (summons vanish mid-attack: check for errors).
- [ ] Minion: summons have Minion. Feed / Hand of Greed / Book Repair Knife don't trigger on them.
- [ ] Growing Impatience: every 10 (Limit) cards you play, ALL enemies gain 10 Strength + 20 Vigor. The 3rd time in your turn, your turn ends. Counted per player. The clock shows cards left before the next one.
- [ ] Rings: an unblocked Attack hit is reduced by your Ring count, Rings aren't spent. If any damage still gets through, Rings ÷10 (rounded down). Non-attack damage (Poison, HP loss) isn't reduced. Super Form toggle still turns it off.

**Decisions I made**
- Your answers: emeralds are stripped and won back by every player; Impatience procs every Limit cards (3rd ends the turn); Rings divide only when HP is lost; 25% damage while summons live.
- Super Form is still given at the transition (not only after all 7 emeralds): the spec has the Emerald button flash at the fight start, and the button only exists with Super Form. The emerald sections stay unavailable until won back.
- Players keep their own combo emerald relic (it unlocks Act 4), but its passive and wheel section are seized like the others until its boss is beaten.
- A boss's emerald challenge only lasts while that boss fights. Red's challenge (Ritual on enemies) loses 1 Ritual per enemy when it ends.
- The emerald goes to the first creature of the boss encounter; the whole encounter must be beaten to win it back.
- Bad Faith / Damage Debt keep their power icons; only Requested was taken out of the buff row.
- The new Rings rule applies everywhere Rings exist, not only in the Architect fight.
- Elites: one at a time from the old elite list (it loops), max boss + 1 elite alive (`MaxGroupsAlive`). The buff cycle (Intensify, Impatience…) is unchanged. Tunables in StrifeConfig, guesses marked `//todo : choose value` (Block per move, max groups).
- Summons vanish with Escape (no death: no Fatal, no death hooks); the vanishing is instant.
- Requests with several effects pick the Valkyr by their main effect: any damage → Attack. Curb Stomp and What Were You Thinking are Attack.
- Draw / Energy / buffs use the Buff intent icon; "add a card to hand" (Fake Texting) uses the status-card intent. Bottomless Magazines shows "+" (it draws to a full hand).
- The request dialogue lines are repeatable (the sheet's "Is Repeatable?" boxes are all empty but one-time lines would run out fast at 20%).
- Valkyr pick, talk chance and line are 3 rolls on the shared Niche RNG every time, so MP stays in sync (it shifts later Niche rolls compared to before).

## 45. Chaos Telephone replaces the plural Chaos Emeralds (2026-11-28)

**Setup**
- [ ] Re-export the pck (new images: `images/relics/chaos_telephone.png`, `chaos_telephone_outline.png`, `big/chaos_telephone.png`).

**Changes**
- [ ] The 7 plural "Chaos Emeralds" relics are gone (classes + loc removed). Seek / Emerald Challenge always gives the singular Emerald.
- [ ] With all 7 Emeralds unlocked in your save: Seek → win the Emerald Challenge Elite → you get your Emerald **and** a "Chaos Telephone" relic reward on the reward screen.
- [ ] Without all 7 unlocked: no Telephone reward, Emerald only.
- [ ] Emerald Challenge card text says "...and a Chaos Telephone reward" (and shows the Telephone hover tip) only when it will grant one.
- [ ] Save & quit on the reward screen, reload: the Telephone reward is still there.
- [ ] Two Emerald Challenge copies in the deck: only one Telephone reward.
- [ ] Act 4 starts after the Act 3 boss only if ALL players hold a Chaos Telephone (MP: test one player without it → no Act 4).
- [ ] Super Form's Emerald wheel button now uses the singular Emerald icon.
- [ ] Shion "A Taste of Power", Slal and Seels Emerald epochs still unlock from winning with the singular Emerald.

**Decisions I made**
- The Telephone is a skippable relic reward (as asked: "added to the battle rewards"); skipping it means no Act 4 that run.
- If you already hold your own Emerald, the Challenge still offers the Telephone (no Emerald).
- Old runs saved holding a plural Emerald relic won't load the relic anymore (removed from the game, as asked). The Special Stage card's saved `GrantsCombo` field keeps its name so cards in old saves still give the Telephone.
- The `emerald_combo_*` images stay: the Act 4 shrine still uses the grey/white ones.

## 46. Architect: Perfected Design on bosses only, passives kept (2026-11-29)

**Changes**
- [ ] Summoned bosses have Perfected Design and twice their usual Max HP, starting at full HP. Every creature in the boss's encounter gets it.
- [ ] Summoned elites don't have Perfected Design. They're still Minions and still share his Strength and Vigor.
- [ ] Perfected Design: a summoned boss deals double damage and takes normal damage (it used to take half). Its tooltip reads "Has double HP and deals double damage."
- [ ] Fight start: every emerald you hold applies its passive right away, even though all 7 still circle the Architect.
- [ ] Their Bursts stay locked while seized: the Emerald wheel sections are greyed out, and no Emerald Power card is added to the Draw Pile.
- [ ] Beat a boss: its emerald comes back and its Burst can be picked from the wheel. The passive isn't applied twice.
- [ ] A player who didn't hold that emerald still gets the relic and its passive when it comes back.

**Decisions I made**
- Creatures a summoned boss spawns later (its own summons) don't get Perfected Design. Only the boss encounter's creatures do when the Architect summons them.
- The HP doubling uses GainMaxHp once when the boss joins, so a boss that sets its own HP between phases (Test Subject…) may lose the doubling in its later phases. Check it.
- `PerfectedDesignDamageTaken` was replaced by `PerfectedDesignHpMultiplier` (2) in StrifeConfig.

## 47. Seek / Emerald rework (2026-11-29)

**Setup**
- [ ] Re-export the pck (changed `scenes/fx/emerald_wheel.gd`; new images `images/ui/ring_spin.png`, `images/ui/ring_sparkle.png`, cut from the Knuckles' Chaotix "Items" sheet).

**Seek**
- [ ] Seek shows at every rest site while you hold fewer than 7 Emeralds (no more once-per-run limit).
- [ ] Seek opens a wheel of the 7 Emeralds. The ones you hold, or that an Emerald Challenge in your deck already promises, are greyed out with a tooltip saying why.
- [ ] Clicking an Emerald toggles it (green). The top section is a green checkmark, greyed out until at least one Emerald is picked. It confirms.
- [ ] Closing the wheel (right click / outside / cancel) cancels Seek, and you can still pick another rest option.
- [ ] You get ONE Emerald Challenge card. With several Emeralds, it lists every challenge, and its hover tips show every challenge and Emerald.
- [ ] Next Elite: all the picked challenges apply. Win it: you get every picked Emerald (plus the Chaos Telephone reward if all 7 were unlocked in your save).
- [ ] An old save with an Emerald Challenge from before the rework still gives your character's Emerald.
- [ ] MP: a teammate's picks show up correctly on your client (card text, challenges, Emeralds won).

**Emeralds**
- [ ] Emerald Power cards are no longer added to the Draw Pile in any fight.
- [ ] The Emerald wheel button shows in EVERY fight once you hold an Emerald. Each held Emerald's power can be added to your Hand once per fight. Outside Super Form it costs its normal energy; in Super Form it's free.
- [ ] Killing an enemy no longer makes a used Emerald Power available again (Super Form included). Team Blast still resets on kill in Super Form.
- [ ] A used Emerald's relic icon greys out for the rest of the fight. Its tooltip and the wheel both say "You completely used up this Emerald's energy." Normal again next fight.
- [ ] Without Super Form, the wheel's top section is greyed out ("Requires the Super Form relic").
- [ ] Elite or Boss fight: each hit that deals damage to an enemy gives 1 Ring per Emerald held (7 Emeralds = 7 Rings). Pets count. Nothing in normal fights.
- [ ] Each passive only applies with 1+ Ring and spends 1 Ring each time (Vision: per enemy attack hit; Water/Ivy/Slow/Avatar/Bullet/Extra: per trigger). At 0 Rings they do nothing.
- [ ] Relic descriptions list the passive, the Ring gain and the Ring cost.

**Rings**
- [ ] With 1+ Ring, an enemy attack hit that would cost HP costs NO HP, and you lose all your Rings. Next hit goes through normally.
- [ ] Losing Rings (hit, passive spending) throws spinning rings out over the 180° above the character: 1 for a passive, more for more Rings (up to 32, two speeds). They fall, bounce once, blink and vanish with a sparkle.
- [ ] Super Form's protection toggle still turns this off and on.

**Act 3 → 4 cutscene**
- [ ] The Emeralds you collected come out of your body and spin. Your Chaos Telephone flashes, then the missing ones fall from above into the orbit. Then the pulse / converge / white fade as before.
- [ ] You end the cutscene holding all 7 Emerald relics + Super Form (MP: every player gets their own missing ones).
- [ ] The orbit is centered on your lying body, also for modded characters (Seels, Slal, other mods'), and its upper/back half passes behind the body.

**Act 4 Architect**
- [ ] During his opening lines, your Emeralds circle around your character (MP: everyone's).
- [ ] The far (upper) half of that ring passes behind your character, the near half in front, also for modded characters (centered on their sprite).
- [ ] Fight start: they still circle you, the passives apply. Start of turn 1: he says one of "I believe this is mine." / "Mine." / "Unfit for you, I'm afraid." / "Let us see." / "You shall be my guinea pig." and every Emerald flies from the players into his orbit.
- [ ] Emerald relic tooltips and wheel tips: stolen = red line, won back = green line, used = grey line.
- [ ] Beating a boss: its Emerald flies to each player and circles above their head (they pile up there one by one).

**Decisions I made**
- The Seek wheel uses the Emerald gem icons (you pick Emeralds there, not powers). The checkmark is drawn in code, so it needs no image.
- Seek can't pick an Emerald that a Challenge already in your deck promises, so the same Emerald can't be sought twice.
- The Emerald Ring gain counts any hit that deals unblocked damage to an enemy in an Elite/Boss room (the Architect's fight is a Boss room). It also works while the Architect holds the Emerald.
- Vision's reduction is decided from your Ring count when damage is calculated, and its Ring is spent after the hit. If the Rings absorbed the hit, they're already gone, so Vision spends nothing.
- The yoink happens at the start of the first player turn (after the fight-start passives). Before that, the Emeralds aren't "stolen" (that only matters for tooltips). The line uses the Architect's MonsterAi RNG, so every client sees the same one.
- `StrifeConfig`: `RingsDivisorOnHit` removed. Added `RingsPerEmeraldOnEliteDamage` (1), `RingsPerPassiveUse` (1) and `YoinkLineCount` (5).
- The "used up" grey line and greyed relic apply in every fight, not just the Architect's. Only the stolen / got-it-back lines are Architect-only.

## 2026-11-29: Escalating passive Ring cost, Argue tooltip, Punch Parry check

**Emerald passives**
- [ ] Each passive costs 1 Ring the first time it applies in a fight, then 1 more each time after (1, 2, 3...). Each passive counts on its own.
- [ ] With fewer Rings than its current cost, it does nothing (Vision doesn't reduce damage, Ivy doesn't poison, etc.).
- [ ] The passive's tooltip shows its current cost; out of combat (relic / power descriptions) the rule is explained in words.
- [ ] A passive's icon hides while you can't afford it and comes back once you have enough Rings (gaining Rings, Slow refunds, etc.). Passives with different costs show / hide separately.
- [ ] Next fight: every cost is back to 1.

**Argue**
- [ ] Every card / power whose tooltips list Argue also shows the Bad Faith tooltip right after it (Mana Drain, Talking Is a Free Action, Mismatched Magic...). No duplicate on cards that already list Bad Faith.

**Decisions I made**
- The cost goes up before the Rings are spent, so the icon refresh after spending already uses the new cost.
- `StrifeConfig`: added `PassiveRingCostIncrease` (1). `RingsPerPassiveUse` is now the starting cost.
- Punch Parry: no change. Its only "extra damage" effect is the Strength loss, which only affects Attack damage (powered) and ends with the turn. Hyper-Destructive Bouncing Ball deals Unpowered damage at the start of your turn, so Strength never touched it. Its "if you have not played an Attack" check also only looks at Attack cards played, not damage dealt.

## Ring Lockout (2026-11-29)

- [ ] When an Attack hit makes you lose your Rings, you get Ring Lockout (grayscale ring icon) after the Ring scatter.
- [ ] 1st time in a fight: 1 turn. 2nd: 2 turns. 3rd: 3 turns, etc. Next fight: back to 1.
- [ ] Hit during the enemy turn: the lockout lasts through your whole next turn and ends at the end of that enemy round (like Weak).
- [ ] While locked out, no Rings at all: Emerald Powers, Chaos Emeralds Elite/Boss hits, Yellow Emerald (Slow), damaging the Architect, Strife shrine relic, Architect starting Rings.
- [ ] Spending Rings on passives (or toggling protection off with Super Form) never gives Ring Lockout.
- [ ] Artifact blocks Ring Lockout (it's a debuff).
- [ ] Rings tooltip shows the Ring Lockout tooltip and vice versa.
- [ ] Multiplayer: each player's lockout counts separately and matches on every client.

**Decisions I made**
- Ticks down like Weak (end of the enemy turn, skipping the enemy turn it was applied in), so "1 turn" = your next turn.
- The "already happened" count is per creature per fight, and counts even if Artifact blocked the lockout.
- Icon: `images/ui/ring_lockout.png` (grayscale of `ring.png`). Its `.import` file isn't made yet: MegaDot will create it the next time it opens the project.

## Emerald passive cost display (2026-11-29)

- [ ] Each Emerald passive's buff icon shows its current Ring cost as its number (1 at the start of a fight, +1 each time it applies).
- [ ] Each Chaos Emerald relic shows that same cost as its counter during a fight, while its passive is on.
- [ ] The relic counter goes up at the same time as the buff icon when the passive spends Rings.
- [ ] The relic counter disappears when the passive turns off (after its Emerald Power) and outside of fights.
- [ ] Multiplayer: each player's numbers match on every client.

**Decisions I made**
- The passives are now Counter powers (the game only draws a number for those). They still never stack.
- The relic counter stays visible even when you can't afford the passive (its buff icon is hidden then), so you can still see the price.

## Emerald Power VFX (2026-11-29)

Setup
- [ ] Open the project in MegaDot once so it imports the new assets (`images/ui/bubble_shield.png`, `audio/sfx/bubble_shield_noise.mp3`, `audio/sfx/bubble_inhale.mp3`; no `.import` files yet), then re-export the pck.
- [x] ~~Build is broken at HEAD~~: fixed. The Counter/RingCost lines had been pasted into `EmeraldBurst` too, which is back to `Single` (as before "display Emerald prices").

Changes
- [ ] Extra: copies now play in **reverse order** (last card played first). Card text says so.
- [ ] Extra: during the copies, the game runs at 2x, the screen turns black and white, and a white VCR "◀" blinks top right. All three go away after the last copy (also if the fight ends mid-way, or you quit to menu).
- [ ] Extra: hits during the copies (hit stop) don't drop the game back to 1x.
- [ ] Slow: enemies animate at 0.8x and you at 1.3x right after playing it, through the enemy turn, back to normal at the start of your next turn.
- [ ] Bullet: ~5 waves of explosions (fire bursts, small shakes, explosion sound) around every enemy, then the Stun.
- [ ] Water: bubble shield sound, one little bubble per Power that will be replayed orbits you (dimmer when "behind").
- [ ] Water: before each copy plays, a bubble flies into the copy in your hand with the inhale sound and pops (squash, burst).
- [ ] Water: no bubbles (and no extra wait) when there's no Power to replay; leftovers fade if it's cut short.
- [ ] Ivy: green, see-through Phantasmal Gardeners rise from below the screen under each enemy, heads at their feet.
- [ ] Ivy: about once a second each one bites and the enemy is nudged left / right; they sink back at the end of your turn.
- [ ] Ivy: playing it twice in a turn doesn't add a second set.
- [ ] Vision: PowerUp animation (Cast for characters without one), then you sway left and right faster and faster with purple afterimages and settle (~1.5s normal, ~0.8s fast), then Intangible / Counter.
- [ ] Avatar: the first play is yours. For each Replay, a slightly blue double walks in from the left (alternating in front / behind you) and does the card's animation (Attack / Cast...) instead of you.
- [ ] Avatar: after the last Replay, all doubles vanish one after the other in a blue beam flash (Valkyr style).
- [ ] Avatar: try it with a Spine character (Ironclad...) and with Shion / Seels / Slal / Fry (sprite-based).
- [ ] Avatar: a card chosen with X = 0 plays once, as before, and the Burst still goes away.
- [ ] Fast mode / Instant: shorter, or no animation, with nothing stuck on screen.
- [ ] Multiplayer: no desync with each of the 7 (especially Avatar, Water and Extra); other players see the effects too.

**Decisions I made**
- Slow lasts until your next turn, Ivy's Gardeners stay all turn, Avatar doubles only do the Replays, Extra = 2x (your answers).
- Bubble sprites: frames from the "General" palette of the Bubble Shield (row 1 bubble + squash, row 2 last frame as the burst), green background keyed out, at 0.9x scale.
- Bubbles fly into the copy while it's in your hand, just before it's autoplayed (the play area only exists mid-play).
- Explosions reuse the game's fire burst VFX and the Spiny Toad explosion sound.
- Gardeners use the game's Phantasmal Gardener art, alternating tall / short skins, their attack animation as the bite.
- Avatar: the Burst now stays until the chosen card's last Replay (it used to go after the first play). Gameplay is the same: the play count is set before the first play.
- Avatar doubles are tinted a little blue so you can tell them from the player.

### Follow-up (2026-11-29)
- [ ] Extra: the black and white is real now, with no white screen. The shader is built in code, so it doesn't depend on the pck any more.
- [ ] After re-exporting the pck: Extra's text says "in reverse order", and Water shows its bubbles and plays its sounds (they never got into the old pck).

## 48. Emeralds: back to the old rules + Architect epoch (2026-11-30)

**Setup**
- [ ] No new assets. The deleted `Strife/EmeraldPassiveIconPatch.cs` (+ `.uid`) only needs a normal rebuild.

**Seek**
- [ ] Without the new epoch: Seek shows once per run, only while you don't hold your own character's Emerald. No wheel: it adds an Emerald Challenge for your own Emerald (like before 11-29). Its text says "your Chaos Emerald".
- [ ] After using it once, Seek is gone for the rest of the run (even if the challenge is still in your deck).
- [ ] With the epoch: Seek works as on 11-29 (multi-pick wheel, every rest site while an Emerald can still be sought). Its text says "Pick any Chaos Emeralds…".
- [ ] MP: a player with the epoch and one without each get their own mode, and their teammates see the same thing.

**Epoch "TODO"**
- [ ] Win a run that went through Act 4 (beat the Architect): the "TODO" epoch is obtained, in the Dreamers column (Invitation7, row 6, above Warm Embrace).
- [ ] Losing in Act 4 doesn't obtain it. Its unlock info reads "Defeat the Architect in Act 4 to reveal this Epoch".
- [ ] Next run after revealing it: Seek uses the wheel. (The run where you get it keeps the old mode: the unlock state is fixed at run start.)
- [ ] Startup log: `[Epochs] Validated … 0 problem(s)` (placeholder portrait, slot not shared).

**Passives**
- [ ] Each held Emerald's passive always works from the start of each fight, with 0 Rings. No Ring cost, no number on its icon, no counter on the relic.
- [ ] Playing its Burst still turns it off from your next turn on, for the rest of the fight.

**Emerald Powers**
- [ ] Outside the Architect fight: each held Emerald shuffles its Emerald Power into the Draw Pile at the start of each fight, normal cost. No Emerald wheel button.
- [ ] Architect fight: no card in the Draw Pile, the wheel works as before (once per fight, free in Super Form, stolen / back / used lines).
- [ ] Playing an Emerald Power gives no Rings (keyword text updated).

**Rings**
- [ ] Hitting enemies in Elite / Boss fights gives no Rings any more.
- [ ] Rings only come from the Architect fight (starting Rings, damaging him, Act 4 shrine relic).
- [ ] Unblocked attack damage is reduced by your Ring count. When some still gets through, Rings are divided by 10 (rounded down) and the lost ones scatter (RingScatter).
- [ ] A hit fully absorbed by Rings costs no Rings.
- [ ] No Ring Lockout anywhere. Super Form's protection toggle still works.

**Yellow Chaos Emerald**
- [ ] Passive: your Attack hits on an enemy with 0 Block deal 1 more damage (the card preview shows it too). An enemy with Block doesn't get it.
- [ ] Burst (Slow, 1 cost): every enemy gets Slow this turn, starting at 30% (upgraded 50%), +10% per card you play as usual.
- [ ] End of your turn: enemies that had no Slow before lose it. Enemies that already had their own Slow keep it (the bonus goes when their Slow resets at their turn start).
- [ ] Artifact blocks it (nothing added). Slow visuals still play. MP: no desync.

**Decisions I made**
- Default Seek = your own character's Emerald, no wheel (your answer). Kill refresh of used Emerald Powers isn't back (your answer).
- "Final fight" = the Act 4 Architect fight (`StrifeArchitect.InArchitectFight`), not "has Super Form".
- Ring Lockout's code is kept but never applied (like trashed cards). Its loc entries stay.
- `StrifeConfig`: `RingsDivisorOnHit` (10) is back. `RingsPerEmeraldOnEliteDamage`, `RingsPerPassiveUse` and `PassiveRingCostIncrease` were removed.
- Yellow Burst: "add 30%" = 3 cards' worth on the game's Slow counter (10% each). Same target as Bullet (cast on Self, hits all enemies).
- The epoch's check reads each player's run unlock state (`player.UnlockState`), so it's MP-safe and survives save/load. Name/text/art are placeholders: class `DreamersTodo1Epoch`, title and description "TODO", listed in MISSING_IMAGES.tsv.

## 49. Faster Architect fight + feedback pass (2026-12-01)

**Setup**
- [ ] Re-export the .pck (strife_architect.tscn marker moved, new loc keys).

**Cards**
- [ ] No Kill like Overkill: card rewards / deck view show the threshold (42, upgraded 52). In combat: green above it with Strength, red below it with negative Strength.
- [ ] Jet Pack+ says "Jettison Jetpack Attack+"; Jettison Jetpack Attack+ says "Jet Pack+".

**Emerald Challenges**
- [ ] Purple: the first Attack each player plays each turn does nothing (energy spent, goes to the Discard Pile as usual), the power flashes. That same card is never parried again this combat; the next Attack is.
- [ ] Purple: replays of a parried Attack (Replay, Duplication...) are parried too. Several enemies with Purple still parry only 1 Attack per player per turn.
- [ ] Purple overlay: Attacks in your Hand that would be parried get a 20% black veil and a big red cross (on top of the card text). It disappears once you've used up your parries this turn, comes back next turn, and never shows on a card that was already parried. Check the veil lines up with the card in the Hand, while dragging/playing, and in MP (only your own parries count).
- [ ] Purple: the Special Stage card and power texts are the new ones. MP: no desync when an attack is parried.
- [ ] Emerald Power keyword tooltip: no Super Form / Architect sentence in Acts 1-3, still there in Act 4.

**Architect fight: flow**
- [ ] Zoomed out (camera 0.75), the Architect stands further right and back. Check nothing goes off screen (his summons, the emerald ring, intents).
- [ ] Turn 1: no health bar, intent Summon + Defend. He takes the emeralds: Red goes on his staff (Ritual + Emerald Bearer on him), the other 6 circle around him (far half behind his body).
- [ ] End of turn 1: he gains Block and summons an unfought Act 1 boss (visited Act 1 first) carrying 1 random emerald. Its challenge is on, its emerald flies to the middle of the room and shines brightly.
- [ ] Turn 2 on: 450 HP bar (×3 duo, ×6 trio, ×10 four players), 25% damage while summons fight. He only defends.
- [ ] The boss beaten OR the 450 bar emptied: bar disappears, the boss (and any elite) vanishes, its emerald flies from the middle to the players (Burst usable), one "boss beaten" line. Intent: Power Up. He can still be targeted (damage counter only).
- [ ] Power Up: "power up" line, +50 Strength, 2000 HP bar. Next turns: 3 hits of 20 (+ Strength + Ritual), then 4, 5...
- [ ] Angry bar emptied: Stunned with a Debuff intent too, -50 Strength, the Red emerald flies from his staff to the players, Ritual and his Emerald Bearer removed, one "emerald lost" line.
- [ ] His stunned turn: stun stars, screen shake, every player's Rings scatter away. Then intent Summon (+ Defend).
- [ ] Round 2: unfought Act 2 boss with 2 emeralds/challenges (both shine in the middle). 450 bar. He defends, then summons an elite every 2nd turn instead (not while 2 groups fight).
- [ ] Round 2 angry: +100 Strength, 3000 bar, starts back at 3 hits. Stun: -100 Strength, nothing else won. Blast, then Act 3 boss with the last 3 emeralds.
- [ ] Round 3 angry: +200 Strength, 4000 bar. Emptied: stunned, then his "ENOUGH" lines and the fight is won.
- [ ] The Kin (and other multi-creature bosses): the Emerald Bearer is on the main boss (most HP), not a follower.

**Growing Impatience**
- [ ] Every 10 cards in a turn: the Architect's attack anim + lightning + fire burst on that player, 40 damage, then 60, then 80 and that player's turn ends. Enemies no longer gain Strength/Vigor from it. Tooltip shows 40/60/80.
- [ ] MP: only the player who played the cards is hit; no desync.

**Visuals to tune**
- [ ] The Red emerald's position on his staff (`EmeraldOrbit.StaffAnchor`, a guess at 20% / 12% of his body).
- [ ] Middle-of-room emeralds (`CenterAnchor` 50% / 30% of the screen, `CenterGap`, glow strength).

**Decisions I made**
- Emerald colors: Red always on his staff; the other 6 shuffled each fight, 1 / 2 / 3 per boss (your answer). 2nd angry bar = 3000 (your answer, `//todo : choose value`). Bars keep the player scaling, no ascension or per-attack scaling (your answer). Field Experiment kept (your answer).
- The bar emptied or the boss beaten doesn't stun him: he powers up on his next turn (spec says the bar disappears, intent Power Up).
- His stunned turn after an angry bar IS the blast (Stun + Debuff intents on the same move), so the next boss comes one turn later. The last stun leads straight to the defeat lines (no portal visual: none exists yet).
- The 3 line sets: "boss beaten" every round, "power up" every power-up, "emerald lost" only when Red is taken.
- Growing Impatience damage is blockable, not reduced by Rings (not an attack); dealt by the Architect (Balance in All Things counts it). The Limit no longer drops (the buff cycle is gone).
- Removed from StrifeConfig: the buff cycle (Strength/Block/Vigor/Heal/Intensify/Impatience buffs, tiers, Plating), DPS-check damage/HP formulas, Summon-phase ×10 bar, Impatience Strength/Vigor. Summons no longer copy his Strength/Vigor. Old BIG_ATTACK_LINE loc entries are now unused.
- Purple parry skips the card's own effect only (OnPlay); its enchantment/affliction effects and "on play" hooks still happen.

## 50. Cooldown → Mana (playtest, may be rolled back) (2026-12-01)

Mana X: Retain. When played, the Star cost goes up by X and the card returns to your Hand. At the end of your turn, the Star cost goes down by 1, down to the printed cost. If you play it without enough Stars, it is discarded instead and you gain 1 Star.

- [ ] Hover tip "Mana X" on every former Cooldown card, Unbelievably Impatient and Our Mages Are Different.
- [ ] Ruin Walk (2★, Mana 2): play with 2★ → deals damage, back in Hand at 4★. End turn → 3★. Next end of turn → 2★, and it stays at 2★.
- [ ] A card with no printed Star cost (e.g. BFS, Mana 3): after a play, a star orb appears showing 3. It counts down 2, 1, then the orb disappears.
- [ ] Not enough Stars: the card stays playable (no red cost), playing it spends no energy and no Stars, does nothing, goes to the Discard Pile, +1 Star. Its extra cost keeps counting down in the Discard Pile.
- [ ] Enough Stars but not enough energy: unplayable as usual.
- [ ] In Hand, a Mana card you lack the Stars for glows red with black-and-white art. It goes back to normal as soon as you have enough Stars (gain Stars mid-turn to check it updates), and when its cost decays at end of turn.
- [ ] Autoplayed Mana cards (e.g. by Mayhem) always resolve normally and still add X.
- [ ] Magic Missile Storm: once it's free, Mana never makes it cost Stars or fizzle (until it's discarded).
- [ ] Mana 4 (3) upgrades (Diagonal Speed Boost, I Can Do Better, Mid-Season Upgrade) add 1 less.
- [ ] Mid-Season Upgrade's "(Gain N Strength)" preview always shows in combat (the cooldown-only hiding is gone).
- [ ] Go Crazy + a fizzling Mana card: no HP loss.
- [ ] Our Mages Are Different: an Exhaust Blood Bend card with Blood X ≥ 1 isn't Exhausted. It returns to Hand with Retain + Mana, its Star cost up by X. Every later play adds that play's Blood. X = 0 → Discard Pile.
- [ ] Our Mages: played by the partner without enough Stars → does nothing, +1 Star to the partner, Discard Pile (not Exhaust). It loses Mana, Retain and the extra cost.
- [ ] Our Mages: the partner's cards' extra cost goes down by 1 at the end of the turn.
- [ ] MP: playing a fizzling Mana card causes no desync.

**Decisions I made**
- "Less than X Stars" = fewer Stars than the card's current Star cost (your answer). The floor is the printed Star cost (your answer). Our Mages gives Mana X too (your answer).
- A fizzling play costs nothing, energy included, and can be played even when you're also short on energy. Only manual plays can fizzle: autoplays skip resource payment.
- The extra cost decays wherever the card is (Hand, Draw, Discard), and is combat-only.
- Our Mages' X is the Blood Bent by each play, so the cost goes up by that amount each time. A fizzle removes the card's Mana (it's a normal Exhaust card again).
- Removed the Cooldown visuals (`Visuals/CooldownLookPatch.cs`, `scenes/fx/cooldown_clock.*`). `Visuals/ManaLookPatch.cs` adds the red glow and gray art to Mana cards in Hand you lack the Stars for (your request). Not in other piles. No clock.
- Rolling back = revert this change set: everything is in the Mana diff (FryCooldownCard renamed to FryManaCard, keyword `COOLDOWN` → `MANA`).

## 51. Change Pending M: the Slal Flashback rework (2026-12-02)

Setup
- [ ] Re-export the pck for the new event art `images/events/welcome_to_ponyville.png` (your Ponyville picture fitted in the left half, dark lilac glow, black under the text).
- [ ] Re-export the pck for the renamed relic images: `images/relics/unity.png`, `unity_outline.png`, `big/unity.png`. MegaDot re-creates their `.import` files (the old `chaos_telephone*.import` were deleted).

Flashback / Continuity Thread
- [ ] Flashback 2, Discard Pile has one 2-cost and some 1-cost cards: it plays either the 2-cost alone, or one 1-cost card and then another 1-cost card. It never plays a card that costs more than the energy left.
- [ ] Flashback never plays X-cost, 0-cost, Novel, Exhaust or Unplayable cards. It can now play Rare cards.
- [ ] A card Flashback played goes back to the Discard Pile and is not picked a second time in the same turn.
- [ ] Cost reductions count (Old Ideas' -1, etc.): a 2-cost card reduced to 1 costs 1 Flashback.
- [ ] Memory Blocked still stops it. Memory's extra Confusion still applies.
- [ ] Continuity Thread: at the end of your turn, you choose 1 card per Flashback. Any playable card is allowed (Novel, Exhaust, Rare, X-cost, 0-cost). They are played and Exhausted, then all Flashback is lost.
- [ ] Flashback power text: "At the end of its turn, is used as Energy to play random non-Novel cards from the Discard Pile. Does not play cards with 0 energy cost or Exhaust." (your wording)

Cards
- [ ] See What Sticks: 1-cost, adds a Fresh Idea. Upgraded: 0-cost, still a plain Fresh Idea.
- [ ] Old Ideas: 1-cost, no Exhaust. Upgraded: 0-cost, no Retain.
- [ ] Thinking Board, Distraction: no Exhaust.
- [ ] Trash Disposal+: a Throw Garbage+ in every OTHER player's Hand (not yours).
- [ ] Burst of Laughter: upgrade removes Exhaust (energy stays 1).
- [ ] Cartoonish Mimicry: no Always Novel.
- [ ] Quick Meal: Slal says "Miom miom … :3" with one "miom" per card transformed.
- [ ] Reactive Shape: no Ethereal, no Exhaust.
- [ ] Pony Form: Event card, 2-cost (1 upgraded). No longer found in card rewards. No more Random bonus: a Novel card gives exactly 1 Random. Still adds a Fresh Idea on the first Novel play each turn.
- [ ] Funny Gag: 6 damage, 2 Weak, +1 damage per Random gain this combat. The Random from its own Novel comes after the hit.
- [ ] Anvil Gag: Gain 1 Memory, 14 damage, 5 Weak, +2 damage per Random gain this combat.
- [ ] Walking Encyclopedia Form: 3-cost Rare in Slal's card rewards (2-cost upgraded). Creativity Unbound no longer offers it (hover tips and text updated).
- [ ] Slime Hammer: 10 (15) damage, +3 per Slimy card in your Discard Pile, no Exhaust.

Emeralds / relics
- [ ] Cyan Emerald Burst: the Power copies go straight to the Play pile (they never show up in the Hand). With the Water passive, no Ethereal copy is created by the Burst.
- [ ] Chaos Telephone is now **Unity**: "You found your piece of the puzzle. In time, the others' will come." Act 4 still opens when every player holds it. The Emerald Challenge card says "…and a Unity reward".

Events
- [ ] The Gambler: "Do not play" = choose 2 cards to remove, then the current curse (Shame first) is added. "Steal the dice" (replaces "Play until you win") = obtain the Cursed Dice, no Gold lost, new text.
- [ ] Welcome to Ponyville shows up only after Slal's Ascension 2 is unlocked (Creative Soul epoch), and only if every player has 3+ upgraded cards.
- [ ] Keep listening (×3): downgrades 1 random upgraded card, shows the next verse. Run away / Drop on the floor get stronger each round: remove 1/2/3/4 cards + Regret/Doubt/Clumsy/Guilty; heal 10/20/30/40 + 1/2/3/4 basic Defends of YOUR character.
- [ ] 4th round: "Wait for it" = Pony Form + 5 Max HP. The end texts match the round (dizzy / rude / dodge variants).

- [ ] Enthusiastic Wave: no Always Novel (your follow-up request).

**Decisions I made**
- Flashback picks one card at a time, at random among those it can still pay for, and pays the card's current cost (cost modifiers count). The Rare filter is gone (your answer).
- Continuity Thread keeps the old "1 chosen card per Flashback" rule. Any playable card can be chosen (your answer).
- Kept current upgrades where the sheet doesn't give one: Funny Gag -1 cost; Anvil Gag +6 damage and +1 per Random gain; Continuity Thread loses Ethereal. Pony Form's power no longer stacks (it has nothing left to stack).
- Gags count each Random gain once, however much Random it gives (same counter as Conclusion).
- Unity: renamed class and ID (`ChaosTelephone` → `Unity`, `SHIONTHEBRUISER-UNITY`). Runs saved mid-way with a Chaos Telephone will lose it. I fixed "your made of" → "you're made of" in the flavour text.
- The Water passive now also ignores any auto-played card, on top of the Burst fix.
- Ponyville: "Downgrade 1 random card" only picks upgraded cards. "Basic Defend" = your character's starting Defend.

## 52. The Procuror: Trixie's fight and the Author Trial (2026-12-02)

Setup
- [ ] Re-export the pck for the new images: `images/monsters/trixie.png`, `images/monsters/whimsical_hat.png`, `images/relics/whimsical_hat.png`, `whimsical_hat_outline.png`, `big/whimsical_hat.png`. Also the new scene `scenes/encounters/procuror.tscn`.
- [ ] README credits: "Trixie Lulamoon sprites: Jordo76".

The Trial
- [ ] Accepting the Trial gives one of 5 defendants, each 1 in 5: the 3 vanilla ones, the Ninja, the Author.
- [ ] MP: on the same floor, every player gets the Author (or nobody does). The other defendants are still rolled per player.
- [ ] Author intro text, then DECIDE: Guilty = gain 3 Max HP, trial over ("IT IS DECIDED…").
- [ ] OBJECT = downgrade the upgraded card named in the option (hover shows it), then the next story page. With no upgraded card, it says "Downgrade nothing" and only moves on.
- [ ] Stage 2: Guilty = 5 Max HP. Stage 3: Guilty = 8 Max HP, or DECIDE: Innocent = the purple "This won't do…" page, then Fight.
- [ ] The portrait shows the Trial background with Trixie on the stand (placeholder for the "Trixie's Trial" art; check her size and position).
- [ ] After a won fight, the event comes back with "IT IS DECIDED. Everyone applauds the spectacle…". After a Cornered fight it shows "TODO" (no text in the sheet).

The fight
- [ ] Trixie stands at the back: no health bar, can't be targeted, does nothing, doesn't need to die. 4 Whimsical Hats in front: 2 start with Confuse, 2 with Flap.
- [ ] Check the layout (hat positions, Trixie's spot, camera zoom 0.85).
- [ ] Every player starts with Auto-correct: the first card each turn does nothing, goes back to the Hand and costs 1 more this turn. Energy is still paid.
- [ ] Hats: 30-35 HP, Whimsical, Flutter 3, Stack 4. Flutter halves attack damage. It loses 1 each time attack damage gets through. At 0 the hat falls (Stunned), skips its next move, lifts off with Flutter 3, then does the move it had planned.
- [ ] Confuse: 1 Dazed on top of your Draw Pile and 1 in your Discard Pile. Flap: 8x2.
- [ ] Whimsical: Flap damage that gets through Block costs no HP. It's added to a "Temporary Damage" debuff instead. Block still blocks.
- [ ] End of the enemy turn: a player with HP ≤ Temporary Damage gets Stunned (can't play cards, turns end on their own) until the end of combat.
- [ ] MP: a Stunned player sits out while the others keep fighting.
- [ ] Solo, or everyone Stunned: "Cornered…", Trixie hops, everyone leaves, no rewards at all (not even the relic).
- [ ] A killed hat is replaced in its slot by a new one with 1 less Stack, 2 less Strength and the same intent. After 4 replacements, a slot's last hat has no Stack.
- [ ] The last hat dies: normal victory, normal rewards plus Whimsical Hat.
- [ ] A player dies (self damage): "[Player] completely ruined The Procuror's performance." Loss screen: "[character] completely ruined The Procuror's performance."
- [ ] MP: a player who already decided Guilty (or is done with the Trial) is pulled into the fight when someone else picks Fight. Someone still deciding holds the fight until they're done. Nobody gets stuck.
- [ ] MP: no desync through Auto-correct, Temporary Damage, Stuns, hat replacements.

Whimsical Hat (relic, already existed)
- [ ] It now has an icon (Trixie's hat) and drops from this fight. Effect unchanged: 2 Dazed into the Draw Pile at combat start, autoplay a random Ethereal card at the end of your turn.

Visuals (placeholders, MISSING_IMAGES.tsv)
- [ ] Trixie and the hats are static sprites rendered from Jordo76's rig. Code animations: hats bob (Idle Fly), swoop (Attack), spin (Daze), fall and tip (Stunned / Idle Ground), rise (Lift Off), pop in (new hat). Trixie pops (Summon), hops (Win) and exits right (Leave). Hit and Death are the game's defaults.

Follow-up: sizes, icons, health bar
- [ ] Re-export the pck again: the sprites were re-rendered at half size (`images/monsters/trixie.png` 264x294, `whimsical_hat.png` 150x97). The Trial portrait now uses its own full-size `images/events/author_trial.png`. New power icons: `images/powers/temporary_damage_power.png`, `hat_flutter_power.png`, `stack_power.png` (+ `big/` versions).
- [ ] Trixie and the hats look right next to the player (your screenshot: they were twice too big). Bob, fall, swoop and hop distances were halved to match.
- [ ] Icons: Whimsical = Trixie's head; Auto-correct = her head as a solid purple silhouette (`images/powers/whimsical_power.png`, `auto_correct_power.png` + `big/`, re-export the pck).
- [ ] Icons: Temporary Damage = Trixie's head (with her horn: the horn alone was unreadable at 64 px), Flutter = her cape, Stack = her hat.
- [ ] Temporary Damage shows on the player's health bar as a dark purple segment from the left up to X HP, drawn like Doom. When HP ≤ X (Stunned at the end of the enemy turn), it covers the whole HP segment. The icon with its number stays.
- [ ] Debug console: `trial author` / `trial ninja` / `trial vanilla` jumps to The Trial with that defendant on the next Accept (solo testing; plain `event TRIAL` keeps the seeded rolls, so the same floor always gives the same defendant).

Follow-up: Trixie's poses
- [ ] Re-export the pck: new `images/monsters/trixie_attack.png`, `trixie_cast.png`, `trixie_run_1.png`, `trixie_run_2.png` (posed from Jordo76's rig, same 265x294 canvas as `trixie.png`, which was re-rendered on it).
- [ ] Attack: when a hat Flaps, Trixie puts a paw forward with a smug grin (and leans in a little), then goes back to idle.
- [ ] Cast: paw up, eyes closed, mouth open, purple glow. At the start of combat (replaces the old Summon pop), when a hat Confuses, and when she Stuns a player.
- [ ] Defeat: when the fight is won, she flips to face right Paper Mario style (squash to a sliver, flip, unsquash), then runs off to the right on a 2-frame run cycle and fades out. Fix: she used to vanish at once (the game kills leftover secondary enemies when the last hat falls); the run now starts the moment she's killed and plays on a copy of her sprite, so check she runs off instead of fading.
- [ ] Cornered (her win) is unchanged: hops, then leaves.
- [ ] Idle: Trixie slowly sways forward and back (about 1.4° forward, 0.9° back, 2.6 s per sway), pivoting on her hooves. It keeps going through her Attack and Cast poses, and stops when she runs away or leaves. Her hooves stay planted and she sits exactly where she did before.

**Decisions I made**
- Temporary Damage is a counter that keeps growing for the whole combat (the sheet doesn't say it goes down). It's the damage left after Block. HP-loss reducers like Intangible or Tungsten Rod don't lower it.
- Stunned (`ProcurorStunPower`) lasts the rest of the combat. The checks happen in Trixie's end-of-enemy-turn hook.
- Auto-correct hits the first card played each turn, autoplays included (e.g. a Flashback play if it's the first).
- Flutter: the hat lifts off with Flutter 3 again on the turn it spends Stunned (the art list has "Lift Off"). The hopper's own Flutter can't be reused (it only works on the Thieving Hopper), so the hats have their own copy.
- Stack works like the Axebot's Stock. Stack 4 = 4 replacements per slot (5 hats per slot, Strength 0/-2/-4/-6/-8).
- Trixie is named "The Procuror" in combat. The hat monster's class is `WhimsicalHatMonster`, so it doesn't clash with the existing relic `WhimsicalHat`.
- MP: the Trial isn't a shared event, but an event fight takes everyone. So the Author roll is run-wide, and players who are done get pulled into the fight. Everyone in the fight gets the Whimsical Hat reward.
- The Author is rolled before the Ninja: Author 1/5, then Ninja 1/4 of the rest (1/5), then vanilla 3/4 of the rest (1/5 each).
- Story text: (shake) → [jitter], (wavey) → [sine], colours kept. Cornered's trial page is "TODO".

## Architect game over music (2026-12-02)

- [ ] Re-export the pck: new `audio/music/game_over.mp3` (Sonic 1's Game Over).
- [ ] Dying in the Act 4 Architect fight (solo, or all players in MP) plays it once instead of the game's game over music. The Act 4 music stops.
- [ ] Dying anywhere else (other Act 4 fights included) still plays the normal game over music.
- [ ] Back on the main menu, the jingle stops and the menu music plays.

**Decisions I made**
- "Dying to the Architect" = the run ends while in his fight, whatever dealt the last hit (his summons, Growing Impatience, your own cards).

## Chaos Emeralds screen: characters + true final battle (2026-12-02)

- [ ] Above each emerald, the icons of the characters who seek it by default (Purple: Shion (+ Fool on beta), Cyan: Slal, Green: Silent, Yellow: Regent, Blue: Defect + Fry, Red: Ironclad + Seels, Grey: everyone else).
- [ ] Before you have ever faced the Act 4 Architect on the profile: no combo icons above the characters.
- [ ] After facing him once (win or loss): a small combo "Chaos Emeralds" icon above every character, solid black.
- [ ] Beat the Architect with a character: that character's icon is in colour. Hover text changes from "not survived yet" to "survived ... can seek any Chaos Emeralds".
- [ ] MP: each player's profile records only their own character.

**Decisions I made**
- "Won the Architect encounter" and "survived the true final battle" both mean the same thing: reaching his defeat (3rd stun). They're recorded at that moment.
- Wins per character are only recorded from now on. Older saves can't tell which character beat him, so every icon starts black. "Faced" also counts older saves that already have a defeat or a damage score.
- Each icon uses the combo icon of the emerald it sits above (`emerald_combo_<color>.png`). The hover title is the character's name.

## Seek wheel per character (2026-12-02)

- [ ] Character that never beat the Architect: Seek is once per run, adds your own character's Emerald Challenge directly, no wheel (even if the "TODO" Dreamers epoch is revealed).
- [ ] Beat the Architect with that character, start a new run: Seek opens the wheel at every rest site.
- [ ] Save & quit mid-run, continue: the mode stays the same.
- [ ] MP: each player gets the mode for their own character on their own profile; both clients agree (no desync when the other player Seeks).

**Decisions I made**
- It's decided once at run start (a run in progress doesn't switch to the wheel after you beat him).
- Runs started before this update use the old one-Emerald Seek until a new run.
- The Dreamers "TODO" epoch stays on the timeline, but no longer unlocks the wheel. Its unlock text now says "Characters who survived the true final battle can Seek any Chaos Emeralds…".

## Chaos Emeralds design update (2026-12-02)

- [ ] Re-export the pck (localization changes).
- [ ] Purple / Vision Burst: gain 1 (2) Intangible, no Counter any more.
- [ ] Green / Ivy passive: at the start of your turn (after the draw), with fewer than 2 Vines in Hand, 1 Vine is added. Vine: 0-cost Skill, Retain, Draw 1 (2), Exhaust.
- [ ] Green / Ivy Burst: gain 1 energy per Vine in your Exhaust Pile (in-combat preview shows how much); this turn, every card you play draws 1 (2). The Ivy card itself doesn't draw. The gardener visuals still last the turn.
- [ ] Yellow / Slow passive: +2 damage against enemies without Block (was +1).
- [ ] Yellow challenge: at the start of your turn, X random cards in Hand cost 1 more this turn (different cards when possible; no X-cost or Unplayable cards).
- [ ] Blue / Avatar passive: +1 energy at the start of your turn (replaces "energy next turn per card in Hand"). It stops once the Burst's turn-off kicks in.
- [ ] Blue challenge: the first X cards you play each turn are Exhausted (every card counts; the counter shows how many are left).
- [ ] Red / Bullet passive: hitting a Vulnerable enemy heals 1 and draws 1 card.
- [ ] Grey challenge is unchanged (still Exhausts from the Discard Pile at end of turn), but now it's its own class: check it still works.
- [ ] Relic, power and Emerald Challenge texts match the above.

**Decisions I made**
- Unchanged from the spec: the Purple passive/challenge, everything Cyan, the Green challenge, the Yellow Burst, the Blue Burst, the Red Burst/challenge (enemies gain Ritual) and everything Grey.
- Vine cost 0 (flagged `//todo : choose cost`). The passive adds the unupgraded version. Art: vine.png (cropped from the supplied screenshot).
- Ivy Burst: Replays don't draw again (one draw per card played). Bullet: heal and draw once per Vulnerable enemy hit, the same as the healing already worked.
- Burst costs the spec doesn't give stay as they were: Vision 1, Water 3 (2), Ivy 2, Slow 1, Avatar 2, Bullet 2 (1), Extra 1 (0).

## Growing Impatience as an Architect attack (2026-12-03)

- [ ] Re-export the pck (localization changes).
- [ ] Card limit = 10 + Ascension level (A0 = 10, A10 = 20). The power icon and the indicator next to the energy counter show it.
- [ ] Each proc is a real attack from the Architect on that player only (not the other players): his Strength and Weak, and the player's Vulnerable, Block, Intangible and Rings all apply.
- [ ] Each proc, he says one random line from: "So passé." / "Ugh. The barbarism." / "Your design is sorely lacking." / "Boring, weak, and meaningless." / "Quit messing around." / "Foolish, and uninteresting at that."
- [ ] The 3rd proc still ends that player's turn. In multiplayer, check the line + attack don't desync (the line uses the MonsterAi RNG).
- [ ] The visuals are unchanged: his Attack animation, lightning and a fire burst on the target.

**Decisions I made**
- Damage stays 40 / 60 / 80 before modifiers. Because it now uses his Strength, the Power Up Strength (+50/100/200) is added to every proc during the angry phase. Tell me if that's too much and I'll leave Strength out or lower the base.
- Ascension adds +1 per level (`StrifeConfig.ImpatienceLimitPerAscension`).

## Red passive and Grey challenge rework (2026-12-03)

- [ ] Re-export the pck (localization changes).
- [ ] Red / Bullet passive: whenever you attack a Vulnerable enemy, it loses 1 Strength this turn (new temporary "Bullet" power on the enemy, gone at end of turn). It no longer heals or draws. It still stops once the Bullet Burst's turn-off kicks in.
- [ ] Multi-hit and AoE attacks: one Strength loss per attack for each Vulnerable enemy hit (a 3-hit attack on one enemy = -1, not -3).
- [ ] Grey challenge: at the end of your turn, before your Hand is discarded, take 2 damage for each card in your Hand (2 × stacks per card). Block absorbs it. It no longer Exhausts from the Discard Pile.
- [ ] Red Chaos Emerald relic, Bullet passive and Grey Emerald Challenge texts match the above.

**Decisions I made**
- "Attack a Vulnerable enemy" works like before: it checks once per attack command, not per hit. Grey counts every card still in your Hand when the turn ends, Retained and Ethereal cards included (please confirm Ethereal ones are still in Hand at that point).
- Grey damage is blockable ("take damage", not "lose HP"), unlike Cyan's HP loss.

## Emerald Challenge visuals (2026-12-04)

- [ ] Re-export the pck (scenes/fx/falling_gag.gd changed: new blue light bulb).
- [ ] Purple: when an Attack is parried, the enemy (the card's target, or the first enemy holding the challenge) plays its Attack animation and fires Dragon Roar's purple shockwave towards the player (mirrored, with the screen shake), then the player plays their hurt animation. Check AoE / untargeted Attacks too.
- [ ] Green: a small (60% of the player's height), green, see-through Hunter Killer stands behind each player who has the challenge, facing the enemies. It bites each time the debuff is applied (every card played). It fades out when the fight ends or the player dies.
- [ ] Cyan: at the end of the turn, a blue light bulb falls from the top of the screen onto the player's head and pops, then the damage lands. If HP was lost, the player is squished and stays a bit flatter, like Funny Gag's flower pot (it stacks every turn). No squish if Rings / Intangible / Buffer stop all of it.
- [ ] Yellow: a small spinning Ring (the Rings' spin sprite) floats above each card the challenge made cost 1 more, while it's in your Hand during that turn. Gone the next turn or once played.
- [ ] Blue: base game characters (and Fry, who uses the Regent's body) switch to their low health idle for the whole fight; Shion, Slal and Seels have none, so only the sweat shows. Come What May's sweat drops come about every 1.5 s on every character.
- [ ] Red: enemies given Ritual by the Red challenge (Special Stage elites, the Architect while Red is on his staff) have Super Form's aura, glow and rising particles in red for as long as they hold that Ritual, and the 💢 mark each time they gain Strength. Vanilla Cultists get nothing. When the Architect's Red is stolen, his aura goes away.
- [ ] Grey: above your discard pile, the Card Debuff intent icon and "- X", X = the damage the challenge would deal with your current Hand (2 × stacks × cards). It updates as you play / draw cards. Only on your own screen.
- [ ] Multiplayer: the parry and the bulb add the same waits on every client (no desync).

**Decisions I made**
- Cyan stays Unblockable; "if the damage is unblocked" = HP was lost (your answer). The squash stacks with Funny Gag's flattening (your answer).
- Red is challenge-only, including the Architect's staff Ritual (your answer). The 💢 shows for any Strength gain while the aura is on, not only Ritual's.
- Green: one Hunter Killer per player, as a child of the player's body (it follows Frontliner / Full Nelson moves). No sound on its bite: it would play on every card.
- Yellow: "spins above the card, around its center" = a Sonic-style spinning Ring centered over the card's top edge. Tell me if you meant a Ring orbiting around the card instead.
- Blue: the sweat is 6 stacks of Come What May's (its fastest rate, ~1.5 s).
- Grey: X is the raw damage before Block. The indicator is hidden when you don't have the challenge.

## Ring gauge (2026-12-04)

- [ ] In the Architect fight, each player has a straight yellow gauge above their head with "RINGS X" over its left end. It's the same length on every character, with a divider every 50 Rings. 200 Rings fill it.
- [ ] The Rings the enemies' attack intents would use up this turn (after your Block, hit by hit) pulse red at the end of the fill. Gaining Block shrinks the red part. When the attacks would use up every Ring, the whole fill pulses.
- [ ] Super Form: the gauge shows at 0 Rings. It turns grey with no red part while protection is turned off from the Emerald wheel.
- [ ] Hovering the gauge shows the Rings power's tip. The gauge hides with the health bar (cutscenes, death) and is gone outside fights.

**Decisions I made**
- 200 Rings fill the gauge (`RingGauge.FullScale`). Above that it stays full and only the number goes up.
- It's shown only on players, because only players hold Rings. It follows the same rule as the top bar counter: you have Rings, or you hold Super Form.
- The forecast ignores Osty and anything else that cuts damage after Block, like Intangible, the same way GV's EP forecast does.

## 53. Change Pending N: The Confuse and Hurry edition (2026-12-05)

Setup
- [ ] Re-export the pck for the localization (`cards.json`, `powers.json`, `card_keywords.json`) and the new card art: `images/card_portraits/fry_absurdly_sharp_claws.png`, `fry_chekhovs_volcano.png`, `fry_healing_winds.png`, `fry_indy_ploy.png` (+ `big/` versions). No new scenes.
- [ ] Old saves: the Command power is now Recon (renamed class and ID). Saves taken mid-combat with Command may not load it back.

New keywords
- [ ] Confuse: apply Confusion equal to Random + Focus, at least 1. In-combat previews on every Confuse card show the amount.
- [ ] Random no longer raises the Confusion your cards apply (Random Blast, Star Rod and Pirate Parrot are unchanged).
- [ ] Hurry Up: ALL your Requested counters go down by 1.
- [ ] Cool Down X: every card in your Hand with a Star cost costs X fewer Stars until it's played (also lowers the extra Star cost a Mana card has built up). Retained cards keep it.
- [ ] Valkyr Strike: the Valkyrs deal 6 + Recon damage to ALL enemies. Valkyr Block: the Valkyrs grant 5 + Recon Block.
- [ ] Command is now Recon everywhere (power, tooltips, the Valkyrs keyword, Summon Bigger Fish, Calling Your Attacks, Call on Me, Draw Aggro, Just in Time).

Slal UI
- [ ] Random is no longer in the buff row. It shows above the energy counter (Random icon + number) and pops when it changes. If you also have Crit (Shion team-up), it sits above the Crit indicator. Hover = Random's tip.
- [ ] Flashback is no longer in the buff row. A yellow bulb with the number sits above the Discard Pile (above the Grey challenge indicator if that's shown). The bulbs over Slal are still there. Hover = Flashback's tip.

Slal cards
- [ ] Blooper: gain 1 energy, 1 (2) Dexterity, Weak = cards played this turn (Blooper counts itself).
- [ ] Wall of Text: 2-cost, Confuse ALL, gain 11 (15) Block. No Exhaust.
- [ ] Anglerfish Form: Gain 1 Dexterity instead of Slippery. Weak → Vulnerable part unchanged.
- [ ] Creativity Unbound: Always Novel. Gives Genie / Sarcophagus / Sparrow / Television Form (Pinwheel left the token list).
- [ ] Pinwheel Form: now a regular Uncommon 2-cost Power. Playing a Novel card gives 1 (2) Focus this turn.
- [ ] Sarcophagus Form: 0-cost token Power. Shapeshift or Mimic → gain 1 (2) Focus and the created card's cost.
- [ ] Surprise Shapeshift: Confuse, Shapeshift (twice). No more Flashback.
- [ ] Elaborate Flourish: Confuse (upgraded: twice), again if you're Weak, again if the target is Weak. The preview shows the total.
- [ ] Puzzling Tip: Gain 2 Weak, Confuse, Mimic 2 or Shapeshift.
- [ ] Bold Announcement: Confuse ALL, 1 damage to ALL, Exhaust. Upgrade removes Exhaust. No more Flashback.
- [ ] Frontflip and a Half: same values, no longer Exhausts.
- [ ] Share Secrets: Confuse twice + the 3 Fresh Ideas.
- [ ] False-Con Punch: Gain 2 Weak, Confuse a random enemy per different card in Hand.
- [ ] Cartoony Dodge: Always Novel, 8 Block, gain 1 Focus per Flashback, then lose ALL Flashback.
- [ ] Slime Hug: Slimy, 10 Block, double (triple) your Weak and the enemy's Weak. Exhaust. No Confusion anymore.
- [ ] TD Fact: 2 (1)-cost, Always Novel, Confuse, then extra Confusion = Novel cards played earlier this combat (Always Novel ones included).
- [ ] Crypted Lore: now a 2 (1)-cost Power. Whenever you play a Fresh Idea, Confuse a random enemy (once per stack). Fresh Idea shows a "Crypted Lore: Confuse a random enemy" line while you have it.
- [ ] Gorilla Form: the first 2 Powers you play each turn give 1 Strength each.
- [ ] True Size: Slal grows slowly until his eyes go off the top of the screen, snaps back with an elastic bounce, then the hit lands. Check it with Funny Gag's flattening too.

Fry cards
- [ ] Ruin Walk: 10 damage to ALL, gain 1 (2) Strength. Apocalypse Stroll: Mana 2, 20 damage to ALL, 3 (4) Strength.
- [ ] Fireballs: 8 damage, then damage equal to its current Star cost to ALL enemies (preview).
- [ ] Here We Go Again!: Uncommon, Ethereal, shuffled into the Draw Pile at a random spot after play.
- [ ] Just in Time: Recon + Hurry Up, +2 damage on upgrade.
- [ ] Crippling the Competition: now an Attack, 8 (9) x2, 2 (3) Vulnerable, Exhaust.
- [ ] Blunt "No", Slap-On-The-Wrist Nuke, Punch Catch, Break Meter: Exhaust. Break Meter can only be played after 3 Attacks this turn (glows gold then).
- [ ] Gratuitous English: 1 card. Master of All: 1 (2) cards, no more Innate upgrade.
- [ ] Trashed (out of every pool, code kept): Double Tap, Faux Affably Evil, Bottomless Magazines, No Endor Holocaust.
- [ ] Salt the Earth / Praetorian Guard: Request 2 and 4 (2, 4 and 6): Valkyr Strike / Valkyr Block.
- [ ] Curb-Stomp Battle: 2 (1)-cost, Request 6: Valkyr Strike 8 times.
- [ ] Attack Pattern Alpha: X-cost. Request 1: 1 Strike, Request 2: 2 Strikes... up to X (X+1).
- [ ] Cape Swish: Rare Mana 1 card, 1 Star. 6 (9) Block, ALL existing Requested counters +1, then Request 1: Valkyr Strike + Valkyr Block.
- [ ] Claw Strike (token, 1-cost, Exhaust): 7 (8) damage + 4 (5) per card with "Claw" in its name outside the Exhaust Pile.
- [ ] New Absurdly Sharp Claws (Common Skill, 1): a Claw Strike (+) into Hand, Draw Pile and Discard Pile.
- [ ] New Chekhov's Volcano (Common Attack, 1): 4 (6) Vigor, Request 3: 2 Valkyr Strikes.
- [ ] New Indy Ploy (Common Attack, 2): 3 (4) x3, Request 3: 2 Valkyr Blocks.
- [ ] New Healing Winds (Rare Skill, 3 (2)): Innate, Ethereal, Exhaust, never generated. Your next Valkyr Strike heals ALL players by 6 + Recon instead of hitting.
- [ ] Mana Shield: 10 (14) Block, no Dexterity loss.
- [ ] Chekhov's Gun: Common, upgrade = +1 energy.
- [ ] Discarded, Not Delivered: does nothing without a Requested counter.
- [ ] Meditation Powerup: 2 (1)-cost. End of turn without an Attack played: Cool Down 1.
- [ ] Retcon: 2-cost, Cool Down 2, remove ALL Damage Debt, Exhaust (upgrade removes Exhaust).
- [ ] Scotty Time: gain 1 (2) Recon, Hurry Up, Cool Down 1.
- [ ] Time Master: Mana 2, 2 Stars. Hurry Up, ALL enemies -2 (3) Strength and you +2 (3) Strength this turn.
- [ ] You Nuke 'Em: Star cost X, Exhaust. 10 + 10X (15 + 15X) damage to ALL.
- [ ] Ultimate Form upgrade: +20 Bad Faith only.
- [ ] Bare-Handed Blade Block: lose 2 HP first, then Block = HP. Upgrade adds Retain.
- [ ] Mid-Season Upgrade: 3 Stars, upgrade adds Innate.
- [ ] What Were You Thinking?: lose 4 HP, gain Recon = HP lost this combat, Hurry Up, Exhaust (upgrade removes Exhaust).
- [ ] Removing the Earpiece: 2 (3) Strength per Requested counter and per Recon, then removes both.
- [ ] Magic Missile Storm: Mana 1, 1 Star, 8 (11) damage to random enemies x2. Each play: +1 hit and -1 energy cost for the combat.
- [ ] Option tokens (BFS, Narrative Shapeshifting, Friendly Ghost, I Can Do Better, Diagonal Speed Boost, Casting a Shadow, Signature Laugh, Comeback Mechanic, Heal Thyself, The Münchausen): no more Mana. Ethereal + Exhaust. Diagonal Speed Boost: discard 1, then give Sly to 1 (2) cards.
- [ ] Anything You Can Do: Mana 3, 3 Stars. Your copy is free this turn.
- [ ] Big Good: no Star cost upgrade anymore.
- [ ] Bloody Handprint: gaining Damage Debt gives 1 (2) Recon.
- [ ] Recycled Animation: each of the first X Stars spent each turn gives 1 energy.
- [ ] All Your Powers Combined: your Valkyr Block Requests also give ALL other players the same Block. Doesn't stack.
- [ ] MP: no desync with Healing Winds, Cool Down, Crypted Lore and the random Confuse targets.

Visuals (placeholders, MISSING_IMAGES.tsv)
- [ ] The 4 new Fry cards show their art (cropped to the card shape). No icons yet for the Healing Winds, Crypted Lore and Recon powers.

**Decisions I made**
- Fireballs: the AoE uses the Star cost the card has when played. Its upgrade stays +3 damage (`//todo`, the sheet gives none). Same for Magic Missile Storm's +3.
- Cool Down X lowers Star costs by X (the sheet says 1 Star, the X is the keyword's). It's cleared when the card is played, and it also cuts a Mana card's built-up extra cost.
- Healing Winds heals players only (not the Valkyrs' targets) and uses up one Valkyr Strike.
- Claw Strike counts Claw cards in Hand, Draw and Discard, not in the Exhaust Pile.
- Blooper counts itself in "cards played this turn".
- Wall of Text, Frontflip and a Half: the sheet doesn't list Exhaust, so I removed it.
- Cards whose sheet Star cost is 0 have no Star cost.
- Recycled Animation counts per Star, not per spend.
- Scotty Time's "Recon 1" = gain 1 Recon.
- Magic Missile Storm is one multi-hit attack (Cast animation, no missile per hit).
- Random and Flashback are hidden from the buff row, so "count your buffs" effects no longer count them.
- TD Fact counts Novel cards played before it, not itself.
- Crypted Lore's Confusion comes from the Fresh Idea (Random + Focus at that moment).
- Crippling the Competition is now an Attack (your answer).

## 54. New challenges: Shadow Resurgence, Impromptu Call, Tracen Rivalry (2026-12-05)

Setup
- [ ] Re-export the pck (new images: events/shadow_resurgence, impromptu_call, impromptu_call_2, tracen_rivalry; monsters/mega_abby; relics/abby_the_mega_absol + big; relics/gentildonnas_challenge + big; ui/gentildonna_challenge).
- [ ] Reach each event (console or a run): SHIONTHEBRUISER-SHADOW_RESURGENCE, -IMPROMPTU_CALL, -TRACEN_RIVALRY.

Orobas / Master Ball
- [ ] Orobas no longer offers Master Ball to Shion, and it's gone from his option list.
- [ ] Master Ball (new): when another player with Abby summoned deals a Critical Hit, you gain 1 Vigor, 1 Block and heal 1 HP. Nothing happens on your own Crits.

Shadow Resurgence (collaborative, needs a Shion, every Shion above 50% HP)
- [ ] Intro text matches the point of view: Shion / another Dreamer (Slal, Seels, Fry) / anyone else.
- [ ] Let her take it out: Shion takes 15 damage and gains Abby the Absol (not a second one). Others gain 55 Gold and Master Ball.
- [ ] Try and exhaust her → "Brace yourself" → Abby's fight.
- [ ] Abby: purple aura, flipped to face the players, HP never goes down. Shadow Resurgence counter 3 → 2 → 1. Super Luck shows the Crit icon.
- [ ] Attacks by act: 2/4/5 x4, then 4/6/8 x2, then 13/15/17. Each unblocked hit gives her 1 Vigor for her next turn only.
- [ ] After her third attack: aura fades, she walks up and hops, "Rescued!", fight won with no regular rewards.
- [ ] Back in the event: point-of-view ending. Shion: Abby, the Mega Absol (replaces Abby the Absol) + Regen Potion. Others: 140 Gold, Regen Potion, Master Ball.
- [ ] Abby, the Mega Absol: Mega sprite as the pet (pixel art at 2x, check size/position), repeats Crits, then grants 3 Block and heals 1 HP.
- [ ] MP: both players vote, Shion and the non-Shion each get their own rewards, no desync in Abby's fight.

Impromptu Call (solo, Shion, Ascension 8+)
- [ ] Picture 1 → Answer → picture 2 with his lines.
- [ ] I'm good: heal 12. Not against a LITTLE help: 2 Colorless card rewards + Guilty.
- [ ] With the Gunvolt mod installed: the third option has the Copen/Gunvolt icon before its title and adds Djinn's Wish. Without it, the option is gone.

Tracen Rivalry (Ascension 2 cleared with Shion; Act 1-2, or Act 3 when everyone has Unity)
- [ ] Shion sees Gentildonna's intro, others the "horse freak" one. Options show solo or multiplayer wording; Generous Rewards hover tip.
- [ ] The challenge relic doesn't show in the relic bar.
- [ ] Next Boss fight: Gentildonna's head above the energy counter (above Random/Crit), red → green when fulfilled; hover title "Gentildonna's Challenge" with the goal and progress.
- [ ] Power (solo): one card dealing 20% of the boss' HP. Guts (solo): damage taken (Blocked too) = 200% Max HP. Wit (solo): 10/15/20 buff + debuff stacks.
- [ ] MP: Power = 60% of the boss' HP dealt over the fight; Guts/Wit = strictly more than every teammate.
- [ ] Win while fulfilled: the fight's rewards gain a Rare card reward, 150 Gold, a Rare potion and a relic. The relic is gone after the boss either way.

Visuals (placeholders, MISSING_IMAGES.tsv)
- [ ] Event portraits are the provided pictures on the left, fading to black under the text.
- [ ] Shadow Resurgence power uses Abby's relic icon untinted (spec: purple tint). No outlines for Mega Abby / Gentildonna's Challenge.

**Decisions I made**
- Master Ball: given to non-Shion players by either Shadow Resurgence option (your pick). The old Orobas version (-20 Max HP, Abby + 2 cards) is replaced. Its Vigor goes straight to Vigor (safe: the owner isn't the attacker).
- Abby the Absol is no longer gated by the Determination epoch in practice: the event gives it with no unlock check (the spec lists none).
- A Shion who already has Abby / Mega Abby doesn't get a duplicate; the event is still offered (your pick).
- Abby's fight: no regular combat rewards (your pick). Her move names are "TODO". The encounter's loss line is "TODO".
- Super Luck counts each unblocked hit (turn 1 can give up to 4 Vigor). Her Vigor is wiped after each of her turns.
- Shadow Resurgence intro: Dreamers = Shion, Slal, Seels, Fry. The "Let her take it out" ending has only Shion / not-Shion versions (as in the spec).
- Impromptu Call: "Answer" button added between the two pictures (label invented). Any act.
- Tracen Rivalry's "Ascension 2 cleared with Shion": solo = your profile; MP = any player's profile (sent with the lobby unlock data). After loading a saved MP run it's treated as not cleared.
- "The boss' HP" = the highest Max HP among enemies at the start of the boss fight. Damage counts Blocked + unblocked, to any enemy. Power (solo) = one card play, including all its hits/targets.
- Wit counts stack amounts from any source (your pick): buffs you gain and debuffs you apply to enemies. Hidden trackers (Crit, Random) don't count.
- Gentildonna's challenge is a relic (hidden at first, visible in the relic bar since 2026-12-08); the indicator shows "value/goal" (or "you/best teammate" in MP comparisons).
- Gunvolt link: no hard dependency. The card is found by its ID (STSGUNVOLTCOPEN-DJINNS_WISH); No code is called across mods yet, so there's no ModInterop class; Helper/GunvoltInterop.cs explains how to add one.

## 55. Slal fixes: Creative Spirit stacks, icons, freeze, Form sound, Water storm (2026-12-06)

Setup
- [ ] Re-export the pck (new scenes/fx/form_storm.tscn + .gd; changed shion_visuals.gd, form_shift.gd; flipped icon PNGs).

Changes
- [ ] Creative Spirit: with 2 stacks (play it twice), 2 Fresh Ideas at the start of the turn; power tooltip says "add 2 Fresh Ideas" (1 stack still "a Fresh Idea").
- [ ] Slal and Seels' character icons (top bar, multiplayer, run history) face the other way; their white outlines match.
- [ ] Slal freeze: play a Form and get hit / play an Attack while he's shapeshifting: he plays that animation, then goes back to idle (no longer stuck on its first frame).
- [ ] Same check for Shion and Seels (the fix is in shared shion_visuals.gd): animations still go back to idle, multi-hits still restart, Nap / Eleventh Hour slowdown still works.
- [ ] Slal Form shapeshift: the "buff get" sound plays the moment he has fully taken the power's shape (Form with no icon found: no sound, as before).
- [ ] Water (Cyan Emerald Burst) as Slal: he spins up with the bubbles and keeps spinning, quickly morphing into each copied power's icon (white morph, then colors) as each bubble is inhaled; at the end he morphs back, slows down facing front and returns to idle.
- [ ] Water as Slal resolves fast: no more full 1.9s Form shapeshift per copied Form. Each copied Form still gives its power (applied silently, buff sound with its icon); other copied Powers keep their usual flash/sound.
- [ ] Water as any other character: unchanged.
- [ ] MP: Slal Water with copied Forms doesn't desync (the skip is decided from game state, the storm is visual only).

**Decisions I made**
- Freeze cause: the Form shapeshift stops his sprite to hold a melt frame; an animation triggered meanwhile only switched `animation`, which never resumes a stopped sprite, and the shapeshift then left it alone. Fix: shion_visuals.gd resumes playback whenever the animation changes on a stopped sprite (form_shift.gd now sets its animation before stopping).
- "Character icons" = ui_icon_slal/seels.png and their _white outlines (not the select portraits or map markers). The PNGs themselves are mirrored.
- Buff sound in the Form shapeshift = vanilla `event:/sfx/buff`, played when the morph into the icon completes (before the colors come back).
- Water storm: icons shown for every copied Power whose applied power can be found (same lookup as Forms); powers with none keep the current icon. Buff sound only for Slal's Forms (the others aren't silenced, so they already play it).
- Storm tunables at the top of scenes/fx/form_storm.gd (spin 4 turns/s, 0.14s morph + 0.08s color per icon, 0.4s wind-down).

## 56. Architect rework: Ancient's Power, Ring bars, shockwaves, Finish This finale (2026-12-08)

Setup
- [ ] Re-export the pck (new images/card_portraits/finish_this/ and big/finish_this/ art, new audio/music/finish_this_phase.mp3; egg_panic.mp3 deleted).
- [ ] Optional: install the updated Gunvolt & Copen mod too (it now has Visuals/StrifeFinaleInterop.cs for Final X-Shredder).

Fight flow
- [ ] Fight start: he takes the emeralds, keeps Red on his staff, his gold Ring bar shows 1000 (× player scaling), first intent is Summon.
- [ ] (Later change) The first boss always carries Cyan (its Emerald Challenge is the first one on), and beating it gives Cyan back first.
- [ ] The boss arrives with 1 emerald (Cyan the first time). He never Blocks.
- [ ] His turns alternate: boss +3 Strength, then Emerald Power + an elite from the boss's act (no new elite while 2 groups are alive).
- [ ] Ancient's Power on him: hovering says "Heavily reduces damage taken when not attacking."
- [ ] While he doesn't intend to attack: hitting him for 7 steals 1 Ring, for 45 steals 2, for 120 steals 3 (bar and your Rings). The damage number still shows the full amount.
- [ ] Debuffs: applying 12 Weak at once steals 2 Rings the same way.
- [ ] While he intends to attack: the whole damage is stolen. Bullet/Whistle changing his intent away from an attack brings the reduction back.
- [ ] Field Experiment: no damage reduction anymore; random-target attacks never pick him.
- [ ] Boss dies: its emerald goes back, his intent becomes Buff, next turn +50 Strength, then his attacks grow every turn.
- [ ] Bar emptied: shockwave (flash, rings, strong shake), his staff emerald goes back, every player loses all Rings, the remaining elites die, a boss still alive dies and gives him its Strength right away; he takes a new emerald, bar refills to 2000, intent = summon the 2nd boss.
- [ ] Round 2: boss death = +100 Strength (immediately if he killed it himself, e.g. via the shockwave).
- [ ] Round 3: he holds TWO emeralds on his staff, bar 4000, boss death = +150.
- [ ] 3rd bar emptied: shockwave, he gives back all the remaining emeralds, no bar anymore (the damage counter is back), intent Buff, +150 Strength, then he attacks forever.
- [ ] Every living player gets the "TODO" buff. At their turn start (after their other powers): pick 0-1 hand card to Transform into their Finish This; with an empty hand it's added instead.
- [ ] Music: the Finish This phase plays finish_this_phase.mp3 instead of the normal Act 4 song. The old "no rings" song (Egg Panic) is gone; Super Form still plays Egg Reverie.
- [ ] MP: the bars scale (×3 duo, ×6 for 3, ×10 for 4); every player can make and play their Finish This.

Finish This cards
- [ ] 0 cost, keyword Final Blast ("Defeats the Architect."), each character's art and line: Fell Cleave, Dark Shroud, Screen Of Death, My Judgement, His Revenge, Meteor Crash, Form Form, To Pieces, Battle Cry, Death Volley (beta), Final X-Shredder, Final Blast for everyone else.
- [ ] Meteor Crash: line and art change while Shion is Berserk (meteor_crash_berserk).
- [ ] Final X-Shredder: line depends on whether Gunvolt or Copen is Tagged-In.
- [ ] Never shows up in rewards, shops or random generation.

Finale (play a Finish This)
- [ ] The played card stays in the middle; the other players' cards and those of every character not in the party fly into a circle; the absent characters appear behind/left of the players (two rows).
- [ ] Neow, Vakuu, Tezcatara are heard one by one and their cards (Neow's Fury, Apparition, Brightest Flame art; Neow's titled "your due") drop in.
- [ ] The circle spins; he says one of "You...", "How could this be?!", "Hold... What are you...?", "No way... I can't believe this...!".
- [ ] Cards stack behind the played one and fade; each character attacks in turn, then the ancients' volley of explosions.
- [ ] Add up the damage numbers: the total equals the damage he took over the whole fight.
- [ ] Fade to white, he dies, the fight is won, the existing ending dialogue follows. Nobody is left moved, tinted or silhouetted afterwards.
- [ ] MP: everyone sees the same sequence and numbers, no desync, the fight ends for all.
- [ ] Fast mode / skipping: the fight still ends cleanly.

Finale attacks (rough versions: check each looks OK and nothing breaks)
- [ ] Ironclad: 8 quick hits, jump, slow motion, heavy blow with purple blood, back.
- [ ] Silent: green haze, everything as silhouettes, she reappears behind him, 10 hits green/purple.
- [ ] Defect: 5 colored orbs circle him, surround the Architect, converge, 12 explosions.
- [ ] Regent: flies to the middle, minion dive bombs, hyperbeam.
- [ ] Necrobinder: Osty grows 5×, flies above him and slams 6 times (squash/stretch), back to normal (a spawned Necrobinder gets a temporary Osty).
- [ ] Shion: afterimage dash, he's knocked around while she instant-transmissions 5 times, back, 10 energy blasts with recoil.
- [ ] Seels: hit sends him to the center, white screen + silhouettes, copies streak through him, back to normal, blood on each delayed hit.
- [ ] Slal: paper spins, jump, slow motion; the Architect morphs into every Slal Form icon with a bounce each; final hit, Slal reels back.
- [ ] Fry: each Valkyr pops up (White clock + slow, Noire aura + sweat, Yellow/Red carpet bombing, Blue blade, Violet 5 dark orbs, Green grows them), dash, slow motion, blade and orbs explode.
- [ ] Gunvolt & Copen (as a player, with their mod): blue and red "Final X-Shredder" cut-ins, Lumen cut-in, Lola's Neon Rays, Voltaic Chains, Astrasphere ×3, Twin Shredder dash + hit stop, 30 slashes.
- [ ] Fool (beta), any other mod character, and Gunvolt when not a player: speed lines + their usual Architect attack effects.

Visuals (placeholders, MISSING_IMAGES.tsv)
- [ ] Ancient's Power and the "TODO" buff borrow the Ring icon.

**Decisions I made**
- His turn order: Strength for the boss first, then Emerald Power + elite, alternating.
- Staff emeralds after Red are random among those still seized; 1 + 1 + 2 on his staff and 1 per boss = all 7.
- Elites stay when the boss dies (only the shockwave kills them).
- Rings stolen = bar reduction = Rings the attacker gains (your pick). Debuffs steal and lower the bar too. Instakills use the same digit rule.
- His real HP stays huge; the bar is drawn on his health bar. So Doom (and anything based on his HP) no longer matters on him.
- The shockwave reuses the EMERALD_LOST lines (no new lines invented).
- The "TODO" buff is given immediately at the 3rd shockwave, so the transform happens from the next turn start.
- Finish This is a Skill targeting yourself, Token rarity. A dead player's character still joins the finale with their card.
- Damage numbers: the total is split unevenly between attackers (+ a share for the ancients), each attack splits its share into hits.
- Vakuu and Tezcatara have no voice sfx in the game: stand-ins (spectral knight soul flame, fire attack).
- Final X-Shredder is played by the Gunvolt mod (ModInterop, no hard dependency); without it, or for a spawned (non-player) Gunvolt, it's the generic attack.
- Music is silenced once he's defeated by the finale.

## 57. Cosmo's good ending (2026-12-08)

Setup
- [ ] Re-export the pck (new scenes/ancients/cosmo_ending.tscn + .gd + .gdshader, images/ancients/cosmo_ending/zigzag_light.png + zigzag_dark.png, audio/music/cosmo_ending.mp3, audio/sfx/disappear.wav).

Changes
- [ ] After the Architect's finale and the won fight: the screen fades to white, then out of white into the dream scene. The old placeholder Architect ending lines are gone.
- [ ] Dream scene: pale yellow middle, the two zigzag strips down both sides (mirrored), scrolling at different speeds, pixels crisp; colors drift to a new random hue/saturation every 2.5-5s.
- [ ] Music: cosmo_ending.mp3 plays (loops) in the dream and keeps going on the victory screen.
- [ ] Cosmo's ancient UI (her green bubbles, "Cosmo / Mother of (re)Animation" banner, no portrait): greeting → your character's narrated reaction → congratulations → narrated inner reaction → "Tell me... what now? Where do you want to go?". One random line per group; Next buttons Look up / Listen / ... / Answer.
- [ ] Reaction: Dreamers get the "It's Cosmo" lines; others get the "plant girl / Cosmo again" lines if Cosmo replaced Neow this run, else the "stranger" lines.
- [ ] Inner reaction groups: Ironclad/Silent/Shion/Fry/Copen (she's lying), Fool/Regent/Seels/Slal (relief), Necrobinder/Defect/Gunvolt (unease), anyone else (unsure).
- [ ] Answers as ancient option buttons (no relic icon): your character's aggressive line ("Go back and finish the job.") and pacific line ("Move on."); Dreamers also get a go-home line ("Go home to Tails Dreamer."). Shion's go-home line is her normal or Berserk one, 50/50. Shion's aggressive line is red.
- [ ] Copen & Gunvolt: the lines follow who's Tagged-In (Gunvolt's lines vs Copen's).
- [ ] Other mod characters: "(He's still alive.)" / "(I want to go home.)".
- [ ] After answering: Cosmo's reaction (random line for that kind of answer) and a Proceed button. Proceed: "disappear" sound, fade to white, then the victory screen, out of the white.
- [ ] Victory text: "In the end, (class) couldn't let go." / "(class) is off to new horizons." / "(first name) returned home.", then the damage dealt to the Architect. Banner and confetti as before.
- [ ] MP: each player has their own talk and answer; the white waits until everyone pressed Proceed; each player's victory text is their own answer.
- [ ] A player holding Wax Choker (blocks ancients) still gets the answers.
- [ ] Back to the menu and into a new run: no leftover white screen.

**Decisions I made**
- The ending is a hidden ancient (SHIONTHEBRUISER-COSMO_ENDING) only for its UI: never on a map, no relics, no heal. It replaces the StrifeEnding event (removed with its loc).
- Cosmo's reaction to your answer is the event page text after the choice (in quotes), like an ancient's "done" text, not a speech bubble.
- Narrated character lines use the narration format ([i], smaller). (blue)Neow(/blue) → [blue], (red) → [red].
- "Cosmo replaced Neow this run" = Act 1's ancient was Cosmo (same for the whole party).
- Next button labels invented: Look up, Listen, ..., Answer.
- Dream layout tunables are shader uniforms in cosmo_ending.tscn (pixel_scale 5, speeds 45 / -28); hue timing in cosmo_ending.gd.
- Without a recorded answer (shouldn't happen), the victory text uses the "new horizons" line.

Later change (2026-12-08, not built yet)
- [ ] Gentildonna's Challenge (Tracen Rivalry) now shows in the relic bar with its icon and tooltip, and is gone after the next Boss fight as before. The energy-counter indicator is unchanged.

## 58. Finale attacks closer to the spec, one-by-one arrival, no rewards screen, Red emerald (2026-12-08)

Setup
- [ ] Rebuild the Gunvolt mod too (its Final X-Shredder was redone). No new assets in this mod.

Changes
- [ ] Finish This transform prompt: "You've got him cornered! Transform a card into a last, ultimate Attack!"
- [ ] The ancients' Finish This (your due / Your End / Bonfire) are Ancient rarity.
- [ ] Cosmo answers your choice: her reaction now shows as her speech bubble (the text isn't in quotes anymore), then Proceed.
- [ ] Red Chaos Emerald: whenever you attack a Vulnerable enemy, heal 1 HP and draw 1 card (once per attack, not per hit). Relic and power tooltips say so.
- [ ] Finale arrival: one at a time, each character flashes in (the ones not in the party with a beam) and casts, then their card flies to the circle; then the next.
- [ ] Finale end: the white stays up; the rewards screen and its Proceed are skipped; Cosmo's dream fades in out of the white.
- [ ] Ironclad: 8 quick attacks, steps back, jumps playing heavy_attack, time slows (.75s), lunges, purple blood burst, back home.
- [ ] Silent: dark green haze with wind streaks; everyone but her and the Architect disappears, both black silhouettes; she casts, appears behind him, 10 hits flashing green/purple; all back to normal.
- [ ] Defect: the real Lightning, Frost, Dark, Plasma and Glass orbs (their idle animations) circle him, then the Architect for 0.5s, then converge; 12 explosions using each orb's own evoke effect.
- [ ] Regent: flies to the middle of the screen, casts, 6 minions dive at the Architect, then his attack with the hyperbeam.
- [ ] Necrobinder: casts, her hurt animation 5 times while Osty grows to 5×; she casts again; Osty above the Architect plays his attack 6 times, the Architect squashed flat then stretched back each time; Osty shrinks back home.
- [ ] Shion: afterimage dash, one hit; he flies to the screen edge, she vanishes (speed lines + beam) and appears between him and the edge, hits him another way, 5 times; he's back in place; she appears in front of him and fires 10 of her real energy blasts (energy animation, the last a Spirit Burst), each recoil moving her back to her place.
- [ ] Seels: a dash hit sends the Architect to the middle; white screen, only black silhouettes; 6 silhouette copies of Seels dash through him with no reaction; back to normal with Seels under him; he casts, then the hits land with blood.
- [ ] Slal: 3 paper spins, a jump, slow-motion spin while casting; each bounce turns the Architect into one Form's icon stretched to his size (squashed then warping back), Slal knocked up and back at a random angle and dashing back; on the last one the Architect is himself again and hurt, Slal sent spinning back.
- [ ] Fry: the Valkyrs one by one: White (slowed, a see-through clock with turning hands), Noire (dark aura behind him, he trembles and sweats), Yellow + Red (fire bursts), Blue (a real Sovereign Blade orbits Fry, or his own if he has one), Violet (5 real Dark Orbs), Green (orbs grow, blade forged). Blade slash + orbs evoke; Fry dashes, time slows .5s, orbs and the made blade blow up; back home.
- [ ] Copen & Gunvolt: see the Gunvolt mod's checklist (Batch 6, later change). Also when they're not a player in the run: the spawned duo plays the full Final X-Shredder too.
- [ ] After each attack the Architect is back in place, his body visible, normal size and color.

**Decisions I made**
- The Red emerald's old Strength-down effect (BulletStrengthDown) is kept in code, unused.
- "Impact frame" for Copen & Lola: a black screen with a white slash for 0.12s.
- The Silent's haze sits behind the creatures (so the silhouettes stay readable) and the wind in front.
- Slal's morph doesn't reuse Form Storm (it only works on sprite characters, the Architect is Spine): his body is hidden and the Form's big icon is stretched over his size.
- A spawned Fry (not in the party) gets a blade owned by the player who played Finish This; it's removed after.
- Seels' copies are extra spawned Seels drawn as silhouettes, freed right after.
- The auto-Proceed waits for the fight to end (up to 10s), then marks you ready like the Proceed button.

## 59. Chaos Emeralds shrine: new relic options (2026-12-08)

Setup
- [ ] Re-export the pck (new images/relics/ + relics/big/ bundle_of_rings, gift_from_the_chao_garden, commanders_stash, with _outline.png; strife_shrine_rings_outline.png removed).

Changes
- [ ] The Act 4 shrine offers Bundle of Rings, Gift from the Chao Garden and Commander's Stash (Ancient relics, their own icons and flavor text).
- [ ] Bundle of Rings: whenever you play a card, gain 1 Ring (flashes each time).
- [ ] Gift from the Chao Garden: on pickup, choose 1 of 3 upgraded Rare cards of your character, or skip.
- [ ] Commander's Stash: on pickup, a random Rare relic, then a rewards screen with 5 Rare potions (take what fits, swap, or leave the rest).

- [ ] The shrine's banner reads "Chaos Emeralds / Seven Miraculous Gems".
- [ ] On arrival, one random line before the options. Most characters: a narration line, half the time "You come to your senses, filled with a brand new power.", otherwise "The Emeralds seem to have revived you." or "Wait... didn't you die? And this power...".
- [ ] Shion: one of her 4 lines instead (the last two in red). Seels: one of his 4 lines. They never get the narration lines.

**Decisions I made**
- The narration lines are spoken by the shrine (narration format), the Shion/Seels lines by the character. One line each, no Next button: the options follow.
- "Brew 5 potions" works like Cauldron (a rewards screen), only Rare potions — you chose this.
- Gift from the Chao Garden keeps the old option's effect (an upgraded Rare card reward of 3).
- The relics are renamed classes/IDs (old STRIFE_SHRINE_* IDs and loc are gone); an Act 4 run saved with an old one won't find it.
- Art: the front box with its rings cut from the screenshot (the back box and blue background removed), the chao's head down to its mask, the saw as given.


## 60. Finale polish, Architect damage score, ending in run history, Cosmo fixes (2026-12-08)

Finale
- [ ] The characters arrive faster for the final blast (shorter slide in, shorter gap between each).
- [ ] Ironclad's final lunge uses his heavy attack animation (no more "Can not find animation: heavy_attack" in the log).
- [ ] Fry: White gives the Architect a shadowy purple aura (no clock icon) and still slows him down. Noire's aura is darker, with the sweat shake.
- [ ] The Architect plays his hurt animation on every hit of every attack.
- [ ] Damage numbers and hit sparks look like the base Act 3 Architect cutscene.
- [ ] After a won Act 4 run, the game over score and the "Damage to the Architect" stats (progress and character stats) show the finale's total damage.

Ending
- [ ] After the white fade, the rewards screen is skipped and you land in Cosmo's dream (no rewards screen on top of her room).
- [ ] Cosmo: Aggressive and Pacific answers both make her reply, then Proceed shows and works (same for Home).
- [ ] Run history: a won Act 4 run shows the ending line of the answer you picked (like the victory screen), in quotes, with the Architect damage line still below. Older runs and other wins keep the game's line.

**Decisions I made**
- The score of a won Act 4 run is replaced by the finale's damage (the game uses the score as "damage to the Architect").
- The rewards screen is skipped by pressing its real Proceed button when it opens (it opened after the transition before and sat on top of Cosmo's room). If it never opens within 15s, you're marked ready anyway.
- Cosmo softlock: her reply was added and scrolled to in the same frame, before it and the Proceed button were laid out, so they ended up just below the visible area. They now wait for layout like the game's own dialogue setup.

## 61. Finale staging, last blow in slow motion, victory over white, no rewards screen (2026-12-08)

Finale
- [ ] When each character launches their Finish This, they step forward in front of the player character, then go back behind them.
- [ ] Attack order: everyone else, then the ancients' volley, and the player character (who played the card) last.
- [ ] After that last attack, the Architect plays his hurt animation once more in slow motion (only him) as the screen fades to white.
- [ ] Seels: after the copies, he reappears well below the Architect and in front of him, so his cast is visible; then back to his place.
- [ ] Fry: each Valkyr pops up right behind him (to his left, drawn behind him), smaller than before.
- [ ] Silent: a drifting green mist over everyone; the others are barely visible under it, she and the Architect are pitch-black silhouettes above it. Damage numbers, sparks, flashes and the wind show above the mist.
- [ ] Gunvolt/Copen: see the Gunvolt mod's BETA_TEST_TODO (Gunvolt below the Architect, Colossal Maelstrom finish).

Ending
- [ ] After the white fade: no rewards screen, no victory sound, no click needed; Cosmo's dream follows by itself (even if the fight takes a while to wrap up under the white).
- [ ] The victory screen appears over a white screen (not black) and the characters don't play their death animation.
- [ ] Text on the victory screen is readable over the white.

**Decisions I made**
- "The player character" is whoever played the Finish This (the same on every client).
- The fight's rewards are not offered at all (the run ends right after anyway); if they never come up within 60s, you're marked ready anyway.
- The final hurt plays at 15% speed and stays on its last frame under the white (1.8s fade).

## 62. Finale: each attack staged with its card, Silent's black silhouette, faster to Cosmo (2026-12-08)

- [ ] Gathering: characters launch their Finish This from where they stand (no step forward there anymore); each card joining the circle (the ancients' too) plays the base game's card sound.
- [ ] Attacks: each character steps forward in front of the player character, their Finish This flies to the middle big (card sound) and fades, they do their finale attack, then go back behind the player character. The player character (last) shows their card too, without stepping.
- [ ] Silent, when she isn't in the party (spawned): pitch black under her mist, like the Architect (she had her normal colors).
- [ ] After the final white fade, Cosmo's dream comes right away (no long wait), still with no rewards screen.

**Decisions I made**
- I read "step forward, show the card, then their finale animation" as the attack phase: the step forward moved from the card circle to before each attack.
- Card sound: event:/sfx/ui/cards/card_impact_into_single (the game's "card into play" impact). If it's the wrong one, tell me which sound you mean.
- You're now marked ready right after the final blow; the fight's rewards are still blocked separately whenever it gets to them.

## 63. Finale audio, Gentildonna's Guts (2026-12-08)

Setup
- [ ] Re-export the pck (audio/music/finish_this_phase.mp3 replaced).

Finale
- [ ] Finish This phase music: Undertale's "Finale" (3-minute version), replacing the old track.
- [ ] Every finale hit on the Architect plays his "takes damage" sound (with the number and spark).
- [ ] Cards joining the circle and cards shown before each attack play the "power got" sound (a Power card flying into play).
- [ ] True victory screen: no game over sound or music.

Gentildonna's Challenge (Tracen Rivalry)
- [ ] Solo "Your Guts": "Don't take more than 33% of your Max HP in unblocked damage during the next Boss fight". The indicator is green from the start and turns red once you go over (Progress: taken / limit). Blocked damage doesn't count.
- [ ] Multiplayer Guts unchanged (lose more HP than any teammate).

**Decisions I made**
- "33% of your HP" = of your Max HP (like the other challenges), rounded down.
- Hit sound: the Architect monster's own take-damage sound (what the game plays for any hit on him).
- "Power got" sound: event:/sfx/ui/cards/card_movement_B_power.

## 64. Finale: ancients' cards, Necrobinder, Shion's bounces (2026-12-08)

- [ ] Before the ancients' explosions, their three Finish This come down to the middle side by side (power sound each), stay a moment, then fly into the Architect; the explosions follow.
- [ ] Necrobinder: she plays her cast animation over and over while Osty grows (no more hurt).
- [ ] Osty slams all the way down to the ground: the Architect is squashed flat under him each time, then springs back.
- [ ] Shion's Meteor Crash: after her first hit, 5 times: he flies into the screen's edge (white flash, small shake), bounces back towards the middle, and she appears in his path there to send him flying again (the other way, at an angle). Then the 10 energy blasts as before.
- [ ] The bounces stay short: each flight and each bounce back is at most about a quarter second.

**Decisions I made**
- The bounce back is rigged: he always comes back to around the middle of the screen (a little randomness so it's not the exact same spot), whatever the angle he hit the edge at.

## 65. Rings hover tip in the top bar (2026-12-08)

- [ ] Hovering the Rings counter in the top bar (right of the Gold) shows the Rings tip under it: what they do, with your current amount.
- [ ] In Super Form at 0 Rings (counter shows 0), the tip still shows, with the general description.
- [ ] The tip goes away when the mouse leaves, and nothing lingers when leaving the fight.

## 66. Spawned Berserk variants, Rings vs Emerald Challenges (2026-12-08)

Finish This finale (characters not in the party)
- [ ] When Shion isn't in the party, her spawned stand-in is her Berserk variant about half the time: Berserk sparks around her, Berserk card art/line on her Finish This.
- [ ] When Gunvolt/Copen isn't in the party, about half the time the stand-in is Berserk Gunvolt (card line "Copen, Lola, now!", Gunvolt goes under the Architect); otherwise unchanged.
- [ ] Multiplayer: every client sees the same variant.

Rings and Emerald Challenges
- [ ] Cyan challenge (end of turn HP loss): your Rings reduce it, even though it's Unblockable; you lose that many Rings (scatter visual).
- [ ] Grey challenge (damage per card in Hand): Block takes it first, then Rings reduce what's left.
- [ ] Rings tooltip: "Unblocked Attack damage and Emerald Challenge damage you take is reduced by your Rings."
- [ ] Other non-attack damage (your own, Poison...) still ignores Rings.

Gunvolt/Copen music (with the Gunvolt mod)
- [ ] In Super Form, Tag-In to the member who started tagged out: the Architect fight music keeps playing (Egg Reverie), Super Form and Rings stay (see the Gunvolt mod's Batch 9).

**Decisions I made**
- Only Cyan and Grey deal damage among the Emerald Challenges; the others (Blue, Purple, Yellow, Green) don't, so nothing changes for them.
- The Cyan preview still shows the full HP loss (before Rings).

## 67. Pronoun-aware Pacific ending (2026-12-08)

- [ ] Pacific ending with Seels (pronoun "they"): the victory screen and run history read "… are off to new horizons."
- [ ] Pacific ending with a she/he character (Shion, Slal, Fry, base game characters): still "… is off to new horizons."

**Decisions I made**
- The verb follows the character's subject pronoun in the loc (characters.json `pronounSubject`), so any "they" character, modded included, gets "are".

## 68. Change Pending O: card changes (2026-12-08)

Setup
- [ ] No pck re-export needed (no new assets; the Blue challenge indicator reuses images/relics/emeralds/emerald_solo_blue.png).

Slal
- [ ] Flashback: at the end of turn it plays only 1 random non-Novel card costing X energy or less (no 0-cost, no Exhaust).
- [ ] Sarcophagus Form (Creativity Unbound token): Flashback can play 1 (2) more cards; their total energy cost still can't go over your Flashback. Shapeshift/Mimic no longer give Focus or refund cost.
- [ ] Confuse = Random + 1 per Flashback (Focus no longer counts), at least 1. Previews on Confuse cards match.
- [ ] Pinwheel Form: Rare, costs 2 (1). Playing a Novel card gives 1 Flashback (no more Focus).
- [ ] Cartoony Dodge: 6 Block, gain 1 Dexterity (not Focus) per Flashback, then lose all Flashback; preview shows the Dexterity.
- [ ] Crypted Lore: now Uncommon; text reads "Confuse a random enemy once" (stacked: "2 times").
- [ ] Streetlight Form: only the first Fresh Idea each turn (2 with two stacks) grants 1 energy; the power counter shows what's left.
- [ ] Fresh Idea: lines show "Streetlight Form: Gain [E]" (only while a charge is left this turn) and "Crypted Lore: Confuse a random enemy once / N times".
- [ ] Fresh Idea+: no Retain anymore; transforms into a random Uncommon card (with Creative Spirit: Uncommon or Rare), never a token.
- [ ] Slime Appetite: whenever a Slimed is Exhausted (played or otherwise), gain 3 (5) Block. Cost 1, no longer adds Slimed.
- [ ] Apple Juice Stocks: Slimed in your Hand show "Apple Juice Stocks: Gain [E]" while the power still has a charge this turn; the line goes away once used.
- [ ] Old Ideas: unchanged (already had Exhaust).

Fry
- [ ] Sucking-In Lines: Skill. Choose a card in Hand to Exhaust; gain Strength = its energy cost and Vigor = its Star cost. Exhaust.
- [ ] Infinity +1 Sword: 25 (30) damage 9 times; in combat shows how many Attacks are in your Discard Pile.
- [ ] Unbelievably Impatient: only Retain cards can be discarded (Mana cards too, since they have Retain).
- [ ] Big Good: multiplayer only (not offered in solo).
- [ ] Stealth Mentor: the targeted ally chooses up to 2 (3) cards from their Hand (they get the selection screen, can pick 0).
- [ ] Chekhov's Volcano: Skill.
- [ ] You Nuke 'Em: also lose X Max HP (nothing at X = 0).
- [ ] Retcon: Mana 4, Argue equal to your Damage Debt (preview), Exhaust; upgraded: no Exhaust. No more Cool Down.
- [ ] Master of All: costs 1.
- [ ] Ruin Walk: Mana 2, 11 (16) damage to ALL enemies, no Strength.
- [ ] Apocalypse Stroll: gain 1 (2) Strength.
- [ ] Spikes of Villainy: no more energy next turn.
- [ ] Mid-Season Upgrade: 5 Stars, Mana 5.
- [ ] Mecha Expansion Pack: Team Blast, Shrink 3 (4) to ALL enemies; ALL players get 3 (4) Strength and Dexterity, taken back at the start of the turn after 3 (4) turns (Mecha Expansion power counts down). No Request. Cost 2 both ways.
- [ ] Tactical Rock–Paper–Scissors: costs 1, Mana 1, no Exhaust (returns to Hand).

Seels
- [ ] Gambling Addiction: Skill, 1 (0). Pick 1 of 3 random Draw Pile cards: it's free this combat, the other two are Exhausted. No more damage/Erratic/Gamble/Eternal.
- [ ] Great Fortunes: 88 Gold. Also triggers (Exhausts itself, gives the Gold) when it's the only card in your Hand at the end of your turn.
- [ ] Press the Attack: plays a copy of each Attack you played this turn that cost less energy than this card (copies are Exhausted). Exhaust; upgraded: no Exhaust.
- [ ] Recall Blood: Skill. Only the next Blood Bend triggers it (two plays = the next two).
- [ ] Blood Mixing: never generated in combat.
- [ ] Parry Attempt: 6 Block + 4 x energy cost; 2 Blur only if the cost is 2 or more (preview shows 0 otherwise).
- [ ] Steal Blood: Skill (Maim still works).

Emerald / mechanics
- [ ] Avatar: the chosen card shows "X" as its cost in Hand and a line "Avatar: Replay X times. (X = current energy)". Still spends all your energy and replays that many times.
- [ ] Blue challenge: only Attacks and Skills count and get Exhausted (Powers, Statuses... don't use it up). A blue emerald sits on the top right of the cards in Hand that would be Exhausted.
- [ ] Purple challenge: a copy of a parried Attack (Music Box's Ethereal copy, other clones) isn't parried / crossed out.
- [ ] Mana + Replay: played without enough Stars, a Replayed Mana card fizzles on every replay (1 Star total, discarded once). Played with enough Stars, every replay plays normally and it returns to Hand.

**Decisions I made**
- Confuse keeps its minimum of 1.
- Ruin Walk loses its Strength (the sheet's new text doesn't have it, while Apocalypse Stroll's uses "..." to keep the rest).
- Tactical RPS "1 Mana Cost" = energy cost 1 plus Mana 1.
- Mecha Expansion Pack: the upgrade (4 turns/Shrink 4/4 Str/4 Dex) replaces the old cost reduction; cost stays 2. Its Strength/Dexterity is real Strength/Dexterity given now and removed later (Mecha Expansion power, no icon yet: in MISSING_IMAGES.tsv).
- Gambling Addiction stays an Event card; the 3 cards are random, you choose which one is free.
- Press the Attack compares energy actually paid (X = X, free/autoplayed = 0), like other "energy cost" effects. Copies are fresh copies (upgraded if the original was).
- Sucking-In Lines reads the Exhausted card's cost while still in Hand (X and no Star cost count as 0); upgrade still costs 0.
- Fresh Idea+ can't become a token (the sheet says Uncommon card).
- Pinwheel Form's old "Focus this turn" power (PinwheelFormFocus) is left in the code but nothing uses it.

## 69. Team-Up / Team Blast fixes, Steadfast Ally (2026-12-09)

Setup
- [ ] Re-export the pck (new/changed portraits: Show of Strength, Steadfast Ally, Dual Strike renamed to `dual_strike.png`). Let MegaDot reimport `dual_strike.png` (its `.import` files were renamed by hand).

Changes
- [ ] Defect: the Team Blast is now **CONNECT** (orb slots + orb copies to the team) and the Team-Up is now **Happy Fleet** (Evoke copies / Focus link, Defect → anyone). Art follows the names. The Team-Up's power is now called Happy Fleet too.
- [ ] Show of Strength: new art (small, big and beta).
- [ ] Cartoonish Mimicry on a card costing 4+: a grid lets you pick 1 of the Mimic cards (or skip) instead of softlocking. Mimic 3 or less still uses the usual 3-card screen. Same fix for every Mimic / "choose a card to add to Hand" with more than 3 choices (Mimic or Shapeshift with 3+ Mimic cards included).
- [ ] Dual Strike: Colorless Team-Up (anyone → anyone). Shows up in rewards/shops for every class in multiplayer, not just Shion. The partner's copy says "Team-Up: (Initiator's class)".
- [ ] Steadfast Ally (Shion → anyone, Skill, 0, Exhaust): you and your partner draw 1 (2) and those cards cost 1 less Energy and 1 less Star this combat (X costs untouched, never below 0).
- [ ] Team Blasts: a played Team Blast goes to the Exhaust Pile (Skills/Attacks) and never comes back from the Discard Pile; other Team Blasts get Exhausted. (Code already did this through TeamBlastSingleton; nothing changed, just confirm in game.)
- [ ] Gift from the Chao Garden: only offers Team-Ups whose Partner class is on the team (e.g. no Offer Life with only a Defect ally).

**Decisions I made**
- Dual Strike's class/ID were renamed (`ShionDualStrike` → `DualStrike`, `SHION_DUAL_STRIKE` → `DUAL_STRIKE`): existing saves holding the old card lose it.
- Colorless Team-Ups have no Initiator class (`InitiatorCharacter` = null); Friendship Bracelet can offer Dual Strike as its "anyone" option.
- Steadfast Ally's art: the second image you sent, cropped to the card ratio (it's small, so the big portrait is upscaled).
- Steadfast Ally has no beta portrait, like the other Team-Ups.

## 70. Al's Todo list (2026-12-12)

"Change Pending O" was already in (section 68). Only the ticked rows of the Todo sheet are here: the Epochs, Dreamer Epoch and Cyan Emerald Challenge rows aren't ticked, so they're untouched.

Setup
- [ ] Re-export the pck (texts, and the Growing Impatience clock scene).

Rings
- [ ] Rings aren't spent hit by hit: every hit of the turn is reduced by your full Ring count. If they absorbed anything, ALL of them scatter at the end of the enemy turn; if nothing got through your Block, you keep them.
- [ ] Their tooltip says when they're about to be lost; the gauge's forecast takes the whole bar as soon as one incoming hit gets through your Block.
- [ ] No more Gold at the end of the fight.
- [ ] (bug) Orbs and other small damage steal the right number of Rings: 1-9 damage = 1 Ring, 10-99 = 2 while he doesn't intend to attack. On beta, damage was counted twice (8 counted as 16).

Architect
- [ ] Each hit of an attack on him deals 10% less than the previous one (100%, 90%, 80%...), 10 hits max per attack; extra hits go to other enemies (random attacks, AoE) or stop. New status on him, named "Futile".
- [ ] Field Experiment: while his summons fight, Lightning orbs, Stampede, Flashback, Hellraiser, Juggernaut, Bouncing Flask, Tingsha... and the mod's own random effects (Volatile Form, Confuse a random enemy, Glass...) never pick him.
- [ ] AoE still damages him while a boss is out. (Nothing changed: the code already allows it since 12-08. Tell me which card or effect if it still fails.)
- [ ] Emptying his bar kills Test Subject for good, whatever its phase, even while it's "dead" and about to revive. Same for a Waterfall Giant about to explode.
- [ ] Waterfall Giant dying from its own explosion: he powers up on his next move, then attacks the turn after. Never a surprise attack.
- [ ] Emerald Bearer's tooltip only shows the challenges, not the emerald's passive.
- [ ] Monstermancy: his summons' Artifact is copied as Counter Strategy; the Strength he gives himself or his boss isn't copied. Artifact is still Artifact in other fights.

Growing Impatience
- [ ] New keyword "Interesting" (only in his fight) on Emerald Powers, Vines, Water / Extra copies, the card given Replay by Extra, and Avatar's chosen card. The first play of each such card each turn doesn't count.
- [ ] The damage of his next strike is shown in red above the clock (with his Strength, your Vulnerable...), and goes away once your turn is over.
- [ ] Once every emerald is won back (Finish This phase), the limit drops by 1 each turn, down to 1.

Cards / Seek
- [ ] Blood Rondo: Uncommon, 1 energy, 11 (12) damage, returns to your Hand.
- [ ] Emerald Challenge: stays in the Deck after you win the emerald, and every later Elite fight has its challenges. The text loses its "gain the emerald" line once it's won.
- [ ] Untelegraph Attacks: cards with their own hit count (Pinball Move, Payback Time, Twin Strike...) show the number of hits they'll really do. Pinball Move and others also attack when their own count is 0.
- [ ] (bug, beta, found on the way) Bad Faith absorbed twice as much as it should and gave twice the Damage Debt.

**Decisions I made**
- "The end of the turn" for Rings is the end of the enemy turn: the Cyan challenge and Growing Impatience hit you during your own turn, and losing your Rings before the enemies attack would make them useless.
- Multihit: one play of a card is one attack, even if it attacks in several steps. A Replay starts over at 100%. Damage is rounded down as usual, so attacks of 1 damage per hit only do 1 in total.
- Rings stolen from the Architect use the reduced damage (score too).
- Interesting isn't put on cards outside the Architect fight, since it does nothing there.
- Blood Rondo: the Berserk lifesteal is gone (not in the new text); cost and upgrade (+1 damage) weren't specified, kept as they were.
- Emerald Challenge: in fights that aren't Elites, it's still an Unplayable card in your Draw Pile, as before.
- The multihit numbers and the limit drop are in `StrifeConfig`.

## 71. Futile, and the Necrobinder's new Finish This (2026-12-12)

Setup
- [ ] Re-export the pck (the status' name).

Architect
- [ ] His multihit resistance status is now called "Futile".

Necrobinder's Finish This
- [ ] One long, slow cast (3s) while Osty powers up: he grows, drawing in more and more energy.
- [ ] Osty appears behind the Architect, turned on his side, and does his attack animation: his fist lands on the Architect, who's sent all the way to the left.
- [ ] Same thing mirrored from the left: sent to the center.
- [ ] Osty appears above with his fist clenched and squishes him flat into the ground.
- [ ] He appears on the Architect's left, backs up, then smashes into him right as he finishes growing back: impact frame, then slow motion as the Architect flies back to his spot.
- [ ] Osty goes back next to the Necrobinder at his normal size, with his shadow. Also check with no Osty alive, and in multiplayer.

**Decisions I made**
- The class/ID of the status is renamed too (`StrifeTodo2` → `Futile`): a save made in the middle of the Architect fight loses that status.
- 4 damage numbers instead of 6, one per blow (the total is the same).
- The old clap and the Architect reeling around are gone.
- Osty's full size depends on the Architect (his fist = 70% of the Architect's height), not on Osty's current size.

## 72. The Fool's and the Defect's Finish This (2026-12-12)

Nothing to re-export for these two.

Fool (beta only)
- [ ] He fires one arrow, then two, then three: the base game's arrows, stuck all over the Architect's body (feathers in front, head coming out behind). They follow him as he moves.
- [ ] The Architect reels back a little at each volley.
- [ ] A giant golden arrow grows on his bow, goes through the Architect, and pins him to the right edge of the screen, up in the air (cracks behind him). He swings there for 1.5s, then falls back to his spot.

Defect
- [ ] After the orb pinball, it grabs the Architect by the throat: he's tilted back, hanging from its claw, feet trailing.
- [ ] During the electrocution, the normal view alternates with an impact frame: white screen, only the Architect's black silhouette.
- [ ] Everything's back to normal after it (health bars, allies, colors).

**Decisions I made**
- The Fool now does 7 hits instead of 11 (the total damage is the same).
- The impact frames alternate every 0.2s: 2.5 flashes a second. Full-screen flashing faster than 3 a second is a risk for photosensitive players. To change it: `phase` in `Defect`, `StrifeFinaleAttacks.cs`.
- Damage numbers are hidden during the impact frames too (only the silhouette shows), then come back.

## 73. Finish This fixes (2026-12-12)

Nothing to re-export.

- [ ] (bug) Defect: during the electrocution's impact frames, the Architect's silhouette stays in the Defect's claw instead of showing at the top left of the screen.
- [ ] Necrobinder: Osty's last punch makes the Architect slide across the floor back to his spot, leaning back, with dust below him (the slow motion covers the start of the slide).
- [ ] Fool: when the giant arrow lets go, the Architect drops off the wall, lands, then slides back to his spot with the same dust.

## 74. Finish This preloading (2026-12-12)

Nothing to re-export.

- [ ] Once the Architect's last bar is emptied (when Finish This is granted), the finale loads in the background: the other characters, every Finish This art, the effects and the music. No freeze then, and none when Finish This is played.
- [ ] The log says `[Strife] Finale ready: X files, Y characters in Z ms`.
- [ ] No character flickers on screen while it loads, and they're all there (in the right place, animated) in the finale.
- [ ] Playing Finish This as soon as possible still works, and so does losing the fight or quitting during that phase, then starting again.

## 75. Extra's new passive, Emerald Challenge fixes (2026-12-14)

Setup
- [ ] Re-export the pck (texts).

Extra (Grey Emerald's passive)
- [ ] At the end of your turn, a picker shows the cards in your Discard Pile that you played this turn: choose one (or confirm with none), and a copy of it is shuffled into your Draw Pile. Nothing opens when no card qualifies.
- [ ] Right after the choice, you can't play cards or press End Turn again before the enemy turn.
- [ ] In the Architect fight, the copy is Interesting. Check in multiplayer too, with two players holding the Grey Emerald.

Emerald Challenges
- [ ] The Emerald Challenge card is removed from the Deck after the Elite fight that gives you its emeralds. Its challenges still apply to every later Elite fight, also after a save/load.
- [ ] Two copies of the card: both leave the Deck, you get each emerald once, and later Elites have the challenge twice.
- [ ] A run saved before this version with a won card in the Deck: the card still works for one more Elite fight, then leaves.
- [ ] Purple, Blue and Yellow: the markers (cross, blue emerald, spinning Ring) show on the cards in your Hand from turn 1, every turn, and in several fights in a row. If one is still missing, send the log: it now has an error line starting with `PurpleParryOverlay`, `BlueExhaustOverlay` or `YellowRingOverlay` when a marker fails.
- [ ] Red (live): enemies gain Strength at the end of their first turn. The base game's Ritual skipped it.
- [ ] Grey: the card now says what the challenge does (2 damage per card in your Hand at the end of your turn). It still had its old text.
- [ ] Cyan: the tooltip shows the HP you'll lose this turn.

**Decisions I made**
- The card leaves the Deck, but you still keep its challenge for every later Elite, as you decided on 2026-12-12.
- Cyan's effect is unchanged: it already loses HP like the base game's cards do (ignores Block and damage modifiers).
- Extra counts every card you played this turn, autoplays and copies included. The copy goes to a random spot in the Draw Pile.

## 76. Change Pending P (2026-12-17)

Setup
- [ ] Re-export the pck (texts).

Slal
- [ ] Funny Gag: 2-cost Skill. Gain 1 Flashback, Confuse, 2 Weak. Upgraded: Confuse twice, 3 Weak (still costs 2). The flower pot still falls.
- [ ] Anvil Gag: 1-cost Skill. Gain 1 Flashback, Confuse 3 times, 5 Weak. Upgraded: 4 times, 7 Weak. The anvil still falls.
- [ ] Both: the Confusion shown in combat already counts the Flashback the card gives, and matches what each Confuse applies.
- [ ] Streetlight Form: 1-cost. Upgraded: the first 2 Fresh Ideas each turn.
- [ ] Slal's color is light blue (#add8e6): potion and relic outlines in the compendium, map pencil, his name, the targeting arrow.
- [ ] Clicking the Flashback bulb above the Discard Pile opens the list of the cards Flashback can play with the current amount. Cards that cost too much, Exhaust, X-cost, Novel and 0-cost cards aren't in it. With Continuity Thread, every playable card is. Nothing to play (or Memory Blocked): a thought bubble instead.
- [ ] Clicking the Discard Pile itself still shows the whole pile. Clicking the bulb while aiming a card cancels the aim.

Fry
- [ ] Spin to Deflect Stuff: 1-cost, 3 Block per card. Upgraded: loses 2 Strength, 4 Block per card.
- [ ] Break Meter: 1 Star.
- [ ] Impossibly Awesome Magic Trick (new, Rare): 5 Stars, Mana 5. Exhaust a card in your Hand; 3 turns later, 2 (3) copies of it go on top of your Draw Pile. The copies keep the card's upgrade. With no other card in Hand, nothing is Requested.

Seels
- [ ] Violent Rush+: the text says Slash+ (it already gave them).
- [ ] Great Fortunes: 9-cost, no longer Unplayable nor Eternal. When a card or potion leaves it alone in your Hand, it plays itself for free, Exhausts and gives 88 Gold.
- [ ] Great Fortunes: also when drawn alone, when played by hand for 9, and when discarded (Sly): 88 Gold once each time, never twice. Two copies in Hand: neither plays itself.
- [ ] Great Fortunes: transforming it outside combat gives 88 Gold. Removing it at the shop gives nothing.

Other
- [ ] Double Boost (new Team-Up, Uncommon, multiplayer only): X for both players, 7 (9) damage as many times as both X added up. The Initiator's card shows their X, the Partner's copy the total. Check with 0 energy on either side and with Untelegraph Attacks.
- [ ] Red Emerald passive: only the first hit on a Vulnerable enemy each turn gives 1 Strength and heals 1 HP. It no longer draws.
- [ ] Welcome to Ponyville, "Drop on the floor": heals 10/20/30/40 and upgrades 1/2/3/4 random Skills. Fewer upgradable Skills than that: upgrades the ones you have.
- [ ] Santa Hat: the first Curse is replaced by a reward of 3 upgraded cards from any character. Check from an event, from a relic, and in multiplayer (the other player isn't stuck).
- [ ] Santa Hat: a Curse added during a fight puts the reward with the fight's rewards.

Cosmo's ending
- [ ] New, shorter dialogue. From your second win on, she also says how many times it's been.
- [ ] Her comment on the fight: no Emerald Power used, all of them used, no Attack damage taken, or down to 50% HP. One at random when several fit, none if nothing does.
- [ ] Four answers for the Dreamers, three for the others. They all fit on the screen.
- [ ] After your answer, her reply and "Follow me now. Your future awaits!" are clicked through (the "..." button shows), then Proceed appears.
- [ ] Hesitate: two lines from her before the conclusion, and the same victory message as Move on.
- [ ] Multiplayer: players with a different number of wins don't desync.

**Already done, nothing changed**
- Grey Emerald passive (section 75).
- Blue Emerald Challenge: the emerald on the cards that would be Exhausted already exists.

**Left for you**
- Double Boost's song lines: I can't write song lyrics, so they're "TODO" (`SHIONTHEBRUISER-DOUBLE_BOOST.song.0` to `.3` in `combat_messages.json`). Nothing is sung while a line is "TODO". Add or remove numbers freely. The Initiator's play sings one line, the Partner's the next. In parentheses for the Silent, the Defect and unknown characters.

**Decisions I made**
- The gags are now Skills: no damage, no Always Novel, no Memory (you confirmed).
- Great Fortunes lost Eternal, which isn't in the new text.
- Ponyville's "Wait for it" still gives 5 Max HP: the event sheet says 9, but this batch only mentions the third option.
- Cosmo: the Necrobinder has no "Move on" line in Al's sheet, so I kept the current one. Gunvolt and Copen have no greeting line: they use the "Other" one.
- Cosmo: "clober" became "clobber", "ascencion" "ascension", "suddenly feel cold" "suddenly feels cold", "the Emeralds" "the Emeralds'".
- Cosmo: "won (pronoun) some red rings" uses herself / himself / themselves.
- Cosmo: wins from before this version are estimated (the number of endings or characters that won, whichever is higher).
- Cosmo: if you quit and continue during the ending, she skips her comment on the fight.

## 77. Chaos Lesson, A Dragon's Shape, Exalted Glory, Act 4 interactions (2026-12-20)

Setup
- [ ] Open both projects (ShionTheBruiser and EudenThePrince) in MegaDot once so the new images and models are imported, then re-export both pcks.

Bug fixes
- [ ] Rings: they absorb at most as many damage as you have Rings; the rest goes through. If any were spent, they're all lost at the end of the enemy turn.
- [ ] Act 4: beating a boss during a summoning phase also kills the Elites still up, and the Architect goes to his attack phase.
- [ ] Shadow Abby: she cries once per attack turn, not on every hit. She still lunges on every hit.
- [ ] Shadow Abby's ending: she walks up to the nearest player or pet and hops there, without going back to her spot first.
- [ ] Abby and Mega Abby: with no other Critical Hit card or relic (another character, or Shion without crit cards), the crit indicator shows 10% from the first turn, and Attacks can crit.

Abby's recall
- [ ] When a player with Abby or Mega Abby is KO'd, she turns solid white, shrinks into a small plain white ball, and the ball flies back to the player and vanishes. Solo: check that it isn't cut by the game over screen.
- [ ] Multiplayer: every player sees it, only for the KO'd player's Abby. If they're revived, she comes back out where she was.
- [ ] A prevented death (revive relic or potion) doesn't recall her.

Chaos Lesson (event)
- [ ] Every option gives what it says: Learned Lesson, Failed Goof, Second Banana, Crushed Earpiece, Torn Journal, Broken Inhibitor, Helplessness.
- [ ] Helplessness > Awakening > The Will to Fight > Super Kamehameha: charges only go up in Hand, and are kept when it transforms. Helplessness cancels the Attack or the buff.
- [ ] Helplessness doesn't cancel the Chaos Emeralds' passives, nor the Strength the Red Emerald's passive gives (hit a Vulnerable enemy without playing an Attack card). That Strength gives Helplessness no charge, but does give one to Awakening and The Will to Fight.
- [ ] The chain transforms at 5 / 12 / 20 charges.
- [ ] The Will to Fight: only the first 3 Attacks each turn are refunded and draw a card. The icon counts down and is back to 3 next turn. Attacks played before it the same turn don't count.
- [ ] Super Kamehameha: Shion takes her Energy pose once and fires Hyperbeam's beam through ALL enemies; the X hits land while it fires. Nothing happens at X = 0.
- [ ] Super Kamehameha is an Energy Attack: Psycho Cut, Energy Charge and Spiked Gloves add to each hit.
- [ ] Torn Journal: Exhausts the first Status or Curse without Ethereal drawn each fight. Broken Inhibitor: 1 Free Card and 1 damage each turn.

A Dragon's Shape (event, with the Euden mod, as Shion)
- [ ] Never appears without the Euden mod, or if a player isn't Shion.
- [ ] Andromeda: when you try to Shapeshift, you get 30 (40) Temporary Health instead. She appears behind you with Unblessed Bonds' animation, and its effects are on you, not on the enemies. Pact: 1 Vigor for each buff or debuff you gain.
- [ ] Renegade Queen: an Overdrive gauge at 50% (100%) capacity. Click it at half full or more to enter Overdrive, then Renegade Dragonfall(+) at the start of each turn. With Shareshift too, the capacities add up.
- [ ] Renegade Dragonfall: 1 damage to ALL enemies, +1 (+2) for each different buff. Its effect shows on Shion as well as on Euden.

Player Overdrive
- [ ] The gauge looks like the enemies', with a blue "OD!" in Overdrive and a red "BREAK!" in Break. Same colors for the power icons.

Exalted Glory (Euden's Finish This)
- [ ] With Euden in the party, and with Euden only summoned for the finale (another character plays Finish This).
- [ ] Elisanne, Ranzal, Cleo and Luca come one after the other. Each sends their color (blue, green, purple, yellow) into an explosion on the Architect, which grows every time.
- [ ] Euden's animation starts while they arrive, at full speed, and his strike sets the explosion off. 8 damage numbers in all.
- [ ] The card reads “With our hearts as one!”
- [ ] If Euden was a dragon, he's himself again first. No freeze when the allies appear.

Act 4 lines
- [ ] The Architect's threat to Copen, Gunvolt (whoever is Tagged-In) and Euden. Ran gets the general one.
- [ ] Co-op pings in the Architect fight for Copen, Gunvolt and Euden: summons up, Architect up, and both while dead.
- [ ] Cosmo's ending: own lines and answers for Euden and Ran; first line and "Hesitate" for Copen and Gunvolt.

Shion's dialogues with Neow (multiplayer)
- [ ] With Fry, Copen and Gunvolt, Euden, and the Fool (beta). Copen/Gunvolt and Euden no longer use the "other mod" lines.

**Already done, nothing changed**
- The Request barks between Shion and the Valkyrs were all in the game already, only unticked in the sheet.

**Decisions I made**
- Helplessness can't cancel Act 4's, the emeralds' and the indicator powers, nor Euden's Shapeshift and Overdrive. A Second Banana power still vanishes when it's cancelled.
- Broken Inhibitor's damage can be blocked.
- Andromeda: "Temporary Health" is the Euden mod's Life Shield. Using her still costs 50% Dragon Energy and Exhausts her. Upgraded: 40 instead of 30. Her Vigor waits for the end of the current Attack.
- A character without a Dragon Energy relic gains 1% for each hit dealt or taken and 5% for each death while they have one of these two cards.
- Renegade Queen: "50% full" is half of the current capacity. You can enter Overdrive by clicking, not leave it.
- A Dragon's Shape in multiplayer needs everyone to be Shion.
- The allies are the four from Dragalia Lost's own Exalted Glory, and their colors are their elements'.
- The gauge next to the portrait is blue in Overdrive too.
- Texts: "be that Razor Wheel" became "put that Razor Wheel", "Midgardsomr" "Midgardsormr", and "Care to find out how much." got a question mark.

## 78. Change Pending Q (2026-12-24)

Setup
- [ ] Re-export the pck (texts).

Spell and Overheating (replace Mana)
- [ ] Spell: Retains and returns to your Hand when played. Every former Mana card reads "Spell - Overheating X".
- [ ] Overheating X: each play adds X to the Star cost for the rest of the combat. Mana Shield (Overheating 2): 1, 3, 5, 7... Nothing goes down at the end of the turn anymore.
- [ ] A Spell played from the Hand without enough Stars is free, has no effect, costs 1 Star less until played, and is discarded. Do it several times in a row: the discount adds up, and is gone after a real play.
- [ ] Autoplayed (not from the Hand), a Spell always has its effect, whatever your Stars.
- [ ] Replay on a Spell you can pay for: every replay has its effect, even if the first one made it too expensive. Replay on a Spell you can't pay for: nothing at all, -1 Star only once, discarded.
- [ ] Cool Down: each affected card flashes in icy blue (Globe Head's Galvanized effect) with a Frost Orb sound, and there's a short pause. Nothing without an affected card. In multiplayer, only the player whose Hand it is sees and hears it.
- [ ] Our Mages Are Different: Seels' Blood Bend X cards become Spells with Overheating X.

Fry's cards
- [ ] Overheating 1 without Spell, 0 Stars: Salt the Earth, Praetorian Guard, Scotty Time, Spin to Deflect Stuff, Master of All, Gratuitous English, Talking Is a Free Action, Chekhov's Gun. Curb-Stomp Battle: Overheating 2. Without enough Stars, they can't be played.
- [ ] Absurdly Sharp Claws: Spell, 0 energy, 0 Stars, Overheating 1. 1 Claw Strike in Hand, 1 in the Discard Pile for each Star it costs. The preview is right.
- [ ] Mana Shield costs 1 Star. Retcon: 1 energy, 4 Stars, Overheating 4.
- [ ] Apocalypse Stroll: 3 (4) Strength. Ruin Walk: 11 (15). Magic Missile Storm: 7 (10). Refuge in Audacity: Argue 4 (6), twice with Damage Debt.
- [ ] Call on Me: Hurry Up if the enemy intends to attack.
- [ ] Regenerating Mana: also gives Block equal to the Star cost of what it Exhausts.
- [ ] Hyper-Destructive Bouncing Ball: at the start of your turn, 3 (5) damage to a random enemy for each Star you have. No longer grows.
- [ ] Turns Red: 1 (2) Strength whenever you increase a card's Star cost. Improvised Armour: Argue as much as the increase.
- [ ] Expendable Clone: 1-cost Attack. Damage to ALL enemies equal to the total Star cost of your Hand, Exhaust your Hand, draw 3 (5).
- [ ] Blocking Stops All Damage: a power icon this turn; if you end the turn with Block, you lose no HP until your next turn. Without Block, nothing.
- [ ] Door Slam of Rage: Vigor equal to the number of times you increased a Star cost this combat.
- [ ] Jettison Jetpack Attack: the text says "twice", then "once", then it becomes Jet Pack.
- [ ] Here We Go Again: 8 (11) damage, 1 energy next turn, 2 less damage each time this combat (never below 0). Back to normal next combat.
- [ ] Remote Body: 1 (0) cost. The Defect gains Focus equal to Fry's Recon for the turn, and Fry 1 Star for each different Orb the Defect has.
- [ ] Battleworn Cape: same effect, new text. Pristine Cape: unspent energy as Stars, then Cool Down 1. No more +1 nor 3 starting Stars.

Seels
- [ ] Scratchin' Pals: 2 (1) cost. Blood Bends X, 1 Slash with Maim 1 in both Hands, X more in both Draw Piles, Exhaust. The Blood is Seels', once.
- [ ] Goopy Blood: the Strength goes away at the end of the turn.
- [ ] Mismatched Magic: at the end of the turn, if Seels Blood Bent and Fry spent Stars, both gain 2 Strength and ALL enemies lose 15 HP. Not if only one of the two happened.

Extra (Grey Chaos Emerald)
- [ ] At the end of your turn, one random Attack or Skill played this turn that is in your Discard Pile is shown, and can be skipped. The copy goes into the Draw Pile and isn't Interesting.

Slal's Team-Ups (each: previews on both sides, and no divergence)
- [ ] Good Audience (anyone, Uncommon), 1 (0): Vigor equal to Slal's Random.
- [ ] Slime Dunk (Ironclad), 1 (0): damage equal to Slal's Block, a Slimed in Slal's Hand.
- [ ] Toxic Joke (Silent), 2: Poison equal to the enemy's Confusion. Ethereal (upgraded: no), Exhaust.
- [ ] The Slimed Throne (Regent), 1: the Regent's Exhausted Minion cards go to their Hand, 1 Star each for Slal. Exhaust (upgraded: no). With a full Hand, the rest goes to the Discard Pile and gives no Star.
- [ ] Chaos Guardian (Necrobinder), 3 (2): Osty gains Slal's Max HP, until Slal takes unblocked attack damage. Osty grows, then shrinks. Losing it never kills Osty. Also with an Osty who died and was Summoned again meanwhile.
- [ ] Share Processes (Defect), 2 (1): Memory equal to the Defect's Focus, Focus equal to Slal's Memory (both read before).
- [ ] Borrow Frown (Shion), 1: Shion Mimics 3, then Slal picks 1 of 3 Shion cards. Upgraded: upgraded cards. Check that both screens work and nobody gets stuck.
- [ ] Slime Cataplasm (Seels), 1: ALL Slal's Status cards are playable for 0. The unenchanted ones in both Hands get Sown 1. Exhaust (upgraded: no).
- [ ] Metal Slime (Fry), 2 (1): damage equal to the Slimed in Slal's Exhaust and Discard Piles, 3 times. 1 Dexterity for Slal.
- [ ] Goo and Sap (Fool, beta), 2 (1): Slal's Mimic X gives X Aim, a Shapeshift 1, "Mimic X or Shapeshift" X+1. The Fool's Stretch gives Slal as much Random.

Emerald challenges of modded characters
- [ ] Copen & Gunvolt: Seek gives the Cyan challenge and Emerald. Euden: Purple. Both show under that color in the Chaos Emeralds menu (were Grey).

**Decisions I made**
- A Wizard Did It is marked "(A changer)" with nothing else: unchanged. The "Ideas" part of the sheet isn't implemented.
- Only missing Stars make a Spell fizzle. With enough Stars but not enough energy, it can't be played.
- A Seels card made a Spell by Our Mages Are Different fizzles like any other Spell.
- Tactical Rock-Paper-Scissors keeps its energy cost (1), and now shows 0 Stars.
- Blocking Stops All Damage checks your Block once the turn is over. Played several times, it lasts as many turns.
- Remote Body counts the Orbs in the Defect's slots now, not the ones Evoked before. The Shipping Orb's code stays, unused.
- Regenerating Mana and Expendable Clone count X-Star cards as 0.
- Mismatched Magic only counts what happens after it's played. Its upgrade isn't specified: //todo.
- Goo and Sap gives the Aim even if the Mimic is skipped.
