using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using NaturalSort.Extension;

namespace MECCG_Deck_Builder
{
    public sealed partial class DeckAssemblyMatrixDialog
    {
        private const string FactionIdleStatusText =
            "Factions are strictly limited to those playable at sites or havens in the drafted Site deck.\n" +
            "Auto-drafted prerequisite cards (e.g. Paths of the Dead) are added alongside their faction if their own site requirements are met.";

        private const string AllyIdleStatusText =
            "Allies are strictly limited to those playable at sites or havens in the drafted Site deck.\n" +
            "Prioritizes allies playable in the drafted region group before outside havens.";

        private const string ItemIdleStatusText =
            "Minor, Major, Greater, and non-Ring/non-Palantír Special Items are drafted if playable at drafted sites or havens.\n" +
            "Pool Minor Items (0-2) are drafted first; all items obey Role, Region/Site/Skill/Character Requirements, Prerequisite, and Hero Target Species.";

        private const string RingsIdleStatusText =
            "Select (Random) or specific cards in each table (click any card row to preview artwork & tags).\n" +
            "Gold Rings, Allow Ring Test, and Tested Rings require a GoldRing-playable site in Sites; Gandalf appears read-only when specifically chosen on Step 3.";

        private const string PalantirIdleStatusText =
            "Palantíri require a GreaterItem- or Palantiri-playable site (or their printed Site Requirement) in the drafted Site deck.\n" +
            "Allow Palantír Use counts are totals (including Saruman counted once if already drafted in Resources/Sideboard).";

        private const string QuestIdleStatusText =
            "Drafts Role = Quest cards (events and Quest Special Items) playable at drafted sites or havens.\n" +
            "Drafts missing Prerequisite cards (e.g. Men of Lamedon, Narsil && Reforging) into the same section if capacity permits.";

        private const string PureQuestRoleLabel = "Quest (Only)";

#pragma warning disable SYSLIB1045 // Use 'GeneratedRegexAttribute'
        private static readonly Regex GoldRingOutcomeRegex = new(
            @"(?:the\s+)?(one[-\s]+ring|dwar(?:ven|f)(?:[-\s]+rings?)?|magic[-\s]+rings?|spirit[-\s]+rings?)[^\(\[\r\n]{0,8}[\(\[]([^\)\]]+)[\)\]]",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex GoldRingRangeRegex = new(
            @"(\d+)\s*[-–]\s*(\d+)",
            RegexOptions.Compiled);

        private static readonly Regex GoldRingNumberRegex = new(
            @"\d+",
            RegexOptions.Compiled);
#pragma warning restore SYSLIB1045

        private Panel BuildFactionsPage()
        {
            var tabFactions = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpFactions = new GroupBox
            {
                Text = "Faction Drafting Counts && Priority Rules",
                Location = new Point(16, 16),
                Size = new Size(810, 250)
            };

            _lblResFactions = new Label
            {
                Text = "Factions in Play Deck (Resources) (0):",
                Location = new Point(16, 30),
                Size = new Size(242, 20)
            };
            _numResourceFactions = new NumericUpDown
            {
                Location = new Point(262, 27),
                Size = new Size(60, 23),
                Minimum = 0,
                Maximum = 15,
                Value = 1
            };
            string resFactionsTip =
                "Number of factions to draft into the Play Deck (Resources).\n" +
                "Default is 1 (minimum needed for Council scoring).";
            _toolTip.SetToolTip(_lblResFactions, resFactionsTip);
            _toolTip.SetToolTip(_numResourceFactions, resFactionsTip);

            var lblResFactionsHint = new Label
            {
                Text = "factions in Resources (1 minimum for Council scoring; highest-priority matches placed here first).",
                Location = new Point(334, 29),
                Size = new Size(464, 32),
                ForeColor = Color.DimGray
            };

            var lblSideFactions = new Label
            {
                Text = "Factions in Sideboard:",
                Location = new Point(16, 66),
                Size = new Size(242, 20)
            };
            _numSideboardFactions = new NumericUpDown
            {
                Location = new Point(262, 63),
                Size = new Size(60, 23),
                Minimum = 0,
                Maximum = 10,
                Value = 0
            };
            string sideFactionsTip =
                "Number of backup factions to draft into the Sideboard.\n" +
                "Counts toward Sideboard Size on General Settings.";
            _toolTip.SetToolTip(lblSideFactions, sideFactionsTip);
            _toolTip.SetToolTip(_numSideboardFactions, sideFactionsTip);

            var lblSideFactionsHint = new Label
            {
                Text = "backup factions in Sideboard (unique titles are never duplicated across Resources & Sideboard).",
                Location = new Point(334, 65),
                Size = new Size(464, 32),
                ForeColor = Color.DimGray,
                UseMnemonic = false
            };

            _lblFactionSupport = new Label
            {
                Text = "Faction Support (Events) (0):",
                Location = new Point(16, 102),
                Size = new Size(242, 20)
            };
            _numResourceFactionSupport = CreateItemSpinner(262, 99, 0, 15, 0);
            _numResourceFactionSupport.Size = new Size(60, 23);
            var lblSupSide = new Label
            {
                Text = "Sideboard:",
                Location = new Point(334, 102),
                Size = new Size(70, 20)
            };
            _numSideboardFactionSupport = CreateItemSpinner(406, 99, 0, 10, 0);
            _numSideboardFactionSupport.Size = new Size(60, 23);
            var lblSupHint = new Label
            {
                Text = "faction-boosting events (Role = Faction; drafted after Factions).",
                Location = new Point(476, 100),
                Size = new Size(322, 34),
                ForeColor = Color.DimGray,
                UseMnemonic = false
            };

            string resSupTip = "Resource events tagged Role = Faction to draft into Play Deck (Resources).";
            string sideSupTip = "Resource events tagged Role = Faction to draft into Sideboard.";
            _toolTip.SetToolTip(_lblFactionSupport, resSupTip);
            _toolTip.SetToolTip(_numResourceFactionSupport, resSupTip);
            _toolTip.SetToolTip(lblSupSide, sideSupTip);
            _toolTip.SetToolTip(_numSideboardFactionSupport, sideSupTip);

            _numResourceFactions.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
            _numSideboardFactions.ValueChanged += (s, e) => ValidateWorkbenchReadiness();

            var lblFactionRulesNote = new Label
            {
                Location = new Point(16, 140),
                Size = new Size(778, 96),
                ForeColor = Color.DimGray,
                UseMnemonic = false,
                Text =
                    "Priority Order (among factions playable at drafted sites or havens with Specific & Prerequisite requirements met):\n" +
                    "  1. Faction Bonus / Specific Character (Pool -> Resources -> Sideboard)\n" +
                    "  2. Character Race Match (Pool -> Resources -> Sideboard)\n" +
                    "  3. Local Region Group Sites before Outside Havens\n" +
                    "  4. Remaining Eligible Factions"
            };

            grpFactions.Controls.AddRange([
                _lblResFactions, _numResourceFactions, lblResFactionsHint,
                lblSideFactions, _numSideboardFactions, lblSideFactionsHint,
                _lblFactionSupport, _numResourceFactionSupport, lblSupSide, _numSideboardFactionSupport, lblSupHint,
                lblFactionRulesNote
            ]);

            GroupBox grpFactionStatus;
            (grpFactionStatus, _rtbFactionStatus) = CreateStatusGroupBox(16, 276, 810, 250, FactionIdleStatusText);

            tabFactions.Controls.AddRange([grpFactions, grpFactionStatus]);
            return tabFactions;
        }

        private Panel BuildAlliesPage()
        {
            var tabAllies = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpAllies = new GroupBox
            {
                Text = "Ally Drafting Counts && Priority Rules",
                Location = new Point(16, 16),
                Size = new Size(810, 184)
            };

            _lblResAllies = new Label
            {
                Text = "Allies in Play Deck (Resources) (0):",
                Location = new Point(16, 30),
                Size = new Size(242, 20)
            };
            _numResourceAllies = new NumericUpDown
            {
                Location = new Point(262, 27),
                Size = new Size(60, 23),
                Minimum = 0,
                Maximum = 15,
                Value = 1
            };
            string resAlliesTip =
                "Number of allies to draft into the Play Deck (Resources).\n" +
                "Default is 1 (minimum needed for Council scoring).";
            _toolTip.SetToolTip(_lblResAllies, resAlliesTip);
            _toolTip.SetToolTip(_numResourceAllies, resAlliesTip);

            var lblResAlliesHint = new Label
            {
                Text = "allies in Resources (1 minimum for Council scoring; local region group matches prioritized first).",
                Location = new Point(334, 29),
                Size = new Size(464, 32),
                ForeColor = Color.DimGray
            };

            var lblSideAllies = new Label
            {
                Text = "Allies in Sideboard:",
                Location = new Point(16, 66),
                Size = new Size(242, 20)
            };
            _numSideboardAllies = new NumericUpDown
            {
                Location = new Point(262, 63),
                Size = new Size(60, 23),
                Minimum = 0,
                Maximum = 10,
                Value = 0
            };
            string sideAlliesTip =
                "Number of backup allies to draft into the Sideboard.\n" +
                "Counts toward Sideboard Size on General Settings.";
            _toolTip.SetToolTip(lblSideAllies, sideAlliesTip);
            _toolTip.SetToolTip(_numSideboardAllies, sideAlliesTip);

            var lblSideAlliesHint = new Label
            {
                Text = "backup allies in Sideboard (unique titles are never duplicated across Resources & Sideboard).",
                Location = new Point(334, 65),
                Size = new Size(464, 32),
                ForeColor = Color.DimGray,
                UseMnemonic = false
            };

            _numResourceAllies.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
            _numSideboardAllies.ValueChanged += (s, e) => ValidateWorkbenchReadiness();

            var lblAllyRulesNote = new Label
            {
                Location = new Point(16, 102),
                Size = new Size(778, 66),
                ForeColor = Color.DimGray,
                UseMnemonic = false,
                Text =
                    "Priority Order (among allies playable at drafted sites or havens with Specific & Prerequisite requirements met):\n" +
                    "  1. Local Region Group Sites (and local havens)\n" +
                    "  2. Outside Havens"
            };

            grpAllies.Controls.AddRange([
                _lblResAllies, _numResourceAllies, lblResAlliesHint,
                lblSideAllies, _numSideboardAllies, lblSideAlliesHint,
                lblAllyRulesNote
            ]);

            GroupBox grpAllyStatus;
            (grpAllyStatus, _rtbAllyStatus) = CreateStatusGroupBox(16, 210, 810, 250, AllyIdleStatusText);

            tabAllies.Controls.AddRange([grpAllies, grpAllyStatus]);
            return tabAllies;
        }

        private Panel BuildRingsPage()
        {
            var tabRings = new Panel { Dock = DockStyle.Fill, Visible = false };
            _grpGoldRings = new GroupBox
            {
                Text = "Gold Rings (0)",
                Location = new Point(16, 10),
                Size = new Size(398, 204)
            };
            _dgvGoldRings = CreateRingCardTableGrid(
                10, 22, 378, 174,
                "Best Odds",
                74,
                "Order of most likely 2d6 Gold Ring test outcomes (D=Dwarven, M=Magic/Spirit, O=The One Ring).\nHover any row for exact dice roll numbers; click to preview.",
                includeSitesColumn: true);
            _grpGoldRings.Controls.Add(_dgvGoldRings);
            _grpAllowRingTest = new GroupBox
            {
                Text = "Allow Ring Test (0)",
                Location = new Point(426, 10),
                Size = new Size(400, 204)
            };
            _dgvAllowRingTest = CreateRingCardTableGrid(
                10, 22, 380, 174,
                "Requirement",
                168,
                "Skill, site, or exclusion requirements (e.g. Sage, Info site, no One Ring for Ringlore).\nGandalf appears read-only when specifically selected on Step 3.");
            _grpAllowRingTest.Controls.Add(_dgvAllowRingTest);
            _grpDwarvenRings = new GroupBox
            {
                Text = "Dwarven Rings (0)",
                Location = new Point(16, 220),
                Size = new Size(398, 216)
            };
            _dgvDwarvenRings = CreateRingCardTableGrid(
                10, 22, 378, 184,
                "Role",
                82,
                "Primary Role tag(s). Unique; any character can bear a Dwarven Ring.\nHover any Role cell below for definition(s).");
            _grpDwarvenRings.Controls.Add(_dgvDwarvenRings);
            _grpMagicRings = new GroupBox
            {
                Text = "Magic Rings (0)",
                Location = new Point(426, 220),
                Size = new Size(400, 216)
            };
            _dgvMagicRings = CreateRingCardTableGrid(
                10, 22, 380, 184,
                "Role",
                102,
                "Primary Role tag(s). Unique; playable when a Gold Ring test indicates Magic Ring.\nHover any Role cell below for definition(s).");
            _grpMagicRings.Controls.Add(_dgvMagicRings);
            var grpRingAnchors = new GroupBox
            {
                Text = "Single-Card Ring Options",
                Location = new Point(16, 442),
                Size = new Size(398, 222)
            };
            _dgvRingAnchors = CreateRingCardTableGrid(
                10, 22, 378, 104,
                "Requirement",
                122,
                "Playability requirement. Click any row to preview artwork & tags in the main window.");
            var lblRingLegend = new Label
            {
                Location = new Point(10, 132),
                Size = new Size(378, 84),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.0f),
                UseMnemonic = false,
                Text =
                    "• Click any card row to preview artwork & tags in the main window.\n" +
                    "• Odds: O=The One Ring, D=Dwarven Ring, M=Magic/Spirit Ring (hover row for rolls).\n" +
                    "• Gold Rings Sites: max non-haven GoldRing sites reserved (<= Play + Side).\n" +
                    "• The One Ring <= 1 total; Lesser Ring <= 3 total; Aid drafts Scroll of Isildur."
            };
            grpRingAnchors.Controls.AddRange([_dgvRingAnchors, lblRingLegend]);
            GroupBox grpRingsStatus;
            (grpRingsStatus, _rtbRingsStatus) = CreateStatusGroupBox(426, 442, 400, 222, RingsIdleStatusText);
            tabRings.Controls.AddRange([
                _grpGoldRings, _grpAllowRingTest,
                _grpDwarvenRings, _grpMagicRings,
                grpRingAnchors, grpRingsStatus
            ]);
            return tabRings;
        }

        private Panel BuildPalantiriPage()
        {
            var tabPalantiri = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpPalantiri = new GroupBox
            {
                Text = "Palantír Package Counts (Resources && Sideboard)",
                Location = new Point(16, 16),
                Size = new Size(495, 220)
            };

            var lblPalHdrCat = new Label { Text = "Category", Location = new Point(16, 24), Size = new Size(165, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblPalHdrRes = new Label { Text = "Resources", Location = new Point(190, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblPalHdrSide = new Label { Text = "Sideboard", Location = new Point(295, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

            _lblPalantiriItems = new Label { Text = "Palantíri (Items) (0):", Location = new Point(16, 55), Size = new Size(165, 20) };
            _numResPalantiri = CreateItemSpinner(190, 52, 0, 7, 0);
            _numSidePalantiri = CreateItemSpinner(295, 52, 0, 7, 0);
            _toolTip.SetToolTip(_numResPalantiri, "Unique Palantír items playable at GreaterItem/Palantiri sites or their printed Site Requirement.");

            _lblAllowPalantirUse = new Label { Text = "Allow Palantír Use (0):", Location = new Point(16, 91), Size = new Size(165, 20) };
            _numResAllowPalantirUse = CreateItemSpinner(190, 88, 0, 6, 0);
            _numSideAllowPalantirUse = CreateItemSpinner(295, 88, 0, 6, 0);
            _toolTip.SetToolTip(_numResAllowPalantirUse, "Total desired (counts Saruman once if already drafted, plus Align/Use Palantír events).");

            var lblPalScopeNote = new Label
            {
                Location = new Point(16, 128),
                Size = new Size(465, 80),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                UseMnemonic = false,
                Text =
                    "• Palantíri honor Site Requirement (e.g. Isengard, Minas Tirith, The White Towers),\n" +
                    "  GreaterItem/Palantiri sites (e.g. Lossadan Cairn), and Target Species (Elostirion).\n" +
                    "• Allow Palantír Use counts Saruman (once per unique title) before drafting\n" +
                    "  Align Palantír / Use Palantír (respecting Skill: Sage)."
            };

            grpPalantiri.Controls.AddRange([
                lblPalHdrCat, lblPalHdrRes, lblPalHdrSide,
                _lblPalantiriItems, _numResPalantiri, _numSidePalantiri,
                _lblAllowPalantirUse, _numResAllowPalantirUse, _numSideAllowPalantirUse,
                lblPalScopeNote
            ]);

            var grpPalantirRoles = new GroupBox
            {
                Text = "Role (Use / Prioritize)",
                Location = new Point(525, 16),
                Size = new Size(300, 220)
            };

            _dgvPalantirRoles = CreateTagPriorityGrid(
                12, 24, 276, 152,
                "Role (Cards)",
                "Palantír items must carry at least one checked Use Role tag. Check Pri to draft matching Palantíri first.");

            var btnAllPalRoles = new Button { Text = "All", Location = new Point(12, 184), Size = new Size(65, 24) };
            btnAllPalRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvPalantirRoles, true);
                ValidateWorkbenchReadiness();
            };

            var btnClearPalRoles = new Button { Text = "Clear", Location = new Point(83, 184), Size = new Size(65, 24) };
            btnClearPalRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvPalantirRoles, false);
                ValidateWorkbenchReadiness();
            };

            var btnClearPalPri = new Button { Text = "Clear Pri", Location = new Point(154, 184), Size = new Size(74, 24) };
            btnClearPalPri.Click += (s, e) =>
            {
                ClearAllGridPriority(_dgvPalantirRoles);
                ValidateWorkbenchReadiness();
            };

            grpPalantirRoles.Controls.AddRange([_dgvPalantirRoles, btnAllPalRoles, btnClearPalRoles, btnClearPalPri]);

            GroupBox grpPalantiriStatus;
            (grpPalantiriStatus, _rtbPalantiriStatus) = CreateStatusGroupBox(16, 246, 809, 310, PalantirIdleStatusText);

            tabPalantiri.Controls.AddRange([grpPalantiri, grpPalantirRoles, grpPalantiriStatus]);
            return tabPalantiri;
        }

        private Panel BuildItemsPage()
        {
            var tabItems = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpItemCounts = new GroupBox
            {
                Text = "Item Drafting Counts",
                Location = new Point(16, 16),
                Size = new Size(495, 226)
            };

            var lblHdrItemType = new Label { Text = "Item Tier", Location = new Point(16, 24), Size = new Size(142, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblHdrPool = new Label { Text = "Pool (0-2)", Location = new Point(166, 24), Size = new Size(78, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblHdrRes = new Label { Text = "Resources", Location = new Point(270, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblHdrSide = new Label { Text = "Sideboard", Location = new Point(375, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

            _lblItemMinor = new Label { Text = "Minor Items (0):", Location = new Point(16, 53), Size = new Size(142, 20) };
            _numPoolMinorItems = CreateItemSpinner(166, 50, 0, 2, 2);
            _numResourceMinorItems = CreateItemSpinner(270, 50, 0, 15, 1);
            _numSideboardMinorItems = CreateItemSpinner(375, 50, 0, 10, 0);
            _toolTip.SetToolTip(_numPoolMinorItems, "Starting Minor Items in Pool (0-2; counts toward 3-copy limit, does not consume Play Deck Size).");

            _lblItemMajor = new Label { Text = "Major Items (0):", Location = new Point(16, 87), Size = new Size(142, 20) };
            var lblMajorPoolNa = new Label { Text = "—", Location = new Point(186, 87), Size = new Size(30, 20), ForeColor = Color.DimGray };
            _numResourceMajorItems = CreateItemSpinner(270, 84, 0, 15, 1);
            _numSideboardMajorItems = CreateItemSpinner(375, 84, 0, 10, 1);

            _lblItemGreater = new Label { Text = "Greater Items (0):", Location = new Point(16, 121), Size = new Size(142, 20) };
            var lblGreaterPoolNa = new Label { Text = "—", Location = new Point(186, 121), Size = new Size(30, 20), ForeColor = Color.DimGray };
            _numResourceGreaterItems = CreateItemSpinner(270, 118, 0, 15, 1);
            _numSideboardGreaterItems = CreateItemSpinner(375, 118, 0, 10, 0);

            _lblItemSpecial = new Label { Text = "Special Items (0):", Location = new Point(16, 155), Size = new Size(142, 20) };
            var lblSpecialPoolNa = new Label { Text = "—", Location = new Point(186, 155), Size = new Size(30, 20), ForeColor = Color.DimGray };
            _numResourceSpecialItems = CreateItemSpinner(270, 152, 0, 10, 0);
            _numSideboardSpecialItems = CreateItemSpinner(375, 152, 0, 10, 0);

            var lblItemScopeNote = new Label
            {
                Location = new Point(16, 183),
                Size = new Size(465, 34),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                UseMnemonic = false,
                Text = "Excludes Gold Rings, Tested Rings, Palantíri, and Quest Items (handled on dedicated steps)."
            };

            grpItemCounts.Controls.AddRange([
                lblHdrItemType, lblHdrPool, lblHdrRes, lblHdrSide,
                _lblItemMinor, _numPoolMinorItems, _numResourceMinorItems, _numSideboardMinorItems,
                _lblItemMajor, lblMajorPoolNa, _numResourceMajorItems, _numSideboardMajorItems,
                _lblItemGreater, lblGreaterPoolNa, _numResourceGreaterItems, _numSideboardGreaterItems,
                _lblItemSpecial, lblSpecialPoolNa, _numResourceSpecialItems, _numSideboardSpecialItems,
                lblItemScopeNote
            ]);

            var grpItemRoles = new GroupBox
            {
                Text = "Role (Use / Prioritize)",
                Location = new Point(525, 16),
                Size = new Size(300, 226)
            };

            _dgvItemRoles = CreateTagPriorityGrid(
                12, 24, 276, 152,
                "Role (Cards)",
                "Items must carry at least one checked Use Role tag. Check Pri to draft matching items first within each tier.");

            var btnAllItemRoles = new Button { Text = "All", Location = new Point(12, 184), Size = new Size(65, 24) };
            btnAllItemRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvItemRoles, true);
                ValidateWorkbenchReadiness();
            };

            var btnClearItemRoles = new Button { Text = "Clear", Location = new Point(83, 184), Size = new Size(65, 24) };
            btnClearItemRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvItemRoles, false);
                ValidateWorkbenchReadiness();
            };

            var btnClearItemPri = new Button { Text = "Clear Pri", Location = new Point(154, 184), Size = new Size(74, 24) };
            btnClearItemPri.Click += (s, e) =>
            {
                ClearAllGridPriority(_dgvItemRoles);
                ValidateWorkbenchReadiness();
            };

            grpItemRoles.Controls.AddRange([_dgvItemRoles, btnAllItemRoles, btnClearItemRoles, btnClearItemPri]);

            GroupBox grpItemStatus;
            (grpItemStatus, _rtbItemStatus) = CreateStatusGroupBox(16, 252, 809, 310, ItemIdleStatusText);

            tabItems.Controls.AddRange([grpItemCounts, grpItemRoles, grpItemStatus]);
            return tabItems;
        }

        private Panel BuildQuestsPage()
        {
            var tabQuests = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpQuests = new GroupBox
            {
                Text = "Quest Drafting Counts && Options (Resources && Sideboard)",
                Location = new Point(16, 16),
                Size = new Size(495, 220)
            };

            var lblQuestHdrCat = new Label { Text = "Category", Location = new Point(16, 24), Size = new Size(184, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblQuestHdrRes = new Label { Text = "Resources", Location = new Point(206, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblQuestHdrSide = new Label { Text = "Sideboard", Location = new Point(311, 24), Size = new Size(85, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

            _lblQuestsCount = new Label { Text = "Quests (Events & Items) (0):", Location = new Point(16, 55), Size = new Size(184, 20), UseMnemonic = false };
            _numResourceQuests = CreateItemSpinner(206, 52, 0, 15, 0);
            _numSideboardQuests = CreateItemSpinner(311, 52, 0, 10, 0);
            _toolTip.SetToolTip(_numResourceQuests, "Number of Role = Quest cards to draft into Resources (default 1).");
            _toolTip.SetToolTip(_numSideboardQuests, "Number of Role = Quest cards to draft into Sideboard (default 0).");

            _chkAutoDraftOneRingPackage = new CheckBox
            {
                Text = "Auto-draft One Ring package if needed (Gold Ring + Ring Test + The One Ring)",
                Location = new Point(16, 88),
                Size = new Size(465, 22),
                Checked = true
            };
            _toolTip.SetToolTip(
                _chkAutoDraftOneRingPackage,
                "Allows Cracks of Doom / Gollum's Fate to auto-draft The One Ring (plus a valid Gold Ring and Allow Ring Test if missing)\n" +
                "when Mount Doom and at least one GoldRing-playable site exist in the drafted Site deck.");

            var lblQuestScopeNote = new Label
            {
                Location = new Point(16, 118),
                Size = new Size(465, 90),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                UseMnemonic = false,
                Text =
                    "• Includes Quest events and Quest Items (Book of Mazarbul, Earth of Galadriel's\n" +
                    "  Orchard, Red Book of Westmarch, Sapling of the White Tree).\n" +
                    "• Enforces Skill Requirement, Target Species (e.g. Dúnadan for Andúril, Hobbit for Red Book),\n" +
                    "  Site Requirement, Region Requirement, and Character Requirement.\n" +
                    "• Prioritizes Quests whose Prerequisite cards are already in the deck."
            };

            grpQuests.Controls.AddRange([
                lblQuestHdrCat, lblQuestHdrRes, lblQuestHdrSide,
                _lblQuestsCount, _numResourceQuests, _numSideboardQuests,
                _chkAutoDraftOneRingPackage,
                lblQuestScopeNote
            ]);

            var grpQuestRoles = new GroupBox
            {
                Text = "Role (Use / Prioritize)",
                Location = new Point(525, 16),
                Size = new Size(300, 220)
            };

            _dgvQuestRoles = CreateTagPriorityGrid(
                12, 24, 276, 152,
                "Role (Cards)",
                "Filters pure Quests (Quest (Only)) vs. hybrid Quests carrying additional Role tags. Check Pri to draft matching Quests first.");

            var btnAllQuestRoles = new Button { Text = "All", Location = new Point(12, 184), Size = new Size(65, 24) };
            btnAllQuestRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvQuestRoles, true);
                ValidateWorkbenchReadiness();
            };

            var btnClearQuestRoles = new Button { Text = "Clear", Location = new Point(83, 184), Size = new Size(65, 24) };
            btnClearQuestRoles.Click += (s, e) =>
            {
                SetAllGridUse(_dgvQuestRoles, false);
                ValidateWorkbenchReadiness();
            };

            var btnClearQuestPri = new Button { Text = "Clear Pri", Location = new Point(154, 184), Size = new Size(74, 24) };
            btnClearQuestPri.Click += (s, e) =>
            {
                ClearAllGridPriority(_dgvQuestRoles);
                ValidateWorkbenchReadiness();
            };

            grpQuestRoles.Controls.AddRange([_dgvQuestRoles, btnAllQuestRoles, btnClearQuestRoles, btnClearQuestPri]);

            GroupBox grpQuestsStatus;
            (grpQuestsStatus, _rtbQuestsStatus) = CreateStatusGroupBox(16, 246, 809, 310, QuestIdleStatusText);

            tabQuests.Controls.AddRange([grpQuests, grpQuestRoles, grpQuestsStatus]);
            return tabQuests;
        }

        private void PopulateItemRolesChecklist(HashSet<string> excludedOverride = null, HashSet<string> prioritizedOverride = null)
        {
            var activeSets = _getActiveSets();
            var roleCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            var distinctCards = _catalog.Cards
                .Where(c => (activeSets.Count == 0 || activeSets.Contains(c.Set)) && IsEligibleBaseItem(c))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null);

            foreach (var card in distinctCards)
            {
                foreach (var role in _filterService.GetCardTagsForCategory(card.Id, "Role")
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    roleCounts[role] = roleCounts.GetValueOrDefault(role, 0) + 1;
                }
            }

            var items = roleCounts
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => (kvp.Key, kvp.Value));

            PopulateTagPriorityGrid(_dgvItemRoles, items, excludedOverride, prioritizedOverride, RoleTooltipDescriptions);
        }

        private sealed record RingGridRowInfo(
            string Key,
            Card Card,
            bool IsRandom,
            bool IsReadOnly,
            int MaxPlay,
            int MaxSide,
            int MaxCombined,
            bool HasSitesColumn = false);
        private readonly Dictionary<string, int> _lastGoldRingRowTotals = new(StringComparer.OrdinalIgnoreCase);
        private DataGridView CreateRingCardTableGrid(
            int x,
            int y,
            int width,
            int height,
            string infoHeader,
            int infoWidth,
            string infoHeaderTooltip,
            bool includeSitesColumn = false)
        {
            var dgv = new DataGridView
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AllowUserToResizeColumns = false,
                RowHeadersVisible = false,
                ColumnHeadersVisible = true,
                ColumnHeadersHeight = 22,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Color.FromArgb(237, 242, 247),
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                EditMode = DataGridViewEditMode.EditOnEnter,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect,
                EnableHeadersVisualStyles = false,
                ShowCellToolTips = true
            };
            dgv.RowTemplate.Height = 21;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 249);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(45, 55, 72);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(242, 245, 249);
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(45, 55, 72);
            dgv.DataError += (s, e) => { e.ThrowException = false; };
            int spinWidth = includeSitesColumn ? 40 : 42;
            var colCard = new DataGridViewTextBoxColumn
            {
                HeaderText = "Card",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colInfo = new DataGridViewTextBoxColumn
            {
                HeaderText = infoHeader,
                ReadOnly = true,
                Width = infoWidth,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 8.0f) },
                ToolTipText = infoHeaderTooltip
            };
            var colPlay = new DataGridViewComboBoxColumn
            {
                HeaderText = "Play",
                Width = spinWidth,
                Resizable = DataGridViewTriState.False,
                FlatStyle = FlatStyle.Flat,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colSide = new DataGridViewComboBoxColumn
            {
                HeaderText = "Side",
                Width = spinWidth,
                Resizable = DataGridViewTriState.False,
                FlatStyle = FlatStyle.Flat,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            for (int n = 0; n <= 10; n++)
            {
                string s = n.ToString();
                colPlay.Items.Add(s);
                colSide.Items.Add(s);
            }
            if (includeSitesColumn)
            {
                var colSites = new DataGridViewComboBoxColumn
                {
                    HeaderText = "Sites",
                    Width = 42,
                    Resizable = DataGridViewTriState.False,
                    FlatStyle = FlatStyle.Flat,
                    DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    ToolTipText = "Max non-haven GoldRing sites to reserve for this row (<= Play + Side).\nSet lower than Play if carrying extra copies for draw odds."
                };
                for (int n = 0; n <= 10; n++)
                {
                    colSites.Items.Add(n.ToString());
                }
                dgv.Columns.AddRange([colCard, colInfo, colPlay, colSide, colSites]);
            }
            else
            {
                dgv.Columns.AddRange([colCard, colInfo, colPlay, colSide]);
            }
            dgv.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgv.IsCurrentCellDirty)
                {
                    dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            dgv.CellValueChanged += (s, e) =>
            {
                if (_isUpdatingRingGrids || e.RowIndex < 0) return;
                if (includeSitesColumn &&
                    dgv.Rows[e.RowIndex].Tag is RingGridRowInfo info &&
                    !info.IsReadOnly &&
                    dgv.Rows[e.RowIndex].Cells.Count > 4 &&
                    dgv.Rows[e.RowIndex].Cells[4] is DataGridViewComboBoxCell sitesCell)
                {
                    var row = dgv.Rows[e.RowIndex];
                    int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                    int sv = int.TryParse(row.Cells[3].Value?.ToString(), out int sideVal) ? Math.Max(0, sideVal) : 0;
                    int total = p + sv;
                    int maxSites = Math.Min(info.MaxCombined, total);
                    int curSites = int.TryParse(sitesCell.Value?.ToString(), out int stv) ? Math.Max(0, stv) : 0;
                    int prevTotal = _lastGoldRingRowTotals.GetValueOrDefault(info.Key, 0);
                    _isUpdatingRingGrids = true;
                    try
                    {
                        if (e.ColumnIndex is 2 or 3)
                        {
                            SyncSitesComboItems(sitesCell, maxSites);
                            if (maxSites == 0)
                            {
                                sitesCell.Value = "0";
                            }
                            else if (curSites > maxSites)
                            {
                                sitesCell.Value = maxSites.ToString();
                            }
                            else if (prevTotal == 0 && total > 0 && curSites == 0)
                            {
                                sitesCell.Value = "1";
                            }
                            _lastGoldRingRowTotals[info.Key] = total;
                        }
                        else if (e.ColumnIndex == 4 && curSites > maxSites)
                        {
                            sitesCell.Value = maxSites.ToString();
                        }
                    }
                    finally
                    {
                        _isUpdatingRingGrids = false;
                    }
                }
                ValidateWorkbenchReadiness();
            };
            dgv.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= 2) return;
                if (dgv.Rows[e.RowIndex].Tag is RingGridRowInfo info && info.Card != null)
                {
                    _previewCardCallback?.Invoke(info.Card);
                }
            };
            return dgv;
        }
        private static void SyncSitesComboItems(DataGridViewComboBoxCell sitesCell, int maxSites)
        {
            if (sitesCell == null) return;
            sitesCell.Items.Clear();
            for (int n = 0; n <= maxSites; n++)
            {
                sitesCell.Items.Add(n.ToString());
            }
        }
        private List<Card> GetHeroDistinctCardsInActiveSets()
        {
            var activeSets = _getActiveSets();
            return [.. _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)];
        }
        private void PopulateRingGrids(DeckAssemblySettings configOverride = null)
        {
            if (_dgvGoldRings == null) return;
            var heroPool = GetHeroDistinctCardsInActiveSets();
            var heroResources = heroPool
                .Where(c => string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var goldRings = heroResources
                .Where(c => string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(c => ScoreGoldRingForSpecials(c.Text, 1, 1, 1))
                .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            var dwarvenRings = heroResources
                .Where(IsDwarvenRingCard)
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            var magicRings = heroResources
                .Where(IsMagicRingCard)
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            var aidCards = heroResources
                .Where(c => HasSpecialAbility(c, "Gold Ring: Aid Test"))
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            var oneRingCards = heroResources
                .Where(IsOneRingCard)
                .ToList();
            var lesserRingCards = heroResources
                .Where(IsLesserRingCard)
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            if (_grpGoldRings != null) _grpGoldRings.Text = $"Gold Rings ({goldRings.Count})";
            if (_grpDwarvenRings != null) _grpDwarvenRings.Text = $"Dwarven Rings ({dwarvenRings.Count})";
            if (_grpMagicRings != null) _grpMagicRings.Text = $"Magic Rings ({magicRings.Count})";
            PopulateRingCardGrid(
                _dgvGoldRings,
                goldRings,
                c => FormatGoldRingOddsOrderShorthand(c.Text),
                randomMaxPlay: Math.Max(9, goldRings.Sum(c => string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3)),
                randomMaxSide: Math.Max(9, goldRings.Sum(c => string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3)),
                "Gold Ring",
                configOverride?.GoldRingCounts,
                includeSitesColumn: true);
            PopulateAllowRingTestGrid(configOverride?.AllowRingTestCounts, heroPool);
            PopulateRingCardGrid(
                _dgvDwarvenRings,
                dwarvenRings,
                GetRingRoleShorthand,
                randomMaxPlay: Math.Max(7, dwarvenRings.Count),
                randomMaxSide: Math.Max(7, dwarvenRings.Count),
                "Dwarven Ring",
                configOverride?.DwarvenRingCounts,
                c => FormatRoleTooltips(_filterService.GetCardTagsForCategory(c.Id, "Role")));
            PopulateRingCardGrid(
                _dgvMagicRings,
                magicRings,
                GetRingRoleShorthand,
                randomMaxPlay: Math.Max(10, magicRings.Count),
                randomMaxSide: Math.Max(10, magicRings.Count),
                "Magic Ring",
                configOverride?.MagicRingCounts,
                c => FormatRoleTooltips(_filterService.GetCardTagsForCategory(c.Id, "Role")));
            PopulateRingAnchorsGrid(aidCards, oneRingCards, lesserRingCards, configOverride?.RingAnchorCounts);
        }
        private void PopulateAllowRingTestGrid(
            Dictionary<string, EnvModifierCountSetting> countsOverride = null,
            List<Card> heroPoolOverride = null)
        {
            if (_dgvAllowRingTest == null) return;
            var heroPool = heroPoolOverride ?? GetHeroDistinctCardsInActiveSets();
            var allowEvents = heroPool
                .Where(c =>
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    HasSpecialAbility(c, "Gold Ring: Allow Test"))
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();
            if (_grpAllowRingTest != null) _grpAllowRingTest.Text = $"Allow Ring Test ({allowEvents.Count})";
            var (gandalfPlay, gandalfSide) = GetGandalfTab3Counts();
            Card gandalfCard = (gandalfPlay + gandalfSide > 0)
                ? heroPool.FirstOrDefault(c =>
                    string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase) &&
                    CardFilterService.EqualsWithDiacriticFallback(c.Name, "Gandalf") &&
                    HasSpecialAbility(c, "Gold Ring: Allow Test"))
                : null;
            var saved = countsOverride ?? ExportRingGridCounts(_dgvAllowRingTest);
            _isUpdatingRingGrids = true;
            try
            {
                _dgvAllowRingTest.SuspendLayout();
                _dgvAllowRingTest.Rows.Clear();
                int maxRandTotal = allowEvents.Sum(c => string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3);
                AddRingComboRow(
                    _dgvAllowRingTest,
                    "(Random)",
                    "Any",
                    new RingGridRowInfo("(Random)", null, IsRandom: true, IsReadOnly: false, MaxPlay: Math.Max(9, maxRandTotal), MaxSide: Math.Max(6, maxRandTotal), MaxCombined: maxRandTotal),
                    saved,
                    "Randomly selects eligible Allow Ring Test cards from this table using Draft Variety.");
                if (gandalfCard != null)
                {
                    var row = new DataGridViewRow();
                    row.CreateCells(_dgvAllowRingTest);
                    row.Cells[0].Value = gandalfCard.Name;
                    row.Cells[1].Value = "Step 3 Wizard";
                    row.Cells[2] = new DataGridViewTextBoxCell { Value = gandalfPlay.ToString() };
                    row.Cells[3] = new DataGridViewTextBoxCell { Value = gandalfSide.ToString() };
                    row.ReadOnly = true;
                    row.Tag = new RingGridRowInfo("Gandalf (Step 3)", gandalfCard, IsRandom: false, IsReadOnly: true, MaxPlay: 0, MaxSide: 0, MaxCombined: 0);
                    Color fore = Color.FromArgb(74, 85, 104);
                    Color back = Color.FromArgb(245, 247, 250);
                    row.DefaultCellStyle.ForeColor = fore;
                    row.DefaultCellStyle.BackColor = back;
                    row.DefaultCellStyle.SelectionForeColor = fore;
                    row.DefaultCellStyle.SelectionBackColor = back;
                    string gTip =
                        "Gandalf is specifically selected on Step 3 (Wizards & Recruits) and counts as 1 Allow Ring Test per section.\n\n" +
                        WrapTooltipText(gandalfCard.Text, 65);
                    for (int cIdx = 0; cIdx < row.Cells.Count; cIdx++)
                    {
                        row.Cells[cIdx].ToolTipText = gTip;
                    }
                    _dgvAllowRingTest.Rows.Add(row);
                }
                foreach (var card in allowEvents)
                {
                    int maxCopies = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                    string tip = !string.IsNullOrWhiteSpace(card.Text) ? WrapTooltipText(card.Text, 65) : card.Name;
                    AddRingComboRow(
                        _dgvAllowRingTest,
                        card.Name,
                        FormatAllowRingTestReqShorthand(card),
                        new RingGridRowInfo(card.Name, card, IsRandom: false, IsReadOnly: false, MaxPlay: maxCopies, MaxSide: maxCopies, MaxCombined: maxCopies),
                        saved,
                        tip);
                }
                _dgvAllowRingTest.ClearSelection();
                _dgvAllowRingTest.ResumeLayout();
            }
            finally
            {
                _isUpdatingRingGrids = false;
            }
        }
        private void PopulateRingCardGrid(
            DataGridView dgv,
            List<Card> cards,
            Func<Card, string> getInfoText,
            int randomMaxPlay,
            int randomMaxSide,
            string categoryLabel,
            Dictionary<string, EnvModifierCountSetting> countsOverride,
            Func<Card, string> getInfoTooltip = null,
            bool includeSitesColumn = false)
        {
            if (dgv == null) return;
            var saved = countsOverride ?? ExportRingGridCounts(dgv);
            int totalAvailableCopies = cards.Sum(c => string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3);
            _isUpdatingRingGrids = true;
            try
            {
                dgv.SuspendLayout();
                dgv.Rows.Clear();
                if (includeSitesColumn) _lastGoldRingRowTotals.Clear();
                var randRow = AddRingComboRow(
                    dgv,
                    "(Random)",
                    "Any",
                    new RingGridRowInfo("(Random)", null, IsRandom: true, IsReadOnly: false, MaxPlay: Math.Min(10, randomMaxPlay), MaxSide: Math.Min(10, randomMaxSide), MaxCombined: totalAvailableCopies, HasSitesColumn: includeSitesColumn),
                    saved,
                    $"Randomly selects eligible {categoryLabel} cards from this table using Draft Variety.");
                if (includeSitesColumn)
                {
                    int p = int.TryParse(randRow.Cells[2].Value?.ToString(), out int pv) ? pv : 0;
                    int s = int.TryParse(randRow.Cells[3].Value?.ToString(), out int sv) ? sv : 0;
                    _lastGoldRingRowTotals["(Random)"] = p + s;
                }
                foreach (var card in cards)
                {
                    int maxCopies = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                    string tip = !string.IsNullOrWhiteSpace(card.Text) ? WrapTooltipText(card.Text, 65) : card.Name;
                    string infoTip = getInfoTooltip?.Invoke(card);
                    var addedRow = AddRingComboRow(
                        dgv,
                        card.Name,
                        getInfoText(card),
                        new RingGridRowInfo(card.Name, card, IsRandom: false, IsReadOnly: false, MaxPlay: maxCopies, MaxSide: maxCopies, MaxCombined: maxCopies, HasSitesColumn: includeSitesColumn),
                        saved,
                        tip,
                        infoTip);
                    if (includeSitesColumn)
                    {
                        int p = int.TryParse(addedRow.Cells[2].Value?.ToString(), out int pv) ? pv : 0;
                        int s = int.TryParse(addedRow.Cells[3].Value?.ToString(), out int sv) ? sv : 0;
                        _lastGoldRingRowTotals[card.Name] = p + s;
                    }
                }
                dgv.ClearSelection();
                dgv.ResumeLayout();
            }
            finally
            {
                _isUpdatingRingGrids = false;
            }
        }
        private void PopulateRingAnchorsGrid(
            List<Card> aidCards,
            List<Card> oneRingCards,
            List<Card> lesserRingCards,
            Dictionary<string, EnvModifierCountSetting> countsOverride)
        {
            if (_dgvRingAnchors == null) return;
            var saved = countsOverride ?? ExportRingGridCounts(_dgvRingAnchors);
            _isUpdatingRingGrids = true;
            try
            {
                _dgvRingAnchors.SuspendLayout();
                _dgvRingAnchors.Rows.Clear();
                void AddAnchorRow(string key, string displayName, string reqText, List<Card> matchingCards)
                {
                    int maxCombined = matchingCards.Sum(c => string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3);
                    int maxPlay = Math.Min(6, maxCombined);
                    int maxSide = Math.Min(6, maxCombined);
                    Card sample = matchingCards.FirstOrDefault();
                    string tip = sample != null && !string.IsNullOrWhiteSpace(sample.Text)
                        ? WrapTooltipText(sample.Text, 65)
                        : "Not available in active expansion sets.";
                    var row = AddRingComboRow(
                        _dgvRingAnchors,
                        displayName,
                        reqText,
                        new RingGridRowInfo(key, sample, IsRandom: false, IsReadOnly: maxCombined == 0, MaxPlay: maxPlay, MaxSide: maxSide, MaxCombined: maxCombined),
                        saved,
                        tip);
                    if (maxCombined == 0)
                    {
                        Color fore = Color.FromArgb(160, 174, 192);
                        Color back = Color.FromArgb(245, 247, 250);
                        row.DefaultCellStyle.ForeColor = fore;
                        row.DefaultCellStyle.BackColor = back;
                        row.DefaultCellStyle.SelectionForeColor = fore;
                        row.DefaultCellStyle.SelectionBackColor = back;
                        row.Cells[2].ReadOnly = true;
                        row.Cells[3].ReadOnly = true;
                    }
                }
                string aidDisplay = aidCards.Count == 1 ? $"Aid: {aidCards[0].Name}" : "Aid Ring Test";
                AddAnchorRow("AidRingTest", aidDisplay, "Greater/Scroll", aidCards);
                AddAnchorRow("TheOneRing", "The One Ring", "GoldRing (<=1)", oneRingCards);
                string lesserDisplay = lesserRingCards.Count <= 1 ? "Lesser Ring" : $"Lesser Rings ({lesserRingCards.Count})";
                AddAnchorRow("LesserRing", lesserDisplay, "GoldRing (<=3)", lesserRingCards);
                _dgvRingAnchors.ClearSelection();
                _dgvRingAnchors.ResumeLayout();
            }
            finally
            {
                _isUpdatingRingGrids = false;
            }
        }
        private static DataGridViewRow AddRingComboRow(
            DataGridView dgv,
            string cardLabel,
            string infoText,
            RingGridRowInfo info,
            Dictionary<string, EnvModifierCountSetting> savedCounts,
            string tooltipText,
            string infoCellTooltip = null)
        {
            var row = new DataGridViewRow();
            row.CreateCells(dgv);
            row.Cells[0].Value = cardLabel;
            row.Cells[1].Value = infoText;
            int playVal = 0;
            int sideVal = 0;
            if (savedCounts != null && savedCounts.TryGetValue(info.Key, out var s))
            {
                playVal = Math.Clamp(s.PlayCount, 0, info.MaxPlay);
                sideVal = Math.Clamp(s.SideboardCount, 0, info.MaxSide);
            }
            if (row.Cells[2] is DataGridViewComboBoxCell playCell)
            {
                playCell.Items.Clear();
                for (int n = 0; n <= info.MaxPlay; n++) playCell.Items.Add(n.ToString());
                playCell.Value = playVal.ToString();
            }
            if (row.Cells[3] is DataGridViewComboBoxCell sideCell)
            {
                sideCell.Items.Clear();
                for (int n = 0; n <= info.MaxSide; n++) sideCell.Items.Add(n.ToString());
                sideCell.Value = sideVal.ToString();
            }
            if (info.HasSitesColumn && row.Cells.Count > 4 && row.Cells[4] is DataGridViewComboBoxCell sitesCell)
            {
                int maxSites = Math.Min(info.MaxCombined, playVal + sideVal);
                int sitesVal = 0;
                if (maxSites > 0)
                {
                    if (savedCounts != null && savedCounts.TryGetValue(info.Key, out var savedSetting) && savedSetting.SitesCount.HasValue)
                    {
                        sitesVal = Math.Clamp(savedSetting.SitesCount.Value, 0, maxSites);
                    }
                    else
                    {
                        sitesVal = 1;
                    }
                }
                SyncSitesComboItems(sitesCell, maxSites);
                sitesCell.Value = sitesVal.ToString();
            }
            row.Tag = info;
            for (int cIdx = 0; cIdx < row.Cells.Count; cIdx++)
            {
                row.Cells[cIdx].ToolTipText = (cIdx == 1 && !string.IsNullOrWhiteSpace(infoCellTooltip))
                    ? infoCellTooltip
                    : tooltipText;
            }
            dgv.Rows.Add(row);
            return row;
        }
        private (int GandalfPlay, int GandalfSide) GetGandalfTab3Counts()
        {
            if (_cmbWizard1 == null) return (0, 0);
            int play = 0;
            int side = 0;
            if (_cmbWizard1.SelectedIndex > 1 &&
                CardFilterService.EqualsWithDiacriticFallback(_cmbWizard1.SelectedItem?.ToString(), "Gandalf"))
            {
                play += GetSelectedWizard1Count();
            }
            if (_cmbWizard2.Enabled && _cmbWizard2.SelectedIndex > 1 &&
                CardFilterService.EqualsWithDiacriticFallback(_cmbWizard2.SelectedItem?.ToString(), "Gandalf"))
            {
                if (IsWizard2InSideboard()) side += GetSelectedWizard2Count();
                else play += GetSelectedWizard2Count();
            }
            return (play, side);
        }
        private static Dictionary<string, EnvModifierCountSetting> ExportRingGridCounts(DataGridView dgv)
        {
            var result = new Dictionary<string, EnvModifierCountSetting>(StringComparer.OrdinalIgnoreCase);
            if (dgv == null) return result;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is not RingGridRowInfo info || info.IsReadOnly) continue;
                int playVal = int.TryParse(row.Cells[2].Value?.ToString(), out int p) ? Math.Clamp(p, 0, info.MaxPlay) : 0;
                int sideVal = int.TryParse(row.Cells[3].Value?.ToString(), out int s) ? Math.Clamp(s, 0, info.MaxSide) : 0;
                int? sitesVal = null;
                if (info.HasSitesColumn && row.Cells.Count > 4 &&
                    int.TryParse(row.Cells[4].Value?.ToString(), out int st))
                {
                    sitesVal = Math.Clamp(st, 0, Math.Min(info.MaxCombined, playVal + sideVal));
                }
                if (playVal > 0 || sideVal > 0)
                {
                    result[info.Key] = new EnvModifierCountSetting
                    {
                        PlayCount = playVal,
                        SideboardCount = sideVal,
                        SitesCount = sitesVal
                    };
                }
            }
            return result;
        }
        private static (int RandomPlay, int RandomSide, int RandomSites, List<(Card Card, int Play, int Side, int Sites)> ExplicitPicks) ReadGoldRingTableSelections(DataGridView dgv)
        {
            int randPlay = 0;
            int randSide = 0;
            int randSites = 0;
            var picks = new List<(Card Card, int Play, int Side, int Sites)>();
            if (dgv == null) return (0, 0, 0, picks);
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is not RingGridRowInfo info || info.IsReadOnly) continue;
                int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                int s = int.TryParse(row.Cells[3].Value?.ToString(), out int sv) ? Math.Max(0, sv) : 0;
                int sites = (row.Cells.Count > 4 && int.TryParse(row.Cells[4].Value?.ToString(), out int stv))
                    ? Math.Clamp(stv, 0, p + s)
                    : 0;
                if (p == 0 && s == 0) continue;
                if (info.IsRandom)
                {
                    randPlay += p;
                    randSide += s;
                    randSites += sites;
                }
                else if (info.Card != null)
                {
                    picks.Add((info.Card, p, s, sites));
                }
            }
            return (randPlay, randSide, randSites, picks);
        }
        private (Dictionary<string, int> ExplicitPlayCounts, Dictionary<string, int> ExplicitSitesRemaining, int RandomSitesRemaining, bool HasConfiguredGoldRings) GetGoldRingTapAllowances()
        {
            var playCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var sitesRemaining = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var (randPlay, randSide, randSites, expPicks) = ReadGoldRingTableSelections(_dgvGoldRings);
            bool hasConfigured = (randPlay + randSide) > 0 || expPicks.Count > 0;
            foreach (var (card, play, _, sites) in expPicks)
            {
                if (play <= 0) continue;
                playCounts[card.Name] = play;
                sitesRemaining[card.Name] = Math.Min(play, sites);
            }
            return (playCounts, sitesRemaining, Math.Min(randPlay, randSites), hasConfigured);
        }
        private static (int RandomPlay, int RandomSide, List<(Card Card, int Play, int Side)> ExplicitPicks) ReadRingTableSelections(DataGridView dgv)
        {
            int randPlay = 0;
            int randSide = 0;
            var picks = new List<(Card Card, int Play, int Side)>();
            if (dgv == null) return (0, 0, picks);
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is not RingGridRowInfo info || info.IsReadOnly) continue;
                int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                int s = int.TryParse(row.Cells[3].Value?.ToString(), out int sv) ? Math.Max(0, sv) : 0;
                if (p == 0 && s == 0) continue;
                if (info.IsRandom)
                {
                    randPlay += p;
                    randSide += s;
                }
                else if (info.Card != null)
                {
                    picks.Add((info.Card, p, s));
                }
            }
            return (randPlay, randSide, picks);
        }
        private static (int Play, int Side) ReadRingAnchorSelection(DataGridView dgv, string key)
        {
            if (dgv == null) return (0, 0);
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is RingGridRowInfo info &&
                    !info.IsReadOnly &&
                    string.Equals(info.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                    int s = int.TryParse(row.Cells[3].Value?.ToString(), out int sv) ? Math.Max(0, sv) : 0;
                    return (p, s);
                }
            }
            return (0, 0);
        }
        private (int ResTotal, int SideTotal, List<string> Errors) GetRingsValidationSummary()
        {
            int resTotal = 0;
            int sideTotal = 0;
            var errors = new List<string>();
            void InspectMultiCardGrid(DataGridView dgv, string tableLabel)
            {
                if (dgv == null) return;
                int explicitCombined = 0;
                int randomCombined = 0;
                int maxTableCopies = 0;
                foreach (DataGridViewRow row in dgv.Rows)
                {
                    if (row.Tag is not RingGridRowInfo info || info.IsReadOnly) continue;
                    int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                    int s = int.TryParse(row.Cells[3].Value?.ToString(), out int sv) ? Math.Max(0, sv) : 0;
                    resTotal += p;
                    sideTotal += s;
                    if (info.HasSitesColumn && row.Cells.Count > 4 &&
                        int.TryParse(row.Cells[4].Value?.ToString(), out int sitesReq) &&
                        sitesReq > p + s)
                    {
                        errors.Add($"⚠ '{info.Key}': Sites ({sitesReq}) cannot exceed combined Play + Side ({p + s}).");
                    }
                    if (info.IsRandom)
                    {
                        randomCombined += p + s;
                        maxTableCopies = info.MaxCombined;
                    }
                    else
                    {
                        explicitCombined += p + s;
                        if (p + s > info.MaxCombined)
                        {
                            string uniqLabel = info.MaxCombined == 1 ? "is Unique" : $"allows max {info.MaxCombined} copies";
                            errors.Add($"⚠ '{info.Key}' {uniqLabel}: combined Play + Side count ({p + s}) cannot exceed {info.MaxCombined}.");
                        }
                    }
                }
                if (randomCombined > 0 && explicitCombined + randomCombined > maxTableCopies)
                {
                    errors.Add($"⚠ {tableLabel}: total requested ({explicitCombined + randomCombined}) exceeds available copies in active sets ({maxTableCopies}).");
                }
            }
            InspectMultiCardGrid(_dgvGoldRings, "Gold Rings");
            InspectMultiCardGrid(_dgvAllowRingTest, "Allow Ring Test");
            InspectMultiCardGrid(_dgvDwarvenRings, "Dwarven Rings");
            InspectMultiCardGrid(_dgvMagicRings, "Magic Rings");
            if (_dgvRingAnchors != null)
            {
                foreach (DataGridViewRow row in _dgvRingAnchors.Rows)
                {
                    if (row.Tag is not RingGridRowInfo info || info.IsReadOnly) continue;
                    int p = int.TryParse(row.Cells[2].Value?.ToString(), out int pv) ? Math.Max(0, pv) : 0;
                    int s = int.TryParse(row.Cells[3].Value?.ToString(), out int sv) ? Math.Max(0, sv) : 0;
                    resTotal += p;
                    sideTotal += s;
                    if (p + s > info.MaxCombined)
                    {
                        string display = row.Cells[0].Value?.ToString() ?? info.Key;
                        if (string.Equals(info.Key, "TheOneRing", StringComparison.OrdinalIgnoreCase))
                        {
                            errors.Add("⚠ The One Ring is Unique: combined Play + Side count cannot exceed 1.");
                        }
                        else
                        {
                            errors.Add($"⚠ {display}: combined Play + Side count ({p + s}) exceeds active-set limit ({info.MaxCombined}).");
                        }
                    }
                }
            }
            return (resTotal, sideTotal, errors);
        }
        private static string FormatGoldRingOddsOrderShorthand(string cardText)
        {
            if (string.IsNullOrWhiteSpace(cardText)) return "-";

            int oneWays = 0;
            int dwarfWays = 0;
            int magicWays = 0;
            foreach (Match m in GoldRingOutcomeRegex.Matches(cardText))
            {
                string type = m.Groups[1].Value.Trim().ToLowerInvariant();
                int ways = SumTwoDiceWays(m.Groups[2].Value);
                if (type.Contains("one")) oneWays = Math.Max(oneWays, ways);
                else if (type.Contains("dwar")) dwarfWays = Math.Max(dwarfWays, ways);
                else magicWays = Math.Max(magicWays, ways);
            }

            var ranked = new List<(string Label, int Ways, int TieOrder)>();
            if (dwarfWays > 0) ranked.Add(("D", dwarfWays, 0));
            if (magicWays > 0) ranked.Add(("M", magicWays, 1));
            if (oneWays > 0) ranked.Add(("O", oneWays, 2));
            if (ranked.Count == 0) return "-";

            ranked = [.. ranked.OrderByDescending(x => x.Ways).ThenBy(x => x.TieOrder)];
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ranked.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(ranked[i].Ways == ranked[i - 1].Ways ? " = " : " > ");
                }
                sb.Append(ranked[i].Label);
            }
            return sb.ToString();
        }
        private string FormatAllowRingTestReqShorthand(Card card)
        {
            if (card == null) return "-";
            var tokens = new List<string>();
            var skillReqs = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
            if (skillReqs.Count > 0) tokens.Add(string.Join("/", skillReqs));
            var species = _filterService.GetCardTagsForCategory(card.Id, "Target Species");
            foreach (var sp in species)
            {
                tokens.Add(sp);
            }
            var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
            foreach (var sr in siteReqs)
            {
                tokens.Add(sr.StartsWith("Information", StringComparison.OrdinalIgnoreCase) ? "Info" : sr);
            }
            if (HasSpecialAbility(card, "Gold Ring: Exclude One Ring"))
            {
                tokens.Add("no One");
            }
            return tokens.Count > 0 ? string.Join(", ", tokens) : "Open";
        }
        private string GetRingRoleShorthand(Card card)
        {
            if (card == null) return "-";
            var roles = _filterService.GetCardTagsForCategory(card.Id, "Role");
            return roles.Count > 0 ? string.Join(", ", roles) : "-";
        }

        private void PopulatePalantirRolesChecklist(HashSet<string> excludedOverride = null, HashSet<string> prioritizedOverride = null)
        {
            var activeSets = _getActiveSets();
            var roleCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            var distinctCards = _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    IsHeroPlayableAlignment(c.Alignment) &&
                    IsPalantirItem(c))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null);

            foreach (var card in distinctCards)
            {
                foreach (var role in _filterService.GetCardTagsForCategory(card.Id, "Role")
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    roleCounts[role] = roleCounts.GetValueOrDefault(role, 0) + 1;
                }
            }

            var items = roleCounts
                .OrderBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => (kvp.Key, kvp.Value));

            PopulateTagPriorityGrid(_dgvPalantirRoles, items, excludedOverride, prioritizedOverride, RoleTooltipDescriptions);
        }

        private void PopulateQuestRolesChecklist(HashSet<string> excludedOverride = null, HashSet<string> prioritizedOverride = null)
        {
            var activeSets = _getActiveSets();
            var roleCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            var distinctCards = _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment) &&
                    HasRoleTag(c, "Quest"))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null);

            foreach (var card in distinctCards)
            {
                var secondaryRoles = _filterService.GetCardTagsForCategory(card.Id, "Role")
                    .Where(r => !string.IsNullOrWhiteSpace(r) && !string.Equals(r, "Quest", StringComparison.OrdinalIgnoreCase))
                    .Select(r => r.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                if (secondaryRoles.Count == 0)
                {
                    roleCounts[PureQuestRoleLabel] = roleCounts.GetValueOrDefault(PureQuestRoleLabel, 0) + 1;
                }
                else
                {
                    foreach (var sr in secondaryRoles)
                    {
                        roleCounts[sr] = roleCounts.GetValueOrDefault(sr, 0) + 1;
                    }
                }
            }

            var items = roleCounts
                .OrderBy(kvp => string.Equals(kvp.Key, PureQuestRoleLabel, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(kvp => kvp.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kvp => (kvp.Key, kvp.Value));

            PopulateTagPriorityGrid(_dgvQuestRoles, items, excludedOverride, prioritizedOverride, RoleTooltipDescriptions);
        }

        private void UpdateResourcePoolAvailabilityCounts()
        {
            var activeSets = _getActiveSets();
            var heroDistinctPool = _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            var heroResources = heroDistinctPool
                .Where(c => string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (_lblResFactions != null)
            {
                int factionCount = heroResources.Count(c => string.Equals(c.Secondary, "Faction", StringComparison.OrdinalIgnoreCase));
                _lblResFactions.Text = $"Factions in Play Deck (Resources) ({factionCount}):";
            }

            if (_lblFactionSupport != null)
            {
                int supportCount = heroResources.Count(IsFactionSupportEvent);
                _lblFactionSupport.Text = $"Faction Support (Events) ({supportCount}):";
            }

            if (_lblResAllies != null)
            {
                int allyCount = heroResources.Count(c => string.Equals(c.Secondary, "Ally", StringComparison.OrdinalIgnoreCase));
                _lblResAllies.Text = $"Allies in Play Deck (Resources) ({allyCount}):";
            }

            PopulateRingGrids();

            if (_lblPalantiriItems != null)
            {
                int palCount = heroResources.Count(IsPalantirItem);
                int allowPalCount = heroDistinctPool.Count(c =>
                    (string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)) &&
                    HasSpecialAbility(c, "Palantír: Allow Use"));

                _lblPalantiriItems.Text = $"Palantíri (Items) ({palCount}):";
                _lblAllowPalantirUse.Text = $"Allow Palantír Use ({allowPalCount}):";
            }

            if (_lblItemMinor != null)
            {
                var eligibleItems = heroResources.Where(IsEligibleBaseItem).ToList();
                int minorCount = eligibleItems.Count(c => string.Equals(c.Secondary, "Minor Item", StringComparison.OrdinalIgnoreCase));
                int majorCount = eligibleItems.Count(c => string.Equals(c.Secondary, "Major Item", StringComparison.OrdinalIgnoreCase));
                int greaterCount = eligibleItems.Count(c => string.Equals(c.Secondary, "Greater Item", StringComparison.OrdinalIgnoreCase));
                int specialCount = eligibleItems.Count(c => string.Equals(c.Secondary, "Special Item", StringComparison.OrdinalIgnoreCase));

                _lblItemMinor.Text = $"Minor Items ({minorCount}):";
                _lblItemMajor.Text = $"Major Items ({majorCount}):";
                _lblItemGreater.Text = $"Greater Items ({greaterCount}):";
                _lblItemSpecial.Text = $"Special Items ({specialCount}):";
            }

            if (_lblQuestsCount != null)
            {
                int questCount = heroResources.Count(IsQuestPackageCard);
                _lblQuestsCount.Text = $"Quests (Events & Items) ({questCount}):";
            }
        }

        private bool RunFactionsDraft(bool silent = false)
        {
            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();

            int reqRes = (int)_numResourceFactions.Value;
            int reqSide = (int)_numSideboardFactions.Value;
            int reqResSup = (int)_numResourceFactionSupport.Value;
            int reqSideSup = (int)_numSideboardFactionSupport.Value;

            if (reqRes == 0 && reqSide == 0 && reqResSup == 0 && reqSideSup == 0)
            {
                SetRichPlainStatus(_rtbFactionStatus, "No factions configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var draftedRegions = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (allSitesInDeck.Count == 0 && (reqRes > 0 || reqSide > 0))
            {
                const string msg = "Factions requires sites/havens in the Site deck (run Regions & Sites first).";
                SetRichPlainStatus(_rtbFactionStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Factions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var localSites = allSitesInDeck
                .Where(s =>
                    !string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.Region) && draftedRegions.Contains(s.Region.Trim())))
                .ToList();

            var outsideHavens = allSitesInDeck
                .Where(s =>
                    string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrWhiteSpace(s.Region) || !draftedRegions.Contains(s.Region.Trim())))
                .ToList();

            var poolChars = _deck.Pool;
            var resChars = _deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)).ToList();
            var sideChars = _deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)).ToList();
            var allDraftedChars = poolChars.Concat(resChars).Concat(sideChars).ToList();

            var factionGroups = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(c.Secondary, "Faction", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            var scoredCandidates = new List<(
                Card Faction,
                List<Card> Prerequisites,
                int PrimaryTier,
                int SourceRank,
                int LocalRank,
                int TieBreaker)>();

            foreach (var faction in factionGroups)
            {
                if (!MatchesCharacterRequirement(faction, allDraftedChars))
                {
                    continue;
                }

                var siteReqTags = _filterService.GetCardTagsForCategory(faction.Id, "Site Requirement");
                if (siteReqTags.Count == 0) continue;

                bool playableLocal = siteReqTags.Any(req => MatchesAnySiteRequirement(localSites, req, _filterService));
                bool playableOutside = !playableLocal && siteReqTags.Any(req => MatchesAnySiteRequirement(outsideHavens, req, _filterService));

                if (!playableLocal && !playableOutside) continue;

                var resolvedPrereqs = new List<Card>();
                if (!TryResolvePrerequisiteChain(
                    faction,
                    allCards,
                    activeSets,
                    allSitesInDeck,
                    allDraftedChars,
                    resolvedPrereqs,
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                {
                    continue;
                }

                int localRank = playableLocal ? 0 : 1;

                int bonusSourceRank = GetBestFactionBonusSourceRank(faction, poolChars, resChars, sideChars);
                int specificSourceRank = GetBestSpecificCharacterSourceRank(faction, poolChars, resChars, sideChars);
                int tier1SourceRank = Math.Min(bonusSourceRank, specificSourceRank);

                int primaryTier;
                int sourceRank;

                if (tier1SourceRank < 3)
                {
                    primaryTier = 1;
                    sourceRank = tier1SourceRank;
                }
                else
                {
                    int raceSourceRank = GetBestCharacterRaceSourceRank(faction, poolChars, resChars, sideChars);
                    if (raceSourceRank < 3)
                    {
                        primaryTier = 2;
                        sourceRank = raceSourceRank;
                    }
                    else
                    {
                        primaryTier = playableLocal ? 3 : 4;
                        sourceRank = 3;
                    }
                }

                scoredCandidates.Add((faction, resolvedPrereqs, primaryTier, sourceRank, localRank, Random.Shared.Next()));
            }

            var orderedCandidates = scoredCandidates
                .OrderBy(x => x.PrimaryTier)
                .ThenBy(x => x.SourceRank)
                .ThenBy(x => x.LocalRank)
                .ThenBy(x => x.TieBreaker)
                .ToList();

            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in _deck.Resources.Concat(_deck.Sideboard))
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            var distributionMode = GetSelectedDraftDistributionMode();
            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);

            var draftedResFactions = new List<Card>();
            var draftedResPrereqs = new List<Card>();
            var factionOverlaps = new List<string>();
            int resCardsAdded = 0;

            // Pass 1: Respect per-cycle site capacity
            DraftFactionsIntoSection(
                orderedCandidates,
                _deck.Resources,
                reqRes,
                resCapacity,
                usedCountsByName,
                distributionMode,
                siteTracker,
                requireAvailableCapacity: true,
                factionOverlaps,
                draftedResFactions,
                draftedResPrereqs,
                ref resCardsAdded);

            // Pass 2: Fallback if requested count still unmet
            if (draftedResFactions.Count < reqRes)
            {
                DraftFactionsIntoSection(
                    orderedCandidates,
                    _deck.Resources,
                    reqRes,
                    resCapacity,
                    usedCountsByName,
                    distributionMode,
                    siteTracker,
                    requireAvailableCapacity: false,
                    factionOverlaps,
                    draftedResFactions,
                    draftedResPrereqs,
                    ref resCardsAdded);
            }

            var draftedSideFactions = new List<Card>();
            var draftedSidePrereqs = new List<Card>();
            int sideCardsAdded = 0;

            DraftFactionsIntoSection(
                orderedCandidates,
                _deck.Sideboard,
                reqSide,
                sideCapacity,
                usedCountsByName,
                distributionMode,
                siteTracker: null,
                requireAvailableCapacity: false,
                overlapsOut: null,
                draftedSideFactions,
                draftedSidePrereqs,
                ref sideCardsAdded);

            resCapacity = Math.Max(0, resCapacity - resCardsAdded);
            sideCapacity = Math.Max(0, sideCapacity - sideCardsAdded);

            var draftedRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in _deck.Sites.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        draftedRegionTypes.Add(rt.Trim());
                    }
                }
            }

            var allDeckNonSiteCards = _deck.Pool
                .Concat(_deck.Resources)
                .Concat(_deck.Sideboard)
                .ToList();

            bool PassesFactionSupportGuards(Card evt)
            {
                if (!MatchesItemRegionRequirement(evt, draftedRegions, draftedRegionTypes))
                {
                    return false;
                }

                var siteReqs = _filterService.GetCardTagsForCategory(evt.Id, "Site Requirement");
                if (siteReqs.Count > 0 && !siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService)))
                {
                    return false;
                }

                if (!MatchesCharacterRequirement(evt, allDraftedChars))
                {
                    return false;
                }

                if (!SatisfiesExistingPrerequisites(evt, allDeckNonSiteCards))
                {
                    return false;
                }

                if (!MatchesSkillRequirement(evt, allDraftedChars))
                {
                    return false;
                }

                if (!MatchesItemTargetSpecies(evt, allDraftedChars))
                {
                    return false;
                }

                return true;
            }

            var supportCandidates = (reqResSup > 0 || reqSideSup > 0)
                ? allCards
                    .Where(c =>
                        (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                        IsFactionSupportEvent(c))
                    .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(PickHeroPreferredFromGroup)
                    .Where(c => c != null && PassesFactionSupportGuards(c))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList()
                : [];

            var draftedResSup = DraftItemsIntoSection(supportCandidates, _deck.Resources, reqResSup, resCapacity, usedCountsByName, distributionMode);
            var draftedSideSup = DraftItemsIntoSection(supportCandidates, _deck.Sideboard, reqSideSup, sideCapacity, usedCountsByName, distributionMode);

            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged((draftedResFactions.Count + draftedResSup.Count) > 0 ? DeckSectionType.Resources : DeckSectionType.Sideboard);
            }

            string resText = draftedResFactions.Count > 0
                ? FormatCardCountList(draftedResFactions) +
                  (draftedResPrereqs.Count > 0 ? $" (+ prereq: {FormatCardCountList(draftedResPrereqs)})" : "")
                : "(None)";

            string sideText = draftedSideFactions.Count > 0
                ? FormatCardCountList(draftedSideFactions) +
                  (draftedSidePrereqs.Count > 0 ? $" (+ prereq: {FormatCardCountList(draftedSidePrereqs)})" : "")
                : "(None)";

            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", resText),
                ("Sideboard:", sideText)
            };

            if (reqResSup > 0 || reqSideSup > 0 || draftedResSup.Count > 0 || draftedSideSup.Count > 0)
            {
                bullets.Add(("Resources Support:", draftedResSup.Count > 0 ? FormatCardCountList(draftedResSup) : "(None)"));
                bullets.Add(("Sideboard Support:", draftedSideSup.Count > 0 ? FormatCardCountList(draftedSideSup) : "(None)"));
            }

            var warnings = new List<string>();
            if (draftedResFactions.Count < reqRes)
            {
                warnings.Add($"Resources Faction Shortfall: Drafted {FormatDraftedCount(draftedResFactions.Count, reqRes)} playable {Plural(reqRes, "faction")}.");
            }
            if (draftedSideFactions.Count < reqSide)
            {
                warnings.Add($"Sideboard Faction Shortfall: Drafted {FormatDraftedCount(draftedSideFactions.Count, reqSide)} playable {Plural(reqSide, "faction")}.");
            }
            if (draftedResSup.Count < reqResSup)
            {
                warnings.Add($"Resources Faction Support Shortfall: Drafted {FormatDraftedCount(draftedResSup.Count, reqResSup)} eligible {Plural(reqResSup, "event")}.");
            }
            if (draftedSideSup.Count < reqSideSup)
            {
                warnings.Add($"Sideboard Faction Support Shortfall: Drafted {FormatDraftedCount(draftedSideSup.Count, reqSideSup)} eligible {Plural(reqSideSup, "event")}.");
            }
            warnings.AddRange(siteTracker.BuildOverlapMessages());

            string headerText = (reqResSup > 0 || reqSideSup > 0 || draftedResSup.Count > 0 || draftedSideSup.Count > 0)
                ? $"Drafted {draftedResFactions.Count} {Plural(draftedResFactions.Count, "faction")} (+ {draftedResSup.Count} support) into Resources and {draftedSideFactions.Count} (+ {draftedSideSup.Count} support) into Sideboard:"
                : $"Drafted {draftedResFactions.Count} {Plural(draftedResFactions.Count, "faction")} into Resources and {draftedSideFactions.Count} into Sideboard:";

            SetRichBulletedStatus(
                _rtbFactionStatus,
                headerText,
                [bullets],
                warnings);
            return true;
        }

        private static void DraftFactionsIntoSection(
            List<(Card Faction, List<Card> Prerequisites, int PrimaryTier, int SourceRank, int LocalRank, int TieBreaker)> orderedCandidates,
            List<Card> targetSection,
            int requestedFactions,
            int sectionCapacity,
            Dictionary<string, int> usedCountsByName,
            DraftDistributionMode distributionMode,
            DeckCycleSiteTracker siteTracker,
            bool requireAvailableCapacity,
            List<string> overlapsOut,
            List<Card> draftedFactionsOut,
            List<Card> draftedPrereqsOut,
            ref int totalCardsAdded)
        {
            if (requestedFactions <= 0 || sectionCapacity <= 0) return;

            bool CanAddCopy(Card card)
            {
                int current = usedCountsByName.GetValueOrDefault(card.Name, 0);
                int max = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                return current < max;
            }

            bool TryResolvePick(Card faction, List<Card> prerequisites, out List<Card> neededPrereqs, out int neededSlots)
            {
                neededPrereqs = [];
                neededSlots = 0;
                if (!CanAddCopy(faction)) return false;

                foreach (var prereq in prerequisites)
                {
                    bool alreadyInSection = targetSection.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, prereq.Name));
                    if (alreadyInSection) continue;
                    if (!CanAddCopy(prereq)) return false;
                    neededPrereqs.Add(prereq);
                }

                neededSlots = 1 + neededPrereqs.Count;
                if (neededSlots > sectionCapacity) return false;

                Card[] cardsToAdd = [faction, .. neededPrereqs];
                if (requireAvailableCapacity && siteTracker != null && !siteTracker.CanAddWithinCapacity(cardsToAdd))
                {
                    return false;
                }

                return true;
            }

            void CommitPick(Card faction, List<Card> neededPrereqs, int neededSlots, ref int cardsAdded)
            {
                targetSection.Add(faction);
                usedCountsByName[faction.Name] = usedCountsByName.GetValueOrDefault(faction.Name, 0) + 1;
                draftedFactionsOut.Add(faction);

                foreach (var prereq in neededPrereqs)
                {
                    targetSection.Add(prereq);
                    usedCountsByName[prereq.Name] = usedCountsByName.GetValueOrDefault(prereq.Name, 0) + 1;
                    draftedPrereqsOut.Add(prereq);
                }

                siteTracker?.Commit([faction, .. neededPrereqs], overlapsOut);
                cardsAdded += neededSlots;
            }

            if (distributionMode == DraftDistributionMode.PlaysetsFirst)
            {
                foreach (var (Faction, Prerequisites, _, _, _, _) in orderedCandidates)
                {
                    while (draftedFactionsOut.Count < requestedFactions &&
                           totalCardsAdded < sectionCapacity &&
                           TryResolvePick(Faction, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                           totalCardsAdded + neededSlots <= sectionCapacity)
                    {
                        CommitPick(Faction, neededPrereqs, neededSlots, ref totalCardsAdded);
                    }
                    if (draftedFactionsOut.Count >= requestedFactions) break;
                }
                return;
            }

            if (distributionMode == DraftDistributionMode.RandomUniform)
            {
                var strata = orderedCandidates
                    .GroupBy(x => (x.PrimaryTier, x.SourceRank, x.LocalRank))
                    .OrderBy(g => g.Key.PrimaryTier)
                    .ThenBy(g => g.Key.SourceRank)
                    .ThenBy(g => g.Key.LocalRank);

                foreach (var stratum in strata)
                {
                    var stratumList = stratum.ToList();
                    while (draftedFactionsOut.Count < requestedFactions && totalCardsAdded < sectionCapacity)
                    {
                        int remainingSlots = sectionCapacity - totalCardsAdded;
                        var available = stratumList
                            .Where(x => TryResolvePick(x.Faction, x.Prerequisites, out _, out int needed) &&
                                        needed <= remainingSlots)
                            .ToList();
                        if (available.Count == 0) break;

                        var (Faction, Prerequisites, PrimaryTier, SourceRank, LocalRank, TieBreaker) = available[Random.Shared.Next(available.Count)];
                        if (TryResolvePick(Faction, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                            totalCardsAdded + neededSlots <= sectionCapacity)
                        {
                            CommitPick(Faction, neededPrereqs, neededSlots, ref totalCardsAdded);
                        }
                        else
                        {
                            break;
                        }
                    }
                    if (draftedFactionsOut.Count >= requestedFactions) break;
                }
                return;
            }

            for (int copyTier = 0; copyTier < 3 && draftedFactionsOut.Count < requestedFactions; copyTier++)
            {
                foreach (var (Faction, Prerequisites, _, _, _, _) in orderedCandidates)
                {
                    if (draftedFactionsOut.Count >= requestedFactions) break;

                    int curCount = usedCountsByName.GetValueOrDefault(Faction.Name, 0);
                    if (curCount != copyTier) continue;

                    if (TryResolvePick(Faction, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                        totalCardsAdded + neededSlots <= sectionCapacity)
                    {
                        CommitPick(Faction, neededPrereqs, neededSlots, ref totalCardsAdded);
                    }
                }
            }
        }

        private bool RunAlliesDraft(bool silent = false)
        {
            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();

            int reqRes = (int)_numResourceAllies.Value;
            int reqSide = (int)_numSideboardAllies.Value;

            if (reqRes == 0 && reqSide == 0)
            {
                SetRichPlainStatus(_rtbAllyStatus, "No allies configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var draftedRegions = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (allSitesInDeck.Count == 0)
            {
                const string msg = "Allies requires sites/havens in the Site deck (run Regions & Sites first).";
                SetRichPlainStatus(_rtbAllyStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Allies", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var localSites = allSitesInDeck
                .Where(s =>
                    !string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.Region) && draftedRegions.Contains(s.Region.Trim())))
                .ToList();

            var outsideHavens = allSitesInDeck
                .Where(s =>
                    string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrWhiteSpace(s.Region) || !draftedRegions.Contains(s.Region.Trim())))
                .ToList();

            var allDraftedChars = _deck.Pool
                .Concat(_deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var allyGroups = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(c.Secondary, "Ally", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            var scoredCandidates = new List<(
                Card Ally,
                List<Card> Prerequisites,
                int LocalRank,
                int TieBreaker)>();

            foreach (var ally in allyGroups)
            {
                if (!MatchesCharacterRequirement(ally, allDraftedChars))
                {
                    continue;
                }

                var siteReqTags = _filterService.GetCardTagsForCategory(ally.Id, "Site Requirement");
                if (siteReqTags.Count == 0) continue;

                bool playableLocal = siteReqTags.Any(req => MatchesAnySiteRequirement(localSites, req, _filterService));
                bool playableOutside = !playableLocal && siteReqTags.Any(req => MatchesAnySiteRequirement(outsideHavens, req, _filterService));

                if (!playableLocal && !playableOutside) continue;

                var resolvedPrereqs = new List<Card>();
                if (!TryResolvePrerequisiteChain(
                    ally,
                    allCards,
                    activeSets,
                    allSitesInDeck,
                    allDraftedChars,
                    resolvedPrereqs,
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                {
                    continue;
                }

                int localRank = playableLocal ? 0 : 1;
                scoredCandidates.Add((ally, resolvedPrereqs, localRank, Random.Shared.Next()));
            }

            var orderedCandidates = scoredCandidates
                .OrderBy(x => x.LocalRank)
                .ThenBy(x => x.TieBreaker)
                .ToList();

            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in _deck.Resources.Concat(_deck.Sideboard))
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            var distributionMode = GetSelectedDraftDistributionMode();
            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);

            var draftedResAllies = new List<Card>();
            var draftedResPrereqs = new List<Card>();
            var allyOverlaps = new List<string>();
            int resCardsAdded = 0;

            DraftAlliesIntoSection(
                orderedCandidates,
                _deck.Resources,
                reqRes,
                resCapacity,
                usedCountsByName,
                distributionMode,
                siteTracker,
                requireAvailableCapacity: true,
                allyOverlaps,
                draftedResAllies,
                draftedResPrereqs,
                ref resCardsAdded);

            if (draftedResAllies.Count < reqRes)
            {
                DraftAlliesIntoSection(
                    orderedCandidates,
                    _deck.Resources,
                    reqRes,
                    resCapacity,
                    usedCountsByName,
                    distributionMode,
                    siteTracker,
                    requireAvailableCapacity: false,
                    allyOverlaps,
                    draftedResAllies,
                    draftedResPrereqs,
                    ref resCardsAdded);
            }

            var draftedSideAllies = new List<Card>();
            var draftedSidePrereqs = new List<Card>();
            int sideCardsAdded = 0;

            DraftAlliesIntoSection(
                orderedCandidates,
                _deck.Sideboard,
                reqSide,
                sideCapacity,
                usedCountsByName,
                distributionMode,
                siteTracker: null,
                requireAvailableCapacity: false,
                overlapsOut: null,
                draftedSideAllies,
                draftedSidePrereqs,
                ref sideCardsAdded);

            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged(draftedResAllies.Count > 0 ? DeckSectionType.Resources : DeckSectionType.Sideboard);
            }

            string resText = draftedResAllies.Count > 0
                ? FormatCardCountList(draftedResAllies) +
                  (draftedResPrereqs.Count > 0 ? $" (+ prereq: {FormatCardCountList(draftedResPrereqs)})" : "")
                : "(None)";

            string sideText = draftedSideAllies.Count > 0
                ? FormatCardCountList(draftedSideAllies) +
                  (draftedSidePrereqs.Count > 0 ? $" (+ prereq: {FormatCardCountList(draftedSidePrereqs)})" : "")
                : "(None)";

            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", resText),
                ("Sideboard:", sideText)
            };

            var warnings = new List<string>();
            if (draftedResAllies.Count < reqRes)
            {
                warnings.Add($"Resources Ally Shortfall: Drafted {FormatDraftedCount(draftedResAllies.Count, reqRes)} playable {Plural(reqRes, "ally", "allies")}.");
            }
            if (draftedSideAllies.Count < reqSide)
            {
                warnings.Add($"Sideboard Ally Shortfall: Drafted {FormatDraftedCount(draftedSideAllies.Count, reqSide)} playable {Plural(reqSide, "ally", "allies")}.");
            }
            warnings.AddRange(siteTracker.BuildOverlapMessages());

            SetRichBulletedStatus(
                _rtbAllyStatus,
                $"Drafted {draftedResAllies.Count} {Plural(draftedResAllies.Count, "ally", "allies")} into Resources and {draftedSideAllies.Count} into Sideboard:",
                [bullets],
                warnings);
            return true;
        }

        private static void DraftAlliesIntoSection(
            List<(Card Ally, List<Card> Prerequisites, int LocalRank, int TieBreaker)> orderedCandidates,
            List<Card> targetSection,
            int requestedAllies,
            int sectionCapacity,
            Dictionary<string, int> usedCountsByName,
            DraftDistributionMode distributionMode,
            DeckCycleSiteTracker siteTracker,
            bool requireAvailableCapacity,
            List<string> overlapsOut,
            List<Card> draftedAlliesOut,
            List<Card> draftedPrereqsOut,
            ref int totalCardsAdded)
        {
            if (requestedAllies <= 0 || sectionCapacity <= 0) return;

            bool CanAddCopy(Card card)
            {
                int current = usedCountsByName.GetValueOrDefault(card.Name, 0);
                int max = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                return current < max;
            }

            bool TryResolvePick(Card ally, List<Card> prerequisites, out List<Card> neededPrereqs, out int neededSlots)
            {
                neededPrereqs = [];
                neededSlots = 0;
                if (!CanAddCopy(ally)) return false;

                foreach (var prereq in prerequisites)
                {
                    bool alreadyInSection = targetSection.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, prereq.Name));
                    if (alreadyInSection) continue;
                    if (!CanAddCopy(prereq)) return false;
                    neededPrereqs.Add(prereq);
                }

                neededSlots = 1 + neededPrereqs.Count;
                if (neededSlots > sectionCapacity) return false;

                Card[] cardsToAdd = [ally, .. neededPrereqs];
                if (requireAvailableCapacity && siteTracker != null && !siteTracker.CanAddWithinCapacity(cardsToAdd))
                {
                    return false;
                }

                return true;
            }

            void CommitPick(Card ally, List<Card> neededPrereqs, int neededSlots, ref int cardsAdded)
            {
                targetSection.Add(ally);
                usedCountsByName[ally.Name] = usedCountsByName.GetValueOrDefault(ally.Name, 0) + 1;
                draftedAlliesOut.Add(ally);

                foreach (var prereq in neededPrereqs)
                {
                    targetSection.Add(prereq);
                    usedCountsByName[prereq.Name] = usedCountsByName.GetValueOrDefault(prereq.Name, 0) + 1;
                    draftedPrereqsOut.Add(prereq);
                }

                siteTracker?.Commit([ally, .. neededPrereqs], overlapsOut);
                cardsAdded += neededSlots;
            }

            if (distributionMode == DraftDistributionMode.PlaysetsFirst)
            {
                foreach (var (Ally, Prerequisites, _, _) in orderedCandidates)
                {
                    while (draftedAlliesOut.Count < requestedAllies &&
                           totalCardsAdded < sectionCapacity &&
                           TryResolvePick(Ally, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                           totalCardsAdded + neededSlots <= sectionCapacity)
                    {
                        CommitPick(Ally, neededPrereqs, neededSlots, ref totalCardsAdded);
                    }
                    if (draftedAlliesOut.Count >= requestedAllies) break;
                }
                return;
            }

            if (distributionMode == DraftDistributionMode.RandomUniform)
            {
                var strata = orderedCandidates
                    .GroupBy(x => x.LocalRank)
                    .OrderBy(g => g.Key);

                foreach (var stratum in strata)
                {
                    var stratumList = stratum.ToList();
                    while (draftedAlliesOut.Count < requestedAllies && totalCardsAdded < sectionCapacity)
                    {
                        int remainingSlots = sectionCapacity - totalCardsAdded;
                        var available = stratumList
                            .Where(x => TryResolvePick(x.Ally, x.Prerequisites, out _, out int needed) &&
                                        needed <= remainingSlots)
                            .ToList();
                        if (available.Count == 0) break;

                        var (Ally, Prerequisites, LocalRank, TieBreaker) = available[Random.Shared.Next(available.Count)];
                        if (TryResolvePick(Ally, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                            totalCardsAdded + neededSlots <= sectionCapacity)
                        {
                            CommitPick(Ally, neededPrereqs, neededSlots, ref totalCardsAdded);
                        }
                        else
                        {
                            break;
                        }
                    }
                    if (draftedAlliesOut.Count >= requestedAllies) break;
                }
                return;
            }

            for (int copyTier = 0; copyTier < 3 && draftedAlliesOut.Count < requestedAllies; copyTier++)
            {
                foreach (var (Ally, Prerequisites, _, _) in orderedCandidates)
                {
                    if (draftedAlliesOut.Count >= requestedAllies) break;

                    int curCount = usedCountsByName.GetValueOrDefault(Ally.Name, 0);
                    if (curCount != copyTier) continue;

                    if (TryResolvePick(Ally, Prerequisites, out var neededPrereqs, out int neededSlots) &&
                        totalCardsAdded + neededSlots <= sectionCapacity)
                    {
                        CommitPick(Ally, neededPrereqs, neededSlots, ref totalCardsAdded);
                    }
                }
            }
        }

        private bool RunRingsDraft(bool silent = false)
        {
            var (randResGold, randSideGold, randSitesGold, expGold) = ReadGoldRingTableSelections(_dgvGoldRings);
            var (randResAllow, randSideAllow, expAllow) = ReadRingTableSelections(_dgvAllowRingTest);
            var (randResDwarf, randSideDwarf, expDwarf) = ReadRingTableSelections(_dgvDwarvenRings);
            var (randResMagic, randSideMagic, expMagic) = ReadRingTableSelections(_dgvMagicRings);
            var (reqResAid, reqSideAid) = ReadRingAnchorSelection(_dgvRingAnchors, "AidRingTest");
            var (reqResOne, reqSideOne) = ReadRingAnchorSelection(_dgvRingAnchors, "TheOneRing");
            var (reqResLesser, reqSideLesser) = ReadRingAnchorSelection(_dgvRingAnchors, "LesserRing");
            int reqResGold = randResGold + expGold.Sum(x => x.Play);
            int reqSideGold = randSideGold + expGold.Sum(x => x.Side);
            int reqResAllow = randResAllow + expAllow.Sum(x => x.Play);
            int reqSideAllow = randSideAllow + expAllow.Sum(x => x.Side);
            int reqResDwarf = randResDwarf + expDwarf.Sum(x => x.Play);
            int reqSideDwarf = randSideDwarf + expDwarf.Sum(x => x.Side);
            int reqResMagic = randResMagic + expMagic.Sum(x => x.Play);
            int reqSideMagic = randSideMagic + expMagic.Sum(x => x.Side);
            int totalRequested =
                reqResGold + reqSideGold +
                reqResAllow + reqSideAllow +
                reqResAid + reqSideAid +
                reqResOne + reqSideOne +
                reqResDwarf + reqSideDwarf +
                reqResMagic + reqSideMagic +
                reqResLesser + reqSideLesser;
            if (totalRequested == 0)
            {
                SetRichPlainStatus(_rtbRingsStatus, "No ring cards configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }
            var (_, _, preValidationErrors) = GetRingsValidationSummary();
            if (preValidationErrors.Count > 0)
            {
                SetRichPlainStatus(_rtbRingsStatus, string.Join("\n", preValidationErrors), Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, string.Join("\n", preValidationErrors), "Rings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }
            var distributionMode = GetSelectedDraftDistributionMode();
            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var goldRingSites = allSitesInDeck
                .Where(s => string.Equals(s.GoldRing, "yes", StringComparison.OrdinalIgnoreCase))
                .ToList();
            bool hasGoldRingSite = goldRingSites.Count > 0;
            bool needsGoldRingSite =
                reqResGold + reqSideGold +
                reqResAllow + reqSideAllow +
                reqResOne + reqSideOne +
                reqResDwarf + reqSideDwarf +
                reqResMagic + reqSideMagic +
                reqResLesser + reqSideLesser > 0;
            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();
            var draftedRegionNames = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);
            var draftedRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in _deck.Sites.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        draftedRegionTypes.Add(rt.Trim());
                    }
                }
            }
            var allDraftedChars = _deck.Pool
                .Concat(_deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            var allDeckNonSiteCards = _deck.Pool
                .Concat(_deck.Resources)
                .Concat(_deck.Sideboard)
                .ToList();
            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allDeckNonSiteCards)
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }
            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);
            string DiagnoseRingGuardFailure(Card card, bool enforceTargetSpecies, bool checkStandardItemSiteFlags)
            {
                if (!IsHeroPlayableAlignment(card.Alignment)) return "not Hero-playable";
                if (!MatchesItemRegionRequirement(card, draftedRegionNames, draftedRegionTypes))
                {
                    var rr = _filterService.GetCardTagsForCategory(card.Id, "Region Requirement");
                    return $"requires Region ({string.Join("; ", rr)})";
                }
                var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                if (siteReqs.Count > 0)
                {
                    if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService)))
                    {
                        return $"requires Site ({string.Join("; ", siteReqs)})";
                    }
                }
                else if (checkStandardItemSiteFlags && !MatchesItemSitePlayability(card, allSitesInDeck))
                {
                    return $"no playable site in Sites for {card.Secondary}";
                }
                if (!MatchesCharacterRequirement(card, allDraftedChars))
                {
                    var cr = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                    return $"requires Character ({string.Join("; ", cr)})";
                }
                if (!SatisfiesExistingPrerequisites(card, allDeckNonSiteCards))
                {
                    var pr = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                    return $"missing Prerequisite ({string.Join(" | ", pr)})";
                }
                if (!MatchesSkillRequirement(card, allDraftedChars))
                {
                    var sr = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
                    return $"requires Skill ({string.Join("; ", sr)})";
                }
                if (enforceTargetSpecies && !MatchesItemTargetSpecies(card, allDraftedChars))
                {
                    var ts = _filterService.GetCardTagsForCategory(card.Id, "Target Species");
                    return $"requires Target Species ({string.Join("; ", ts)})";
                }
                return null;
            }
            bool PassesRingCardGuards(Card card, bool enforceTargetSpecies, bool checkStandardItemSiteFlags) =>
                DiagnoseRingGuardFailure(card, enforceTargetSpecies, checkStandardItemSiteFlags) == null;
            var heroDistinctPool = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();
            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);
            var warnings = new List<string>();
            var innateResAllow = _deck.Resources.Where(c => HasSpecialAbility(c, "Gold Ring: Allow Test")).ToList();
            var innateSideAllow = _deck.Sideboard.Where(c => HasSpecialAbility(c, "Gold Ring: Allow Test")).ToList();
            int resAllowInnateEffective = CountEffectiveSpecialAbility(innateResAllow);
            int sideAllowInnateEffective = CountEffectiveSpecialAbility(innateSideAllow);
            var innateResAid = _deck.Resources.Where(c => HasSpecialAbility(c, "Gold Ring: Aid Test")).ToList();
            var innateSideAid = _deck.Sideboard.Where(c => HasSpecialAbility(c, "Gold Ring: Aid Test")).ToList();
            int resAidInnateEffective = CountEffectiveSpecialAbility(innateResAid);
            int sideAidInnateEffective = CountEffectiveSpecialAbility(innateSideAid);
            List<Card> DraftExplicitPicks(
                List<(Card Card, int Play, int Side)> picks,
                bool isPlaySection,
                List<Card> targetSection,
                ref int remainingCap,
                bool enforceTargetSpecies,
                bool checkStdItemSiteFlags,
                bool useSiteTracker)
            {
                var drafted = new List<Card>();
                foreach (var (card, playReq, sideReq) in picks)
                {
                    int req = isPlaySection ? playReq : sideReq;
                    if (req <= 0) continue;
                    string guardError = DiagnoseRingGuardFailure(card, enforceTargetSpecies, checkStdItemSiteFlags && IsStandardTierItem(card));
                    if (guardError != null)
                    {
                        warnings.Add($"{card.Name} ({(isPlaySection ? "Resources" : "Sideboard")}) skipped: {guardError}.");
                        continue;
                    }
                    int added = 0;
                    if (useSiteTracker && isPlaySection)
                    {
                        var pass1 = DraftItemsIntoSection([card], targetSection, req, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst, null, siteTracker, requireAvailableCapacity: true);
                        drafted.AddRange(pass1);
                        added += pass1.Count;
                        remainingCap -= pass1.Count;
                        if (added < req && remainingCap > 0)
                        {
                            var pass2 = DraftItemsIntoSection([card], targetSection, req - added, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst, null, siteTracker, requireAvailableCapacity: false);
                            drafted.AddRange(pass2);
                            added += pass2.Count;
                            remainingCap -= pass2.Count;
                        }
                    }
                    else
                    {
                        var chunk = DraftItemsIntoSection([card], targetSection, req, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst);
                        drafted.AddRange(chunk);
                        added += chunk.Count;
                        remainingCap -= chunk.Count;
                    }
                    if (added < req)
                    {
                        warnings.Add($"{card.Name} ({(isPlaySection ? "Resources" : "Sideboard")}): drafted {added} of {req} requested.");
                    }
                }
                return drafted;
            }
            List<Card> DraftGoldRingExplicitPicks(bool isPlaySection, List<Card> targetSection, ref int remainingCap)
            {
                var drafted = new List<Card>();
                foreach (var (card, playReq, sideReq, sitesReq) in expGold)
                {
                    int req = isPlaySection ? playReq : sideReq;
                    if (req <= 0) continue;
                    string guardError = DiagnoseRingGuardFailure(card, true, false);
                    if (guardError != null)
                    {
                        warnings.Add($"{card.Name} ({(isPlaySection ? "Resources" : "Sideboard")}) skipped: {guardError}.");
                        continue;
                    }
                    int added = 0;
                    if (isPlaySection)
                    {
                        int tapBudget = Math.Min(req, sitesReq);
                        if (tapBudget > 0 && remainingCap > 0)
                        {
                            var pass1 = DraftItemsIntoSection([card], targetSection, tapBudget, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst, null, siteTracker, requireAvailableCapacity: true);
                            drafted.AddRange(pass1);
                            added += pass1.Count;
                            remainingCap -= pass1.Count;
                            if (added < tapBudget && remainingCap > 0)
                            {
                                var pass2 = DraftItemsIntoSection([card], targetSection, tapBudget - added, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst, null, siteTracker, requireAvailableCapacity: false);
                                drafted.AddRange(pass2);
                                added += pass2.Count;
                                remainingCap -= pass2.Count;
                            }
                        }
                        if (added < req && remainingCap > 0)
                        {
                            var extraDrawCopies = DraftItemsIntoSection([card], targetSection, req - added, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst);
                            drafted.AddRange(extraDrawCopies);
                            added += extraDrawCopies.Count;
                            remainingCap -= extraDrawCopies.Count;
                        }
                    }
                    else
                    {
                        var chunk = DraftItemsIntoSection([card], targetSection, req, remainingCap, usedCountsByName, DraftDistributionMode.PlaysetsFirst);
                        drafted.AddRange(chunk);
                        added += chunk.Count;
                        remainingCap -= chunk.Count;
                    }
                    if (added < req)
                    {
                        warnings.Add($"{card.Name} ({(isPlaySection ? "Resources" : "Sideboard")}): drafted {added} of {req} requested.");
                    }
                }
                return drafted;
            }
            List<Card> DraftRandomPicks(
                List<Card> candidates,
                int randomReq,
                bool isPlaySection,
                List<Card> targetSection,
                ref int remainingCap,
                bool useSiteTracker,
                Func<Card, bool> priFunc = null)
            {
                if (randomReq <= 0 || remainingCap <= 0 || candidates.Count == 0) return [];
                if (useSiteTracker && isPlaySection)
                {
                    var pass1 = DraftItemsIntoSection(candidates, targetSection, randomReq, remainingCap, usedCountsByName, distributionMode, priFunc, siteTracker, requireAvailableCapacity: true);
                    remainingCap -= pass1.Count;
                    if (pass1.Count < randomReq && remainingCap > 0)
                    {
                        var pass2 = DraftItemsIntoSection(candidates, targetSection, randomReq - pass1.Count, remainingCap, usedCountsByName, distributionMode, priFunc, siteTracker, requireAvailableCapacity: false);
                        pass1.AddRange(pass2);
                        remainingCap -= pass2.Count;
                    }
                    return pass1;
                }
                var chunk = DraftItemsIntoSection(candidates, targetSection, randomReq, remainingCap, usedCountsByName, distributionMode, priFunc);
                remainingCap -= chunk.Count;
                return chunk;
            }
            List<Card> draftedResGold = [], draftedSideGold = [];
            List<Card> draftedResAllow = [], draftedSideAllow = [];
            List<Card> draftedResAid = [], draftedSideAid = [];
            List<Card> draftedResOne = [], draftedSideOne = [];
            List<Card> draftedResDwarf = [], draftedSideDwarf = [];
            List<Card> draftedResMagic = [], draftedSideMagic = [];
            List<Card> draftedResLesser = [], draftedSideLesser = [];
            if (hasGoldRingSite)
            {
                // 1. Gold Rings (explicit picks + (Random) using Draft Variety; only up to Sites copies reserve site taps)
                var goldCandidates = heroDistinctPool
                    .Where(c =>
                        string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) &&
                        PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: false))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();
                draftedResGold.AddRange(DraftGoldRingExplicitPicks(true, _deck.Resources, ref resCapacity));
                int randTapBudget = Math.Min(randResGold, randSitesGold);
                if (randTapBudget > 0)
                {
                    draftedResGold.AddRange(DraftRandomPicks(goldCandidates, randTapBudget, true, _deck.Resources, ref resCapacity, useSiteTracker: true));
                }
                int randExtraDraw = randResGold - randTapBudget;
                if (randExtraDraw > 0)
                {
                    draftedResGold.AddRange(DraftRandomPicks(goldCandidates, randExtraDraw, true, _deck.Resources, ref resCapacity, useSiteTracker: false));
                }
                draftedSideGold.AddRange(DraftGoldRingExplicitPicks(false, _deck.Sideboard, ref sideCapacity));
                draftedSideGold.AddRange(DraftRandomPicks(goldCandidates, randSideGold, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false));
                // 2. Allow Ring Test (explicit picks + (Random))
                var baseAllowCandidates = heroDistinctPool
                    .Where(c =>
                        HasSpecialAbility(c, "Gold Ring: Allow Test") &&
                        PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: IsStandardTierItem(c)))
                    .ToList();
                List<Card> OrderAllowForSection(int oneCount, int otherTestedCount) =>
                    [.. baseAllowCandidates
                        .Where(c => !(oneCount > 0 && otherTestedCount == 0 && HasSpecialAbility(c, "Gold Ring: Exclude One Ring")))
                        .OrderBy(c => oneCount > 0 && HasSpecialAbility(c, "Gold Ring: Exclude One Ring") ? 1 : 0)
                        .ThenBy(_ => Random.Shared.Next())];
                bool IsNonExcludedAllow(Card c) => !HasSpecialAbility(c, "Gold Ring: Exclude One Ring");
                draftedResAllow.AddRange(DraftExplicitPicks(expAllow, true, _deck.Resources, ref resCapacity, enforceTargetSpecies: true, checkStdItemSiteFlags: true, useSiteTracker: false));
                var resAllowPool = OrderAllowForSection(reqResOne, reqResDwarf + reqResMagic + reqResLesser);
                draftedResAllow.AddRange(DraftRandomPicks(resAllowPool, randResAllow, true, _deck.Resources, ref resCapacity, useSiteTracker: false, priFunc: reqResOne > 0 ? IsNonExcludedAllow : null));
                draftedSideAllow.AddRange(DraftExplicitPicks(expAllow, false, _deck.Sideboard, ref sideCapacity, enforceTargetSpecies: true, checkStdItemSiteFlags: true, useSiteTracker: false));
                var sideAllowPool = OrderAllowForSection(reqSideOne, reqSideDwarf + reqSideMagic + reqSideLesser);
                draftedSideAllow.AddRange(DraftRandomPicks(sideAllowPool, randSideAllow, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false, priFunc: reqSideOne > 0 ? IsNonExcludedAllow : null));
            }
            // 3. Aid Ring Test (e.g. Scroll of Isildur — playable at GreaterItem/Scroll sites even without GoldRing site)
            var aidCandidates = heroDistinctPool
                .Where(c =>
                    HasSpecialAbility(c, "Gold Ring: Aid Test") &&
                    PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: IsStandardTierItem(c)))
                .OrderBy(_ => Random.Shared.Next())
                .ToList();
            int neededResAid = Math.Max(0, reqResAid - resAidInnateEffective);
            int neededSideAid = Math.Max(0, reqSideAid - sideAidInnateEffective);
            draftedResAid = DraftRandomPicks(aidCandidates, neededResAid, true, _deck.Resources, ref resCapacity, useSiteTracker: true);
            draftedSideAid = DraftRandomPicks(aidCandidates, neededSideAid, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false);
            if (hasGoldRingSite)
            {
                // 4. Tested Rings: The One Ring, Dwarven Rings, Magic Rings, Lesser Ring
                var oneCandidates = heroDistinctPool
                    .Where(c => IsOneRingCard(c) && PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: false))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();
                draftedResOne = DraftRandomPicks(oneCandidates, reqResOne, true, _deck.Resources, ref resCapacity, useSiteTracker: false);
                draftedSideOne = DraftRandomPicks(oneCandidates, reqSideOne, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false);
                // Dwarven Rings: playable by any character (do not enforce Target Species: Dwarf)
                var dwarfCandidates = heroDistinctPool
                    .Where(c => IsDwarvenRingCard(c) && PassesRingCardGuards(c, enforceTargetSpecies: false, checkStandardItemSiteFlags: false))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();
                draftedResDwarf.AddRange(DraftExplicitPicks(expDwarf, true, _deck.Resources, ref resCapacity, enforceTargetSpecies: false, checkStdItemSiteFlags: false, useSiteTracker: false));
                draftedResDwarf.AddRange(DraftRandomPicks(dwarfCandidates, randResDwarf, true, _deck.Resources, ref resCapacity, useSiteTracker: false));
                draftedSideDwarf.AddRange(DraftExplicitPicks(expDwarf, false, _deck.Sideboard, ref sideCapacity, enforceTargetSpecies: false, checkStdItemSiteFlags: false, useSiteTracker: false));
                draftedSideDwarf.AddRange(DraftRandomPicks(dwarfCandidates, randSideDwarf, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false));
                var magicCandidates = heroDistinctPool
                    .Where(c => IsMagicRingCard(c) && PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: false))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();
                draftedResMagic.AddRange(DraftExplicitPicks(expMagic, true, _deck.Resources, ref resCapacity, enforceTargetSpecies: true, checkStdItemSiteFlags: false, useSiteTracker: false));
                draftedResMagic.AddRange(DraftRandomPicks(magicCandidates, randResMagic, true, _deck.Resources, ref resCapacity, useSiteTracker: false));
                draftedSideMagic.AddRange(DraftExplicitPicks(expMagic, false, _deck.Sideboard, ref sideCapacity, enforceTargetSpecies: true, checkStdItemSiteFlags: false, useSiteTracker: false));
                draftedSideMagic.AddRange(DraftRandomPicks(magicCandidates, randSideMagic, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false));
                var lesserCandidates = heroDistinctPool
                    .Where(c => IsLesserRingCard(c) && PassesRingCardGuards(c, enforceTargetSpecies: true, checkStandardItemSiteFlags: false))
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();
                draftedResLesser = DraftRandomPicks(lesserCandidates, reqResLesser, true, _deck.Resources, ref resCapacity, useSiteTracker: false);
                draftedSideLesser = DraftRandomPicks(lesserCandidates, reqSideLesser, false, _deck.Sideboard, ref sideCapacity, useSiteTracker: false);
            }
            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged(DeckSectionType.Resources);
            }
            var resAll = draftedResGold.Concat(draftedResAllow).Concat(draftedResAid)
                .Concat(draftedResOne).Concat(draftedResDwarf).Concat(draftedResMagic).Concat(draftedResLesser)
                .ToList();
            var sideAll = draftedSideGold.Concat(draftedSideAllow).Concat(draftedSideAid)
                .Concat(draftedSideOne).Concat(draftedSideDwarf).Concat(draftedSideMagic).Concat(draftedSideLesser)
                .ToList();
            string resText = resAll.Count > 0 ? FormatCardCountList(resAll) : "(None)";
            string sideText = sideAll.Count > 0 ? FormatCardCountList(sideAll) : "(None)";
            var innateNotes = new List<string>();
            if (innateResAllow.Count > 0) innateNotes.Add($"Resources Allow Test: {FormatInnateAbilitySummary(innateResAllow, resAllowInnateEffective)}");
            if (innateSideAllow.Count > 0) innateNotes.Add($"Sideboard Allow Test: {FormatInnateAbilitySummary(innateSideAllow, sideAllowInnateEffective)}");
            if (innateResAid.Count > 0) innateNotes.Add($"Resources Aid Test: {FormatInnateAbilitySummary(innateResAid, resAidInnateEffective)}");
            if (innateSideAid.Count > 0) innateNotes.Add($"Sideboard Aid Test: {FormatInnateAbilitySummary(innateSideAid, sideAidInnateEffective)}");
            string goldSiteNames = goldRingSites.Count > 0
                ? string.Join(", ", goldRingSites.Select(s => s.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort()))
                : "(None)";
            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", resText),
                ("Sideboard:", sideText),
                ($"GoldRing-playable sites ({goldRingSites.Count}):", goldSiteNames)
            };
            if (innateNotes.Count > 0)
            {
                bullets.Add(("Already in deck from earlier steps:", string.Join(" | ", innateNotes)));
            }
            void CheckShortfall(string label, int actual, int requested)
            {
                if (actual < requested)
                {
                    string countText = actual == 0 ? $"0 of {requested}" : $"Only {actual} of {requested}";
                    warnings.Add($"{label} Shortfall: {countText} met.");
                }
            }
            if (!hasGoldRingSite && needsGoldRingSite)
            {
                warnings.Add("0 GoldRing-playable sites exist in the drafted Site deck; skipped Gold Rings, Ring Tests & Tested Rings (widen Seed Region / Region Count or enable Ruins & Lairs).");
            }
            else
            {
                CheckShortfall("Resources Gold Rings", draftedResGold.Count, reqResGold);
                CheckShortfall("Sideboard Gold Rings", draftedSideGold.Count, reqSideGold);
                CheckShortfall("Resources Allow Ring Test", draftedResAllow.Count, reqResAllow);
                CheckShortfall("Sideboard Allow Ring Test", draftedSideAllow.Count, reqSideAllow);
                CheckShortfall("Resources The One Ring", draftedResOne.Count, reqResOne);
                CheckShortfall("Sideboard The One Ring", draftedSideOne.Count, reqSideOne);
                CheckShortfall("Resources Dwarven Rings", draftedResDwarf.Count, reqResDwarf);
                CheckShortfall("Sideboard Dwarven Rings", draftedSideDwarf.Count, reqSideDwarf);
                CheckShortfall("Resources Magic Rings", draftedResMagic.Count, reqResMagic);
                CheckShortfall("Sideboard Magic Rings", draftedSideMagic.Count, reqSideMagic);
                CheckShortfall("Resources Lesser Rings", draftedResLesser.Count, reqResLesser);
                CheckShortfall("Sideboard Lesser Rings", draftedSideLesser.Count, reqSideLesser);
            }
            CheckShortfall("Resources Aid Ring Test", resAidInnateEffective + draftedResAid.Count, reqResAid);
            CheckShortfall("Sideboard Aid Ring Test", sideAidInnateEffective + draftedSideAid.Count, reqSideAid);
            int totalTestedRingsInDeck =
                draftedResOne.Count + draftedSideOne.Count +
                draftedResDwarf.Count + draftedSideDwarf.Count +
                draftedResMagic.Count + draftedSideMagic.Count +
                draftedResLesser.Count + draftedSideLesser.Count;
            if (totalTestedRingsInDeck > 0)
            {
                int totalGoldInDeck = draftedResGold.Count + draftedSideGold.Count;
                if (totalGoldInDeck == 0)
                {
                    warnings.Add("Tested Rings drafted with 0 Gold Rings in deck (cannot enter play without testing a Gold Ring).");
                }
                var allAllowInDeck = innateResAllow.Concat(innateSideAllow).Concat(draftedResAllow).Concat(draftedSideAllow).ToList();
                if (allAllowInDeck.Count == 0)
                {
                    warnings.Add("Tested Rings drafted with 0 Allow Ring Test cards (including Gandalf) in deck.");
                }
                else if (draftedResOne.Count + draftedSideOne.Count > 0 &&
                         allAllowInDeck.All(c => HasSpecialAbility(c, "Gold Ring: Exclude One Ring")))
                {
                    warnings.Add("The One Ring cannot be brought into play by Ringlore (Gold Ring: Exclude One Ring); add Test of Form/Lore, Wizard's Test, or Gandalf.");
                }
            }
            warnings.AddRange(siteTracker.BuildOverlapMessages());
            SetRichBulletedStatus(
                _rtbRingsStatus,
                $"Drafted {resAll.Count} {Plural(resAll.Count, "ring card")} into Resources and {sideAll.Count} into Sideboard:",
                [bullets],
                warnings);
            return true;
        }

        private bool RunPalantiriDraft(bool silent = false)
        {
            int reqResPal = (int)_numResPalantiri.Value;
            int reqSidePal = (int)_numSidePalantiri.Value;
            int reqResAllow = (int)_numResAllowPalantirUse.Value;
            int reqSideAllow = (int)_numSideAllowPalantirUse.Value;

            int totalRequested = reqResPal + reqSidePal + reqResAllow + reqSideAllow;
            if (totalRequested == 0)
            {
                SetRichPlainStatus(_rtbPalantiriStatus, "No Palantír cards configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var checkedPalantirRoles = GetCheckedGridTags(_dgvPalantirRoles);
            var prioritizedPalantirRoles = GetPrioritizedGridTags(_dgvPalantirRoles);
            var distributionMode = GetSelectedDraftDistributionMode();
            if (reqResPal + reqSidePal > 0 && HasAnyGridRows(_dgvPalantirRoles) && checkedPalantirRoles.Count == 0)
            {
                const string msg = "Please select at least one Use Role under Role on the Palantíri tab.";
                SetRichPlainStatus(_rtbPalantiriStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Palantíri", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var draftedRegionNames = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var draftedRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in _deck.Sites.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        draftedRegionTypes.Add(rt.Trim());
                    }
                }
            }

            var allDraftedChars = _deck.Pool
                .Concat(_deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var allDeckNonSiteCards = _deck.Pool
                .Concat(_deck.Resources)
                .Concat(_deck.Sideboard)
                .ToList();

            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allDeckNonSiteCards)
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            bool MatchesPalantirSitePlayability(Card palantirItem)
            {
                var siteReqs = _filterService.GetCardTagsForCategory(palantirItem.Id, "Site Requirement");
                if (siteReqs.Count > 0)
                {
                    return siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService));
                }

                bool needsHoard = string.Equals(palantirItem.Hoard, "yes", StringComparison.OrdinalIgnoreCase);
                return allSitesInDeck.Any(site =>
                {
                    if (needsHoard && !string.Equals(site.Hoard, "yes", StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    return string.Equals(site.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(site.Palantiri, "yes", StringComparison.OrdinalIgnoreCase);
                });
            }

            bool PassesPalantirCardGuards(Card card, bool enforceRoleFocus, bool isPalantirItem)
            {
                if (!IsHeroPlayableAlignment(card.Alignment)) return false;

                if (enforceRoleFocus)
                {
                    var roleTags = _filterService.GetCardTagsForCategory(card.Id, "Role");
                    if (roleTags.Count > 0 && !roleTags.Any(r => checkedPalantirRoles.Contains(r)))
                    {
                        return false;
                    }
                }

                if (!MatchesItemRegionRequirement(card, draftedRegionNames, draftedRegionTypes)) return false;

                if (isPalantirItem)
                {
                    if (!MatchesPalantirSitePlayability(card)) return false;
                }
                else
                {
                    var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                    if (siteReqs.Count > 0)
                    {
                        if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService)))
                        {
                            return false;
                        }
                    }
                }

                if (!MatchesCharacterRequirement(card, allDraftedChars)) return false;

                if (!SatisfiesExistingPrerequisites(card, allDeckNonSiteCards)) return false;

                if (!MatchesSkillRequirement(card, allDraftedChars)) return false;

                if (!MatchesItemTargetSpecies(card, allDraftedChars)) return false;

                return true;
            }

            var heroDistinctPool = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            // 1. Draft Palantíri Items (Resources Pass 1 within site capacity -> Pass 2 fallback -> Sideboard)
            var palantirCandidates = heroDistinctPool
                .Where(c =>
                    IsPalantirItem(c) &&
                    PassesPalantirCardGuards(c, enforceRoleFocus: true, isPalantirItem: true))
                .OrderBy(_ => Random.Shared.Next())
                .ToList();

            bool IsPriPalantir(Card c) =>
                prioritizedPalantirRoles.Count > 0 &&
                _filterService.GetCardTagsForCategory(c.Id, "Role").Any(r => prioritizedPalantirRoles.Contains(r));

            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);
            var palantirOverlaps = new List<string>();

            var draftedResPal = DraftItemsIntoSection(palantirCandidates, _deck.Resources, reqResPal, resCapacity, usedCountsByName, distributionMode, IsPriPalantir, siteTracker, requireAvailableCapacity: true, palantirOverlaps);
            resCapacity -= draftedResPal.Count;
            if (draftedResPal.Count < reqResPal && resCapacity > 0)
            {
                var extraPal = DraftItemsIntoSection(palantirCandidates, _deck.Resources, reqResPal - draftedResPal.Count, resCapacity, usedCountsByName, distributionMode, IsPriPalantir, siteTracker, requireAvailableCapacity: false, palantirOverlaps);
                draftedResPal.AddRange(extraPal);
                resCapacity -= extraPal.Count;
            }

            var draftedSidePal = DraftItemsIntoSection(palantirCandidates, _deck.Sideboard, reqSidePal, sideCapacity, usedCountsByName, distributionMode, IsPriPalantir);
            sideCapacity -= draftedSidePal.Count;

            // 2. Allow Palantír Use (counts Unique Saruman once per distinct title before drafting Align/Use Palantír)
            var innateResAllow = _deck.Resources.Where(c => HasSpecialAbility(c, "Palantír: Allow Use")).ToList();
            var innateSideAllow = _deck.Sideboard.Where(c => HasSpecialAbility(c, "Palantír: Allow Use")).ToList();
            int resAllowEffective = CountEffectiveSpecialAbility(innateResAllow);
            int sideAllowEffective = CountEffectiveSpecialAbility(innateSideAllow);
            int neededResAllow = Math.Max(0, reqResAllow - resAllowEffective);
            int neededSideAllow = Math.Max(0, reqSideAllow - sideAllowEffective);

            var allowCandidates = heroDistinctPool
                .Where(c =>
                    HasSpecialAbility(c, "Palantír: Allow Use") &&
                    PassesPalantirCardGuards(c, enforceRoleFocus: false, isPalantirItem: false))
                .OrderBy(_ => Random.Shared.Next())
                .ToList();

            var draftedResAllow = DraftItemsIntoSection(allowCandidates, _deck.Resources, neededResAllow, resCapacity, usedCountsByName, distributionMode);
            resCapacity -= draftedResAllow.Count;
            var draftedSideAllow = DraftItemsIntoSection(allowCandidates, _deck.Sideboard, neededSideAllow, sideCapacity, usedCountsByName, distributionMode);

            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged(DeckSectionType.Resources);
            }

            // 3. Discover playable sites in _deck.Sites (GreaterItem / Palantiri flags or Palantír Site Requirements)
            var siteSpecificTargets = heroDistinctPool
                .Where(IsPalantirItem)
                .SelectMany(p => _filterService.GetCardTagsForCategory(p.Id, "Site Requirement"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var palantirSites = allSitesInDeck
                .Where(site =>
                    string.Equals(site.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(site.Palantiri, "yes", StringComparison.OrdinalIgnoreCase) ||
                    siteSpecificTargets.Any(req => MatchesAnySiteRequirement([site], req, _filterService)))
                .ToList();

            // 4. Status & Shortfall Reporting
            var resAll = draftedResPal.Concat(draftedResAllow).ToList();
            var sideAll = draftedSidePal.Concat(draftedSideAllow).ToList();

            string resText = resAll.Count > 0 ? FormatCardCountList(resAll) : "(None)";
            string sideText = sideAll.Count > 0 ? FormatCardCountList(sideAll) : "(None)";
            string palSiteNames = palantirSites.Count > 0
                ? string.Join(", ", palantirSites.Select(s => s.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort()))
                : "(None)";

            var innateNotes = new List<string>();
            if (innateResAllow.Count > 0) innateNotes.Add($"Resources Allow Use: {FormatInnateAbilitySummary(innateResAllow, resAllowEffective)}");
            if (innateSideAllow.Count > 0) innateNotes.Add($"Sideboard Allow Use: {FormatInnateAbilitySummary(innateSideAllow, sideAllowEffective)}");

            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", resText),
                ("Sideboard:", sideText),
                ($"Palantír-playable sites ({palantirSites.Count}):", palSiteNames)
            };

            if (innateNotes.Count > 0)
            {
                bullets.Add(("Already in deck from earlier tabs:", string.Join(" | ", innateNotes)));
            }

            bool hasSage = allDraftedChars.Any(c => CardFilterService.MatchesCardnumCriterion(c, "Skill", "Sage"));
            var warnings = new List<string>();

            if (draftedResPal.Count < reqResPal)
            {
                string resPalCountText = draftedResPal.Count == 0 ? $"0 of {reqResPal}" : $"Only {draftedResPal.Count} of {reqResPal}";
                warnings.Add($"Resources Palantíri Shortfall: {resPalCountText} playable Palantír {Plural(reqResPal, "item")} drafted.");
            }
            if (draftedSidePal.Count < reqSidePal)
            {
                string sidePalCountText = draftedSidePal.Count == 0 ? $"0 of {reqSidePal}" : $"Only {draftedSidePal.Count} of {reqSidePal}";
                warnings.Add($"Sideboard Palantíri Shortfall: {sidePalCountText} playable Palantír {Plural(reqSidePal, "item")} drafted.");
            }
            int totalResAllow = resAllowEffective + draftedResAllow.Count;
            if (totalResAllow < reqResAllow)
            {
                string extra = !hasSage ? " (requires a Sage or Saruman)" : string.Empty;
                string allowCountText = totalResAllow == 0 ? $"0 of {reqResAllow}" : $"Only {totalResAllow} of {reqResAllow}";
                warnings.Add($"Resources Allow Palantír Use Shortfall: {allowCountText} met{extra}.");
            }
            int totalSideAllow = sideAllowEffective + draftedSideAllow.Count;
            if (totalSideAllow < reqSideAllow)
            {
                string extra = !hasSage ? " (requires a Sage or Saruman)" : string.Empty;
                string allowCountText = totalSideAllow == 0 ? $"0 of {reqSideAllow}" : $"Only {totalSideAllow} of {reqSideAllow}";
                warnings.Add($"Sideboard Allow Palantír Use Shortfall: {allowCountText} met{extra}.");
            }
            warnings.AddRange(siteTracker.BuildOverlapMessages());

            SetRichBulletedStatus(
                _rtbPalantiriStatus,
                $"Drafted {resAll.Count} {Plural(resAll.Count, "Palantír card")} into Resources and {sideAll.Count} into Sideboard:",
                [bullets],
                warnings);
            return true;
        }

        private bool RunItemsDraft(bool silent = false)
        {
            int reqPoolMinor = (int)_numPoolMinorItems.Value;
            int reqResMinor = (int)_numResourceMinorItems.Value;
            int reqSideMinor = (int)_numSideboardMinorItems.Value;
            int reqResMajor = (int)_numResourceMajorItems.Value;
            int reqSideMajor = (int)_numSideboardMajorItems.Value;
            int reqResGreater = (int)_numResourceGreaterItems.Value;
            int reqSideGreater = (int)_numSideboardGreaterItems.Value;
            int reqResSpecial = (int)_numResourceSpecialItems.Value;
            int reqSideSpecial = (int)_numSideboardSpecialItems.Value;

            int totalRequested = reqPoolMinor + reqResMinor + reqSideMinor +
                                 reqResMajor + reqSideMajor +
                                 reqResGreater + reqSideGreater +
                                 reqResSpecial + reqSideSpecial;

            if (totalRequested == 0)
            {
                SetRichPlainStatus(_rtbItemStatus, "No items configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var checkedRoles = GetCheckedGridTags(_dgvItemRoles);
            var prioritizedRoles = GetPrioritizedGridTags(_dgvItemRoles);
            var distributionMode = GetSelectedDraftDistributionMode();
            if (HasAnyGridRows(_dgvItemRoles) && checkedRoles.Count == 0)
            {
                const string msg = "Please select at least one Use Role under Role on the Items tab.";
                SetRichPlainStatus(_rtbItemStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Items", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var draftedRegionNames = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var draftedRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in _deck.Sites.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        draftedRegionTypes.Add(rt.Trim());
                    }
                }
            }

            var poolChars = _deck.Pool
                .Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var allDraftedChars = poolChars
                .Concat(_deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var allDeckNonSiteCards = _deck.Pool
                .Concat(_deck.Resources)
                .Concat(_deck.Sideboard)
                .ToList();

            // Build base item pool (grouped by Name, preferring Hero alignment), excluding Rings & Palantíri
            var candidateItems = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    IsEligibleBaseItem(c))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            bool PassesNonSiteGuards(Card item)
            {
                var roleTags = _filterService.GetCardTagsForCategory(item.Id, "Role");
                if (roleTags.Count == 0 || !roleTags.Any(r => checkedRoles.Contains(r)))
                {
                    return false;
                }

                if (!MatchesItemRegionRequirement(item, draftedRegionNames, draftedRegionTypes))
                {
                    return false;
                }

                if (!MatchesCharacterRequirement(item, allDraftedChars))
                {
                    return false;
                }

                if (!SatisfiesExistingPrerequisites(item, allDeckNonSiteCards))
                {
                    return false;
                }

                if (!MatchesSkillRequirement(item, allDraftedChars))
                {
                    return false;
                }

                if (!MatchesItemTargetSpecies(item, allDraftedChars))
                {
                    return false;
                }

                return true;
            }

            List<Card> GetTierCandidates(string secondaryType, bool checkSites) =>
                [.. candidateItems
                    .Where(item =>
                        string.Equals(item.Secondary, secondaryType, StringComparison.OrdinalIgnoreCase) &&
                        PassesNonSiteGuards(item) &&
                        (!checkSites || MatchesItemSitePlayability(item, allSitesInDeck)))
                    .OrderBy(_ => Random.Shared.Next())];

            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allDeckNonSiteCards)
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            bool IsPriItem(Card c) =>
                prioritizedRoles.Count > 0 &&
                _filterService.GetCardTagsForCategory(c.Id, "Role").Any(r => prioritizedRoles.Contains(r));

            bool tailorToDeck = _chkTailorHazardsToCurrentDeck.Checked;
            bool hasOrPlannedGatesOfMorning = _deck.Resources.Concat(_deck.Sideboard)
                .Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, "Gates of Morning"));
            bool hasOrPlannedDoorsOfNight = _deck.Hazards.Concat(_deck.Sideboard)
                .Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, "Doors of Night"));

            Func<Card, bool> resReactiveGuard = tailorToDeck
                ? item => CanStep11CoverReactiveNeeds(
                    item, allSitesInDeck, draftedRegionNames, draftedRegionTypes,
                    hasOrPlannedGatesOfMorning, hasOrPlannedDoorsOfNight, isSideboardTarget: false)
                : null;

            Func<Card, bool> sideReactiveGuard = tailorToDeck
                ? item => CanStep11CoverReactiveNeeds(
                    item, allSitesInDeck, draftedRegionNames, draftedRegionTypes,
                    hasOrPlannedGatesOfMorning, hasOrPlannedDoorsOfNight, isSideboardTarget: true)
                : null;

            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);
            var itemOverlaps = new List<string>();

            // 1. Pool Minor Items (placed at Rivendell before Turn 1; no site tap)
            int effectivePoolCap = Math.Min(reqPoolMinor, poolChars.Count);
            var poolMinorCandidates = GetTierCandidates("Minor Item", checkSites: false);
            var draftedPoolMinor = DraftItemsIntoSection(poolMinorCandidates, _deck.Pool, effectivePoolCap, effectivePoolCap, usedCountsByName, distributionMode, IsPriItem, runtimeCardGuard: resReactiveGuard);

            var specialCandidates = GetTierCandidates("Special Item", checkSites: true);
            var greaterCandidates = GetTierCandidates("Greater Item", checkSites: true);
            var majorCandidates = GetTierCandidates("Major Item", checkSites: true);
            var minorCandidates = GetTierCandidates("Minor Item", checkSites: true);

            // 2. Resources Items Pass 1 (within per-cycle site capacity across Special -> Greater -> Major -> Minor)
            var draftedResSpecial = DraftItemsIntoSection(specialCandidates, _deck.Resources, reqResSpecial, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: true, itemOverlaps, resReactiveGuard);
            resCapacity -= draftedResSpecial.Count;
            var draftedResGreater = DraftItemsIntoSection(greaterCandidates, _deck.Resources, reqResGreater, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: true, itemOverlaps, resReactiveGuard);
            resCapacity -= draftedResGreater.Count;
            var draftedResMajor = DraftItemsIntoSection(majorCandidates, _deck.Resources, reqResMajor, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: true, itemOverlaps, resReactiveGuard);
            resCapacity -= draftedResMajor.Count;
            var draftedResMinor = DraftItemsIntoSection(minorCandidates, _deck.Resources, reqResMinor, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: true, itemOverlaps, resReactiveGuard);
            resCapacity -= draftedResMinor.Count;

            // 3. Resources Items Pass 2 (fallback if any tier is short)
            if (draftedResSpecial.Count < reqResSpecial && resCapacity > 0)
            {
                var extra = DraftItemsIntoSection(specialCandidates, _deck.Resources, reqResSpecial - draftedResSpecial.Count, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: false, itemOverlaps, resReactiveGuard);
                draftedResSpecial.AddRange(extra);
                resCapacity -= extra.Count;
            }
            if (draftedResGreater.Count < reqResGreater && resCapacity > 0)
            {
                var extra = DraftItemsIntoSection(greaterCandidates, _deck.Resources, reqResGreater - draftedResGreater.Count, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: false, itemOverlaps, resReactiveGuard);
                draftedResGreater.AddRange(extra);
                resCapacity -= extra.Count;
            }
            if (draftedResMajor.Count < reqResMajor && resCapacity > 0)
            {
                var extra = DraftItemsIntoSection(majorCandidates, _deck.Resources, reqResMajor - draftedResMajor.Count, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: false, itemOverlaps, resReactiveGuard);
                draftedResMajor.AddRange(extra);
                resCapacity -= extra.Count;
            }
            if (draftedResMinor.Count < reqResMinor && resCapacity > 0)
            {
                var extra = DraftItemsIntoSection(minorCandidates, _deck.Resources, reqResMinor - draftedResMinor.Count, resCapacity, usedCountsByName, distributionMode, IsPriItem, siteTracker, requireAvailableCapacity: false, itemOverlaps, resReactiveGuard);
                draftedResMinor.AddRange(extra);
            }

            // 4. Sideboard Items
            var draftedSideSpecial = DraftItemsIntoSection(specialCandidates, _deck.Sideboard, reqSideSpecial, sideCapacity, usedCountsByName, distributionMode, IsPriItem, runtimeCardGuard: sideReactiveGuard);
            sideCapacity -= draftedSideSpecial.Count;
            var draftedSideGreater = DraftItemsIntoSection(greaterCandidates, _deck.Sideboard, reqSideGreater, sideCapacity, usedCountsByName, distributionMode, IsPriItem, runtimeCardGuard: sideReactiveGuard);
            sideCapacity -= draftedSideGreater.Count;
            var draftedSideMajor = DraftItemsIntoSection(majorCandidates, _deck.Sideboard, reqSideMajor, sideCapacity, usedCountsByName, distributionMode, IsPriItem, runtimeCardGuard: sideReactiveGuard);
            sideCapacity -= draftedSideMajor.Count;
            var draftedSideMinor = DraftItemsIntoSection(minorCandidates, _deck.Sideboard, reqSideMinor, sideCapacity, usedCountsByName, distributionMode, IsPriItem, runtimeCardGuard: sideReactiveGuard);

            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged(DeckSectionType.Resources);
            }

            var draftedResAll = draftedResMinor.Concat(draftedResMajor).Concat(draftedResGreater).Concat(draftedResSpecial).ToList();
            var draftedSideAll = draftedSideMinor.Concat(draftedSideMajor).Concat(draftedSideGreater).Concat(draftedSideSpecial).ToList();

            string poolText = draftedPoolMinor.Count > 0 ? FormatCardCountList(draftedPoolMinor) : "(None)";
            string resText = draftedResAll.Count > 0 ? FormatCardCountList(draftedResAll) : "(None)";
            string sideText = draftedSideAll.Count > 0 ? FormatCardCountList(draftedSideAll) : "(None)";

            var bullets = new List<(string Label, string Value)>
            {
                ("Pool:", poolText),
                ("Resources:", resText),
                ("Sideboard:", sideText)
            };

            var warnings = new List<string>();
            if (reqPoolMinor > poolChars.Count)
            {
                string poolCharCountText = poolChars.Count == 0
                    ? "0 starting characters"
                    : $"only {poolChars.Count} starting {Plural(poolChars.Count, "character")}";
                warnings.Add($"Pool Minor Item Shortfall: Requested {reqPoolMinor}, but {poolCharCountText} in Pool.");
            }
            else if (draftedPoolMinor.Count < reqPoolMinor)
            {
                warnings.Add($"Pool Minor Item Shortfall: Drafted {FormatDraftedCount(draftedPoolMinor.Count, reqPoolMinor)}.");
            }

            void CheckShortfall(string label, int drafted, int requested)
            {
                if (drafted < requested)
                {
                    warnings.Add($"{label} Shortfall: Drafted {FormatDraftedCount(drafted, requested)} eligible {Plural(requested, "item")}.");
                }
            }

            CheckShortfall("Resources Minor Item", draftedResMinor.Count, reqResMinor);
            CheckShortfall("Sideboard Minor Item", draftedSideMinor.Count, reqSideMinor);
            CheckShortfall("Resources Major Item", draftedResMajor.Count, reqResMajor);
            CheckShortfall("Sideboard Major Item", draftedSideMajor.Count, reqSideMajor);
            CheckShortfall("Resources Greater Item", draftedResGreater.Count, reqResGreater);
            CheckShortfall("Sideboard Greater Item", draftedSideGreater.Count, reqSideGreater);
            CheckShortfall("Resources Special Item", draftedResSpecial.Count, reqResSpecial);
            CheckShortfall("Sideboard Special Item", draftedSideSpecial.Count, reqSideSpecial);
            warnings.AddRange(siteTracker.BuildOverlapMessages());

            int totalItemsDrafted = draftedPoolMinor.Count + draftedResAll.Count + draftedSideAll.Count;
            SetRichBulletedStatus(
                _rtbItemStatus,
                $"Drafted {totalItemsDrafted} {Plural(totalItemsDrafted, "item")} ({draftedPoolMinor.Count} Pool, {draftedResAll.Count} Resources, {draftedSideAll.Count} Sideboard):",
                [bullets],
                warnings);
            return true;
        }

        private bool RunQuestsDraft(bool silent = false)
        {
            int reqRes = (int)_numResourceQuests.Value;
            int reqSide = (int)_numSideboardQuests.Value;

            if (reqRes == 0 && reqSide == 0)
            {
                SetRichPlainStatus(_rtbQuestsStatus, "No quests configured (0 drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var checkedQuestRoles = GetCheckedGridTags(_dgvQuestRoles);
            var prioritizedQuestRoles = GetPrioritizedGridTags(_dgvQuestRoles);
            var distributionMode = GetSelectedDraftDistributionMode();
            bool FailQuests(string msg)
            {
                SetRichPlainStatus(_rtbQuestsStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Quests", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            if (HasAnyGridRows(_dgvQuestRoles) && checkedQuestRoles.Count == 0)
            {
                return FailQuests("Please select at least one Use Role under Role on the Quests tab.");
            }

            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (allSitesInDeck.Count == 0)
            {
                return FailQuests("Quests requires sites/havens in the Site deck (run Regions & Sites first).");
            }

            var goldRingSites = allSitesInDeck
                .Where(s => string.Equals(s.GoldRing, "yes", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var draftedRegionNames = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var draftedRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in _deck.Sites.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        draftedRegionTypes.Add(rt.Trim());
                    }
                }
            }

            var allDraftedChars = _deck.Pool
                .Concat(_deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            var allDeckNonSiteCards = _deck.Pool
                .Concat(_deck.Resources)
                .Concat(_deck.Sideboard)
                .ToList();

            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in allDeckNonSiteCards)
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCapacity = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int sideCapacity = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            var heroDistinctPool = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            bool PassesGeneralCardGuards(Card card, bool enforceQuestSiteFallback)
            {
                if (!IsHeroPlayableAlignment(card.Alignment)) return false;

                if (!MatchesItemRegionRequirement(card, draftedRegionNames, draftedRegionTypes)) return false;

                var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                if (siteReqs.Count > 0)
                {
                    if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService)))
                    {
                        return false;
                    }
                }
                else if (enforceQuestSiteFallback && IsStandardTierItem(card) && !MatchesItemSitePlayability(card, allSitesInDeck))
                {
                    return false;
                }

                if (!MatchesCharacterRequirement(card, allDraftedChars)) return false;

                if (!MatchesSkillRequirement(card, allDraftedChars)) return false;

                if (!MatchesItemTargetSpecies(card, allDraftedChars)) return false;

                return true;
            }

            bool CanAddCopyWithPending(Card card, Dictionary<string, int> pendingCounts)
            {
                int current = usedCountsByName.GetValueOrDefault(card.Name, 0) + pendingCounts.GetValueOrDefault(card.Name, 0);
                int max = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                return current < max;
            }

            bool IsCardAlreadySatisfiedForSection(Card card, List<Card> targetSection)
            {
                if (card == null) return false;
                if (string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase))
                {
                    return _deck.Pool.Concat(_deck.Resources).Concat(_deck.Sideboard)
                        .Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, card.Name));
                }

                if (targetSection == _deck.Resources)
                {
                    return _deck.Resources.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, card.Name));
                }

                return _deck.Resources.Concat(_deck.Sideboard)
                    .Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, card.Name));
            }

            string oneRingDiag = null;

            bool TryResolveOneRingPackage(
                List<Card> targetSection,
                List<Card> branchAdded,
                Dictionary<string, int> pendingCounts)
            {
                var oneRingCard = heroDistinctPool.FirstOrDefault(IsOneRingCard);
                if (oneRingCard == null)
                {
                    oneRingDiag ??= "Cracks of Doom skipped: The One Ring not found in active sets.";
                    return false;
                }

                if (IsCardAlreadySatisfiedForSection(oneRingCard, targetSection))
                {
                    return true;
                }

                if (!_chkAutoDraftOneRingPackage.Checked || goldRingSites.Count == 0)
                {
                    oneRingDiag ??= !_chkAutoDraftOneRingPackage.Checked
                        ? "Cracks of Doom skipped: 'Auto-draft One Ring package' is unchecked."
                        : "Cracks of Doom skipped: 0 GoldRing-playable sites in Sites.";
                    return false;
                }

                if (!PassesGeneralCardGuards(oneRingCard, enforceQuestSiteFallback: false) ||
                    !CanAddCopyWithPending(oneRingCard, pendingCounts))
                {
                    oneRingDiag ??= "Cracks of Doom skipped: The One Ring failed card guards or copy limit.";
                    return false;
                }

                branchAdded.Add(oneRingCard);
                pendingCounts[oneRingCard.Name] = pendingCounts.GetValueOrDefault(oneRingCard.Name, 0) + 1;

                var supportScope = targetSection == _deck.Resources
                    ? _deck.Resources
                    : _deck.Resources.Concat(_deck.Sideboard);

                var eligibleOneRingGolds = heroDistinctPool
                    .Where(c =>
                        string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) &&
                        ScoreGoldRingForSpecials(c.Text, 1, 0, 0) > 0 &&
                        PassesGeneralCardGuards(c, enforceQuestSiteFallback: false))
                    .Select(c => (Card: c, Score: ScoreGoldRingForSpecials(c.Text, 1, 0, 0)))
                    .ToList();

                if (eligibleOneRingGolds.Count == 0)
                {
                    oneRingDiag ??= "Cracks of Doom skipped: 0 eligible Gold Rings found for The One Ring.";
                    return false;
                }

                double bestOneRingGoldScore = eligibleOneRingGolds.Max(x => x.Score);

                bool hasOptimalGoldRing = supportScope.Any(c =>
                    string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) &&
                    ScoreGoldRingForSpecials(c.Text, 1, 0, 0) >= bestOneRingGoldScore);

                if (!hasOptimalGoldRing)
                {
                    var chosenGold = eligibleOneRingGolds
                        .Where(x => x.Score >= bestOneRingGoldScore && CanAddCopyWithPending(x.Card, pendingCounts))
                        .OrderBy(_ => Random.Shared.Next())
                        .Select(x => x.Card)
                        .FirstOrDefault();

                    chosenGold ??= eligibleOneRingGolds
                        .Where(x => CanAddCopyWithPending(x.Card, pendingCounts))
                        .OrderByDescending(x => x.Score)
                        .ThenBy(_ => Random.Shared.Next())
                        .Select(x => x.Card)
                        .FirstOrDefault();

                    if (chosenGold == null)
                    {
                        oneRingDiag ??= "Cracks of Doom skipped: no Gold Ring copy available.";
                        return false;
                    }

                    branchAdded.Add(chosenGold);
                    pendingCounts[chosenGold.Name] = pendingCounts.GetValueOrDefault(chosenGold.Name, 0) + 1;
                }

                var oneRingAllowSources = supportScope
                    .Where(c =>
                        HasSpecialAbility(c, "Gold Ring: Allow Test") &&
                        !HasSpecialAbility(c, "Gold Ring: Exclude One Ring"))
                    .ToList();

                int reusableAllowCount = CountEffectiveSpecialAbility(
                    oneRingAllowSources.Where(c => !string.Equals(c.Secondary, "Short-event", StringComparison.OrdinalIgnoreCase)));

                if (reusableAllowCount == 0)
                {
                    int singleUseUsableAllowCount = oneRingAllowSources
                        .Count(c => string.Equals(c.Secondary, "Short-event", StringComparison.OrdinalIgnoreCase));

                    int existingTestedSpecialRings = supportScope
                        .Count(c => IsDwarvenRingCard(c) || IsMagicRingCard(c) || IsLesserRingCard(c));

                    int excludedSingleUseAllowCount = supportScope.Count(c =>
                        HasSpecialAbility(c, "Gold Ring: Allow Test") &&
                        HasSpecialAbility(c, "Gold Ring: Exclude One Ring") &&
                        string.Equals(c.Secondary, "Short-event", StringComparison.OrdinalIgnoreCase));

                    int uncoveredPriorRings = Math.Max(0, existingTestedSpecialRings - excludedSingleUseAllowCount);

                    if (singleUseUsableAllowCount == 0 || singleUseUsableAllowCount <= uncoveredPriorRings)
                    {
                        var chosenAllow = heroDistinctPool
                            .Where(c =>
                                HasSpecialAbility(c, "Gold Ring: Allow Test") &&
                                !HasSpecialAbility(c, "Gold Ring: Exclude One Ring") &&
                                PassesGeneralCardGuards(c, enforceQuestSiteFallback: true) &&
                                CanAddCopyWithPending(c, pendingCounts))
                            .OrderBy(c => usedCountsByName.GetValueOrDefault(c.Name, 0) + pendingCounts.GetValueOrDefault(c.Name, 0))
                            .ThenBy(_ => Random.Shared.Next())
                            .FirstOrDefault();

                        if (chosenAllow == null)
                        {
                            oneRingDiag ??= "Cracks of Doom skipped: no eligible Allow Ring Test card found.";
                            return false;
                        }

                        branchAdded.Add(chosenAllow);
                        pendingCounts[chosenAllow.Name] = pendingCounts.GetValueOrDefault(chosenAllow.Name, 0) + 1;
                    }
                }

                return true;
            }

            bool TryResolveQuestPrereqBranch(
                Card card,
                List<Card> targetSection,
                List<Card> resolvedExtras,
                Dictionary<string, int> pendingCounts,
                HashSet<string> visitedNames)
            {
                if (card == null || !visitedNames.Add(card.Name)) return true;

                var prereqTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                if (prereqTags.Count == 0) return true;

                var candidateBranches = new List<(List<Card> Extras, Dictionary<string, int> Counts)>();

                foreach (var orBranch in prereqTags)
                {
                    var andTerms = orBranch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (andTerms.Length == 0) continue;

                    var branchExtras = new List<Card>();
                    var branchCounts = new Dictionary<string, int>(pendingCounts, StringComparer.OrdinalIgnoreCase);
                    var branchVisited = new HashSet<string>(visitedNames, StringComparer.OrdinalIgnoreCase);
                    bool branchOk = true;

                    foreach (var prereqName in andTerms)
                    {
                        if (CardFilterService.EqualsWithDiacriticFallback(prereqName, "The One Ring"))
                        {
                            if (!TryResolveOneRingPackage(targetSection, branchExtras, branchCounts))
                            {
                                branchOk = false;
                                break;
                            }
                            continue;
                        }

                        var prereqCard = heroDistinctPool.FirstOrDefault(c =>
                            CardFilterService.EqualsWithDiacriticFallback(c.Name, prereqName));

                        if (prereqCard == null)
                        {
                            branchOk = false;
                            break;
                        }

                        if (!IsCardAlreadySatisfiedForSection(prereqCard, targetSection) &&
                            branchCounts.GetValueOrDefault(prereqCard.Name, 0) == 0)
                        {
                            if (!PassesGeneralCardGuards(prereqCard, enforceQuestSiteFallback: true) ||
                                !CanAddCopyWithPending(prereqCard, branchCounts))
                            {
                                branchOk = false;
                                break;
                            }

                            branchExtras.Add(prereqCard);
                            branchCounts[prereqCard.Name] = branchCounts.GetValueOrDefault(prereqCard.Name, 0) + 1;
                        }

                        if (!TryResolveQuestPrereqBranch(prereqCard, targetSection, branchExtras, branchCounts, branchVisited))
                        {
                            branchOk = false;
                            break;
                        }
                    }

                    if (branchOk)
                    {
                        candidateBranches.Add((branchExtras, branchCounts));
                    }
                }

                if (candidateBranches.Count == 0) return false;

                var (Extras, Counts) = candidateBranches
                    .OrderBy(b => b.Extras.Count)
                    .ThenBy(_ => Random.Shared.Next())
                    .First();

                resolvedExtras.AddRange(Extras);
                foreach (var kvp in Counts)
                {
                    pendingCounts[kvp.Key] = kvp.Value;
                }

                return true;
            }

            var questCandidates = heroDistinctPool
                .Where(c =>
                    HasRoleTag(c, "Quest") &&
                    MatchesQuestRoleFocus(c, checkedQuestRoles) &&
                    PassesGeneralCardGuards(c, enforceQuestSiteFallback: true))
                .Select(c => (Card: c, TieBreaker: Random.Shared.Next()))
                .OrderBy(x => x.TieBreaker)
                .ToList();

            if (!questCandidates.Any(q => CardFilterService.EqualsWithDiacriticFallback(q.Card.Name, "Cracks of Doom")))
            {
                oneRingDiag ??= "Cracks of Doom not in questCandidates (failed Role / Role Focus / Mount Doom / Guards).";
            }

            bool IsPrioritizedQuest(Card quest)
            {
                if (prioritizedQuestRoles.Count == 0) return false;
                return MatchesQuestRoleFocus(quest, prioritizedQuestRoles);
            }

            void DraftQuestsIntoSection(
                List<Card> targetSection,
                int requestedCount,
                ref int remainingCapacity,
                List<Card> draftedQuestsOut,
                List<Card> draftedExtrasOut,
                DeckCycleSiteTracker siteTracker = null,
                bool requireAvailableCapacity = false,
                List<string> overlapsOut = null)
            {
                if (requestedCount <= 0 || remainingCapacity <= 0) return;

                bool TryFindBestQuestPick(
                    int? requiredCopyTier,
                    Card forcedCard,
                    int remCap,
                    out Card chosenQuest,
                    out List<Card> chosenExtras)
                {
                    chosenQuest = null;
                    chosenExtras = null;
                    int bestPri = int.MaxValue;
                    int bestTier = int.MaxValue;
                    int bestTie = int.MaxValue;

                    foreach (var (candidate, tieBreaker) in questCandidates)
                    {
                        if (forcedCard != null && !CardFilterService.EqualsWithDiacriticFallback(candidate.Name, forcedCard.Name))
                        {
                            continue;
                        }

                        int curCount = usedCountsByName.GetValueOrDefault(candidate.Name, 0);
                        int max = string.Equals(candidate.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                        if (curCount >= max) continue;
                        if (requiredCopyTier.HasValue && curCount != requiredCopyTier.Value) continue;

                        var extras = new List<Card>();
                        var pending = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                        {
                            [candidate.Name] = 1
                        };

                        if (!TryResolveQuestPrereqBranch(
                            candidate,
                            targetSection,
                            extras,
                            pending,
                            new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                        {
                            continue;
                        }

                        int slotsNeeded = 1 + extras.Count;
                        if (slotsNeeded > remCap)
                        {
                            if (CardFilterService.EqualsWithDiacriticFallback(candidate.Name, "Cracks of Doom"))
                            {
                                oneRingDiag ??= $"Cracks of Doom skipped: needs {slotsNeeded} slots, only {remCap} remaining.";
                            }
                            continue;
                        }

                        if (requireAvailableCapacity && siteTracker != null &&
                            !siteTracker.CanAddWithinCapacity([candidate, .. extras]))
                        {
                            if (CardFilterService.EqualsWithDiacriticFallback(candidate.Name, "Cracks of Doom"))
                            {
                                oneRingDiag ??= "Cracks of Doom skipped in Pass 1: Gold Ring exceeds non-haven site capacity for the planned deck cycle(s).";
                            }
                            continue;
                        }

                        int pri = IsPrioritizedQuest(candidate) ? 0 : 1;
                        bool hasPrereqTag = _filterService.GetCardTagsForCategory(candidate.Id, "Prerequisite").Count > 0;
                        int tier = (hasPrereqTag && extras.Count == 0) ? 1 : 2;
                        int effTie = distributionMode == DraftDistributionMode.RandomUniform ? Random.Shared.Next() : tieBreaker;

                        if (pri < bestPri ||
                            (pri == bestPri && tier < bestTier) ||
                            (pri == bestPri && tier == bestTier && effTie < bestTie))
                        {
                            bestPri = pri;
                            bestTier = tier;
                            bestTie = effTie;
                            chosenQuest = candidate;
                            chosenExtras = extras;
                        }
                    }

                    return chosenQuest != null;
                }

                void CommitQuestPick(Card chosenQuest, List<Card> chosenExtras, ref int remCap)
                {
                    targetSection.Add(chosenQuest);
                    usedCountsByName[chosenQuest.Name] = usedCountsByName.GetValueOrDefault(chosenQuest.Name, 0) + 1;
                    draftedQuestsOut.Add(chosenQuest);

                    foreach (var extra in chosenExtras)
                    {
                        targetSection.Add(extra);
                        usedCountsByName[extra.Name] = usedCountsByName.GetValueOrDefault(extra.Name, 0) + 1;
                        draftedExtrasOut.Add(extra);
                    }

                    siteTracker?.Commit([chosenQuest, .. chosenExtras], overlapsOut);
                    remCap -= 1 + chosenExtras.Count;
                }

                if (distributionMode == DraftDistributionMode.PlaysetsFirst)
                {
                    while (draftedQuestsOut.Count < requestedCount && remainingCapacity > 0)
                    {
                        if (!TryFindBestQuestPick(null, null, remainingCapacity, out var firstQuest, out var firstExtras)) break;
                        CommitQuestPick(firstQuest, firstExtras, ref remainingCapacity);

                        while (draftedQuestsOut.Count < requestedCount &&
                               remainingCapacity > 0 &&
                               TryFindBestQuestPick(null, firstQuest, remainingCapacity, out var nextQuest, out var nextExtras))
                        {
                            CommitQuestPick(nextQuest, nextExtras, ref remainingCapacity);
                        }
                    }
                    return;
                }

                if (distributionMode == DraftDistributionMode.RandomUniform)
                {
                    while (draftedQuestsOut.Count < requestedCount && remainingCapacity > 0)
                    {
                        if (!TryFindBestQuestPick(null, null, remainingCapacity, out var chosenQuest, out var chosenExtras)) break;
                        CommitQuestPick(chosenQuest, chosenExtras, ref remainingCapacity);
                    }
                    return;
                }

                for (int copyTier = 0; copyTier < 3 && draftedQuestsOut.Count < requestedCount && remainingCapacity > 0; copyTier++)
                {
                    while (draftedQuestsOut.Count < requestedCount && remainingCapacity > 0)
                    {
                        if (!TryFindBestQuestPick(copyTier, null, remainingCapacity, out var chosenQuest, out var chosenExtras)) break;
                        CommitQuestPick(chosenQuest, chosenExtras, ref remainingCapacity);
                    }
                }
            }

            var siteTracker = new DeckCycleSiteTracker(this, (int)_numDecksBeforeCouncil.Value, _deck.Resources, allSitesInDeck);
            var questOverlaps = new List<string>();

            var draftedResQuests = new List<Card>();
            var draftedResExtras = new List<Card>();
            DraftQuestsIntoSection(_deck.Resources, reqRes, ref resCapacity, draftedResQuests, draftedResExtras, siteTracker, requireAvailableCapacity: true, questOverlaps);
            if (draftedResQuests.Count < reqRes && resCapacity > 0)
            {
                DraftQuestsIntoSection(_deck.Resources, reqRes, ref resCapacity, draftedResQuests, draftedResExtras, siteTracker, requireAvailableCapacity: false, questOverlaps);
            }

            var draftedSideQuests = new List<Card>();
            var draftedSideExtras = new List<Card>();
            DraftQuestsIntoSection(_deck.Sideboard, reqSide, ref sideCapacity, draftedSideQuests, draftedSideExtras);

            _deck.SortSections();
            if (!silent)
            {
                NotifyDeckChanged(draftedResQuests.Count > 0 ? DeckSectionType.Resources : DeckSectionType.Sideboard);
            }

            string resText = draftedResQuests.Count > 0
                ? FormatCardCountList(draftedResQuests) +
                  (draftedResExtras.Count > 0 ? $" (+ prereq/ring: {FormatCardCountList(draftedResExtras)})" : "")
                : "(None)";

            string sideText = draftedSideQuests.Count > 0
                ? FormatCardCountList(draftedSideQuests) +
                  (draftedSideExtras.Count > 0 ? $" (+ prereq/ring: {FormatCardCountList(draftedSideExtras)})" : "")
                : "(None)";

            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", resText),
                ("Sideboard:", sideText)
            };

            if (!string.IsNullOrEmpty(oneRingDiag) &&
                !draftedResQuests.Any(q => CardFilterService.EqualsWithDiacriticFallback(q.Name, "Cracks of Doom")))
            {
                bullets.Add(("Diagnostic:", oneRingDiag));
            }

            var warnings = new List<string>();
            if (draftedResQuests.Count < reqRes)
            {
                warnings.Add($"Resources Quest Shortfall: Drafted {FormatDraftedCount(draftedResQuests.Count, reqRes)} eligible {Plural(reqRes, "quest")}.");
            }
            if (draftedSideQuests.Count < reqSide)
            {
                warnings.Add($"Sideboard Quest Shortfall: Drafted {FormatDraftedCount(draftedSideQuests.Count, reqSide)} eligible {Plural(reqSide, "quest")}.");
            }
            warnings.AddRange(siteTracker.BuildOverlapMessages());

            SetRichBulletedStatus(
                _rtbQuestsStatus,
                $"Drafted {draftedResQuests.Count} {Plural(draftedResQuests.Count, "quest")} into Resources and {draftedSideQuests.Count} into Sideboard:",
                [bullets],
                warnings);
            return true;
        }

        private static List<Card> DraftItemsIntoSection(
            List<Card> candidates,
            List<Card> targetSection,
            int requestedCount,
            int sectionCapacity,
            Dictionary<string, int> usedCountsByName,
            DraftDistributionMode distributionMode = DraftDistributionMode.VarietyFirst,
            Func<Card, bool> isPrioritized = null,
            DeckCycleSiteTracker siteTracker = null,
            bool requireAvailableCapacity = false,
            List<string> overlapsOut = null,
            Func<Card, bool> runtimeCardGuard = null)
        {
            var drafted = new List<Card>();
            int limit = Math.Min(requestedCount, sectionCapacity);
            if (limit <= 0 || candidates.Count == 0)
            {
                return drafted;
            }

            bool CanAddCopy(Card card)
            {
                int current = usedCountsByName.GetValueOrDefault(card.Name, 0);
                int max = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                return current < max;
            }

            bool CanPickNow(Card card) =>
                CanAddCopy(card) &&
                (runtimeCardGuard == null || runtimeCardGuard(card)) &&
                (!requireAvailableCapacity || siteTracker == null || siteTracker.CanAddWithinCapacity([card]));

            void CommitCard(Card card)
            {
                targetSection.Add(card);
                usedCountsByName[card.Name] = usedCountsByName.GetValueOrDefault(card.Name, 0) + 1;
                drafted.Add(card);
                siteTracker?.Commit([card], overlapsOut);
            }

            void DraftPoolBatch(List<Card> pool)
            {
                if (pool.Count == 0 || drafted.Count >= limit) return;

                if (distributionMode == DraftDistributionMode.PlaysetsFirst)
                {
                    foreach (var item in pool)
                    {
                        while (drafted.Count < limit && CanPickNow(item))
                        {
                            CommitCard(item);
                        }
                        if (drafted.Count >= limit) break;
                    }
                    return;
                }

                if (distributionMode == DraftDistributionMode.RandomUniform)
                {
                    while (drafted.Count < limit)
                    {
                        var available = pool.Where(CanPickNow).ToList();
                        if (available.Count == 0) break;
                        CommitCard(available[Random.Shared.Next(available.Count)]);
                    }
                    return;
                }

                for (int copyTier = 0; copyTier < 3 && drafted.Count < limit; copyTier++)
                {
                    foreach (var item in pool)
                    {
                        if (drafted.Count >= limit) break;
                        int curCount = usedCountsByName.GetValueOrDefault(item.Name, 0);
                        if (curCount != copyTier || !CanPickNow(item)) continue;
                        CommitCard(item);
                    }
                }
            }

            if (isPrioritized != null)
            {
                var priPool = candidates.Where(isPrioritized).ToList();
                var nonPriPool = candidates.Where(c => !isPrioritized(c)).ToList();
                DraftPoolBatch(priPool);
                DraftPoolBatch(nonPriPool);
            }
            else
            {
                DraftPoolBatch(candidates);
            }

            return drafted;
        }

        private bool IsEligibleBaseItem(Card card)
        {
            if (card == null) return false;
            if (!string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase)) return false;
            if (!IsHeroPlayableAlignment(card.Alignment)) return false;

            bool isTargetItemTier =
                string.Equals(card.Secondary, "Minor Item", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Secondary, "Major Item", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Secondary, "Greater Item", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Secondary, "Special Item", StringComparison.OrdinalIgnoreCase);

            if (!isTargetItemTier) return false;

            // Exclude Palantíri (dedicated Palantíri tab)
            if (HasRaceToken(card, "Palantír")) return false;

            // Exclude Ring Special Items (handled by dedicated Rings tab)
            if (IsSpecialRingItem(card)) return false;

            // Exclude Quest items (handled by dedicated Quests tab)
            if (HasRoleTag(card, "Quest")) return false;

            return true;
        }

        private bool MatchesQuestRoleFocus(Card quest, HashSet<string> checkedRoles)
        {
            var secondaryRoles = _filterService.GetCardTagsForCategory(quest.Id, "Role")
                .Where(r => !string.IsNullOrWhiteSpace(r) && !string.Equals(r, "Quest", StringComparison.OrdinalIgnoreCase))
                .Select(r => r.Trim())
                .ToList();

            if (secondaryRoles.Count == 0)
            {
                return checkedRoles.Contains(PureQuestRoleLabel);
            }

            return secondaryRoles.Any(r => checkedRoles.Contains(r));
        }

        private static double ScoreGoldRingForSpecials(string cardText, int wOne, int wDwarf, int wMagic)
        {
            if (string.IsNullOrWhiteSpace(cardText)) return 0;

            int oneWays = 0;
            int dwarfWays = 0;
            int magicWays = 0;

            foreach (Match match in GoldRingOutcomeRegex.Matches(cardText))
            {
                string ringType = match.Groups[1].Value.Trim().ToLowerInvariant();
                string numbersText = match.Groups[2].Value;
                int ways = SumTwoDiceWays(numbersText);

                if (ringType.Contains("one")) oneWays = Math.Max(oneWays, ways);
                else if (ringType.Contains("dwar")) dwarfWays = Math.Max(dwarfWays, ways);
                else if (ringType.Contains("magic") || ringType.Contains("spirit")) magicWays = Math.Max(magicWays, ways);
            }

            return (wOne * 5.0 * oneWays) + (wDwarf * 2.0 * dwarfWays) + (wMagic * magicWays);
        }

        private static int SumTwoDiceWays(string numbersText)
        {
            if (string.IsNullOrWhiteSpace(numbersText)) return 0;

            var outcomes = new HashSet<int>();

            foreach (Match rangeMatch in GoldRingRangeRegex.Matches(numbersText))
            {
                if (int.TryParse(rangeMatch.Groups[1].Value, out int start) &&
                    int.TryParse(rangeMatch.Groups[2].Value, out int end))
                {
                    for (int n = Math.Min(start, end); n <= Math.Max(start, end); n++)
                    {
                        if (n >= 2 && n <= 12) outcomes.Add(n);
                    }
                }
            }

            foreach (Match numMatch in GoldRingNumberRegex.Matches(numbersText))
            {
                if (int.TryParse(numMatch.Value, out int n) && n >= 2 && n <= 12)
                {
                    outcomes.Add(n);
                }
            }

            int totalWays = 0;
            foreach (int n in outcomes)
            {
                totalWays += 6 - Math.Abs(7 - n); // 2d6 combinations out of 36
            }
            return totalWays;
        }

        private int GetBestFactionBonusSourceRank(
            Card faction,
            List<Card> poolChars,
            List<Card> resChars,
            List<Card> sideChars)
        {
            if (AnyCharacterHasFactionBonus(poolChars, faction)) return 0;
            if (AnyCharacterHasFactionBonus(resChars, faction)) return 1;
            if (AnyCharacterHasFactionBonus(sideChars, faction)) return 2;
            return 3;
        }

        private int GetBestSpecificCharacterSourceRank(
            Card faction,
            List<Card> poolChars,
            List<Card> resChars,
            List<Card> sideChars)
        {
            var charReqs = _filterService.GetCardTagsForCategory(faction.Id, "Character Requirement");
            if (charReqs.Count == 0) return 3;
            bool MatchesIn(List<Card> chars) => charReqs.Any(branch =>
            {
                var terms = branch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                return terms.Length > 0 && terms.All(name => chars.Any(ch => CardFilterService.EqualsWithDiacriticFallback(ch.Name, name)));
            });
            if (MatchesIn(poolChars)) return 0;
            if (MatchesIn(resChars)) return 1;
            if (MatchesIn(sideChars)) return 2;
            return 3;
        }

        private bool AnyCharacterHasFactionBonus(List<Card> chars, Card faction)
        {
            if (chars == null || chars.Count == 0) return false;

            foreach (var ch in chars)
            {
                var bonusTags = _filterService.GetCardTagsForCategory(ch.Id, "Faction Bonus");
                foreach (var tag in bonusTags)
                {
                    if (string.IsNullOrWhiteSpace(tag) ||
                        tag == "*" ||
                        string.Equals(tag, "All", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (CardFilterService.TryParsePredicate(tag, out _, out _, out _))
                    {
                        if (CardFilterService.MatchesPredicate(faction, tag, _filterService))
                        {
                            return true;
                        }
                    }
                    else if (CardFilterService.EqualsWithDiacriticFallback(faction.Name, tag))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static int GetBestCharacterRaceSourceRank(
            Card faction,
            List<Card> poolChars,
            List<Card> resChars,
            List<Card> sideChars)
        {
            if (string.IsNullOrWhiteSpace(faction.Race)) return 3;

            if (AnyCharacterMatchesFactionRace(poolChars, faction.Race)) return 0;
            if (AnyCharacterMatchesFactionRace(resChars, faction.Race)) return 1;
            if (AnyCharacterMatchesFactionRace(sideChars, faction.Race)) return 2;
            return 3;
        }

        private static bool AnyCharacterMatchesFactionRace(List<Card> chars, string factionRace)
        {
            if (chars == null || chars.Count == 0 || string.IsNullOrWhiteSpace(factionRace)) return false;

            var factionRaces = factionRace.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var ch in chars)
            {
                if (string.IsNullOrWhiteSpace(ch.Race)) continue;
                var charRaces = ch.Race.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (charRaces.Any(cr => factionRaces.Any(fr => CardFilterService.EqualsWithDiacriticFallback(cr, fr))))
                {
                    return true;
                }
            }

            return false;
        }
    }
}

