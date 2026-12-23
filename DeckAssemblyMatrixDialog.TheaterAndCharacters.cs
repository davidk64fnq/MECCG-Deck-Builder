using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NaturalSort.Extension;

namespace MECCG_Deck_Builder
{
    public sealed partial class DeckAssemblyMatrixDialog
    {
        private static readonly string[] HeroHavens = ["Rivendell", "Lórien", "Grey Havens", "Edhellond"];

        private const string StarterIdleStatusText =
            "Total Mind limit: <= 20. Optional Company Minimums allow overlapping traits (e.g. a Hobbit Warrior counts toward both).\n" +
            "Starting characters prioritize: 1) drafted region group (including local havens), 2) any matching character.";

        private const string TheaterIdleStatusText =
            "Configure seed region, region/site counts, terrain/hold filters, and Environment anchors/modifiers, then click Run Pipeline on General Settings.";

        private Panel BuildRegionsAndSitesPage()
        {
            var tabTheater = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpDraftOpts = new GroupBox
            {
                Text = "Drafting Guidelines",
                Location = new Point(16, 12),
                Size = new Size(415, 218)
            };

            var lblSeed = new Label { Text = "Seed Region:", Location = new Point(12, 25), Size = new Size(134, 20) };
            _toolTip.SetToolTip(
                lblSeed,
                "The starting region from which the connected region group\n" +
                "expands outward (border-to-border) up to Region Count.");

            _cmbSeedRegion = new ComboBox
            {
                Location = new Point(150, 22),
                Size = new Size(252, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbSeedRegion.SelectedIndexChanged += (s, e) =>
            {
                if (_isUpdatingSeedDropdown) return;
                UpdateSeedTooltip();
                PopulateSeedRegionDropdown();
                ValidateWorkbenchReadiness();
            };

            var lblRegCount = new Label { Text = "Region Count:", Location = new Point(12, 55), Size = new Size(134, 20) };
            _numRegionCount = new NumericUpDown
            {
                Location = new Point(150, 52),
                Size = new Size(60, 23),
                Minimum = 4,
                Maximum = 12,
                Value = 5
            };
            _numRegionCount.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
            string regCountTip =
                "Target number of connected (border-to-border) regions to draft.\n" +
                "Minimum is 4, allowing most local site-to-site moves within a single turn.";
            _toolTip.SetToolTip(lblRegCount, regCountTip);
            _toolTip.SetToolTip(_numRegionCount, regCountTip);

            var lblMaxSites = new Label { Text = "Max Sites:", Location = new Point(12, 85), Size = new Size(134, 20) };
            _numMaxSiteCount = new NumericUpDown
            {
                Location = new Point(150, 82),
                Size = new Size(60, 23),
                Minimum = 1,
                Maximum = 50,
                Value = 12
            };
            string maxSitesTip =
                "Maximum number of matching sites (excluding the 4 havens) to draft.\n" +
                "Prefers a connected region group within Max; if all attempts exceed Max, keeps a random subset up to Max.";
            _toolTip.SetToolTip(lblMaxSites, maxSitesTip);
            _toolTip.SetToolTip(_numMaxSiteCount, maxSitesTip);

            _chkRequireHavenInRegionGroup = new CheckBox
            {
                Text = "Region group must contain a haven",
                Location = new Point(12, 111),
                Size = new Size(390, 22),
                Checked = false
            };
            _chkRequireHavenInRegionGroup.CheckedChanged += (s, e) => ValidateWorkbenchReadiness();
            _toolTip.SetToolTip(
                _chkRequireHavenInRegionGroup,
                "When checked, the drafted region group must include at least one Hero haven's region\n" +
                "(Rivendell, Lórien, Grey Havens, or Edhellond) reachable through checked Region Terrains within Region Count.\n" +
                "Useful if you prefer Region Movement over Starter Movement to reach havens.");

            var lblTheaterRulesNote = new Label
            {
                Location = new Point(12, 138),
                Size = new Size(390, 70),
                ForeColor = Color.DimGray,
                UseMnemonic = false,
                Text =
                    "Automatic Site Deck Rules:\n" +
                    "• Always drafts all 4 havens (Rivendell, Lórien, Grey Havens, Edhellond).\n" +
                    "• Starting Company & Recruits prioritize these regions, sites, & havens."
            };

            grpDraftOpts.Controls.AddRange([
                lblSeed, _cmbSeedRegion,
                lblRegCount, _numRegionCount,
                lblMaxSites, _numMaxSiteCount,
                _chkRequireHavenInRegionGroup,
                lblTheaterRulesNote
            ]);

            var grpFilters = new GroupBox
            {
                Text = "Terrain && Hold Classifications (Uncheck to exclude)",
                Location = new Point(445, 12),
                Size = new Size(380, 218)
            };

            var lblRegTypes = new Label
            {
                Text = "Region Terrains:",
                Location = new Point(12, 22),
                Size = new Size(172, 16)
            };

            _clbRegionTypes = new CheckedListBox
            {
                Location = new Point(12, 40),
                Size = new Size(172, 166),
                CheckOnClick = true
            };
            _clbRegionTypes.Items.AddRange(["Wilderness", "Border-land", "Free-domain", "Shadow-land", "Dark-domain", "Coastal Sea"]);
            SetAllChecked(_clbRegionTypes, true);
            _clbRegionTypes.ItemCheck += (s, e) =>
            {
                if (IsHandleCreated)
                {
                    BeginInvoke(() =>
                    {
                        PopulateSeedRegionDropdown();
                        ValidateWorkbenchReadiness();
                    });
                }
            };
            _toolTip.SetToolTip(
                _clbRegionTypes,
                "Only regions with a checked terrain type are listed in Seed Region and eligible for drafting.\n" +
                "All terrains are checked by default; uncheck any terrain you wish to avoid.");

            var lblSiteTypes = new Label
            {
                Text = "Site Holds:",
                Location = new Point(196, 22),
                Size = new Size(172, 16)
            };

            _clbSiteTypes = new CheckedListBox
            {
                Location = new Point(196, 40),
                Size = new Size(172, 166),
                CheckOnClick = true
            };
            _clbSiteTypes.Items.AddRange(["Free-hold", "Border-hold", "Ruins & Lairs", "Shadow-hold", "Dark-hold"]);
            SetAllChecked(_clbSiteTypes, true);
            _clbSiteTypes.ItemCheck += (s, e) => BeginInvoke(ValidateWorkbenchReadiness);
            _toolTip.SetToolTip(
                _clbSiteTypes,
                "Only sites with a checked hold type will be drafted\n" +
                "(all 4 havens are always included automatically).\n" +
                "Unchecking Free-hold/Border-hold will limit available recruit Home sites.");

            grpFilters.Controls.AddRange([lblRegTypes, _clbRegionTypes, lblSiteTypes, _clbSiteTypes]);

            // --- Row 2: Environment Anchors & Terrain/Site Modifiers ---
            var grpEnvAnchors = new GroupBox
            {
                Text = "Environment Anchors",
                Location = new Point(16, 238),
                Size = new Size(292, 224)
            };

            var lblHdrAnchor = new Label { Text = "Card", Location = new Point(12, 24), Size = new Size(126, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblHdrAnchorPlay = new Label { Text = "Play", Location = new Point(142, 24), Size = new Size(60, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var lblHdrAnchorSide = new Label { Text = "Side", Location = new Point(214, 24), Size = new Size(60, 18), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };

            NumericUpDown CreateEnvSpinner(int x, int y, string tip)
            {
                var nud = CreateItemSpinner(x, y, 0, 3, 0);
                nud.Size = new Size(58, 23);
                _toolTip.SetToolTip(nud, tip);
                return nud;
            }

            var lblGom = new Label { Text = "Gates of Morning:", Location = new Point(12, 51), Size = new Size(128, 20), UseMnemonic = false };
            _numResGatesOfMorning = CreateEnvSpinner(142, 48, "Resource Permanent-event (up to 3 total across Resources + Sideboard). Unlocks GoM modifiers.");
            _numSideGatesOfMorning = CreateEnvSpinner(214, 48, "Sideboard Gates of Morning (up to 3 total across Resources + Sideboard). Unlocks GoM modifiers.");

            var lblDon = new Label { Text = "Doors of Night:", Location = new Point(12, 83), Size = new Size(128, 20), UseMnemonic = false };
            _numHazDoorsOfNight = CreateEnvSpinner(142, 80, "Hazard Permanent-event (up to 3 total across Hazards + Sideboard). Unlocks DoN modifiers.");
            _numSideDoorsOfNight = CreateEnvSpinner(214, 80, "Sideboard Doors of Night (up to 3 total across Hazards + Sideboard). Unlocks DoN modifiers.");

            var lblResTwi = new Label { Text = "Twilight (Res):", Location = new Point(12, 115), Size = new Size(130, 20), UseMnemonic = false };
            _numResTwilight = CreateEnvSpinner(142, 112, "Shares 3-copy limit across Resources, Hazards & Sideboard.");
            _numSideTwilight = CreateEnvSpinner(214, 112, "Sideboard Twilight counted in Resources (shares 3-copy limit across deck).");

            var lblHazTwi = new Label { Text = "Twilight (Haz):", Location = new Point(12, 147), Size = new Size(130, 20), UseMnemonic = false };
            _numHazTwilight = CreateEnvSpinner(142, 144, "Shares 3-copy limit across Resources, Hazards & Sideboard.");
            _numSideHazTwilight = CreateEnvSpinner(214, 144, "Sideboard Twilight counted in Hazards (shares 3-copy limit across deck).");

            var lblEnvAnchorNote = new Label
            {
                Location = new Point(12, 176),
                Size = new Size(268, 40),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.0f),
                UseMnemonic = false,
                Text = "Twilight shares a 3-copy cap across the deck. Setting GoM/DoN > 0 unlocks the modifiers at right."
            };

            grpEnvAnchors.Controls.AddRange([
                lblHdrAnchor, lblHdrAnchorPlay, lblHdrAnchorSide,
                lblGom, _numResGatesOfMorning, _numSideGatesOfMorning,
                lblDon, _numHazDoorsOfNight, _numSideDoorsOfNight,
                lblResTwi, _numResTwilight, _numSideTwilight,
                lblHazTwi, _numHazTwilight, _numSideHazTwilight,
                lblEnvAnchorNote
            ]);

            var grpEnvModifiers = new GroupBox
            {
                Text = "Terrain && Site Modifiers (Greyed Out Without Anchor)",
                Location = new Point(320, 238),
                Size = new Size(505, 224)
            };

            _dgvEnvModifiers = new DataGridView
            {
                Location = new Point(12, 22),
                Size = new Size(481, 164),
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
            _dgvEnvModifiers.RowTemplate.Height = 21;
            _dgvEnvModifiers.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 249);
            _dgvEnvModifiers.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(45, 55, 72);
            _dgvEnvModifiers.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            _dgvEnvModifiers.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(242, 245, 249);
            _dgvEnvModifiers.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(45, 55, 72);
            _dgvEnvModifiers.DataError += (s, e) => { e.ThrowException = false; };

            var colModCard = new DataGridViewTextBoxColumn
            {
                HeaderText = "Card",
                ReadOnly = true,
                Width = 136,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colModEffect = new DataGridViewTextBoxColumn
            {
                HeaderText = "Effect",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                DefaultCellStyle = new DataGridViewCellStyle { Font = new Font("Segoe UI", 8.0f) },
                ToolTipText =
                    "Scope: all = all matching regions/sites, 1 = one chosen region/site\n" +
                    "Region: f=Free, b=Border, w=Wild, s=Shadow, d=Dark, c=Coastal Sea\n" +
                    "Site Hold: F=Free, B=Border, R=Ruins & Lairs, S=Shadow, D=Dark\n" +
                    "Hover any row for full card text."
            };
            var colModDeck = new DataGridViewTextBoxColumn
            {
                HeaderText = "Deck",
                ReadOnly = true,
                Width = 36,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colModReq = new DataGridViewTextBoxColumn
            {
                HeaderText = "Req",
                ReadOnly = true,
                Width = 74,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colModPlay = new DataGridViewComboBoxColumn
            {
                HeaderText = "Play",
                Width = 40,
                Resizable = DataGridViewTriState.False,
                FlatStyle = FlatStyle.Flat,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colModPlay.Items.AddRange(["0", "1", "2", "3"]);
            var colModSide = new DataGridViewComboBoxColumn
            {
                HeaderText = "Side",
                Width = 40,
                Resizable = DataGridViewTriState.False,
                FlatStyle = FlatStyle.Flat,
                DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colModSide.Items.AddRange(["0", "1", "2", "3"]);

            _dgvEnvModifiers.Columns.AddRange([colModCard, colModEffect, colModDeck, colModReq, colModPlay, colModSide]);
            _dgvEnvModifiers.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (_dgvEnvModifiers.IsCurrentCellDirty)
                {
                    _dgvEnvModifiers.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            _dgvEnvModifiers.CellValueChanged += (s, e) =>
            {
                if (_isUpdatingEnvModifiers || e.RowIndex < 0) return;
                ValidateWorkbenchReadiness();
            };
            _dgvEnvModifiers.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= 4) return;
                if (_dgvEnvModifiers.Rows[e.RowIndex].Tag is EnvModifierRowInfo info)
                {
                    _previewCardCallback?.Invoke(info.Card);
                }
            };

            var lblEnvModNote = new Label
            {
                Location = new Point(12, 190),
                Size = new Size(481, 28),
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.0f),
                UseMnemonic = false,
                Text = "Drafted in Step 1 when anchor > 0 (greyed-out rows are skipped, keeping picks remembered). Remaining copies (to 3) can still auto-fill in Steps 10 & 12."
            };

            grpEnvModifiers.Controls.AddRange([_dgvEnvModifiers, lblEnvModNote]);

            GroupBox grpTheaterStatus;
            (grpTheaterStatus, _rtbTheaterStatus) = CreateStatusGroupBox(16, 470, 809, 192, TheaterIdleStatusText);

            tabTheater.Controls.AddRange([grpDraftOpts, grpFilters, grpEnvAnchors, grpEnvModifiers, grpTheaterStatus]);
            return tabTheater;
        }

        private sealed record EnvModifierRowInfo(Card Card, string RequiresKey);

        private void PopulateEnvModifiersGrid(Dictionary<string, EnvModifierCountSetting> countsOverride = null)
        {
            if (_dgvEnvModifiers == null) return;

            var savedCounts = countsOverride ?? ExportEnvModifierCounts();
            var activeSets = _getActiveSets();

            var modifierCards = _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    (string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(c.Primary, "Hazard", StringComparison.OrdinalIgnoreCase)) &&
                    IsHeroPlayableAlignment(c.Alignment) &&
                    (HasSpecialAbility(c, "Terrain: Modify") || HasSpecialAbility(c, "Site: Modify")))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .OrderBy(c => string.Equals(c.Primary, "Resource", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();

            _isUpdatingEnvModifiers = true;
            try
            {
                _dgvEnvModifiers.SuspendLayout();
                _dgvEnvModifiers.Rows.Clear();

                foreach (var card in modifierCards)
                {
                    var envTags = _filterService.GetCardTagsForCategory(card.Id, "Environment Requirement");
                    if (envTags.Count == 0)
                    {
                        envTags = _filterService.GetCardTagsForCategory(card.Id, "Environment Stance");
                    }

                    bool reqGoM = envTags.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Gates of Morning"));
                    bool reqDoN = envTags.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Doors of Night"));

                    string reqKey = (reqGoM, reqDoN) switch
                    {
                        (true, true) => "GoM / DoN",
                        (true, false) => "GoM",
                        (false, true) => "DoN",
                        _ => "Any"
                    };

                    string deckLabel = string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase) ? "Res" : "Haz";
                    int playVal = 0;
                    int sideVal = 0;
                    if (savedCounts != null && savedCounts.TryGetValue(card.Name, out var s))
                    {
                        playVal = Math.Clamp(s.PlayCount, 0, 3);
                        sideVal = Math.Clamp(s.SideboardCount, 0, 3);
                    }

                    string effectShorthand = ExtractTerrainSiteEffectShorthand(card.Text);
                    int rowIdx = _dgvEnvModifiers.Rows.Add(card.Name, effectShorthand, deckLabel, reqKey, playVal.ToString(), sideVal.ToString());
                    var row = _dgvEnvModifiers.Rows[rowIdx];
                    row.Tag = new EnvModifierRowInfo(card, reqKey);
                    string tipText = !string.IsNullOrWhiteSpace(card.Text) ? WrapTooltipText(card.Text, 65) : card.Name;
                    for (int cIdx = 0; cIdx < row.Cells.Count; cIdx++)
                    {
                        row.Cells[cIdx].ToolTipText = tipText;
                    }
                }

                _dgvEnvModifiers.ClearSelection();
                _dgvEnvModifiers.ResumeLayout();
            }
            finally
            {
                _isUpdatingEnvModifiers = false;
            }

            UpdateEnvModifierRowStates();
        }

        private bool IsEnvModifierAnchorActive(string requiresKey)
        {
            bool hasGoM = (_numResGatesOfMorning.Value + _numSideGatesOfMorning.Value) > 0;
            bool hasDoN = (_numHazDoorsOfNight.Value + _numSideDoorsOfNight.Value) > 0;

            return requiresKey switch
            {
                "GoM" => hasGoM,
                "DoN" => hasDoN,
                "GoM / DoN" => hasGoM || hasDoN,
                _ => true
            };
        }

        private void UpdateEnvModifierRowStates()
        {
            if (_dgvEnvModifiers == null || _numResGatesOfMorning == null || _numHazDoorsOfNight == null) return;

            _isUpdatingEnvModifiers = true;
            try
            {
                foreach (DataGridViewRow row in _dgvEnvModifiers.Rows)
                {
                    if (row.Tag is not EnvModifierRowInfo info) continue;
                    bool active = IsEnvModifierAnchorActive(info.RequiresKey);

                    Color fore = active ? Color.FromArgb(26, 32, 44) : Color.FromArgb(160, 174, 192);
                    Color back = active ? Color.White : Color.FromArgb(245, 247, 250);

                    row.DefaultCellStyle.ForeColor = fore;
                    row.DefaultCellStyle.BackColor = back;
                    row.DefaultCellStyle.SelectionForeColor = fore;
                    row.DefaultCellStyle.SelectionBackColor = active ? Color.FromArgb(235, 242, 250) : back;
                    row.Cells[4].ReadOnly = !active;
                    row.Cells[5].ReadOnly = !active;
                }
            }
            finally
            {
                _isUpdatingEnvModifiers = false;
            }
        }

        private static string ExtractTerrainSiteEffectShorthand(string cardText)
        {
            if (string.IsNullOrWhiteSpace(cardText)) return "—";

            static string ToCode(string term)
            {
                string t = System.Text.RegularExpressions.Regex
                    .Replace(term.Trim().ToLowerInvariant(), @"[\u2010-\u2014\s]+", "-");
                if (t.StartsWith("free-domain") || t.StartsWith("freedomain")) return "f";
                if (t.StartsWith("border-land") || t.StartsWith("borderland")) return "b";
                if (t.StartsWith("wilderness")) return "w";
                if (t.StartsWith("shadow-land") || t.StartsWith("shadowland")) return "s";
                if (t.StartsWith("dark-domain") || t.StartsWith("darkdomain")) return "d";
                if (t.StartsWith("coastal-sea") || t.StartsWith("coastalsea")) return "c";
                if (t.StartsWith("free-hold") || t.StartsWith("freehold")) return "F";
                if (t.StartsWith("border-hold") || t.StartsWith("borderhold")) return "B";
                if (t.StartsWith("ruins")) return "R";
                if (t.StartsWith("shadow-hold") || t.StartsWith("shadowhold")) return "S";
                if (t.StartsWith("dark-hold") || t.StartsWith("darkhold")) return "D";
                return term.Trim();
            }

            const string termPattern =
                @"(Free[-\u2010-\u2014\s]?domains?|Border[-\u2010-\u2014\s]?lands?|Wilderness(?:es)?|Shadow[-\u2010-\u2014\s]?lands?|Dark[-\u2010-\u2014\s]?domains?|Coastal\s+Seas?|Free[-\u2010-\u2014\s]?holds?|Border[-\u2010-\u2014\s]?holds?|Ruins\s*(?:&|and)\s*Lairs?|Shadow[-\u2010-\u2014\s]?holds?|Dark[-\u2010-\u2014\s]?holds?)";
            string pattern = $@"{termPattern}(?:\s*[\[\(\{{][^\]\)\}}]*[\]\)\}}])?(?:,?\s+(?:(?:is|are|may\s+be)\s+treated|to\s+treat))?\s*,?\s+(?:as|to|into)\s+(?:an?\s+)?{termPattern}";

            var matches = System.Text.RegularExpressions.Regex.Matches(
                cardText, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (matches.Count == 0) return "—";

            int firstStart = matches[0].Index;
            string prefixSlice = cardText[Math.Max(0, firstStart - 24)..firstStart];
            string scopePrefix = string.Empty;
            if (System.Text.RegularExpressions.Regex.IsMatch(prefixSlice, @"\ball\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                scopePrefix = "all: ";
            }
            else if (System.Text.RegularExpressions.Regex.IsMatch(prefixSlice, @"\bone\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                scopePrefix = "1: ";
            }

            var sb = new System.Text.StringBuilder(scopePrefix);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int prevEnd = -1;

            foreach (System.Text.RegularExpressions.Match m in matches)
            {
                string entry = $"{ToCode(m.Groups[1].Value)}→{ToCode(m.Groups[2].Value)}";
                if (!seen.Add(entry)) continue;

                if (prevEnd >= 0)
                {
                    string between = cardText[prevEnd..m.Index];
                    if (between.Contains("Doors of Night", StringComparison.OrdinalIgnoreCase) ||
                        between.Contains("Gates of Morning", StringComparison.OrdinalIgnoreCase))
                    {
                        sb.Append(" | ");
                    }
                    else if (System.Text.RegularExpressions.Regex.IsMatch(between, @"\bor\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    {
                        sb.Append(" or ");
                    }
                    else
                    {
                        sb.Append(", ");
                    }
                }

                sb.Append(entry);
                prevEnd = m.Index + m.Length;
            }

            return sb.Length > scopePrefix.Length ? sb.ToString() : "—";
        }

        private static string WrapTooltipText(string text, int maxLineLength = 65)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var words = text.Replace("\r", " ").Replace("\n", " ")
                            .Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var sb = new System.Text.StringBuilder();
            int lineLen = 0;

            foreach (var w in words)
            {
                if (lineLen > 0 && lineLen + 1 + w.Length > maxLineLength)
                {
                    sb.AppendLine();
                    lineLen = 0;
                }
                if (lineLen > 0)
                {
                    sb.Append(' ');
                    lineLen++;
                }
                sb.Append(w);
                lineLen += w.Length;
            }

            return sb.ToString();
        }

        private Dictionary<string, EnvModifierCountSetting> ExportEnvModifierCounts()
        {
            var result = new Dictionary<string, EnvModifierCountSetting>(StringComparer.OrdinalIgnoreCase);
            if (_dgvEnvModifiers == null) return result;

            foreach (DataGridViewRow row in _dgvEnvModifiers.Rows)
            {
                if (row.Tag is not EnvModifierRowInfo info) continue;
                int playVal = int.TryParse(row.Cells[4].Value?.ToString(), out int p) ? Math.Clamp(p, 0, 3) : 0;
                int sideVal = int.TryParse(row.Cells[5].Value?.ToString(), out int s) ? Math.Clamp(s, 0, 3) : 0;
                if (playVal > 0 || sideVal > 0)
                {
                    result[info.Card.Name] = new EnvModifierCountSetting { PlayCount = playVal, SideboardCount = sideVal };
                }
            }

            return result;
        }

        private (int ResPlay, int HazPlay, int SideTotal) GetActiveEnvModifierTotals()
        {
            int res = 0, haz = 0, side = 0;
            if (_dgvEnvModifiers == null) return (0, 0, 0);

            foreach (DataGridViewRow row in _dgvEnvModifiers.Rows)
            {
                if (row.Tag is not EnvModifierRowInfo info || !IsEnvModifierAnchorActive(info.RequiresKey)) continue;
                int playVal = int.TryParse(row.Cells[4].Value?.ToString(), out int p) ? Math.Clamp(p, 0, 3) : 0;
                int sideVal = int.TryParse(row.Cells[5].Value?.ToString(), out int s) ? Math.Clamp(s, 0, 3) : 0;
                if (string.Equals(info.Card.Primary, "Resource", StringComparison.OrdinalIgnoreCase)) res += playVal;
                else haz += playVal;
                side += sideVal;
            }

            return (res, haz, side);
        }

        private Panel BuildStartingCompanyPage()
        {
            var tabStarter = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpStarterGrid = new GroupBox
            {
                Text = "Starting Characters (Pool - Up to 5, Total Mind <= 20)",
                Location = new Point(16, 12),
                Size = new Size(810, 200)
            };

            BuildCharacterGrid(
                grpStarterGrid,
                _starterRows,
                5,
                42,
                30,
                ValidateWorkbenchReadiness,
                ValidateWorkbenchReadiness,
                includeBackupColumn: true);

            foreach (var row in _starterRows)
            {
                row.TxtMind.Text = ">=1";
                row.TxtDI.Text = "<=4";
            }

            var grpStarterMinimums = BuildMinimumsGroupBox(
                "Company Minimums (Across Starting Pool - Overlapping Traits Allowed)",
                16,
                220,
                810,
                98,
                maxPerItem: 5,
                _starterMinSpecies,
                _starterMinSkills,
                _starterMinSpeciesLabels,
                _starterMinSkillLabels);

            GroupBox grpStarterStatus;
            (grpStarterStatus, _rtbStarterStatus) = CreateStatusGroupBox(16, 326, 810, 336, StarterIdleStatusText);
            tabStarter.Controls.AddRange([grpStarterGrid, grpStarterMinimums, grpStarterStatus]);

            return tabStarter;
        }

        private Panel BuildWizardsAndRecruitsPage()
        {
            var tabRecruits = new Panel { Dock = DockStyle.Fill, Visible = false };

            var grpWizards = new GroupBox
            {
                Text = "Avatar / Wizard Selection (Primary: Resources | Secondary: Sideboard or Resources)",
                Location = new Point(16, 8),
                Size = new Size(810, 80)
            };

            var lblWiz1 = new Label { Text = "Primary Wizard:", Location = new Point(16, 23), Size = new Size(110, 18) };
            _cmbWizard1 = new ComboBox
            {
                Location = new Point(130, 20),
                Size = new Size(140, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbWizard1.Items.AddRange(["(None)", "Random", "Alatar", "Gandalf", "Pallando", "Radagast", "Saruman"]);
            _cmbWizard1.SelectedIndex = 1; // Random

            var lblWiz1Cop = new Label { Text = "Copies:", Location = new Point(285, 23), Size = new Size(50, 18) };
            _cmbWizard1Copies = new ComboBox
            {
                Location = new Point(335, 20),
                Size = new Size(50, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _cmbWizard1Copies.Items.AddRange(["1", "2", "3"]);
            _cmbWizard1Copies.SelectedIndex = 1; // 2 copies

            var lblWiz2 = new Label { Text = "Secondary Wizard:", Location = new Point(16, 51), Size = new Size(110, 18) };
            _cmbWizard2 = new ComboBox
            {
                Location = new Point(130, 48),
                Size = new Size(140, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _cmbWizard2.Items.AddRange(["(None)", "Random", "Alatar", "Gandalf", "Pallando", "Radagast", "Saruman"]);
            _cmbWizard2.SelectedIndex = 1; // Random

            var lblWiz2Cop = new Label { Text = "Copies:", Location = new Point(285, 51), Size = new Size(50, 18) };
            _cmbWizard2Copies = new ComboBox
            {
                Location = new Point(335, 48),
                Size = new Size(50, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _cmbWizard2Copies.Items.AddRange(["1", "2"]);
            _cmbWizard2Copies.SelectedIndex = 0; // 1 copy

            var lblWiz2Dest = new Label { Text = "Destination:", Location = new Point(405, 51), Size = new Size(75, 18) };
            _cmbWizard2Dest = new ComboBox
            {
                Location = new Point(485, 48),
                Size = new Size(110, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Enabled = false
            };
            _cmbWizard2Dest.Items.AddRange(["Sideboard", "Resources"]);
            _cmbWizard2Dest.SelectedIndex = 0;

            _cmbWizard1.SelectedIndexChanged += WizardSelection_Changed;
            _cmbWizard1Copies.SelectedIndexChanged += WizardSelection_Changed;
            _cmbWizard2.SelectedIndexChanged += WizardSelection_Changed;
            _cmbWizard2Copies.SelectedIndexChanged += WizardSelection_Changed;
            _cmbWizard2Dest.SelectedIndexChanged += WizardSelection_Changed;
            WizardSelection_Changed(null, null);

            grpWizards.Controls.AddRange([
                lblWiz1, _cmbWizard1, lblWiz1Cop, _cmbWizard1Copies,
                lblWiz2, _cmbWizard2, lblWiz2Cop, _cmbWizard2Copies,
                lblWiz2Dest, _cmbWizard2Dest
            ]);

            _grpRecruits = new GroupBox
            {
                Text = "Play Deck Characters (Resources - 0/10)",
                Location = new Point(16, 94),
                Size = new Size(810, 198)
            };

            BuildCharacterGrid(
                _grpRecruits,
                _recruitRows,
                5,
                40,
                24,
                ValidateWorkbenchReadiness,
                ValidateWorkbenchReadiness,
                includeBackupColumn: false);

            var lblOpenRecruits = new Label
            {
                Text = "Open Recruits (Any):",
                Location = new Point(16, 169),
                Size = new Size(138, 20)
            };
            _numOpenRecruits = new NumericUpDown
            {
                Location = new Point(158, 166),
                Size = new Size(54, 23),
                Minimum = 0,
                Maximum = 10,
                Value = 0
            };
            _numOpenRecruits.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
            _toolTip.SetToolTip(
                _numOpenRecruits,
                "Additional unrestricted Play Deck recruits (combined with Starting Company Backups & active rows, max 10 total).\n" +
                "Ideal when pairing with Company Minimums without filling separate rows.");

            var lblOpenRecruitsHint = new Label
            {
                Text = "extra unrestricted Play Deck recruits (combined with Backups && active rows, max 10 total).",
                Location = new Point(222, 169),
                Size = new Size(572, 20),
                ForeColor = Color.DimGray
            };

            _grpRecruits.Controls.AddRange([lblOpenRecruits, _numOpenRecruits, lblOpenRecruitsHint]);

            var grpRecruitMinimums = BuildMinimumsGroupBox(
                "Company Minimums (Play Deck / Resources Only - Overlapping Traits Allowed)",
                16,
                298,
                810,
                96,
                maxPerItem: 10,
                _recruitMinSpecies,
                _recruitMinSkills,
                _recruitMinSpeciesLabels,
                _recruitMinSkillLabels);

            var grpReserves = new GroupBox
            {
                Text = "Sideboard Characters (Sideboard - Up to 3)",
                Location = new Point(16, 400),
                Size = new Size(810, 114)
            };

            BuildCharacterGrid(
                grpReserves,
                _reserveRows,
                3,
                38,
                24,
                ValidateWorkbenchReadiness,
                ValidateWorkbenchReadiness,
                includeBackupColumn: false);

            GroupBox grpRecruitStatus;
            (grpRecruitStatus, _rtbRecruitStatus) = CreateStatusGroupBox(16, 520, 810, 144);

            tabRecruits.Controls.AddRange([grpWizards, _grpRecruits, grpRecruitMinimums, grpReserves, grpRecruitStatus]);

            return tabRecruits;
        }

        private GroupBox BuildMinimumsGroupBox(
            string title,
            int x,
            int y,
            int width,
            int height,
            int maxPerItem,
            Dictionary<string, NumericUpDown> speciesInputs,
            Dictionary<string, NumericUpDown> skillInputs,
            Dictionary<string, Label> speciesLabels,
            Dictionary<string, Label> skillLabels)
        {
            var grp = new GroupBox
            {
                Text = title,
                Location = new Point(x, y),
                Size = new Size(width, height)
            };

            string[] speciesList = ["Dwarf", "Dúnadan", "Elf", "Hobbit", "Man"];
            string[] skillList = ["Diplomat", "Ranger", "Sage", "Scout", "Warrior"];

            int colWidth = 156;
            int row1Y = 26;
            int row2Y = 58;

            for (int i = 0; i < speciesList.Length; i++)
            {
                string sp = speciesList[i];
                int colX = 16 + (i * colWidth);

                var lbl = new Label
                {
                    Text = $"{sp} (0):",
                    Location = new Point(colX, row1Y + 3),
                    Size = new Size(96, 18),
                    UseMnemonic = false
                };
                var nud = new NumericUpDown
                {
                    Location = new Point(colX + 98, row1Y),
                    Size = new Size(48, 23),
                    Minimum = 0,
                    Maximum = maxPerItem,
                    Value = 0
                };
                nud.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
                _toolTip.SetToolTip(nud, $"Minimum number of {sp} characters across this section (0-{maxPerItem}). Overlapping traits allowed.");

                speciesLabels[sp] = lbl;
                speciesInputs[sp] = nud;
                grp.Controls.AddRange([lbl, nud]);
            }

            for (int i = 0; i < skillList.Length; i++)
            {
                string sk = skillList[i];
                int colX = 16 + (i * colWidth);

                var lbl = new Label
                {
                    Text = $"{sk} (0):",
                    Location = new Point(colX, row2Y + 3),
                    Size = new Size(96, 18),
                    UseMnemonic = false
                };
                var nud = new NumericUpDown
                {
                    Location = new Point(colX + 98, row2Y),
                    Size = new Size(48, 23),
                    Minimum = 0,
                    Maximum = maxPerItem,
                    Value = 0
                };
                nud.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
                _toolTip.SetToolTip(nud, $"Minimum number of {sk} characters across this section (0-{maxPerItem}). Multi-skill characters count toward each matching skill.");

                skillLabels[sk] = lbl;
                skillInputs[sk] = nud;
                grp.Controls.AddRange([lbl, nud]);
            }

            return grp;
        }

        private void UpdateCharacterMinimumsAvailabilityCounts()
        {
            if (_starterMinSpeciesLabels.Count == 0 && _recruitMinSpeciesLabels.Count == 0) return;

            var activeSets = _getActiveSets();
            var distinctChars = _catalog.Cards
                .Where(c =>
                    string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase) &&
                    !IsAvatar(c) &&
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            foreach (var sp in _starterMinSpeciesLabels.Keys.ToList())
            {
                int count = distinctChars.Count(c => CardFilterService.MatchesCardnumCriterion(c, "Race", sp));
                _starterMinSpeciesLabels[sp].Text = $"{sp} ({count}):";
                if (_recruitMinSpeciesLabels.TryGetValue(sp, out var recLbl))
                {
                    recLbl.Text = $"{sp} ({count}):";
                }
            }

            foreach (var sk in _starterMinSkillLabels.Keys.ToList())
            {
                int count = distinctChars.Count(c => CardFilterService.MatchesCardnumCriterion(c, "Skill", sk));
                _starterMinSkillLabels[sk].Text = $"{sk} ({count}):";
                if (_recruitMinSkillLabels.TryGetValue(sk, out var recLbl))
                {
                    recLbl.Text = $"{sk} ({count}):";
                }
            }
        }

        private void BuildCharacterGrid(
            Control page,
            List<CharacterRowControls> rowList,
            int count,
            int startY,
            int rowSpacing,
            Action onRowChanged,
            Action onTextFieldExit = null,
            bool includeBackupColumn = false)
        {
            const int startX = 16;
            const int colGap = 12;
            const int skillWidth = 114;
            const int speciesWidth = 114;
            const int mindWidth = 94;
            const int diWidth = 84;
            const int prowessWidth = 94;
            const int bodyWidth = 90;
            const int backupWidth = 64;

            int x1 = startX;
            int x2 = x1 + skillWidth + colGap;
            int x3 = x2 + speciesWidth + colGap;
            int x4 = x3 + mindWidth + colGap;
            int x5 = x4 + diWidth + colGap;
            int x6 = x5 + prowessWidth + colGap;
            int x7 = x6 + bodyWidth + colGap;
            int xClear = includeBackupColumn ? (x7 + backupWidth + colGap) : x7;

            var headerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            var lblHdrSkill = new Label { Text = "Skill Focus", Location = new Point(x1, startY - 20), Size = new Size(skillWidth, 18), Font = headerFont };
            var lblHdrRace = new Label { Text = "Species / Race", Location = new Point(x2, startY - 20), Size = new Size(speciesWidth, 18), Font = headerFont };
            var lblHdrMind = new Label { Text = "Mind", Location = new Point(x3, startY - 20), Size = new Size(mindWidth, 18), Font = headerFont };
            var lblHdrDI = new Label { Text = "DI", Location = new Point(x4, startY - 20), Size = new Size(diWidth, 18), Font = headerFont };
            var lblHdrProwess = new Label { Text = "Prowess", Location = new Point(x5, startY - 20), Size = new Size(prowessWidth, 18), Font = headerFont };
            var lblHdrBody = new Label { Text = "Body", Location = new Point(x6, startY - 20), Size = new Size(bodyWidth, 18), Font = headerFont };

            _toolTip.SetToolTip(lblHdrMind, "Numeric filter or range, e.g. <=3, 2-4, >=6.");
            _toolTip.SetToolTip(lblHdrDI, "Direct Influence filter, e.g. <=4, >=2.");
            _toolTip.SetToolTip(lblHdrProwess, "Base Prowess filter or range, e.g. >=5, 3-6.");
            _toolTip.SetToolTip(lblHdrBody, "Base Body filter or range, e.g. >=8, <=7.");

            page.Controls.AddRange([lblHdrSkill, lblHdrRace, lblHdrMind, lblHdrDI, lblHdrProwess, lblHdrBody]);

            if (includeBackupColumn)
            {
                var lblHdrBackup = new Label
                {
                    Text = "Backup",
                    Location = new Point(x7, startY - 20),
                    Size = new Size(backupWidth, 18),
                    Font = headerFont,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                _toolTip.SetToolTip(lblHdrBackup, "Check to also draft a distinct backup character matching this row into Play Deck (Resources) on Step 3.");
                page.Controls.Add(lblHdrBackup);
            }

            for (int i = 0; i < count; i++)
            {
                int y = startY + (i * rowSpacing);
                var row = new CharacterRowControls
                {
                    CmbSkill = new ComboBox { Location = new Point(x1, y), Size = new Size(skillWidth, 23), DropDownStyle = ComboBoxStyle.DropDownList },
                    CmbSpecies = new ComboBox { Location = new Point(x2, y), Size = new Size(speciesWidth, 23), DropDownStyle = ComboBoxStyle.DropDownList },
                    TxtMind = new TextBox { Location = new Point(x3, y), Size = new Size(mindWidth, 23) },
                    TxtDI = new TextBox { Location = new Point(x4, y), Size = new Size(diWidth, 23) },
                    TxtProwess = new TextBox { Location = new Point(x5, y), Size = new Size(prowessWidth, 23) },
                    TxtBody = new TextBox { Location = new Point(x6, y), Size = new Size(bodyWidth, 23) },
                    BtnClear = new Button { Text = "✕", Location = new Point(xClear, y - 1), Size = new Size(28, 25), ForeColor = Color.DimGray }
                };

                row.CmbSkill.Items.AddRange(["Any", "Diplomat", "Ranger", "Sage", "Scout", "Warrior"]);
                row.CmbSkill.SelectedIndex = 0;

                row.CmbSpecies.Items.AddRange(["Any", "Dwarf", "Dúnadan", "Elf", "Hobbit", "Man"]);
                row.CmbSpecies.SelectedIndex = 0;

                if (onRowChanged != null)
                {
                    row.CmbSkill.SelectedIndexChanged += (s, e) => onRowChanged();
                    row.CmbSpecies.SelectedIndexChanged += (s, e) => onRowChanged();

                    if (onTextFieldExit != null)
                    {
                        row.TxtMind.Leave += (s, e) => onTextFieldExit();
                        row.TxtDI.Leave += (s, e) => onTextFieldExit();
                        row.TxtProwess.Leave += (s, e) => onTextFieldExit();
                        row.TxtBody.Leave += (s, e) => onTextFieldExit();
                    }
                    else
                    {
                        row.TxtMind.TextChanged += (s, e) => onRowChanged();
                        row.TxtDI.TextChanged += (s, e) => onRowChanged();
                        row.TxtProwess.TextChanged += (s, e) => onRowChanged();
                        row.TxtBody.TextChanged += (s, e) => onRowChanged();
                    }
                }
                else if (onTextFieldExit != null)
                {
                    row.TxtMind.Leave += (s, e) => onTextFieldExit();
                    row.TxtDI.Leave += (s, e) => onTextFieldExit();
                    row.TxtProwess.Leave += (s, e) => onTextFieldExit();
                    row.TxtBody.Leave += (s, e) => onTextFieldExit();
                }

                if (includeBackupColumn)
                {
                    row.ChkBackup = new CheckBox
                    {
                        Location = new Point(x7 + ((backupWidth - 16) / 2), y + 3),
                        Size = new Size(18, 18),
                        Checked = false
                    };
                    _toolTip.SetToolTip(row.ChkBackup, "Also draft a distinct character matching this row into Play Deck (Resources) on Step 3.");
                    if (onRowChanged != null)
                    {
                        row.ChkBackup.CheckedChanged += (s, e) => onRowChanged();
                    }
                    page.Controls.Add(row.ChkBackup);
                }

                row.BtnClear.Click += (s, e) =>
                {
                    row.Clear();
                    onRowChanged?.Invoke();
                };

                rowList.Add(row);
                page.Controls.AddRange([row.CmbSkill, row.CmbSpecies, row.TxtMind, row.TxtDI, row.TxtProwess, row.TxtBody, row.BtnClear]);
            }
        }

        private void UpdateSeedTooltip()
        {
            string sel = _cmbSeedRegion.SelectedItem?.ToString() ?? "";
            string tip = sel switch
            {
                "Random" =>
                    "Picks a random seed region anywhere across Middle-earth\n" +
                    "(respecting checked Region Terrains).",
                _ when !string.IsNullOrWhiteSpace(sel) =>
                    $"Starts expanding the connected region group outward from {sel}.",
                _ => string.Empty
            };
            _toolTip.SetToolTip(_cmbSeedRegion, tip);
        }

        private void PopulateSeedRegionDropdown(string preferredSelection = null)
        {
            if (_isUpdatingSeedDropdown) return;
            _isUpdatingSeedDropdown = true;
            try
            {
                string prev = preferredSelection ?? _cmbSeedRegion.SelectedItem?.ToString() ?? "Random";
                var activeSets = _getActiveSets();
                var checkedTerrains = _clbRegionTypes.CheckedItems.Cast<string>().ToList();

                var allActiveRegions = _catalog.Cards
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) &&
                                (activeSets.Count == 0 || activeSets.Contains(c.Set)))
                    .GroupBy(c => c.Name.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
                    .ToList();

                var listedRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var regCard in allActiveRegions)
                {
                    var rTypes = DeckGenerationService.GetRegionTypesForCard(regCard, _catalog.Cards, _filterService);
                    if (rTypes.Any(rt => checkedTerrains.Any(ct => CardFilterService.EqualsWithDiacriticFallback(rt, ct))))
                    {
                        listedRegions.Add(regCard.Name.Trim());
                    }
                }

                // Hybrid safety net: keep an already-selected/loaded active region selectable so validation can warn about it
                if (!string.IsNullOrWhiteSpace(prev) &&
                    !string.Equals(prev, "Random", StringComparison.OrdinalIgnoreCase) &&
                    allActiveRegions.Any(r => CardFilterService.EqualsWithDiacriticFallback(r.Name.Trim(), prev)))
                {
                    listedRegions.Add(prev);
                }

                _cmbSeedRegion.BeginUpdate();
                _cmbSeedRegion.Items.Clear();
                _cmbSeedRegion.Items.Add("Random");

                foreach (var reg in listedRegions.OrderBy(r => r, StringComparer.OrdinalIgnoreCase))
                {
                    _cmbSeedRegion.Items.Add(reg);
                }

                int idx = _cmbSeedRegion.FindStringExact(prev);
                _cmbSeedRegion.SelectedIndex = idx >= 0 ? idx : 0;
                _cmbSeedRegion.EndUpdate();
            }
            finally
            {
                _isUpdatingSeedDropdown = false;
            }
        }

        private bool IsSeedRegionExcludedByTerrains(out string seedName, out string seedTerrainsText)
        {
            seedName = _cmbSeedRegion?.SelectedItem?.ToString() ?? "Random";
            seedTerrainsText = string.Empty;

            if (string.IsNullOrWhiteSpace(seedName) ||
                string.Equals(seedName, "Random", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string targetSeed = seedName;
            var checkedTerrains = _clbRegionTypes.CheckedItems.Cast<string>().ToList();
            if (checkedTerrains.Count == 0) return false;

            var activeSets = _getActiveSets();
            var regCard = _catalog.Cards.FirstOrDefault(c =>
                string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) &&
                (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                CardFilterService.EqualsWithDiacriticFallback(c.Name, targetSeed));

            if (regCard == null) return false;

            var rTypes = DeckGenerationService.GetRegionTypesForCard(regCard, _catalog.Cards, _filterService);
            if (rTypes.Count > 0)
            {
                seedTerrainsText = string.Join(", ", rTypes);
            }

            bool isAllowed = rTypes.Any(rt =>
                checkedTerrains.Any(ct => CardFilterService.EqualsWithDiacriticFallback(rt, ct)));

            return !isAllowed;
        }

        private Dictionary<string, string> GetHeroHavenRegions(IReadOnlyList<Card> allCards, ISet<string> activeSets)
        {
            var havenRegionByHavenName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var havenName in HeroHavens)
            {
                var havenCard = FindHeroPreferredCard(allCards, activeSets, "Site", havenName);
                if (havenCard != null && !string.IsNullOrWhiteSpace(havenCard.Region))
                {
                    havenRegionByHavenName[havenCard.Name] = havenCard.Region.Trim();
                }
            }
            return havenRegionByHavenName;
        }

        private static List<string> FindShortestAllowedRegionPath(
            Dictionary<string, HashSet<string>> graph,
            string startRegion,
            IEnumerable<string> targetRegions,
            HashSet<string> allowedRegions)
        {
            var targetSet = new HashSet<string>(targetRegions ?? [], StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(startRegion) || targetSet.Count == 0 ||
                allowedRegions == null || !allowedRegions.Contains(startRegion))
            {
                return [];
            }

            if (targetSet.Contains(startRegion))
            {
                return [startRegion];
            }

            var queue = new Queue<string>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parent = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            queue.Enqueue(startRegion);
            visited.Add(startRegion);

            string destination = null;
            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                if (targetSet.Contains(current))
                {
                    destination = current;
                    break;
                }

                if (graph.TryGetValue(current, out var neighbors))
                {
                    foreach (var neighbor in neighbors)
                    {
                        if (allowedRegions.Contains(neighbor) && visited.Add(neighbor))
                        {
                            parent[neighbor] = current;
                            queue.Enqueue(neighbor);
                        }
                    }
                }
            }

            if (destination == null) return [];

            var path = new List<string> { destination };
            string curr = destination;
            while (parent.TryGetValue(curr, out var p))
            {
                path.Add(p);
                curr = p;
                if (string.Equals(curr, startRegion, StringComparison.OrdinalIgnoreCase)) break;
            }
            path.Reverse();
            return path;
        }

        private bool IsHavenReachabilityError(out string errorMessage)
        {
            errorMessage = string.Empty;
            var checkedTerrains = _clbRegionTypes.CheckedItems.Cast<string>().ToList();
            if (checkedTerrains.Count == 0) return false;

            var allCards = _catalog.Cards;
            var activeSets = _getActiveSets();
            string terrainFilter = string.Join("; ", checkedTerrains);

            var allowedRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in allCards.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                var rTypes = DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService);
                if (DeckGenerationService.MatchesRegionTypeFilter(rTypes, terrainFilter))
                {
                    allowedRegions.Add(regCard.Name.Trim());
                }
            }

            var havenRegionsByHaven = GetHeroHavenRegions(allCards, activeSets);
            var allowedHavenPairs = havenRegionsByHaven
                .Where(kvp => allowedRegions.Contains(kvp.Value))
                .ToList();

            if (allowedHavenPairs.Count == 0)
            {
                errorMessage =
                    "⚠ 'Region group must contain a haven' is checked, but no Hero haven's region matches the checked Region Terrains.\n" +
                    "Enable a haven's Region Terrain or uncheck the option.";
                return true;
            }

            string seedChoice = _cmbSeedRegion?.SelectedItem?.ToString() ?? "Random";
            if (string.IsNullOrWhiteSpace(seedChoice) ||
                string.Equals(seedChoice, "Random", StringComparison.OrdinalIgnoreCase) ||
                !allowedRegions.Contains(seedChoice))
            {
                return false;
            }

            var graph = _filterService.BuildRegionAdjacencyGraph(allCards);
            int targetRegions = (int)_numRegionCount.Value;

            int bestMinRegions = int.MaxValue;
            string bestHavenName = null;
            string bestHavenRegion = null;

            foreach (var (havenName, havenRegion) in allowedHavenPairs)
            {
                var path = FindShortestAllowedRegionPath(graph, seedChoice, [havenRegion], allowedRegions);
                if (path.Count > 0 && path.Count < bestMinRegions)
                {
                    bestMinRegions = path.Count;
                    bestHavenName = havenName;
                    bestHavenRegion = havenRegion;
                }
            }

            if (bestMinRegions == int.MaxValue)
            {
                errorMessage =
                    $"⚠ 'Region group must contain a haven': Seed Region '{seedChoice}' cannot reach any allowed haven region through the checked Region Terrains.\n" +
                    "Enable connecting Region Terrains, choose another Seed Region, or uncheck the option.";
                return true;
            }

            if (bestMinRegions > targetRegions)
            {
                errorMessage =
                    $"⚠ 'Region group must contain a haven': Seed Region '{seedChoice}' needs at least {bestMinRegions} regions to reach {bestHavenName} ({bestHavenRegion}), exceeding Region Count ({targetRegions}).\n" +
                    $"Increase Region Count to {bestMinRegions}+, choose another Seed Region, or uncheck the option.";
                return true;
            }

            return false;
        }

        private void WizardSelection_Changed(object sender, EventArgs e)
        {
            if (_isUpdatingWizardControls) return;
            _isUpdatingWizardControls = true;

            try
            {
                bool hasWiz1 = _cmbWizard1.SelectedIndex > 0;
                _cmbWizard1Copies.Enabled = hasWiz1;
                int wiz1Copies = hasWiz1 && int.TryParse(_cmbWizard1Copies.SelectedItem?.ToString(), out int c1) ? c1 : 0;

                bool canHaveWiz2 = hasWiz1 && wiz1Copies < 3;
                _cmbWizard2.Enabled = canHaveWiz2;

                if (!canHaveWiz2)
                {
                    _cmbWizard2.SelectedIndex = 0;
                    _cmbWizard2Copies.Enabled = false;
                    _cmbWizard2Dest.Enabled = false;
                }
                else
                {
                    string wiz1Name = _cmbWizard1.SelectedItem?.ToString() ?? "";
                    string wiz2Name = _cmbWizard2.SelectedItem?.ToString() ?? "";
                    if (_cmbWizard1.SelectedIndex > 1 && string.Equals(wiz1Name, wiz2Name, StringComparison.OrdinalIgnoreCase))
                    {
                        _cmbWizard2.SelectedIndex = 0;
                    }

                    bool hasWiz2 = _cmbWizard2.SelectedIndex > 0;
                    _cmbWizard2Copies.Enabled = hasWiz2;
                    _cmbWizard2Dest.Enabled = hasWiz2;

                    if (hasWiz2)
                    {
                        int maxWiz2Copies = Math.Min(2, 3 - wiz1Copies);
                        string prevWiz2Cop = _cmbWizard2Copies.SelectedItem?.ToString() ?? "1";
                        _cmbWizard2Copies.Items.Clear();
                        for (int i = 1; i <= maxWiz2Copies; i++)
                        {
                            _cmbWizard2Copies.Items.Add(i.ToString());
                        }
                        int idx = _cmbWizard2Copies.FindStringExact(prevWiz2Cop);
                        _cmbWizard2Copies.SelectedIndex = idx >= 0 ? idx : 0;

                        if (_cmbWizard2Dest.SelectedIndex < 0)
                        {
                            _cmbWizard2Dest.SelectedIndex = 0;
                        }
                    }
                    else
                    {
                        _cmbWizard2Copies.Enabled = false;
                        _cmbWizard2Dest.Enabled = false;
                    }
                }
            }
            finally
            {
                _isUpdatingWizardControls = false;
            }

            if (_dgvAllowRingTest != null)
            {
                PopulateAllowRingTestGrid();
            }

            ValidateWorkbenchReadiness();
        }

        private int GetSelectedWizard1Count()
        {
            if (_cmbWizard1.SelectedIndex > 0 && int.TryParse(_cmbWizard1Copies.SelectedItem?.ToString(), out int c1))
            {
                return c1;
            }
            return 0;
        }

        private int GetSelectedWizard2Count()
        {
            if (_cmbWizard2.Enabled && _cmbWizard2.SelectedIndex > 0 && int.TryParse(_cmbWizard2Copies.SelectedItem?.ToString(), out int c2))
            {
                return c2;
            }
            return 0;
        }

        private bool IsWizard2InSideboard()
        {
            return _cmbWizard2.Enabled && _cmbWizard2.SelectedIndex > 0 &&
                   string.Equals(_cmbWizard2Dest.SelectedItem?.ToString(), "Sideboard", StringComparison.OrdinalIgnoreCase);
        }

        private bool RunRegionsAndSitesDraft(bool silent = false)
        {
            bool FailTheater(string msg)
            {
                SetRichPlainStatus(_rtbTheaterStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, "Regions & Sites", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var checkedTerrains = _clbRegionTypes.CheckedItems.Cast<string>().ToList();
            var checkedHolds = _clbSiteTypes.CheckedItems.Cast<string>().ToList();

            if (checkedTerrains.Count == 0 || checkedHolds.Count == 0)
            {
                return FailTheater("Please select at least one Region Terrain and at least one Site Hold under Terrain & Hold Classifications.");
            }

            var activeSets = _getActiveSets();
            var allCards = _catalog.Cards;
            int targetRegions = (int)_numRegionCount.Value;
            int maxSites = (int)_numMaxSiteCount.Value;

            string terrainFilter = string.Join("; ", checkedTerrains);
            string holdFilter = string.Join("; ", checkedHolds);

            var graph = _filterService.BuildRegionAdjacencyGraph(allCards);

            var allowedRegions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var regCard in allCards.Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase)))
            {
                var rTypes = DeckGenerationService.GetRegionTypesForCard(regCard, allCards, _filterService);
                if (DeckGenerationService.MatchesRegionTypeFilter(rTypes, terrainFilter))
                {
                    allowedRegions.Add(regCard.Name.Trim());
                }
            }

            if (allowedRegions.Count == 0)
            {
                return FailTheater("No regions match the checked Region Terrains.");
            }

            string seedChoice = _cmbSeedRegion.SelectedItem?.ToString() ?? "Random";
            bool isRandomSeed = string.Equals(seedChoice, "Random", StringComparison.OrdinalIgnoreCase);

            var candidateSeeds = allCards
                .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) &&
                            (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                            allowedRegions.Contains(c.Name.Trim()))
                .Select(c => c.Name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (candidateSeeds.Count == 0)
            {
                return FailTheater("No regions in your active expansion sets match the checked Region Terrains.");
            }

            if (!isRandomSeed && !allowedRegions.Contains(seedChoice))
            {
                return FailTheater($"Selected Seed Region '{seedChoice}' is excluded by the checked Region Terrains.");
            }

            bool requireHaven = _chkRequireHavenInRegionGroup.Checked;
            HashSet<string> allowedHavenRegions = null;
            if (requireHaven)
            {
                allowedHavenRegions = GetHeroHavenRegions(allCards, activeSets).Values
                    .Where(r => allowedRegions.Contains(r))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (allowedHavenRegions.Count == 0)
                {
                    return FailTheater("'Region group must contain a haven' is checked, but no Hero haven's region matches the checked Region Terrains.");
                }

                if (isRandomSeed)
                {
                    candidateSeeds = [.. candidateSeeds.Where(seed =>
                    {
                        var path = FindShortestAllowedRegionPath(graph, seed, allowedHavenRegions, allowedRegions);
                        return path.Count > 0 && path.Count <= targetRegions;
                    })];

                    if (candidateSeeds.Count == 0)
                    {
                        return FailTheater($"No active region can reach an allowed haven region within Region Count ({targetRegions}).");
                    }
                }
                else
                {
                    var checkPath = FindShortestAllowedRegionPath(graph, seedChoice, allowedHavenRegions, allowedRegions);
                    if (checkPath.Count == 0 || checkPath.Count > targetRegions)
                    {
                        return FailTheater($"Seed Region '{seedChoice}' cannot reach an allowed haven region within Region Count ({targetRegions}).");
                    }
                }
            }

            const int maxAttempts = 50;
            string bestSeed = seedChoice;
            List<string> bestCluster = [];
            int bestScore = -1;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                string trialSeed = isRandomSeed
                    ? candidateSeeds[Random.Shared.Next(candidateSeeds.Count)]
                    : seedChoice;

                var trialCluster = new List<string> { trialSeed };
                ExpandClusterToTarget(graph, trialCluster, targetRegions, allowedRegions);

                if (requireHaven && !trialCluster.Any(r => allowedHavenRegions.Contains(r)))
                {
                    var reachablePaths = allowedHavenRegions
                        .Select(hr => FindShortestAllowedRegionPath(graph, trialSeed, [hr], allowedRegions))
                        .Where(p => p.Count > 0 && p.Count <= targetRegions)
                        .ToList();

                    if (reachablePaths.Count > 0)
                    {
                        var chosenPath = reachablePaths[Random.Shared.Next(reachablePaths.Count)];
                        trialCluster = [.. chosenPath];
                        ExpandClusterToTarget(graph, trialCluster, targetRegions, allowedRegions);
                    }
                }

                int matchingSiteCount = allCards
                    .Where(c =>
                        string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase) &&
                        (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                        trialCluster.Contains(c.Region, StringComparer.OrdinalIgnoreCase) &&
                        DeckGenerationService.MatchesSiteTypeFilter(c, holdFilter) &&
                        DeckGenerationService.MatchesRegionTypeFilter(DeckGenerationService.GetRegionTypesForCard(c, allCards, _filterService), terrainFilter))
                    .Select(c => c.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                bool meetsRegions = trialCluster.Count >= targetRegions;
                bool hasSites = matchingSiteCount > 0;
                bool withinMaxSites = hasSites && matchingSiteCount <= maxSites;

                int regionScore = meetsRegions ? 100000 : trialCluster.Count * 1000;
                int sitePresenceScore = hasSites ? 10000 : 0;
                int score = regionScore + sitePresenceScore;

                if (score >= bestScore)
                {
                    bestScore = score;
                    bestSeed = trialSeed;
                    bestCluster = trialCluster;
                }

                if (meetsRegions && withinMaxSites)
                {
                    bestSeed = trialSeed;
                    bestCluster = trialCluster;
                    break;
                }
            }

            var draftedSitesAndRegions = new List<Card>();
            var addedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var havenName in HeroHavens)
            {
                var havenCard = FindHeroPreferredCard(allCards, activeSets, "Site", havenName);
                if (havenCard != null && addedNames.Add(havenCard.Name))
                {
                    draftedSitesAndRegions.Add(havenCard);
                }
            }

            foreach (var regName in bestCluster)
            {
                var regCard = FindHeroPreferredCard(allCards, activeSets, "Region", regName);
                if (regCard != null && addedNames.Add(regCard.Name))
                {
                    draftedSitesAndRegions.Add(regCard);
                }
            }

            var matchingAdventureSites = allCards
                .Where(c =>
                    string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase) &&
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    bestCluster.Contains(c.Region, StringComparer.OrdinalIgnoreCase) &&
                    DeckGenerationService.MatchesSiteTypeFilter(c, holdFilter) &&
                    DeckGenerationService.MatchesRegionTypeFilter(DeckGenerationService.GetRegionTypesForCard(c, allCards, _filterService), terrainFilter))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null && !addedNames.Contains(c.Name))
                .ToList();

            int totalAvailableAdvSites = matchingAdventureSites.Count;
            bool wasCappedByMax = totalAvailableAdvSites > maxSites;
            IEnumerable<Card> selectedAdventureSites = wasCappedByMax
                ? matchingAdventureSites.OrderBy(_ => Random.Shared.Next()).Take(maxSites)
                : matchingAdventureSites;

            foreach (var site in selectedAdventureSites)
            {
                if (addedNames.Add(site.Name))
                {
                    draftedSitesAndRegions.Add(site);
                }
            }

            _deck.Sites.Clear();
            _deck.Sites.AddRange(draftedSitesAndRegions);

            // Draft Environment Anchors & active Terrain/Site Modifiers directly into Resources/Hazards/Sideboard
            var usedCountsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in _deck.Pool.Concat(_deck.Resources).Concat(_deck.Hazards).Concat(_deck.Sideboard))
            {
                usedCountsByName[c.Name] = usedCountsByName.GetValueOrDefault(c.Name, 0) + 1;
            }

            int resCap = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Resources.Count);
            int hazCap = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Hazards.Count);
            int sideCap = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count);

            List<Card> DraftEnvCopies(Card card, List<Card> targetSection, int requested, ref int cap)
            {
                var added = new List<Card>();
                if (card == null || requested <= 0 || cap <= 0) return added;
                int max = string.Equals(card.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
                int cur = usedCountsByName.GetValueOrDefault(card.Name, 0);
                while (added.Count < requested && cap > 0 && cur < max)
                {
                    targetSection.Add(card);
                    cur++;
                    usedCountsByName[card.Name] = cur;
                    added.Add(card);
                    cap--;
                }
                return added;
            }

            Card gomCard = FindHeroPreferredCard(allCards, activeSets, "Resource", "Gates of Morning");
            Card donCard = FindHeroPreferredCard(allCards, activeSets, "Hazard", "Doors of Night");
            Card twilightCard = allCards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    CardFilterService.EqualsWithDiacriticFallback(c.Name, "Twilight"))
                .OrderBy(c => string.Equals(c.Alignment, "Neutral", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .FirstOrDefault();

            var draftedEnvAnchors = new List<Card>();
            var warnings = new List<string>();

            var dResGom = DraftEnvCopies(gomCard, _deck.Resources, (int)_numResGatesOfMorning.Value, ref resCap);
            var dSideGom = DraftEnvCopies(gomCard, _deck.Sideboard, (int)_numSideGatesOfMorning.Value, ref sideCap);
            var dHazDon = DraftEnvCopies(donCard, _deck.Hazards, (int)_numHazDoorsOfNight.Value, ref hazCap);
            var dSideDon = DraftEnvCopies(donCard, _deck.Sideboard, (int)_numSideDoorsOfNight.Value, ref sideCap);
            var dResTwi = DraftEnvCopies(twilightCard, _deck.Resources, (int)_numResTwilight.Value, ref resCap);
            var dSideResTwi = DraftEnvCopies(twilightCard, _deck.Sideboard, (int)_numSideTwilight.Value, ref sideCap);
            var dHazTwi = DraftEnvCopies(twilightCard, _deck.Hazards, (int)_numHazTwilight.Value, ref hazCap);
            var dSideHazTwi = DraftEnvCopies(twilightCard, _deck.Sideboard, (int)_numSideHazTwilight.Value, ref sideCap);

            draftedEnvAnchors.AddRange(dResGom);
            draftedEnvAnchors.AddRange(dSideGom);
            draftedEnvAnchors.AddRange(dHazDon);
            draftedEnvAnchors.AddRange(dSideDon);
            draftedEnvAnchors.AddRange(dResTwi);
            draftedEnvAnchors.AddRange(dSideResTwi);
            draftedEnvAnchors.AddRange(dHazTwi);
            draftedEnvAnchors.AddRange(dSideHazTwi);

            if (dResGom.Count < (int)_numResGatesOfMorning.Value) warnings.Add($"Resources Gates of Morning Shortfall: Drafted {dResGom.Count} of {(int)_numResGatesOfMorning.Value}.");
            if (dSideGom.Count < (int)_numSideGatesOfMorning.Value) warnings.Add($"Sideboard Gates of Morning Shortfall: Drafted {dSideGom.Count} of {(int)_numSideGatesOfMorning.Value}.");
            if (dHazDon.Count < (int)_numHazDoorsOfNight.Value) warnings.Add($"Hazards Doors of Night Shortfall: Drafted {dHazDon.Count} of {(int)_numHazDoorsOfNight.Value}.");
            if (dSideDon.Count < (int)_numSideDoorsOfNight.Value) warnings.Add($"Sideboard Doors of Night Shortfall: Drafted {dSideDon.Count} of {(int)_numSideDoorsOfNight.Value}.");
            if (dResTwi.Count < (int)_numResTwilight.Value) warnings.Add($"Resources Twilight Shortfall: Drafted {dResTwi.Count} of {(int)_numResTwilight.Value}.");
            if (dSideResTwi.Count < (int)_numSideTwilight.Value) warnings.Add($"Sideboard Twilight (Res) Shortfall: Drafted {dSideResTwi.Count} of {(int)_numSideTwilight.Value}.");
            if (dHazTwi.Count < (int)_numHazTwilight.Value) warnings.Add($"Hazards Twilight Shortfall: Drafted {dHazTwi.Count} of {(int)_numHazTwilight.Value}.");
            if (dSideHazTwi.Count < (int)_numSideHazTwilight.Value) warnings.Add($"Sideboard Twilight (Haz) Shortfall: Drafted {dSideHazTwi.Count} of {(int)_numSideHazTwilight.Value}.");

            var draftedEnvMods = new List<Card>();
            if (_dgvEnvModifiers != null)
            {
                foreach (DataGridViewRow row in _dgvEnvModifiers.Rows)
                {
                    if (row.Tag is not EnvModifierRowInfo info || !IsEnvModifierAnchorActive(info.RequiresKey)) continue;
                    int playReq = int.TryParse(row.Cells[4].Value?.ToString(), out int p) ? Math.Clamp(p, 0, 3) : 0;
                    int sideReq = int.TryParse(row.Cells[5].Value?.ToString(), out int s) ? Math.Clamp(s, 0, 3) : 0;
                    bool isRes = string.Equals(info.Card.Primary, "Resource", StringComparison.OrdinalIgnoreCase);

                    if (playReq > 0)
                    {
                        var addedPlay = isRes
                            ? DraftEnvCopies(info.Card, _deck.Resources, playReq, ref resCap)
                            : DraftEnvCopies(info.Card, _deck.Hazards, playReq, ref hazCap);
                        draftedEnvMods.AddRange(addedPlay);
                        if (addedPlay.Count < playReq)
                        {
                            warnings.Add($"{(isRes ? "Resources" : "Hazards")} {info.Card.Name} Shortfall: Drafted {addedPlay.Count} of {playReq}.");
                        }
                    }

                    if (sideReq > 0)
                    {
                        var addedSide = DraftEnvCopies(info.Card, _deck.Sideboard, sideReq, ref sideCap);
                        draftedEnvMods.AddRange(addedSide);
                        if (addedSide.Count < sideReq)
                        {
                            warnings.Add($"Sideboard {info.Card.Name} Shortfall: Drafted {addedSide.Count} of {sideReq}.");
                        }
                    }
                }
            }

            _deck.SortSections();

            if (!silent)
            {
                NotifyDeckChanged(DeckSectionType.Sites);
            }

            int finalHavens = draftedSitesAndRegions.Count(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) && string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase));
            int finalRegions = draftedSitesAndRegions.Count(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase));
            int finalAdvSites = draftedSitesAndRegions.Count(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) && !string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase));

            string capNote = wasCappedByMax ? $" (capped from {totalAvailableAdvSites} available)" : string.Empty;
            string regionListStr = string.Join(", ", bestCluster.OrderBy(r => r, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort()));
            var draftedAdvSiteCards = draftedSitesAndRegions
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) && !string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase))
                .ToList();
            string advSitesStr = draftedAdvSiteCards.Count > 0 ? FormatCardCountList(draftedAdvSiteCards) : "(None)";

            var bullets = new List<(string Label, string Value)>
            {
                ("Regions:", regionListStr),
                ("Sites:", advSitesStr)
            };

            if (draftedEnvAnchors.Count > 0)
            {
                bullets.Add(("Env Anchors:", FormatCardCountList(draftedEnvAnchors)));
            }
            if (draftedEnvMods.Count > 0)
            {
                bullets.Add(("Env Modifiers:", FormatCardCountList(draftedEnvMods)));
            }

            if (bestCluster.Count < targetRegions)
            {
                warnings.Add($"Region Shortfall: Found only {bestCluster.Count} of {targetRegions} connected regions matching checked terrains.");
            }
            if (finalAdvSites == 0)
            {
                warnings.Add("Site Shortfall: 0 adventure sites matched the checked Site Holds inside these regions.");
            }

            SetRichBulletedStatus(
                _rtbTheaterStatus,
                $"Drafted {draftedSitesAndRegions.Count} {Plural(draftedSitesAndRegions.Count, "card")} ({finalHavens} {Plural(finalHavens, "Haven")}, {finalRegions} {Plural(finalRegions, "Region")}, {finalAdvSites} {Plural(finalAdvSites, "Site")}{capNote}). Seed: {bestSeed}",
                [bullets],
                warnings);
            return true;
        }

        private bool RunStartingCompanyDraft(bool silent = false)
        {
            bool FailStarter(string msg, string caption = "Starting Company")
            {
                SetRichPlainStatus(_rtbStarterStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            var activeRows = _starterRows.Where(r => r.IsActive).ToList();
            if (activeRows.Count == 0)
            {
                SetRichPlainStatus(_rtbStarterStatus, "No starting company rows configured (0 characters drafted into Pool).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            var activeSets = _getActiveSets();
            var allCards = _catalog.Cards;

            var draftedRegions = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var havenSites = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(c.Site, "Haven", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (draftedRegions.Count == 0 && havenSites.Count == 0)
            {
                return FailStarter("Starting Company requires regions/havens in the Site deck (run Regions & Sites first).");
            }

            var localHavens = havenSites
                .Where(h => !string.IsNullOrWhiteSpace(h.Region) && draftedRegions.Contains(h.Region.Trim()))
                .ToList();

            var slotSpecs = new List<CharacterSlotSpec>(activeRows.Count);
            for (int i = 0; i < activeRows.Count; i++)
            {
                var t1 = GetCandidatesForCharacterRow(activeRows[i], allCards, activeSets, draftedRegions, localHavens);
                var t1Ids = new HashSet<string>(t1.Select(c => c.Id), StringComparer.OrdinalIgnoreCase);

                var t2 = GetCandidatesForCharacterRow(activeRows[i], allCards, activeSets, null, null)
                    .Where(c => !t1Ids.Contains(c.Id))
                    .ToList();

                int combinedCount = t1.Count + t2.Count;
                if (combinedCount == 0)
                {
                    return FailStarter($"No matching characters found for Starting Company Row {i + 1} in your active expansion sets.");
                }

                int rowMinMind = t1.Concat(t2).Min(c => ParseCardMind(c.Mind));
                slotSpecs.Add(new CharacterSlotSpec(i, t1, t2, rowMinMind));
            }

            int minPossibleMindSum = slotSpecs.Sum(s => s.MinMind);
            if (minPossibleMindSum > 20)
            {
                return FailStarter(
                    $"Cannot draft starting company: The minimum possible Mind sum for your selected rows is {minPossibleMindSum}, which exceeds the official 20-Mind starting pool limit.\n\n" +
                    "Please lower your Mind thresholds or clear one of the rows.",
                    "Starting Company (20-Mind Limit)");
            }

            var minSpecies = _starterMinSpecies
                .Where(kv => kv.Value.Value > 0)
                .ToDictionary(kv => kv.Key, kv => (int)kv.Value.Value, StringComparer.OrdinalIgnoreCase);
            var minSkills = _starterMinSkills
                .Where(kv => kv.Value.Value > 0)
                .ToDictionary(kv => kv.Key, kv => (int)kv.Value.Value, StringComparer.OrdinalIgnoreCase);

            var baseUsedTitles = new HashSet<string>(
                _deck.Resources.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)).Select(c => c.Name)
                .Concat(_deck.Sideboard.Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)).Select(c => c.Name)),
                StringComparer.OrdinalIgnoreCase);

            List<Card> bestCompany = null;
            int bestScore = -1;
            int tiedBestCount = 0;
            int bestT1Count = 0;
            int bestT2Count = 0;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                var usedTitles = new HashSet<string>(baseUsedTitles, StringComparer.OrdinalIgnoreCase);
                if (!TryPickQuotaGuidedCharacterGroup(
                    slotSpecs,
                    minSpecies,
                    minSkills,
                    usedTitles,
                    maxTotalMind: 20,
                    allowDuplicateNonUnique: false,
                    out var picked,
                    out int t1Count,
                    out int t2Count))
                {
                    continue;
                }

                int score = t1Count;
                if (score > bestScore)
                {
                    bestCompany = picked;
                    bestScore = score;
                    tiedBestCount = 1;
                    bestT1Count = t1Count;
                    bestT2Count = t2Count;
                }
                else if (score == bestScore && Random.Shared.Next(++tiedBestCount) == 0)
                {
                    bestCompany = picked;
                    bestT1Count = t1Count;
                    bestT2Count = t2Count;
                }
            }

            if (bestCompany == null)
            {
                return FailStarter(
                    "Unable to find a valid starting company combination matching your rows, Company Minimums, and <= 20 Mind limit (after 100 attempts).\n\n" +
                    "Try broadening filters, lowering Mind thresholds, or reducing Company Minimums.");
            }

            _deck.Pool.Clear();
            _deck.Pool.AddRange(bestCompany);
            _deck.SortSections();

            if (!silent)
            {
                NotifyDeckChanged(DeckSectionType.Pool);
            }

            int finalMind = bestCompany.Sum(c => ParseCardMind(c.Mind));
            string companyNames = string.Join(", ", bestCompany
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .Select(c => $"{c.Name} ({c.Mind} Mind)"));

            var tierParts = new List<string>();
            if (bestT1Count > 0) tierParts.Add($"{bestT1Count} {Plural(bestT1Count, "local region")}");
            if (bestT2Count > 0) tierParts.Add($"{bestT2Count} other");
            string tierNote = bestT2Count == 0
                ? " [All from drafted regions]"
                : $" [{string.Join(", ", tierParts)}]";

            var bullets = new List<(string Label, string Value)>
            {
                ("Starting Pool:", companyNames)
            };

            var activeMinimumSummaries = minSpecies.Select(kv => $"{kv.Key} >= {kv.Value}")
                .Concat(minSkills.Select(kv => $"{kv.Key} >= {kv.Value}"))
                .ToList();
            if (activeMinimumSummaries.Count > 0)
            {
                bullets.Add(("Minimums Met:", string.Join(", ", activeMinimumSummaries)));
            }

            SetRichBulletedStatus(
                _rtbStarterStatus,
                $"Drafted {bestCompany.Count} starting {(bestCompany.Count == 1 ? "character" : "characters")} (Total Mind: {finalMind}/20){tierNote}:",
                [bullets]);
            return true;
        }

        private bool RunNonStartingCharactersDraft(bool silent = false)
        {
            bool FailRecruits(string msg, string caption = "Wizards & Recruits")
            {
                SetRichPlainStatus(_rtbRecruitStatus, $"⚠ {msg}", Color.Firebrick, FontStyle.Bold);
                if (!silent)
                {
                    MessageBox.Show(this, msg, caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }

            int wiz1Count = GetSelectedWizard1Count();
            int wiz2Count = GetSelectedWizard2Count();
            var backupStarterRows = _starterRows
                .Select((Row, Index) => (Row, RowNumber: Index + 1))
                .Where(x => x.Row.IsActive && x.Row.ChkBackup?.Checked == true)
                .ToList();
            var activeRecruitRows = _recruitRows.Where(r => r.IsActive).ToList();
            int openRecruitCount = (int)_numOpenRecruits.Value;
            var activeReserveRows = _reserveRows.Where(r => r.IsActive).ToList();

            int totalResourcesRecruits = backupStarterRows.Count + activeRecruitRows.Count + openRecruitCount;

            if (wiz1Count == 0 && wiz2Count == 0 && totalResourcesRecruits == 0 && activeReserveRows.Count == 0)
            {
                SetRichPlainStatus(_rtbRecruitStatus, "No Wizards or additional characters configured (0 characters drafted).", Color.FromArgb(74, 85, 104), FontStyle.Italic);
                return true;
            }

            if (totalResourcesRecruits > 10)
            {
                ValidateWorkbenchReadiness();
                return FailRecruits($"Selection exceeds the 10-character limit for Play Deck Characters ({totalResourcesRecruits}/10).");
            }

            int wizInSide = IsWizard2InSideboard() ? wiz2Count : 0;
            int totalSideboardChars = activeReserveRows.Count + wizInSide;
            if (totalSideboardChars > (int)_numSideboardSize.Value)
            {
                ValidateWorkbenchReadiness();
                return FailRecruits(
                    $"Sideboard characters ({totalSideboardChars}) exceed the Sideboard Size limit ({(int)_numSideboardSize.Value}) set in General Settings.",
                    "Sideboard Size Limit");
            }

            var activeSets = _getActiveSets();
            var allCards = _catalog.Cards;

            var allWizards = allCards.Where(c =>
                string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.Race, "Wizard", StringComparison.OrdinalIgnoreCase) &&
                (activeSets.Count == 0 || activeSets.Contains(c.Set))).ToList();

            string wiz1Choice = wiz1Count > 0 ? _cmbWizard1.SelectedItem.ToString() : string.Empty;
            string wiz2Choice = wiz2Count > 0 ? _cmbWizard2.SelectedItem.ToString() : string.Empty;

            bool isWiz1Random = string.Equals(wiz1Choice, "Random", StringComparison.OrdinalIgnoreCase);
            bool isWiz2Random = string.Equals(wiz2Choice, "Random", StringComparison.OrdinalIgnoreCase);

            if (wiz1Count > 0 && !isWiz1Random &&
                allWizards.FirstOrDefault(w => CardFilterService.EqualsWithDiacriticFallback(w.Name, wiz1Choice)) == null)
            {
                return FailRecruits($"Could not find Primary Wizard '{wiz1Choice}' in your active expansion sets.");
            }

            if (wiz1Count > 0 && isWiz1Random && allWizards.Count == 0)
            {
                return FailRecruits("No Wizards found in your active expansion sets.");
            }

            var draftedRegions = new HashSet<string>(
                _deck.Sites
                    .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(c.Name))
                    .Select(c => c.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var allSitesInDeck = _deck.Sites
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (allSitesInDeck.Count == 0 && (totalResourcesRecruits > 0 || activeReserveRows.Count > 0))
            {
                return FailRecruits("Wizards & Recruits requires sites/havens in the Site deck (run Regions & Sites first).");
            }

            var tier1Sites = allSitesInDeck
                .Where(s =>
                    !string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(s.Region) && draftedRegions.Contains(s.Region.Trim())))
                .ToList();

            var resourcesSlotSpecs = new List<CharacterSlotSpec>();
            var reserveRowSpecs = new List<(int RowNum, List<Card> Tier1, List<Card> Tier2)>();

            (List<Card> T1, List<Card> T2) BuildSlotCandidates(CharacterRowControls row)
            {
                var t1 = tier1Sites.Count > 0
                    ? GetCandidatesForCharacterRow(row, allCards, activeSets, null, tier1Sites)
                        .Where(c => SatisfiesRecruitSiteRequirement(c, allSitesInDeck))
                        .ToList()
                    : [];
                var t1Ids = new HashSet<string>(t1.Select(c => c.Id), StringComparer.OrdinalIgnoreCase);

                var t2 = GetCandidatesForCharacterRow(row, allCards, activeSets, null, null)
                    .Where(c => !t1Ids.Contains(c.Id) && SatisfiesRecruitSiteRequirement(c, allSitesInDeck))
                    .ToList();

                return (t1, t2);
            }

            foreach (var (row, rowNum) in backupStarterRows)
            {
                var (t1, t2) = BuildSlotCandidates(row);
                if (t1.Count == 0 && t2.Count == 0)
                {
                    return FailRecruits($"No matching characters found for Starting Company Backup Row {rowNum} whose Site Requirement is satisfied by the drafted Site deck.");
                }
                resourcesSlotSpecs.Add(new CharacterSlotSpec(resourcesSlotSpecs.Count, t1, t2, 0));
            }

            for (int i = 0; i < activeRecruitRows.Count; i++)
            {
                var (t1, t2) = BuildSlotCandidates(activeRecruitRows[i]);
                if (t1.Count == 0 && t2.Count == 0)
                {
                    return FailRecruits($"No matching characters found for Play Deck Character Row {i + 1} whose Site Requirement is satisfied by the drafted Site deck.");
                }
                resourcesSlotSpecs.Add(new CharacterSlotSpec(resourcesSlotSpecs.Count, t1, t2, 0));
            }

            if (openRecruitCount > 0)
            {
                var openRow = new CharacterRowControls
                {
                    CmbSkill = new ComboBox { Items = { "Any" }, SelectedIndex = 0 },
                    CmbSpecies = new ComboBox { Items = { "Any" }, SelectedIndex = 0 },
                    TxtMind = new TextBox(),
                    TxtDI = new TextBox(),
                    TxtProwess = new TextBox(),
                    TxtBody = new TextBox()
                };
                var (openT1, openT2) = BuildSlotCandidates(openRow);
                if (openT1.Count == 0 && openT2.Count == 0)
                {
                    return FailRecruits("No eligible non-Avatar characters found for Open Recruits whose Site Requirement is satisfied by the drafted Site deck.");
                }
                for (int i = 0; i < openRecruitCount; i++)
                {
                    resourcesSlotSpecs.Add(new CharacterSlotSpec(resourcesSlotSpecs.Count, openT1, openT2, 0));
                }
            }

            for (int i = 0; i < activeReserveRows.Count; i++)
            {
                var (t1, t2) = BuildSlotCandidates(activeReserveRows[i]);
                if (t1.Count == 0 && t2.Count == 0)
                {
                    return FailRecruits($"No matching characters found for Sideboard Character Row {i + 1} whose Site Requirement is satisfied by the drafted Site deck.");
                }
                reserveRowSpecs.Add((i + 1, t1, t2));
            }

            var recruitMinSpecies = _recruitMinSpecies
                .Where(kv => kv.Value.Value > 0)
                .ToDictionary(kv => kv.Key, kv => (int)kv.Value.Value, StringComparer.OrdinalIgnoreCase);
            var recruitMinSkills = _recruitMinSkills
                .Where(kv => kv.Value.Value > 0)
                .ToDictionary(kv => kv.Key, kv => (int)kv.Value.Value, StringComparer.OrdinalIgnoreCase);

            List<Card> finalRecruits = null;
            List<Card> finalReserves = null;
            int bestScore = -1;
            int tiedBestCount = 0;
            int bestT1Count = 0;
            int bestT2Count = 0;
            string lastFailureReason = null;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                var attemptRecruits = new List<Card>();
                var attemptReserves = new List<Card>();
                var usedTitles = new HashSet<string>(_deck.Pool.Select(c => c.Name), StringComparer.OrdinalIgnoreCase);

                string chosenPrimaryWizardName = null;
                if (wiz1Count > 0)
                {
                    Card wiz1Card = isWiz1Random
                        ? allWizards[Random.Shared.Next(allWizards.Count)]
                        : allWizards.First(w => CardFilterService.EqualsWithDiacriticFallback(w.Name, wiz1Choice));

                    chosenPrimaryWizardName = wiz1Card.Name;
                    for (int i = 0; i < wiz1Count; i++) attemptRecruits.Add(wiz1Card);
                    usedTitles.Add(wiz1Card.Name);
                }

                if (wiz2Count > 0)
                {
                    var remainingWizards = allWizards
                        .Where(w => !string.Equals(w.Name, chosenPrimaryWizardName, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    Card wiz2Card = isWiz2Random
                        ? (remainingWizards.Count > 0 ? remainingWizards[Random.Shared.Next(remainingWizards.Count)] : null)
                        : remainingWizards.FirstOrDefault(w => CardFilterService.EqualsWithDiacriticFallback(w.Name, wiz2Choice));

                    if (wiz2Card == null)
                    {
                        lastFailureReason = $"Could not find distinct Secondary Wizard '{wiz2Choice}' in your active expansion sets.";
                        continue;
                    }

                    bool toSideboard = IsWizard2InSideboard();
                    for (int i = 0; i < wiz2Count; i++)
                    {
                        if (toSideboard) attemptReserves.Add(wiz2Card);
                        else attemptRecruits.Add(wiz2Card);
                    }
                    usedTitles.Add(wiz2Card.Name);
                }

                int resT1 = 0;
                int resT2 = 0;
                if (resourcesSlotSpecs.Count > 0)
                {
                    if (!TryPickQuotaGuidedCharacterGroup(
                        resourcesSlotSpecs,
                        recruitMinSpecies,
                        recruitMinSkills,
                        usedTitles,
                        maxTotalMind: null,
                        allowDuplicateNonUnique: true,
                        out var pickedRecruits,
                        out resT1,
                        out resT2))
                    {
                        lastFailureReason = "Not enough distinct matching characters to satisfy Play Deck Character rows and Resources Company Minimums.";
                        continue;
                    }
                    attemptRecruits.AddRange(pickedRecruits);
                }
                else if (recruitMinSpecies.Count > 0 || recruitMinSkills.Count > 0)
                {
                    lastFailureReason = "Resources Company Minimums are set with 0 Play Deck Character slots.";
                    continue;
                }

                int resvT1 = 0;
                int resvT2 = 0;
                bool failedReserve = false;

                foreach (var (RowNum, Tier1, Tier2) in reserveRowSpecs.OrderBy(_ => Random.Shared.Next()))
                {
                    var availT1 = Tier1.Where(c => !usedTitles.Contains(c.Name)).ToList();
                    Card chosen = null;
                    if (availT1.Count > 0)
                    {
                        chosen = availT1[Random.Shared.Next(availT1.Count)];
                        resvT1++;
                    }
                    else
                    {
                        var availT2 = Tier2.Where(c => !usedTitles.Contains(c.Name)).ToList();
                        if (availT2.Count > 0)
                        {
                            chosen = availT2[Random.Shared.Next(availT2.Count)];
                            resvT2++;
                        }
                    }

                    if (chosen == null)
                    {
                        lastFailureReason = $"Not enough distinct matching characters to fill Sideboard Character Row {RowNum}.";
                        failedReserve = true;
                        break;
                    }

                    attemptReserves.Add(chosen);
                    if (string.Equals(chosen.Unique, "Unique", StringComparison.OrdinalIgnoreCase))
                    {
                        usedTitles.Add(chosen.Name);
                    }
                }

                if (failedReserve) continue;

                int totalT1 = resT1 + resvT1;
                int totalT2 = resT2 + resvT2;
                if (totalT1 > bestScore)
                {
                    finalRecruits = attemptRecruits;
                    finalReserves = attemptReserves;
                    bestScore = totalT1;
                    tiedBestCount = 1;
                    bestT1Count = totalT1;
                    bestT2Count = totalT2;
                }
                else if (totalT1 == bestScore && Random.Shared.Next(++tiedBestCount) == 0)
                {
                    finalRecruits = attemptRecruits;
                    finalReserves = attemptReserves;
                    bestT1Count = totalT1;
                    bestT2Count = totalT2;
                }
            }

            if (finalRecruits == null || finalReserves == null)
            {
                return FailRecruits(lastFailureReason ?? "Unable to draft Wizards & Recruits with current criteria.");
            }

            _deck.Resources.AddRange(finalRecruits);
            _deck.Sideboard.AddRange(finalReserves);
            _deck.SortSections();

            if (!silent)
            {
                NotifyDeckChanged(finalRecruits.Count > 0 ? DeckSectionType.Resources : DeckSectionType.Sideboard);
            }

            string recruitNames = finalRecruits.Count > 0 ? FormatCardCountList(finalRecruits) : "(None)";
            string reserveNames = finalReserves.Count > 0 ? FormatCardCountList(finalReserves) : "(None)";

            int draftedWizCount = finalRecruits.Concat(finalReserves).Count(IsAvatar);
            int totalRecruitSlotCount = resourcesSlotSpecs.Count + reserveRowSpecs.Count;
            var bracketParts = new List<string>();
            if (draftedWizCount > 0)
            {
                bracketParts.Add($"{draftedWizCount} {(draftedWizCount == 1 ? "Wizard" : "Wizards")}");
            }
            if (totalRecruitSlotCount > 0)
            {
                if (bestT1Count > 0)
                {
                    bracketParts.Add($"{bestT1Count} {(bestT1Count == 1 ? "local site" : "local sites")}");
                }
                if (bestT2Count > 0)
                {
                    bracketParts.Add($"{bestT2Count} other");
                }
            }

            string tierNote = bracketParts.Count > 0
                ? (draftedWizCount == 0 && bestT2Count == 0
                    ? " [All from local sites]"
                    : $" [{string.Join(", ", bracketParts)}]")
                : string.Empty;

            var wizardNotes = new List<string>();
            if (allSitesInDeck.Count > 0)
            {
                var draftedWizards = finalRecruits.Concat(finalReserves)
                    .Where(IsAvatar)
                    .Select(w => w.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase);

                foreach (var wizName in draftedWizards)
                {
                    string landSite = null;
                    if (CardFilterService.EqualsWithDiacriticFallback(wizName, "Saruman")) landSite = "Isengard";
                    else if (CardFilterService.EqualsWithDiacriticFallback(wizName, "Radagast")) landSite = "Rhosgobel";

                    if (landSite != null && !allSitesInDeck.Any(s => CardFilterService.EqualsWithDiacriticFallback(s.Name, landSite)))
                    {
                        wizardNotes.Add($"{wizName}'s home site ({landSite}) is not in the Site deck (deploys at a haven).");
                    }
                }
            }

            var bullets = new List<(string Label, string Value)>
            {
                ("Resources:", recruitNames),
                ("Sideboard:", reserveNames)
            };

            var activeMinimumSummaries = recruitMinSpecies.Select(kv => $"{kv.Key} >= {kv.Value}")
                .Concat(recruitMinSkills.Select(kv => $"{kv.Key} >= {kv.Value}"))
                .ToList();
            if (activeMinimumSummaries.Count > 0)
            {
                bullets.Add(("Resources Minimums Met:", string.Join(", ", activeMinimumSummaries)));
            }

            if (wizardNotes.Count > 0)
            {
                bullets.Add(("Note:", string.Join(" ", wizardNotes)));
            }

            SetRichBulletedStatus(
                _rtbRecruitStatus,
                $"Drafted {finalRecruits.Count} into Resources and {finalReserves.Count} into Sideboard{tierNote}:",
                [bullets]);

            return true;
        }

        private sealed record CharacterSlotSpec(
            int OriginalIndex,
            List<Card> Tier1,
            List<Card> Tier2,
            int MinMind);

        private static bool TryPickQuotaGuidedCharacterGroup(
            List<CharacterSlotSpec> slotSpecs,
            Dictionary<string, int> minSpecies,
            Dictionary<string, int> minSkills,
            HashSet<string> usedTitles,
            int? maxTotalMind,
            bool allowDuplicateNonUnique,
            out List<Card> picked,
            out int t1Count,
            out int t2Count)
        {
            picked = new List<Card>(slotSpecs.Count);
            t1Count = 0;
            t2Count = 0;

            bool hasQuotas = minSpecies.Values.Any(v => v > 0) || minSkills.Values.Any(v => v > 0);

            // When quotas are active, fill narrower/constrained rows first so open rows adapt around them
            var orderedSpecs = hasQuotas
                ? slotSpecs.OrderBy(s => s.Tier1.Count + s.Tier2.Count).ThenBy(_ => Random.Shared.Next()).ToList()
                : slotSpecs.OrderBy(_ => Random.Shared.Next()).ToList();

            var unmetSpecies = minSpecies
                .Where(kv => kv.Value > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

            var unmetSkills = minSkills
                .Where(kv => kv.Value > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);

            int currentMind = 0;
            int remainingMinMind = orderedSpecs.Sum(s => s.MinMind);

            for (int stepIdx = 0; stepIdx < orderedSpecs.Count; stepIdx++)
            {
                var spec = orderedSpecs[stepIdx];
                int remainingSlots = orderedSpecs.Count - stepIdx;
                remainingMinMind -= spec.MinMind;
                int maxAllowedMind = maxTotalMind.HasValue
                    ? (maxTotalMind.Value - currentMind - remainingMinMind)
                    : int.MaxValue;

                bool IsEligibleNow(Card c) =>
                    !usedTitles.Contains(c.Name) &&
                    (!maxTotalMind.HasValue || ParseCardMind(c.Mind) <= maxAllowedMind);

                var availT1 = spec.Tier1.Where(IsEligibleNow).ToList();
                var availT2 = spec.Tier2.Where(IsEligibleNow).ToList();

                int totalUnmetSpecies = unmetSpecies.Values.Sum();
                bool mustPickUnmetSpecies = totalUnmetSpecies >= remainingSlots;
                var urgentSkills = unmetSkills
                    .Where(kv => kv.Value >= remainingSlots)
                    .Select(kv => kv.Key)
                    .ToList();

                if (mustPickUnmetSpecies || urgentSkills.Count > 0)
                {
                    bool PassesUrgencyGuards(Card c)
                    {
                        if (mustPickUnmetSpecies &&
                            !unmetSpecies.Keys.Any(sp => CardFilterService.MatchesCardnumCriterion(c, "Race", sp)))
                        {
                            return false;
                        }

                        foreach (var sk in urgentSkills)
                        {
                            if (!CardFilterService.MatchesCardnumCriterion(c, "Skill", sk))
                            {
                                return false;
                            }
                        }

                        return true;
                    }

                    availT1 = [.. availT1.Where(PassesUrgencyGuards)];
                    availT2 = [.. availT2.Where(PassesUrgencyGuards)];
                }

                if (availT1.Count == 0 && availT2.Count == 0)
                {
                    return false;
                }

                int QuotaProgressScore(Card c)
                {
                    int score = 0;
                    foreach (var (sp, need) in unmetSpecies)
                    {
                        if (need > 0 && CardFilterService.MatchesCardnumCriterion(c, "Race", sp))
                        {
                            score += (need * 10) + 1;
                        }
                    }
                    foreach (var (sk, need) in unmetSkills)
                    {
                        if (need > 0 && CardFilterService.MatchesCardnumCriterion(c, "Skill", sk))
                        {
                            score += (need * 10) + 1;
                        }
                    }
                    return score;
                }

                static Card PickWeightedByScore(List<Card> candidates, Func<Card, int> scoreFn)
                {
                    int totalWeight = candidates.Sum(scoreFn);
                    if (totalWeight <= 0) return candidates[Random.Shared.Next(candidates.Count)];

                    int roll = Random.Shared.Next(totalWeight);
                    int cum = 0;
                    foreach (var c in candidates)
                    {
                        cum += scoreFn(c);
                        if (roll < cum) return c;
                    }
                    return candidates[^1];
                }

                Card chosen = null;
                bool pickedFromT1 = false;
                bool hasAnyUnmet = unmetSpecies.Count > 0 || unmetSkills.Count > 0;

                if (hasAnyUnmet)
                {
                    var progT1 = availT1.Where(c => QuotaProgressScore(c) > 0).ToList();
                    if (progT1.Count > 0)
                    {
                        chosen = PickWeightedByScore(progT1, QuotaProgressScore);
                        pickedFromT1 = true;
                    }
                    else
                    {
                        var progT2 = availT2.Where(c => QuotaProgressScore(c) > 0).ToList();
                        if (progT2.Count > 0)
                        {
                            chosen = PickWeightedByScore(progT2, QuotaProgressScore);
                        }
                    }
                }

                if (chosen == null)
                {
                    if (availT1.Count > 0)
                    {
                        chosen = availT1[Random.Shared.Next(availT1.Count)];
                        pickedFromT1 = true;
                    }
                    else
                    {
                        chosen = availT2[Random.Shared.Next(availT2.Count)];
                    }
                }

                if (pickedFromT1) t1Count++;
                else t2Count++;

                foreach (var sp in unmetSpecies.Keys.ToList())
                {
                    if (CardFilterService.MatchesCardnumCriterion(chosen, "Race", sp))
                    {
                        int rem = unmetSpecies[sp] - 1;
                        if (rem <= 0) unmetSpecies.Remove(sp);
                        else unmetSpecies[sp] = rem;
                    }
                }

                foreach (var sk in unmetSkills.Keys.ToList())
                {
                    if (CardFilterService.MatchesCardnumCriterion(chosen, "Skill", sk))
                    {
                        int rem = unmetSkills[sk] - 1;
                        if (rem <= 0) unmetSkills.Remove(sk);
                        else unmetSkills[sk] = rem;
                    }
                }

                picked.Add(chosen);
                if (!allowDuplicateNonUnique || string.Equals(chosen.Unique, "Unique", StringComparison.OrdinalIgnoreCase))
                {
                    usedTitles.Add(chosen.Name);
                }
                currentMind += ParseCardMind(chosen.Mind);
            }

            return unmetSpecies.Count == 0 &&
                   unmetSkills.Count == 0 &&
                   (!maxTotalMind.HasValue || currentMind <= maxTotalMind.Value);
        }

        private static void ExpandClusterToTarget(
            Dictionary<string, HashSet<string>> graph,
            List<string> cluster,
            int targetCount,
            HashSet<string> allowedRegions)
        {
            while (cluster.Count < targetCount)
            {
                var candidateNeighbors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var reg in cluster)
                {
                    if (graph.TryGetValue(reg, out var neighbors))
                    {
                        foreach (var n in neighbors)
                        {
                            if (!cluster.Contains(n, StringComparer.OrdinalIgnoreCase) &&
                                (allowedRegions == null || allowedRegions.Contains(n)))
                            {
                                candidateNeighbors.Add(n);
                            }
                        }
                    }
                }

                if (candidateNeighbors.Count == 0)
                {
                    break;
                }

                var candidatesList = candidateNeighbors.ToList();
                cluster.Add(candidatesList[Random.Shared.Next(candidatesList.Count)]);
            }
        }

        private static bool MatchesAnySiteInList(Card character, List<Card> siteList, CardFilterService filterService)
        {
            if (siteList == null || siteList.Count == 0 || string.IsNullOrWhiteSpace(character.Home))
            {
                return false;
            }

            string cleanHome = character.Home.Trim();
            return siteList.Any(s =>
                CardFilterService.EqualsWithDiacriticFallback(s.Name, cleanHome) ||
                string.Equals(s.Name.Replace("-", " "), cleanHome.Replace("-", " "), StringComparison.OrdinalIgnoreCase) ||
                CardFilterService.MatchesPredicate(s, cleanHome, filterService));
        }

        private List<Card> GetCandidatesForCharacterRow(
            CharacterRowControls row,
            IReadOnlyList<Card> allCards,
            ISet<string> activeSets,
            HashSet<string> allowedRegions,
            List<Card> allowedSites)
        {
            bool checkRegions = allowedRegions != null && allowedRegions.Count > 0;
            bool checkSites = allowedSites != null && allowedSites.Count > 0;

            return [.. allCards.Where(c =>
            {
                if (!string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase)) return false;
                if (activeSets.Count > 0 && !activeSets.Contains(c.Set)) return false;
                if (IsAvatar(c)) return false;

                if (row.CmbSkill.SelectedIndex > 0)
                {
                    string targetSkill = row.CmbSkill.SelectedItem.ToString();
                    if (!CardFilterService.MatchesCardnumCriterion(c, "Skill", targetSkill)) return false;
                }

                if (row.CmbSpecies.SelectedIndex > 0)
                {
                    string targetSpecies = row.CmbSpecies.SelectedItem.ToString();
                    if (!CardFilterService.MatchesCardnumCriterion(c, "Race", targetSpecies)) return false;
                }

                if (!string.IsNullOrWhiteSpace(row.TxtMind.Text))
                {
                    if (!DeckGenerationService.EvaluateNumericAttributeComparison(c, "Mind", row.TxtMind.Text.Trim())) return false;
                }

                if (!string.IsNullOrWhiteSpace(row.TxtDI.Text))
                {
                    if (!DeckGenerationService.EvaluateNumericAttributeComparison(c, "Direct", row.TxtDI.Text.Trim(), "0")) return false;
                }

                if (!string.IsNullOrWhiteSpace(row.TxtProwess?.Text))
                {
                    if (!DeckGenerationService.EvaluateNumericAttributeComparison(c, "Prowess", row.TxtProwess.Text.Trim())) return false;
                }

                if (!string.IsNullOrWhiteSpace(row.TxtBody?.Text))
                {
                    if (!DeckGenerationService.EvaluateNumericAttributeComparison(c, "Body", row.TxtBody.Text.Trim())) return false;
                }

                if (checkRegions || checkSites)
                {
                    bool matchedLocation = false;

                    if (checkRegions)
                    {
                        var homeRegionTags = _filterService.GetCardTagsForCategory(c.Id, "Home Region");
                        if (homeRegionTags.Any(t => allowedRegions.Any(ar => CardFilterService.EqualsWithDiacriticFallback(t.Trim(), ar))))
                        {
                            matchedLocation = true;
                        }

                        if (!matchedLocation && !string.IsNullOrWhiteSpace(c.Home))
                        {
                            string cleanHome = c.Home.Trim();
                            var homeSite = allCards.FirstOrDefault(s =>
                                string.Equals(s.Primary, "Site", StringComparison.OrdinalIgnoreCase) &&
                                (CardFilterService.EqualsWithDiacriticFallback(s.Name, cleanHome) ||
                                 string.Equals(s.Name.Replace("-", " "), cleanHome.Replace("-", " "), StringComparison.OrdinalIgnoreCase)));

                            if (homeSite != null && !string.IsNullOrWhiteSpace(homeSite.Region) &&
                                allowedRegions.Any(ar => CardFilterService.EqualsWithDiacriticFallback(homeSite.Region.Trim(), ar)))
                            {
                                matchedLocation = true;
                            }
                        }
                    }

                    if (!matchedLocation && checkSites && MatchesAnySiteInList(c, allowedSites, _filterService))
                    {
                        matchedLocation = true;
                    }

                    if (!matchedLocation) return false;
                }

                return true;
            })];
        }

        private bool SatisfiesRecruitSiteRequirement(Card character, List<Card> allSitesInDeck)
        {
            var siteReqs = _filterService.GetCardTagsForCategory(character.Id, "Site Requirement");
            if (siteReqs.Count == 0) return true;
            return siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService));
        }
    }
}

