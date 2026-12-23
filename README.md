# MECCG Deck Builder

An offline-capable Windows desktop application for building, organizing, filtering, and exporting decks for the Middle-earth Collectible Card Game (MECCG) by Iron Crown Enterprises (I.C.E.), including official expansions and Council of Elrond Dreamcard sets.

---

## Features

- Curated Offline Database: Launches instantly using a local, validated card and set database (cards-dc.json, sets-dc.json) with zero startup network dependency. Creature species are normalized into canonical singular nouns with multi-species support (`Animal; Man; Bear`, `Orc; Man`).
- Five-Section Deck Partitions: Manage cards across standard competitive partitions:
  - Pool: Starting company, starter items, and opening resources.
  - Resources: Resource events, allies, factions, and items.
  - Hazards: Creatures, hazard events, and corruption.
  - Sideboard: Sideboard reserves.
  - Sites: Sites and movement regions.
- Dynamic Stats Summary: Window title bar displays live card counts per section with dedicated character counts: (Pool / Resources [Characters] / Hazards / Sideboard / Sites).
- Card Artwork Preview & Caching: On-demand card artwork download from Cardnum with local disk caching (METW/, MEDM/, etc.) and an in-memory cache. ICE errata cards load corrected artwork automatically.
- Dual-Layer Filtering:
  - Official Card Attributes (Slots 1–3): Filter by Primary type, Alignment, Race, Skills, Stats, Unique status, Sites, and more. Supports `[Blank]` / `[None]` to audit cards with unpopulated fields.
  - Custom User Taxonomy (Slots 4–6): Filter by custom categories and tags (e.g., Strategy -> Ring Destruction, Role -> Scout Support). Supports `[Blank]` to identify untagged cards awaiting classification.
- Live Card Taxonomy Inspector: Inspect card metadata and author custom tags side-by-side with the card artwork and deck partitions, featuring column-aligned wrapping, filter synchronization, checkmark tracking, natural alphabetical sorting, and a pinned Quick Assign toolbar.
- Multi-Platform Export Formats:
  - Tabletop Simulator (.json): Generates ready-to-use deck files compatible with TTS MECCG mods.
  - Play MECCG (.play & .playPBEM): Native format for online play.
  - Cardnum Deck (.cnum): Standard `1 <Code>` listing format.
  - Archive Breakdown (.archive): Categorized breakdown (Items, Events, Characters by race, Sites by type).
  - Plain Text (.txt): Formatted deck listing.
- Procedural Deck Generator: Generate complete decks from declarative JSON rule templates with attribute and category queries, deck copy limits (including official tournament Avatar allowances: up to 3 of one Avatar or a legal 2+1 mix in Resources), and randomized thematic branches (RandomChoice). Features configurable distribution strategies (`Distribution: Variety | Focused | Uniform`), relational operators (`<`, `<=`, `>`, `>=`, `!=`) and range bounding on numeric stats, dynamic attribute predicate selectors (`Attribute=Value`, `&&`, e.g. `Site=Haven`, `Site=Dark-hold`, `Site=Ruins & Lairs`, `Region=Udûn`, `Region=Under-deeps && Site!=Dark-hold`, `Adjacent Sites!=[Blank]`), runtime variable capture (SaveAs), unified starting site resolution (`{Leader.Home}` supporting both named sites and native dynamic predicates), consolidated location taxonomy (`Site Requirement`, `Region Requirement`), dynamic cross-card property placeholders (e.g. {Leader.Category:Faction Bonus}, {Leader.Category:Home Region}), universal wildcard sentinels (`*` and `All`), blank matching ([Blank]), and automated shortfall fallbacks (Fallback). Re-run instant variations with F5 or load rules via Deck > Generate from Rules... (Ctrl+G). Active expansion sets in the Catalog menu are preserved across generation runs.
- Session Persistence: Remembers active expansion set selection across application restarts and preserves extraction regex parameters across sessions.
- Modular Deck Assembly Workbench: Modeless independent-window drafting studio with a fixed left-hand navigation sidebar (`Deck > Assemble from Components...` [`Ctrl+M`]) ordered `General Settings` + Steps `1.`–`12.` and global workbench `F5` execution with live attempt progress, starting with `General Settings` (target sizing, `Decks Before Council` [1–4] per-cycle non-haven site-capacity matching across Steps 4–9 with grouped `Shared site pool` overlap warnings, `Draft Variety` [`Variety First`, `Playsets First`, `Random`], `Tailor Hazards to current deck` mode toggle, `.workbench.json` profiles with `Reset Defaults`, `Run Pipeline (F5)`, `Clear Deck`, `Save/Recall Snapshot`, and live `X(Y)` non-Hazard MP totals), `Env, Regions & Sites` (terrain-filtered seed region, `Max Sites` cap, optional `"Region group must contain a haven"` reachability guard, Environment anchors `Gates of Morning`/`Doors of Night`/`Twilight`, and anchor-gated `Terrain`/`Site` modifier grid populated from `Special Ability: Terrain: Modify` / `Site: Modify` with dynamic `all:`/`1:` `Effect` shorthand, wrapped tooltips, and click-to-preview in the main window), `Starting Company` (5-row roster with `Skill`, `Species`, `Mind >= 1`, `DI <= 4`, `Prowess`, `Body`, and `Backup` columns, trait-coverage `Company Minimums` [`0–5`] with live `(N)` counts, field-exit validation, and 100-trial 20-Mind quota-guided search prioritizing drafted regions -> any eligible character), `Wizards & Recruits` (tournament Wizard rules, 5 play-deck character rows + inherited `Backup` rows + `Open Recruits (Any)` [`0–10`], Resources `Company Minimums` [`0–10`] with live `(N)` counts, 3 sideboard character rows with `Prowess`/`Body`, set-aware Wizard/Backup/minimums validation, and 100-trial quota-guided search prioritizing local sites -> any eligible character with `Site Requirement` checks), `Factions` (Resources/Sideboard faction counts with live `(N)` active-set totals, `Site Requirement` & `Specific` checks, priority tiers, per-cycle site capacity, `Prerequisite` auto-drafting, and `Faction Support (Events)` via `Role = Faction`), `Allies` (Resources/Sideboard ally counts with live `(N)` totals, local site prioritization, per-cycle site-capacity matching, and prerequisite chaining), `Rings` (explicit card tables with default `(Random)` top rows, click-to-preview, and wrapped tooltips for `Gold Rings` [with `Best Odds` order `D > M > O` and a `Sites` cap `<= Play + Side` so extra draw-odds copies don't over-reserve site taps], `Allow Ring Test` [including a read-only *Gandalf* row when specifically chosen on Step 3], `Dwarven Rings`, and `Magic Rings` [with `Role` column and shared Role tooltip definitions], plus a `Single-Card Ring Options` table for `Aid Ring Test` [*Scroll of Isildur*], `The One Ring` [<= 1], and `Lesser Ring` [<= 3], per-cycle `GoldRing` site capacity, and soft `⚠` warnings when Tested Rings lack Gold Rings or Allow Ring Test cards), `Palantíri` (`Palantíri (Items)` and `Allow Palantír Use` with live `(N)` totals, `GreaterItem`/`Palantiri`/`Site Requirement` playability, per-cycle site capacity ahead of `Items`, per-tab `Role`, and unique innate *Saruman* counting), `Items` (`Pool 0–2` Minor Items plus Resources/Sideboard Minor, Major, Greater, and non-tested Special Items including *Wizard's Ring* with live `(N)` tier totals, running after `Rings` and `Palantíri` so Pass 1 steers around claimed Gold Ring / Palantír sites, with dynamic `Role` filter and site/Hoard/Scroll/Region/Specific/Prerequisite/Hero `Target Species` checks), `Quests` (`Role = Quest` events and Quest items with live `(N)` total, `Quest (Only)` + secondary `Role`, canonical hold-type and `&&` `Site Requirement` checks, per-cycle site capacity, `Skill`/`Target Species`/`Prerequisite` resolution, satisfied-prerequisite priority, and optional One Ring package auto-drafting), `Resource Events` (`Gates of Morning` and `Twilight` environment counts, `Environment Requirement` gating, `3×` `Environment Stance` favoring when *Gates of Morning* is included, and proportionate `Role` auto-fill up to `Play Deck Size` + Sideboard events, excluding `Role = Faction` events), `Creatures` (`Nazgûl` + `Nazgûl Support` [`Target Species = Nazgûl`], `Standard Creatures` [1.0], and non-Nazgûl `Dual-Mode Half-Creatures` [0.5] with live `12`-creature-equivalent tracking, proportionate `Creature Race` `Use`/`Pri` `(N)` bucketing with `3×` priority weight and `Draft Variety` sampling, Unique Dragon home-lair restriction when `Doors of Night = 0` in Target Current Deck mode, `3×` `Environment Stance` favoring when `Doors of Night > 0`, and either manual `Region Terrains`/`Site Holds` keying filters or automatic `_deck.Sites` keying), and `Hazard Events` (`Doors of Night` and `Twilight` environment counts sharing a 3-copy `Twilight` limit across `Resources + Hazards + Sideboard`, `Environment Requirement` gating and `3×` `Environment Stance` favoring for *Doors of Night*, proportionate `Role` `Use`/`Pri` `(N)` auto-fill to `Play Deck Size` + Sideboard events with `Duration` held last and gated on `Long-event` presence, and manual `Keying Filters` vs. full `Target Current Deck` keying across `Sites`, `Regions`, and `Resources`—ideal for paired/swapped two-deck play—including generic `Race = Ring` detection and `Countered Species` proactive gating/Step 11 creature reservation so reactive cards like *Praise to Elbereth*, *Stars*, *The Cock Crows*, *Dark Quarrels*, and *Star-glass* are never dead). The workbench also includes an **`Audit Catalog...`** diagnostic tool on `General Settings` to check all Hero-playable cards in active sets across all 12 steps, uses `Character Requirement` and `Skill Requirement` taxonomy tags for clean rule gating (separate from Cardnum's `Specific` and non-character `Skill` attributes), preserves the farthest-attempt partial deck and inline failure reason on 25-attempt pipeline hard locks, refreshes counts live on `Catalog` expansion changes, and enforces consistent singular/plural validation and shortfall formatting. Note that Steps 6–9 (`Rings`, `Palantíri`, `Items`, `Quests`) also use `Use`/`Pri` `(N)` grids to draft prioritized roles first within each tier.

---

## Keyboard & Mouse Shortcuts

| Action | Location | Behavior |
|---|---|---|
| Left Click | Master List | Select card and preview image |
| Double Click | Master List | Add card to the active deck tab |
| Double Click | Any Deck Tab | Duplicate the clicked card in that tab |
| Drag & Drop | Master List -> Tab | Add card to the target tab |
| Right Click | Master List | Context menu: Copy to tab, view Card Attributes, view Assigned Tags, assign custom tags |
| Right Click | Deck Tab | Context menu: Copy, Move to another tab, Delete, view Card Attributes / Tags |
| Right Click | Filter ComboBox | Context menu: Clear this filter slot or clear all filters |
| Escape | Filter ComboBox | Reset focused filter ComboBox to blank |
| Ctrl + N | Global | Start a new deck (Deck > New Deck) |
| Ctrl + O | Global | Open saved deck JSON (Deck > Open Deck...) |
| Ctrl + S | Global | Save current deck JSON (Deck > Save Deck) |
| Ctrl + E | Global | Export deck dialog (Deck > Export Deck...) |
| Ctrl + G | Global | Generate deck from rules (Deck > Generate from Rules...) |
| F5 | Global | Re-run last used deck generation rules file (Deck > Re-run Deck Rules) |
| Ctrl + R | Global | Clear all active filter slots (Taxonomy > Clear All Active Filters) |
| F1 | Global | Open Help documentation (Help > Help Contents) |
| Enter | Quick Assign Tag Box | Assign tag(s) to the active card (+ Assign) |
| Ctrl + M | Global | Open Modular Deck Assembly Workbench (Deck > Assemble from Components...) |

---

## Getting Started

### Prerequisites
- Windows 10 / 11
- .NET 8.0 Desktop Runtime (or Visual Studio 2022 v17.8+)

### Building from Source
1. Clone the repository:
   git clone https://github.com/davidk64fnq/MECCG-Deck-Builder.git
   cd MECCG-Deck-Builder

2. Restore packages and build:
   dotnet restore
   dotnet build -c Release

3. Run the executable in bin/Release/net8.0-windows/MECCG Deck Builder.exe.

---

## Offline Use & Image Pre-downloading
To pre-cache card artwork for tournament or offline use:
1. Open the application.
2. Under the Catalog menu, check the expansion sets you wish to cache (or choose Select All Expansions).
3. Select Catalog > Download Card Artwork.... Card artwork will download to local set folders asynchronously.

---

## Documentation
Full compiled HTML Help documentation is available in-app via Help > Help Contents (F1) or by opening MECCG_Deck_Builder.chm.

---

## Acknowledgments
- Card data and artwork courtesy of the Cardnum Project (https://cardnum.net).
- Middle-earth Collectible Card Game is originally (C) Iron Crown Enterprises and Tolkien Enterprises.