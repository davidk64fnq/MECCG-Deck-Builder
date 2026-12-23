using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using NaturalSort.Extension;

namespace MECCG_Deck_Builder
{
    public sealed partial class DeckAssemblyMatrixDialog
    {
        private static readonly HashSet<string> CanonicalHoldTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "Haven", "Free-hold", "Border-hold", "Ruins & Lairs", "Shadow-hold", "Dark-hold", "Wizardhaven"
        };

        private enum DraftDistributionMode
        {
            VarietyFirst = 0,
            PlaysetsFirst = 1,
            RandomUniform = 2
        }

        private static readonly HashSet<string> HeroTargetSpecies = new(StringComparer.OrdinalIgnoreCase)
        {
            "Dúnadan", "Dwarf", "Elf", "Hobbit", "Man", "Wizard"
        };

        private static readonly Dictionary<string, string> RoleTooltipDescriptions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Automatic Attack"] = "Modifies, strengthens, cancels, or adds automatic attacks at visited sites.",
            ["Card Flow"] = "Draws extra cards, scouts/reorders decks or hands, retrieves from discard, or forces discards.",
            ["Combat"] = "Increases combat prowess/body, modifies strike rolls, or escalates hazard attacks.",
            ["Corruption"] = "Forces corruption checks/burdens, removes corruption points, or aids corruption checks.",
            ["Duration"] = "Extends the duration of active events in play (e.g. The Will of Sauron).",
            ["Faction"] = "Enables, boosts, or disrupts faction influence attempts and allegiance.",
            ["Influence"] = "Adjusts Direct/General Influence, character recruitment, or influence checks.",
            ["Item"] = "Searches for, retrieves, protects, steals/discards items, or aids Gold Ring/Palantír use.",
            ["Movement"] = "Accelerates movement, opens shortcuts, returns to havens, or blocks/forces company retreat.",
            ["Protection"] = "Cancels attacks, dodges strikes, lowers hazard limits, or grants strike immunity/survival.",
            ["Quest"] = "Scores Marshalling Points by completing site journeys, storing relics, or destroying The One Ring.",
            ["Quest (Only)"] = "Pure Quest cards carrying only the Quest role (no secondary tactical role tags).",
            ["Readiness"] = "Untaps characters/allies, heals wounds, or taps/bounces opposing characters.",
            ["Site"] = "Alters site status, hold types, tapping/untapping, or site-phase access.",
            ["Terrain"] = "Converts region path symbols and terrain types between safe and hostile."
        };

        private static string FormatRoleTooltips(IEnumerable<string> roles)
        {
            if (roles == null) return string.Empty;
            var lines = new List<string>();
            foreach (var role in roles.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (RoleTooltipDescriptions.TryGetValue(role, out string desc))
                {
                    lines.Add($"{role}: {desc}");
                }
            }
            return lines.Count > 0 ? string.Join("\n", lines) : string.Empty;
        }

        private DraftDistributionMode GetSelectedDraftDistributionMode()
        {
            return _cmbDraftVariety?.SelectedIndex switch
            {
                1 => DraftDistributionMode.PlaysetsFirst,
                2 => DraftDistributionMode.RandomUniform,
                _ => DraftDistributionMode.VarietyFirst
            };
        }

        private DataGridView CreateTagPriorityGrid(int x, int y, int width, int height, string labelHeader, string toolTipText)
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
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                ShowCellToolTips = true
            };
            dgv.RowTemplate.Height = 21;
            dgv.DefaultCellStyle.SelectionBackColor = Color.White;
            dgv.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 249);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(45, 55, 72);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.0f, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(242, 245, 249);
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(45, 55, 72);

            var colUse = new DataGridViewCheckBoxColumn
            {
                HeaderText = "Use",
                Width = 34,
                Resizable = DataGridViewTriState.False,
                ToolTipText = "Include cards with this tag."
            };
            var colPri = new DataGridViewCheckBoxColumn
            {
                HeaderText = "Pri",
                Width = 32,
                Resizable = DataGridViewTriState.False,
                ToolTipText = "Prioritize this tag during drafting (first in tier, or 3x weight on auto-fill/species tabs)."
            };
            var colLabel = new DataGridViewTextBoxColumn
            {
                HeaderText = labelHeader,
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                Resizable = DataGridViewTriState.False,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            dgv.Columns.AddRange([colUse, colPri, colLabel]);

            bool updating = false;
            dgv.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgv.IsCurrentCellDirty)
                {
                    dgv.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            };
            dgv.CellValueChanged += (s, e) =>
            {
                if (updating || e.RowIndex < 0) return;
                updating = true;
                try
                {
                    var row = dgv.Rows[e.RowIndex];
                    if (e.ColumnIndex == 0 && !Convert.ToBoolean(row.Cells[0].Value))
                    {
                        row.Cells[1].Value = false;
                    }
                    else if (e.ColumnIndex == 1 && Convert.ToBoolean(row.Cells[1].Value))
                    {
                        row.Cells[0].Value = true;
                    }
                }
                finally
                {
                    updating = false;
                }

                if (IsHandleCreated)
                {
                    BeginInvoke(ValidateWorkbenchReadiness);
                }
            };

            if (!string.IsNullOrWhiteSpace(toolTipText))
            {
                _toolTip.SetToolTip(dgv, toolTipText);
            }

            return dgv;
        }

        private static void PopulateTagPriorityGrid(
            DataGridView dgv,
            IEnumerable<(string Name, int Count)> items,
            HashSet<string> excludedOverride = null,
            HashSet<string> prioritizedOverride = null,
            IReadOnlyDictionary<string, string> tagTooltips = null)
        {
            if (dgv == null) return;

            var excluded = excludedOverride ?? GetExcludedGridTags(dgv).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var prioritized = prioritizedOverride ?? GetPrioritizedGridTags(dgv);

            dgv.SuspendLayout();
            dgv.Rows.Clear();
            foreach (var (name, count) in items)
            {
                bool use = !excluded.Contains(name);
                bool pri = use && prioritized.Contains(name);
                int idx = dgv.Rows.Add(use, pri, $"{name} ({count})");
                var row = dgv.Rows[idx];
                row.Tag = name;
                if (tagTooltips != null && tagTooltips.TryGetValue(name, out string desc))
                {
                    row.Cells[2].ToolTipText = $"{name}: {desc}";
                }
            }
            dgv.ClearSelection();
            dgv.ResumeLayout();
        }

        private static bool HasAnyGridRows(DataGridView dgv) => dgv != null && dgv.Rows.Count > 0;

        private static HashSet<string> GetCheckedGridTags(DataGridView dgv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (dgv == null) return set;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is string name && !string.IsNullOrWhiteSpace(name) &&
                    row.Cells[0].Value is bool use && use)
                {
                    set.Add(name);
                }
            }
            return set;
        }

        private static HashSet<string> GetPrioritizedGridTags(DataGridView dgv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (dgv == null) return set;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is string name && !string.IsNullOrWhiteSpace(name) &&
                    row.Cells[0].Value is bool use && use &&
                    row.Cells[1].Value is bool pri && pri)
                {
                    set.Add(name);
                }
            }
            return set;
        }

        private static List<string> GetExcludedGridTags(DataGridView dgv)
        {
            var list = new List<string>();
            if (dgv == null) return list;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.Tag is string name && !string.IsNullOrWhiteSpace(name) &&
                    row.Cells[0].Value is bool use && !use)
                {
                    list.Add(name);
                }
            }
            return list;
        }

        private static void SetAllGridUse(DataGridView dgv, bool use)
        {
            if (dgv == null) return;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                row.Cells[0].Value = use;
                if (!use)
                {
                    row.Cells[1].Value = false;
                }
            }
        }

        private static void ClearAllGridPriority(DataGridView dgv)
        {
            if (dgv == null) return;
            foreach (DataGridViewRow row in dgv.Rows)
            {
                row.Cells[1].Value = false;
            }
        }

        private sealed class DeckCycleSiteTracker
        {
            private sealed record OverlapRecord(
                Card Tapper,
                List<int> TapIndices,
                List<Card> BottleneckCards,
                List<int> BottleneckSiteIndices,
                bool UsedExactBottleneck);

            private readonly DeckAssemblyMatrixDialog _owner;
            private readonly int _capacityPerSite;
            private readonly List<Card> _allSitesInDeck;
            private readonly List<Card> _nonHavenSites;
            private readonly List<Card> _occupyingCards = [];
            private readonly List<Card> _matchedCards = [];
            private readonly List<OverlapRecord> _overlaps = [];
            private int _matchedCount;

            public DeckCycleSiteTracker(
                DeckAssemblyMatrixDialog owner,
                int cyclesBeforeCouncil,
                IEnumerable<Card> existingResourceCards,
                List<Card> allSitesInDeck)
            {
                _owner = owner;
                _capacityPerSite = Math.Max(1, cyclesBeforeCouncil);
                _allSitesInDeck = allSitesInDeck ?? [];
                _nonHavenSites = [.. _allSitesInDeck.Where(s => !string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase))];

                if (existingResourceCards == null) return;

                var (explicitGoldPlayCounts, explicitGoldSitesRemaining, randomGoldSitesRemaining, hasConfiguredGoldRings) =
                    _owner.GetGoldRingTapAllowances();
                var explicitGoldSeenCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                foreach (var card in existingResourceCards)
                {
                    if (!_owner.NeedsDistinctNonHavenSite(card, _allSitesInDeck)) continue;

                    if (hasConfiguredGoldRings &&
                        string.Equals(card.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase))
                    {
                        int seen = explicitGoldSeenCounts.GetValueOrDefault(card.Name, 0);
                        int explicitPlayTarget = explicitGoldPlayCounts.GetValueOrDefault(card.Name, 0);
                        if (seen < explicitPlayTarget)
                        {
                            explicitGoldSeenCounts[card.Name] = seen + 1;
                            int rem = explicitGoldSitesRemaining.GetValueOrDefault(card.Name, 0);
                            if (rem <= 0) continue;
                            explicitGoldSitesRemaining[card.Name] = rem - 1;
                        }
                        else
                        {
                            if (randomGoldSitesRemaining <= 0) continue;
                            randomGoldSitesRemaining--;
                        }
                    }

                    _occupyingCards.Add(card);

                    var testMatched = new List<Card>(_matchedCards.Count + 1);
                    testMatched.AddRange(_matchedCards);
                    testMatched.Add(card);

                    int newMatched = _owner.MaxNonHavenSiteAssignments(testMatched, _allSitesInDeck, _nonHavenSites, _capacityPerSite);
                    if (newMatched > _matchedCount)
                    {
                        _matchedCards.Add(card);
                        _matchedCount = newMatched;
                    }
                }
            }

            public bool CanAddWithinCapacity(IEnumerable<Card> newCards)
            {
                var tappers = newCards.Where(c => _owner.NeedsDistinctNonHavenSite(c, _allSitesInDeck)).ToList();
                if (tappers.Count == 0) return true;

                var testList = new List<Card>(_matchedCards.Count + tappers.Count);
                testList.AddRange(_matchedCards);
                testList.AddRange(tappers);

                int newMatched = _owner.MaxNonHavenSiteAssignments(testList, _allSitesInDeck, _nonHavenSites, _capacityPerSite);
                return newMatched >= _matchedCount + tappers.Count;
            }

            public void Commit(IEnumerable<Card> addedCards, List<string> overlapsOut = null)
            {
                _ = overlapsOut;
                var tappers = addedCards.Where(c => _owner.NeedsDistinctNonHavenSite(c, _allSitesInDeck)).ToList();
                if (tappers.Count == 0) return;

                foreach (var tapper in tappers)
                {
                    var testMatched = new List<Card>(_matchedCards.Count + 1);
                    testMatched.AddRange(_matchedCards);
                    testMatched.Add(tapper);

                    int newMatched = _owner.MaxNonHavenSiteAssignments(testMatched, _allSitesInDeck, _nonHavenSites, _capacityPerSite);
                    if (newMatched > _matchedCount)
                    {
                        _matchedCards.Add(tapper);
                        _matchedCount = newMatched;
                    }
                    else
                    {
                        _overlaps.Add(CaptureOverlap(tapper));
                    }
                    _occupyingCards.Add(tapper);
                }
            }

            public List<string> BuildOverlapMessages()
            {
                var messages = new List<string>();
                if (_overlaps.Count == 0) return messages;

                var groups = _overlaps.GroupBy(o => (
                    BottleneckSiteKey: string.Join("|", o.BottleneckSiteIndices),
                    BottleneckCardsText: o.BottleneckCards.Count > 0 ? FormatCardCountList(o.BottleneckCards) : string.Empty,
                    o.UsedExactBottleneck));

                foreach (var group in groups)
                {
                    var first = group.First();
                    string cardsSummary = FormatCardCountList(group.Select(g => g.Tapper));

                    if (first.TapIndices.Count == 0)
                    {
                        string verb = group.Count() > 1 ? "have" : "has";
                        messages.Add($"Site capacity exceeded in Resources: {cardsSummary} {verb} no matching non-haven site in Sites.");
                        continue;
                    }

                    var distinctTapKeys = group
                        .Select(g => string.Join("|", g.TapIndices))
                        .Distinct(StringComparer.Ordinal)
                        .ToList();

                    string tapSitesSummary = distinctTapKeys.Count == 1
                        ? FormatSiteIndices(first.TapIndices, 3)
                        : null;

                    string bottleneckSitesSummary = FormatSiteIndices(first.BottleneckSiteIndices, 4);
                    int slotCount = first.UsedExactBottleneck
                        ? first.BottleneckCards.Count
                        : first.BottleneckSiteIndices.Count * _capacityPerSite;

                    string slotWord = slotCount == 1 ? "slot" : "slots";
                    string filledBy = !string.IsNullOrEmpty(group.Key.BottleneckCardsText)
                        ? $" already filled by {group.Key.BottleneckCardsText}"
                        : string.Empty;

                    if (distinctTapKeys.Count == 1 &&
                        string.Equals(distinctTapKeys[0], group.Key.BottleneckSiteKey, StringComparison.Ordinal))
                    {
                        messages.Add(
                            $"Site capacity exceeded in Resources ({_capacityPerSite} tap/site per deck): " +
                            $"{cardsSummary} ({tapSitesSummary}) — {slotCount}-slot capacity{filledBy}.");
                    }
                    else if (tapSitesSummary != null)
                    {
                        messages.Add(
                            $"Site capacity exceeded in Resources ({_capacityPerSite} tap/site per deck): " +
                            $"{cardsSummary} (playable at {tapSitesSummary})\n" +
                            $"   Shared site pool ({bottleneckSitesSummary} — {slotCount} {slotWord}){filledBy}.");
                    }
                    else
                    {
                        messages.Add(
                            $"Site capacity exceeded in Resources ({_capacityPerSite} tap/site per deck): " +
                            $"{cardsSummary}\n" +
                            $"   Shared site pool ({bottleneckSitesSummary} — {slotCount} {slotWord}){filledBy}.");
                    }
                }

                return messages;
            }

            private OverlapRecord CaptureOverlap(Card tapper)
            {
                var tapIndices = _owner.GetNonHavenTapSiteIndices(tapper, _allSitesInDeck, _nonHavenSites);
                if (tapIndices.Count == 0)
                {
                    return new OverlapRecord(tapper, tapIndices, [], [], false);
                }

                var bottleneckCards = new List<Card>();
                for (int i = 0; i < _matchedCards.Count; i++)
                {
                    var withoutI = new List<Card>(_matchedCards.Count);
                    for (int j = 0; j < _matchedCards.Count; j++)
                    {
                        if (j != i) withoutI.Add(_matchedCards[j]);
                    }
                    withoutI.Add(tapper);

                    if (_owner.MaxNonHavenSiteAssignments(withoutI, _allSitesInDeck, _nonHavenSites, _capacityPerSite) >= _matchedCount)
                    {
                        bottleneckCards.Add(_matchedCards[i]);
                    }
                }

                bool usedExactBottleneck = bottleneckCards.Count > 0;
                if (!usedExactBottleneck)
                {
                    var tapIndexSet = tapIndices.ToHashSet();
                    bottleneckCards = [.. _occupyingCards
                        .Where(other => _owner.GetNonHavenTapSiteIndices(other, _allSitesInDeck, _nonHavenSites).Any(idx => tapIndexSet.Contains(idx)))];
                }

                var siteSet = new HashSet<int>(tapIndices);
                foreach (var bc in bottleneckCards)
                {
                    foreach (int idx in _owner.GetNonHavenTapSiteIndices(bc, _allSitesInDeck, _nonHavenSites))
                    {
                        siteSet.Add(idx);
                    }
                }

                return new OverlapRecord(
                    tapper,
                    tapIndices,
                    bottleneckCards,
                    [.. siteSet.OrderBy(i => i)],
                    usedExactBottleneck);
            }

            private string FormatSiteIndices(IReadOnlyList<int> indices, int maxDisplay)
            {
                var names = indices.Select(i => _nonHavenSites[i].Name).ToList();
                return names.Count <= maxDisplay
                    ? string.Join(", ", names)
                    : $"{string.Join(", ", names.Take(maxDisplay))}, ... ({names.Count} sites)";
            }
        }

        private bool IsSiteTappingResourceCard(Card card)
        {
            if (card == null) return false;
            if (!string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase)) return false;
            if (string.Equals(card.Secondary, "Faction", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Secondary, "Ally", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(card.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return IsItemCard(card) && !IsSpecialRingItem(card);
        }

        private bool NeedsDistinctNonHavenSite(Card card, List<Card> allSitesInDeck)
        {
            if (!IsSiteTappingResourceCard(card) || allSitesInDeck == null || allSitesInDeck.Count == 0)
            {
                return false;
            }
            return !HasFreeHavenOption(card, allSitesInDeck);
        }

        private bool HasFreeHavenOption(Card card, List<Card> allSitesInDeck)
        {
            var havensInDeck = allSitesInDeck
                .Where(s => string.Equals(s.Site, "Haven", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (havensInDeck.Count == 0) return false;

            var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
            if (siteReqs.Count > 0)
            {
                return siteReqs.Any(req => MatchesAnySiteRequirement(havensInDeck, req, _filterService));
            }
            return havensInDeck.Any(h => MatchesCardFlagPlayabilityAtSite(card, h));
        }

        private List<int> GetNonHavenTapSiteIndices(Card card, List<Card> allSitesInDeck, List<Card> nonHavenSites)
        {
            var indices = new List<int>();
            if (card == null || nonHavenSites == null || nonHavenSites.Count == 0) return indices;

            var siteReqTags = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
            if (siteReqTags.Count > 0)
            {
                var matchedIndices = new HashSet<int>();
                foreach (var rawReq in siteReqTags)
                {
                    string cleanReq = rawReq.Trim();
                    if (cleanReq.Contains("&&"))
                    {
                        if (!MatchesAnySiteRequirement(allSitesInDeck, cleanReq, _filterService)) continue;

                        var terms = cleanReq.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        foreach (var term in terms)
                        {
                            for (int i = 0; i < nonHavenSites.Count; i++)
                            {                                if (SiteMatchesSingleRequirement(nonHavenSites[i], term, _filterService))
                                {
                                    matchedIndices.Add(i);
                                }
                            }
                        }
                    }
                    else
                    {
                        for (int i = 0; i < nonHavenSites.Count; i++)
                        {
                            if (SiteMatchesSingleRequirement(nonHavenSites[i], cleanReq, _filterService))
                            {
                                matchedIndices.Add(i);
                            }
                        }
                    }
                }
                indices.AddRange(matchedIndices.OrderBy(i => i));
                return indices;
            }

            for (int i = 0; i < nonHavenSites.Count; i++)
            {
                if (MatchesCardFlagPlayabilityAtSite(card, nonHavenSites[i]))
                {
                    indices.Add(i);
                }
            }
            return indices;
        }

        private static bool MatchesCardFlagPlayabilityAtSite(Card card, Card site)
        {
            if (card == null || site == null) return false;

            bool needsHoard = string.Equals(card.Hoard, "yes", StringComparison.OrdinalIgnoreCase);
            if (needsHoard && !string.Equals(site.Hoard, "yes", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (string.Equals(card.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(site.GoldRing, "yes", StringComparison.OrdinalIgnoreCase);
            }

            if (IsPalantirItem(card))
            {
                return string.Equals(site.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(site.Palantiri, "yes", StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(card.Secondary, "Minor Item", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(site.MinorItem, "yes", StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(card.Secondary, "Major Item", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(site.MajorItem, "yes", StringComparison.OrdinalIgnoreCase);
            }

            if (string.Equals(card.Secondary, "Greater Item", StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(site.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private int MaxNonHavenSiteAssignments(
            List<Card> cards,
            List<Card> allSitesInDeck,
            List<Card> nonHavenSites,
            int capacityPerSite)
        {
            if (cards == null || cards.Count == 0 || nonHavenSites == null || nonHavenSites.Count == 0 || capacityPerSite <= 0)
            {
                return 0;
            }

            var adj = new List<int>[cards.Count];
            for (int i = 0; i < cards.Count; i++)
            {
                adj[i] = GetNonHavenTapSiteIndices(cards[i], allSitesInDeck, nonHavenSites);
            }

            var siteOccupants = new List<int>[nonHavenSites.Count];
            for (int i = 0; i < nonHavenSites.Count; i++)
            {
                siteOccupants[i] = [];
            }

            int matched = 0;
            for (int u = 0; u < cards.Count; u++)
            {
                bool[] visited = new bool[nonHavenSites.Count];
                if (TryMatchSite(u, adj, siteOccupants, capacityPerSite, visited))
                {
                    matched++;
                }
            }

            return matched;
        }

        private static bool TryMatchSite(
            int u,
            List<int>[] adj,
            List<int>[] siteOccupants,
            int capacityPerSite,
            bool[] visited)
        {
            foreach (int siteIdx in adj[u])
            {
                if (visited[siteIdx]) continue;
                visited[siteIdx] = true;

                if (siteOccupants[siteIdx].Count < capacityPerSite)
                {
                    siteOccupants[siteIdx].Add(u);
                    return true;
                }

                for (int k = 0; k < siteOccupants[siteIdx].Count; k++)
                {
                    int existingCardIdx = siteOccupants[siteIdx][k];
                    if (TryMatchSite(existingCardIdx, adj, siteOccupants, capacityPerSite, visited))
                    {
                        siteOccupants[siteIdx][k] = u;
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsItemCard(Card card)
        {
            if (card == null || string.IsNullOrWhiteSpace(card.Secondary)) return false;
            return card.Secondary.Contains("Item", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasRaceToken(Card card, string token)
        {
            if (card == null || string.IsNullOrWhiteSpace(card.Race) || string.IsNullOrWhiteSpace(token))
            {
                return false;
            }
            var parts = card.Race.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return parts.Any(p => CardFilterService.EqualsWithDiacriticFallback(p, token));
        }

        private bool HasSpecialAbility(Card card, string abilityTag) =>
            card != null &&
            _filterService.GetCardTagsForCategory(card.Id, "Special Ability")
                .Any(t => CardFilterService.EqualsWithDiacriticFallback(t, abilityTag));

        private bool HasRoleTag(Card card, string roleTag) =>
            card != null &&
            _filterService.GetCardTagsForCategory(card.Id, "Role")
                .Any(t => CardFilterService.EqualsWithDiacriticFallback(t, roleTag));

        private bool IsQuestPackageCard(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
            IsHeroPlayableAlignment(card.Alignment) &&
            HasRoleTag(card, "Quest");

        private static bool IsResourceEventPackageCard(Card card) =>
            card != null &&
            ((string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
              card.Secondary != null &&
              card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase)) ||
             CardFilterService.EqualsWithDiacriticFallback(card.Name, "Twilight"));

        private bool IsFactionSupportEvent(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
            IsHeroPlayableAlignment(card.Alignment) &&
            card.Secondary != null &&
            card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase) &&
            HasRoleTag(card, "Faction");

        private bool IsGeneralResourceEvent(Card card) =>
            IsResourceEventPackageCard(card) &&
            !IsRingPackageCard(card) &&
            !IsPalantirPackageCard(card) &&
            !IsQuestPackageCard(card);

        private bool IsGeneralHazardEvent(Card card) =>
            card != null &&
            !IsCreaturesTabCard(card) &&
            string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
            card.Secondary != null &&
            card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase);

        private static bool IsNazgulCard(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
            HasRaceToken(card, "Nazgûl");

        private bool IsNazgulSupportCard(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
            !HasRaceToken(card, "Nazgûl") &&
            card.Secondary != null &&
            card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase) &&
            _filterService.GetCardTagsForCategory(card.Id, "Target Species")
                .Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Nazgûl"));

        private static bool IsStandardCreatureCard(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(card.Secondary, "Creature", StringComparison.OrdinalIgnoreCase);

        private static bool IsDualModeNonNazgulCreature(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
            !HasRaceToken(card, "Nazgûl") &&
            card.Secondary != null &&
            card.Secondary.Contains("Creature", StringComparison.OrdinalIgnoreCase) &&
            card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase);

        private bool IsCreaturesTabCard(Card card) =>
            IsNazgulCard(card) ||
            IsNazgulSupportCard(card) ||
            IsStandardCreatureCard(card) ||
            IsDualModeNonNazgulCreature(card);

        private bool HasDraftedRingInDeck() =>
            _deck.Pool.Concat(_deck.Resources).Concat(_deck.Sideboard)
                .Any(c =>
                    string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) ||
                    IsSpecialRingItem(c) ||
                    (IsItemCard(c) && HasRaceToken(c, "Ring")));

        private bool HasDraftedPalantirInDeck() =>
            _deck.Pool.Concat(_deck.Resources).Concat(_deck.Sideboard)
                .Any(IsPalantirItem);

        private bool MatchesHazardTargetItem(
            Card card,
            bool hasDraftedRing,
            bool hasDraftedPalantir,
            bool hasDoorsOfNight,
            bool hasGatesOfMorning)
        {
            var itemTags = _filterService.GetCardTagsForCategory(card.Id, "Target Item");
            if (itemTags.Count == 0) return true;

            return itemTags.Any(t =>
            {
                if (CardFilterService.TryParsePredicate(t, out string predAttr, out string predOp, out string predVal) &&
                    string.Equals(predAttr, "Environment", StringComparison.OrdinalIgnoreCase) &&
                    (predOp is "=" or "=="))
                {
                    return (CardFilterService.EqualsWithDiacriticFallback(predVal, "Doors of Night") && hasDoorsOfNight) ||
                           (CardFilterService.EqualsWithDiacriticFallback(predVal, "Gates of Morning") && hasGatesOfMorning);
                }

                return (CardFilterService.EqualsWithDiacriticFallback(t, "Ring") && hasDraftedRing) ||
                       (CardFilterService.EqualsWithDiacriticFallback(t, "Palantír") && hasDraftedPalantir);
            });
        }

        private static int CountEffectiveSpecialAbility(IEnumerable<Card> cards)
        {
            int count = 0;
            var seenUnique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in cards)
            {
                if (string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase))
                {
                    if (seenUnique.Add(c.Name))
                    {
                        count++;
                    }
                }
                else
                {
                    count++;
                }
            }
            return count;
        }

        private static string FormatInnateAbilitySummary(List<Card> cards, int effectiveCount)
        {
            string raw = FormatCardCountList(cards);
            return effectiveCount < cards.Count
                ? $"{raw} (counts as {effectiveCount} unique)"
                : raw;
        }

        private bool MatchesSkillRequirement(Card card, List<Card> allDraftedChars)
        {
            if (card == null) return true;
            var skillReqs = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
            if (skillReqs.Count == 0) return true;
            foreach (var orBranch in skillReqs)
            {
                var andTerms = orBranch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (andTerms.Length == 0) continue;
                bool branchMet = andTerms.All(tok =>
                    allDraftedChars.Any(ch => CardFilterService.MatchesCardnumCriterion(ch, "Skill", tok)));
                if (branchMet) return true;
            }
            return false;
        }

        private bool MatchesCharacterRequirement(Card card, List<Card> allDraftedChars)
        {
            if (card == null) return true;
            var charReqs = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
            if (charReqs.Count == 0) return true;
            foreach (var orBranch in charReqs)
            {
                var andTerms = orBranch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (andTerms.Length == 0) continue;
                bool branchMet = andTerms.All(charName =>
                    allDraftedChars.Any(ch => CardFilterService.EqualsWithDiacriticFallback(ch.Name, charName)));
                if (branchMet) return true;
            }
            return false;
        }

        private static bool IsPalantirItem(Card card) =>
            card != null &&
            string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase) &&
            IsItemCard(card) &&
            HasRaceToken(card, "Palantír");

        private bool IsPalantirPackageCard(Card card)
        {
            if (card == null) return false;
            if (IsPalantirItem(card)) return true;
            if (card.Secondary != null && card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase))
            {
                return HasSpecialAbility(card, "Palantír: Allow Use");
            }
            return false;
        }

        private static bool IsStandardTierItem(Card card)
        {
            if (card == null) return false;
            return string.Equals(card.Secondary, "Minor Item", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(card.Secondary, "Major Item", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(card.Secondary, "Greater Item", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsRingPackageCard(Card card)
        {
            if (card == null) return false;
            if (string.Equals(card.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase)) return true;
            if (IsSpecialRingItem(card)) return true;
            if (card.Secondary != null && card.Secondary.Contains("event", StringComparison.OrdinalIgnoreCase))
            {
                return HasSpecialAbility(card, "Gold Ring: Allow Test") ||
                       HasSpecialAbility(card, "Gold Ring: Aid Test");
            }
            return false;
        }

        private static bool IsSpecialRingItem(Card card)
        {
            if (card == null || !string.Equals(card.Secondary, "Special Item", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return IsOneRingCard(card) ||
                   IsDwarvenRingCard(card) ||
                   IsMagicRingCard(card) ||
                   IsLesserRingCard(card);
        }

        private static bool IsSpecialItemCard(Card c) =>
            c != null && string.Equals(c.Secondary, "Special Item", StringComparison.OrdinalIgnoreCase);

        private static bool IsOneRingCard(Card c) =>
            IsSpecialItemCard(c) &&
            (HasRaceToken(c, "The One Ring") ||
             HasRaceToken(c, "One Ring") ||
             CardFilterService.EqualsWithDiacriticFallback(c.Name, "The One Ring"));

        private static bool IsDwarvenRingCard(Card c) =>
            IsSpecialItemCard(c) &&
            (HasRaceToken(c, "Dwarven Ring") ||
             c.Name.StartsWith("Dwarven Ring", StringComparison.OrdinalIgnoreCase));

        private static bool IsMagicRingCard(Card c) =>
            IsSpecialItemCard(c) &&
            (HasRaceToken(c, "Magic Ring") ||
             c.Name.StartsWith("Magic Ring", StringComparison.OrdinalIgnoreCase));

        private static bool IsLesserRingCard(Card c) =>
            IsSpecialItemCard(c) &&
            (HasRaceToken(c, "Lesser Ring") ||
             CardFilterService.EqualsWithDiacriticFallback(c.Name, "Lesser Ring"));

        private static (GroupBox Box, RichTextBox Status) CreateStatusGroupBox(
            int x,
            int y,
            int width,
            int height,
            string initialText = null,
            string title = "Drafting Status && Results")
        {
            var grp = new GroupBox
            {
                Text = title,
                Location = new Point(x, y),
                Size = new Size(width, height)
            };

            var rtb = CreateStatusRichTextBox(16, 26, width - 32, height - 36, initialText);
            grp.Controls.Add(rtb);
            return (grp, rtb);
        }

        private static RichTextBox CreateStatusRichTextBox(int x, int y, int width, int height, string initialText = null)
        {
            var rtb = new RichTextBox
            {
                Location = new Point(x, y),
                Size = new Size(width, height),
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Control,
                ForeColor = Color.FromArgb(74, 85, 104),
                Font = new Font("Segoe UI", 9.0f),
                ReadOnly = true,
                TabStop = false,
                DetectUrls = false,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                WordWrap = true
            };

            if (!string.IsNullOrEmpty(initialText))
            {
                SetRichPlainStatus(rtb, initialText, Color.FromArgb(74, 85, 104), FontStyle.Italic);
            }

            return rtb;
        }

        private static void SetRichPlainStatus(RichTextBox rtb, string text, Color color, FontStyle style)
        {
            if (rtb == null) return;

            rtb.SuspendLayout();
            rtb.Clear();
            rtb.ForeColor = color;
            using var font = new Font("Segoe UI", 9.0f, style);
            rtb.SelectionStart = 0;
            rtb.SelectionLength = 0;
            rtb.SelectionIndent = 0;
            rtb.SelectionHangingIndent = 0;
            rtb.SelectionColor = color;
            rtb.SelectionFont = font;
            rtb.AppendText(text ?? string.Empty);
            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();
            rtb.ResumeLayout();
        }

        private static void SetRichBulletedStatus(
            RichTextBox rtb,
            string headerLine,
            IReadOnlyList<IReadOnlyList<(string Label, string Value)>> bulletGroups,
            IReadOnlyList<string> warnings = null)
        {
            if (rtb == null) return;

            Color headerColor = Color.FromArgb(74, 85, 104);
            Color labelColor = Color.FromArgb(26, 54, 93);
            Color valueColor = Color.FromArgb(45, 55, 72);
            Color noneColor = Color.FromArgb(113, 128, 150);
            Color warnColor = Color.FromArgb(180, 83, 9);

            using var headerFont = new Font("Segoe UI", 9.0f, FontStyle.Italic);
            using var labelFont = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            using var valueFont = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            using var noneFont = new Font("Segoe UI", 8.75f, FontStyle.Italic);
            using var warnFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var bulletGapFont = new Font("Segoe UI", 3.0f, FontStyle.Regular);
            using var groupGapFont = new Font("Segoe UI", 5.5f, FontStyle.Regular);

            void AppendSegment(string text, Color color, Font font)
            {
                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionLength = 0;
                rtb.SelectionColor = color;
                rtb.SelectionFont = font;
                rtb.AppendText(text);
            }

            void StartParagraph(int hangingIndent)
            {
                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionLength = 0;
                rtb.SelectionIndent = 0;
                rtb.SelectionHangingIndent = hangingIndent;
            }

            void EndParagraphAndAddGap(Font closingFont, Font gapFont)
            {
                AppendSegment("\n", headerColor, closingFont);
                StartParagraph(0);
                AppendSegment("\n", headerColor, gapFont);
            }

            rtb.SuspendLayout();
            rtb.Clear();
            rtb.ForeColor = headerColor;

            Font lastClosingFont = null;

            if (!string.IsNullOrWhiteSpace(headerLine))
            {
                StartParagraph(0);
                AppendSegment(headerLine, headerColor, headerFont);
                lastClosingFont = headerFont;
            }

            if (bulletGroups != null)
            {
                foreach (var group in bulletGroups)
                {
                    if (group == null || group.Count == 0) continue;

                    for (int i = 0; i < group.Count; i++)
                    {
                        var (label, value) = group[i];
                        if (lastClosingFont != null)
                        {
                            EndParagraphAndAddGap(lastClosingFont, i == 0 ? groupGapFont : bulletGapFont);
                        }

                        StartParagraph(0);
                        AppendSegment($"{label} ", labelColor, labelFont);
                        bool isNone = string.Equals(value, "(None)", StringComparison.Ordinal);
                        Font curValFont = isNone ? noneFont : valueFont;
                        AppendSegment(value ?? string.Empty, isNone ? noneColor : valueColor, curValFont);
                        lastClosingFont = curValFont;
                    }
                }
            }

            if (warnings != null)
            {
                for (int i = 0; i < warnings.Count; i++)
                {
                    if (lastClosingFont != null)
                    {
                        EndParagraphAndAddGap(lastClosingFont, i == 0 ? groupGapFont : bulletGapFont);
                    }
                    StartParagraph(0);
                    AppendSegment($"⚠ {warnings[i]}", warnColor, warnFont);
                    lastClosingFont = warnFont;
                }
            }

            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();
            rtb.ResumeLayout();
        }

        private static string Plural(int count, string singular, string plural = null) =>
            count == 1 ? singular : (plural ?? $"{singular}s");

        private static string FormatDraftedCount(int drafted, int requested) =>
            drafted == 0 ? $"0 of {requested}" : $"only {drafted} of {requested}";

        private static string FormatCardCountList(IEnumerable<Card> cards) =>
            string.Join(", ", cards
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(g => g.First().Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .Select(g => g.Count() > 1 ? $"{g.Count()}x {g.First().Name}" : g.First().Name));

        private bool MatchesItemSitePlayability(Card item, List<Card> allSitesInDeck)
        {
            if (allSitesInDeck == null || allSitesInDeck.Count == 0) return false;

            var siteReqs = _filterService.GetCardTagsForCategory(item.Id, "Site Requirement");
            if (siteReqs.Count > 0)
            {
                return siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService));
            }

            bool needsHoard = string.Equals(item.Hoard, "yes", StringComparison.OrdinalIgnoreCase);
            return allSitesInDeck.Any(site =>
            {
                if (needsHoard && !string.Equals(site.Hoard, "yes", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
                if (string.Equals(item.Secondary, "Minor Item", StringComparison.OrdinalIgnoreCase))
                {
                    return string.Equals(site.MinorItem, "yes", StringComparison.OrdinalIgnoreCase);
                }
                if (string.Equals(item.Secondary, "Major Item", StringComparison.OrdinalIgnoreCase))
                {
                    return string.Equals(site.MajorItem, "yes", StringComparison.OrdinalIgnoreCase);
                }
                if (string.Equals(item.Secondary, "Greater Item", StringComparison.OrdinalIgnoreCase))
                {
                    return string.Equals(site.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase);
                }
                return false;
            });
        }

        private bool MatchesItemRegionRequirement(
            Card item,
            HashSet<string> draftedRegionNames,
            HashSet<string> draftedRegionTypes)
        {
            var regReqs = _filterService.GetCardTagsForCategory(item.Id, "Region Requirement");
            if (regReqs.Count == 0) return true;

            return regReqs.Any(req =>
                draftedRegionNames.Any(rn => CardFilterService.EqualsWithDiacriticFallback(rn, req)) ||
                draftedRegionTypes.Any(rt => CardFilterService.EqualsWithDiacriticFallback(rt, req)));
        }

        private bool MatchesItemTargetSpecies(
            Card item,
            List<Card> allDraftedChars,
            bool hasGatesOfMorning = false,
            bool hasDoorsOfNight = false)
        {
            var speciesTags = _filterService.GetCardTagsForCategory(item.Id, "Target Species");
            if (speciesTags.Count == 0) return true;

            bool hasAnyRecognizedClause = false;

            foreach (var tag in speciesTags)
            {
                if (CardFilterService.TryParsePredicate(tag, out string predAttr, out string predOp, out string predVal))
                {
                    hasAnyRecognizedClause = true;
                    if (string.Equals(predAttr, "Environment", StringComparison.OrdinalIgnoreCase) &&
                        (predOp is "=" or "=="))
                    {
                        if ((CardFilterService.EqualsWithDiacriticFallback(predVal, "Gates of Morning") && hasGatesOfMorning) ||
                            (CardFilterService.EqualsWithDiacriticFallback(predVal, "Doors of Night") && hasDoorsOfNight))
                        {
                            return true;
                        }
                    }
                    else if (allDraftedChars.Any(ch => CardFilterService.MatchesPredicate(ch, tag, _filterService)))
                    {
                        return true;
                    }
                    continue;
                }

                if (HeroTargetSpecies.Any(hr => CardFilterService.EqualsWithDiacriticFallback(tag, hr)))
                {
                    hasAnyRecognizedClause = true;
                    if (allDraftedChars.Any(ch => CardFilterService.MatchesCardnumCriterion(ch, "Race", tag)))
                    {
                        return true;
                    }
                }
            }

            // Ignore Creature-only Target Species if no Hero race or predicate was present
            return !hasAnyRecognizedClause;
        }

        private bool SatisfiesExistingPrerequisites(Card card, List<Card> existingDeckCards)
        {
            var prereqTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
            if (prereqTags.Count == 0) return true;

            foreach (var orBranch in prereqTags)
            {
                var andTerms = orBranch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (andTerms.Length == 0) continue;

                bool allPresent = andTerms.All(term =>
                    existingDeckCards.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, term)));
                if (allPresent) return true;
            }
            return false;
        }

        private bool TryResolvePrerequisiteChain(
            Card card,
            IReadOnlyList<Card> allCards,
            ISet<string> activeSets,
            List<Card> allSitesInDeck,
            List<Card> allDraftedChars,
            List<Card> resolvedPrereqs,
            HashSet<string> visitedNames)
        {
            if (card == null || !visitedNames.Add(card.Name)) return true;

            var prereqTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
            if (prereqTags.Count == 0) return true;

            // Semicolon-separated entries in Prerequisite are OR branches; "&&" inside an entry requires all terms (AND).
            foreach (var orBranch in prereqTags)
            {
                var andTerms = orBranch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (andTerms.Length == 0) continue;

                var branchResolved = new List<Card>();
                var branchVisited = new HashSet<string>(visitedNames, StringComparer.OrdinalIgnoreCase);
                bool branchSucceeded = true;

                foreach (var prereqName in andTerms)
                {
                    var prereqCard = allCards
                        .Where(c =>
                            (activeSets == null || activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                            CardFilterService.EqualsWithDiacriticFallback(c.Name, prereqName) &&
                            IsHeroPlayableAlignment(c.Alignment))
                        .OrderBy(c => string.Equals(c.Alignment, "Hero", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                        .FirstOrDefault();

                    if (prereqCard == null)
                    {
                        branchSucceeded = false;
                        break;
                    }

                    if (!MatchesCharacterRequirement(prereqCard, allDraftedChars) ||
                        !MatchesSkillRequirement(prereqCard, allDraftedChars))
                    {
                        branchSucceeded = false;
                        break;
                    }

                    var prereqSiteReqs = _filterService.GetCardTagsForCategory(prereqCard.Id, "Site Requirement");
                    if (prereqSiteReqs.Count > 0 &&
                        !prereqSiteReqs.Any(req => MatchesAnySiteRequirement(allSitesInDeck, req, _filterService)))
                    {
                        branchSucceeded = false;
                        break;
                    }

                    if (!resolvedPrereqs.Any(p => CardFilterService.EqualsWithDiacriticFallback(p.Name, prereqCard.Name)) &&
                        !branchResolved.Any(p => CardFilterService.EqualsWithDiacriticFallback(p.Name, prereqCard.Name)))
                    {
                        branchResolved.Add(prereqCard);
                    }

                    if (!TryResolvePrerequisiteChain(
                        prereqCard,
                        allCards,
                        activeSets,
                        allSitesInDeck,
                        allDraftedChars,
                        branchResolved,
                        branchVisited))
                    {
                        branchSucceeded = false;
                        break;
                    }
                }

                if (branchSucceeded)
                {
                    foreach (var p in branchResolved)
                    {
                        if (!resolvedPrereqs.Any(existing => CardFilterService.EqualsWithDiacriticFallback(existing.Name, p.Name)))
                        {
                            resolvedPrereqs.Add(p);
                        }
                    }
                    foreach (var v in branchVisited)
                    {
                        visitedNames.Add(v);
                    }
                    return true;
                }
            }

            return false;
        }

        private static bool SiteMatchesSingleRequirement(Card site, string cleanReq, CardFilterService filterService)
        {
            if (site == null || string.IsNullOrWhiteSpace(cleanReq)) return false;

            if (CardFilterService.TryParsePredicate(cleanReq, out _, out _, out _))
            {
                return CardFilterService.MatchesPredicate(site, cleanReq, filterService);
            }

            if (CanonicalHoldTypes.Contains(CardFilterService.NormalizeSiteType(cleanReq)))
            {
                return CardFilterService.MatchesSiteType(site.Site, cleanReq);
            }

            return CardFilterService.EqualsWithDiacriticFallback(site.Name, cleanReq) ||
                   string.Equals(site.Name.Replace("-", " "), cleanReq.Replace("-", " "), StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesAnySiteRequirement(List<Card> sites, string requirement, CardFilterService filterService)
        {
            if (sites == null || sites.Count == 0 || string.IsNullOrWhiteSpace(requirement)) return false;

            string cleanReq = requirement.Trim();
            if (cleanReq.Contains("&&"))
            {
                var andTerms = cleanReq.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                return andTerms.Length > 0 && andTerms.All(term => MatchesAnySiteRequirement(sites, term, filterService));
            }

            return sites.Any(s => SiteMatchesSingleRequirement(s, cleanReq, filterService));
        }

        private static bool IsHeroPlayableAlignment(string alignment)
        {
            if (string.IsNullOrWhiteSpace(alignment)) return true;
            return string.Equals(alignment, "Hero", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(alignment, "Neutral", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(alignment, "Dual", StringComparison.OrdinalIgnoreCase);
        }

        private static Card FindHeroPreferredCard(
            IReadOnlyList<Card> allCards,
            ISet<string> activeSets,
            string primary,
            string name)
        {
            if (allCards == null || string.IsNullOrWhiteSpace(name)) return null;

            var inActiveSets = allCards
                .Where(c =>
                    (activeSets == null || activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, primary, StringComparison.OrdinalIgnoreCase) &&
                    CardFilterService.EqualsWithDiacriticFallback(c.Name, name))
                .ToList();

            if (inActiveSets.Count > 0)
            {
                return PickHeroPreferredFromGroup(inActiveSets);
            }

            var anywhere = allCards
                .Where(c =>
                    string.Equals(c.Primary, primary, StringComparison.OrdinalIgnoreCase) &&
                    CardFilterService.EqualsWithDiacriticFallback(c.Name, name))
                .ToList();

            return PickHeroPreferredFromGroup(anywhere);
        }

        private static Card PickHeroPreferredFromGroup(IEnumerable<Card> group)
        {
            var list = group?.ToList();
            if (list == null || list.Count == 0) return null;
            return list.FirstOrDefault(c => string.Equals(c.Alignment, "Hero", StringComparison.OrdinalIgnoreCase))
                ?? list.FirstOrDefault(c => string.Equals(c.Alignment, "Neutral", StringComparison.OrdinalIgnoreCase))
                ?? list[0];
        }

        private static bool IsAvatar(Card card)
        {
            if (card == null) return false;
            return string.Equals(card.Secondary, "Avatar", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(card.Race, "Wizard", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(card.Race, "Ringwraith", StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseCardMind(string mindStr)
        {
            if (string.IsNullOrWhiteSpace(mindStr)) return 0;
            string clean = mindStr.Trim('(', ')').Trim();
            return int.TryParse(clean, out int val) ? val : 0;
        }

        private static (int Base, int Conditional) ParseCardMPs(string mpsStr)
        {
            if (string.IsNullOrWhiteSpace(mpsStr)) return (0, 0);
            string trimmed = mpsStr.Trim();
            if (string.Equals(trimmed, "None", StringComparison.OrdinalIgnoreCase)) return (0, 0);

            int openParen = trimmed.IndexOf('(');
            int closeParen = openParen >= 0 ? trimmed.IndexOf(')', openParen + 1) : -1;

            // Purely parenthesized e.g. "(2)" -> 0 base, 2 conditional
            if (openParen == 0 && closeParen > 0)
            {
                string inner = trimmed[1..closeParen].Trim();
                return int.TryParse(inner, out int condOnly) ? (0, condOnly) : (0, 0);
            }

            // Base + conditional e.g. "4(6)" -> 4 base, 6 conditional
            if (openParen > 0 && closeParen > openParen)
            {
                string basePart = trimmed[..openParen].Trim();
                string condPart = trimmed[(openParen + 1)..closeParen].Trim();
                int baseVal = int.TryParse(basePart, out int b) ? b : 0;
                int condVal = int.TryParse(condPart, out int c) ? c : baseVal;
                return (baseVal, condVal);
            }

            // Plain integer e.g. "3", "-2" -> (3, 3)
            return int.TryParse(trimmed, out int plain) ? (plain, plain) : (0, 0);
        }

        private NumericUpDown CreateItemSpinner(int x, int y, int min, int max, int defVal)
        {
            var nud = new NumericUpDown
            {
                Location = new Point(x, y),
                Size = new Size(64, 23),
                Minimum = min,
                Maximum = max,
                Value = defVal
            };
            nud.ValueChanged += (s, e) => ValidateWorkbenchReadiness();
            return nud;
        }

        private static void SetComboSelection(ComboBox cb, string value)
        {
            if (cb == null || string.IsNullOrWhiteSpace(value)) return;
            int idx = cb.FindStringExact(value);
            if (idx >= 0) cb.SelectedIndex = idx;
        }

        private static void SetAllChecked(CheckedListBox clb, bool isChecked)
        {
            if (clb == null) return;
            for (int i = 0; i < clb.Items.Count; i++)
            {
                clb.SetItemChecked(i, isChecked);
            }
        }

        private static void SetCheckedItems(CheckedListBox clb, List<string> selectedItems)
        {
            if (clb == null) return;
            var selectedSet = new HashSet<string>(selectedItems ?? [], StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < clb.Items.Count; i++)
            {
                string itemStr = clb.Items[i]?.ToString() ?? "";
                clb.SetItemChecked(i, selectedSet.Contains(itemStr));
            }
        }

        private static void ApplyRowSettings(CharacterRowControls row, CharacterRowSettings settings)
        {
            if (row == null || settings == null) return;
            SetComboSelection(row.CmbSkill, settings.Skill);
            SetComboSelection(row.CmbSpecies, settings.Species);
            row.TxtMind.Text = settings.Mind ?? string.Empty;
            row.TxtDI.Text = settings.DI ?? string.Empty;
            if (row.TxtProwess != null) row.TxtProwess.Text = settings.Prowess ?? string.Empty;
            if (row.TxtBody != null) row.TxtBody.Text = settings.Body ?? string.Empty;
            if (row.ChkBackup != null) row.ChkBackup.Checked = settings.BackupInResources && row.IsActive;
        }

        private bool IsCreatureKeyableToSites(
            Card card,
            HashSet<string> draftedRegions,
            HashSet<string> draftedRegionTypes,
            List<Card> draftedSites,
            bool hasDoorsOfNight)
        {
            // Standard creatures (e.g. Unique Dragons) carrying Environment Stance: Doors of Night
            // require Doors of Night to roam via Region Requirement; without it, only their Site Requirement lair applies.
            bool requiresDoNToRoam = !hasDoorsOfNight &&
                IsStandardCreatureCard(card) &&
                _filterService.GetCardTagsForCategory(card.Id, "Environment Stance")
                    .Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Doors of Night"));

            if (!requiresDoNToRoam)
            {
                var regReqs = _filterService.GetCardTagsForCategory(card.Id, "Region Requirement");
                foreach (var req in regReqs)
                {
                    string clean = req.Trim();
                    if (draftedRegions.Any(dr => CardFilterService.EqualsWithDiacriticFallback(dr, clean)) ||
                        draftedRegionTypes.Any(rt => CardFilterService.EqualsWithDiacriticFallback(rt, clean)))
                    {
                        return true;
                    }
                }
            }

            var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
            foreach (var req in siteReqs)
            {
                if (MatchesAnySiteRequirement(draftedSites, req, _filterService))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CreatureSatisfiesReactiveCard(Card creature, Card reactiveCard)
        {
            if (creature == null || reactiveCard == null) return false;
            if (!IsNazgulCard(creature) && !IsStandardCreatureCard(creature) && !IsDualModeNonNazgulCreature(creature))
            {
                return false;
            }

            var counteredSpecies = _filterService.GetCardTagsForCategory(reactiveCard.Id, "Countered Species");
            return counteredSpecies.Any(sp => HasRaceToken(creature, sp));
        }

        private bool IsReactiveCardAlreadySatisfied(
            Card card,
            IReadOnlyList<Card> allSitesInDeck,
            bool hasOrPlannedGatesOfMorning,
            bool hasOrPlannedDoorsOfNight)
        {
            if (card == null) return true;

            var counteredSpecies = _filterService.GetCardTagsForCategory(card.Id, "Countered Species");
            if (counteredSpecies.Count == 0) return true;

            var envStance = _filterService.GetCardTagsForCategory(card.Id, "Environment Stance");
            if ((hasOrPlannedGatesOfMorning && envStance.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Gates of Morning"))) ||
                (hasOrPlannedDoorsOfNight && envStance.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Doors of Night"))))
            {
                return true;
            }

            if (allSitesInDeck != null)
            {
                foreach (var site in allSitesInDeck)
                {
                    var autoAttacks = _filterService.GetCardTagsForCategory(site.Id, "Automatic Attack");
                    if (autoAttacks.Any(aa => counteredSpecies.Any(cs => CardFilterService.EqualsWithDiacriticFallback(aa, cs))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool CanStep11CoverReactiveNeeds(
            Card candidateCard,
            List<Card> allSitesInDeck,
            HashSet<string> draftedRegionNames,
            HashSet<string> draftedRegionTypes,
            bool hasOrPlannedGatesOfMorning,
            bool hasOrPlannedDoorsOfNight,
            bool isSideboardTarget)
        {
            if (candidateCard == null) return true;

            var candCountered = _filterService.GetCardTagsForCategory(candidateCard.Id, "Countered Species");
            if (candCountered.Count == 0 ||
                IsReactiveCardAlreadySatisfied(candidateCard, allSitesInDeck, hasOrPlannedGatesOfMorning, hasOrPlannedDoorsOfNight))
            {
                return true;
            }

            var needsByKey = new Dictionary<string, (HashSet<string> Species, bool NeedsHazardsOnly)>(StringComparer.OrdinalIgnoreCase);

            void AddNeed(Card c, bool cardIsSideboardOnly)
            {
                var tags = _filterService.GetCardTagsForCategory(c.Id, "Countered Species");
                if (tags.Count == 0 ||
                    IsReactiveCardAlreadySatisfied(c, allSitesInDeck, hasOrPlannedGatesOfMorning, hasOrPlannedDoorsOfNight))
                {
                    return;
                }

                var normSet = new HashSet<string>(
                    tags.Select(t => t.Trim()).Where(t => t.Length > 0),
                    StringComparer.OrdinalIgnoreCase);
                if (normSet.Count == 0) return;

                string key = string.Join("|", normSet.OrderBy(t => t, StringComparer.OrdinalIgnoreCase));
                if (needsByKey.TryGetValue(key, out var existing))
                {
                    needsByKey[key] = (existing.Species, existing.NeedsHazardsOnly || !cardIsSideboardOnly);
                }
                else
                {
                    needsByKey[key] = (normSet, !cardIsSideboardOnly);
                }
            }

            foreach (var c in _deck.Pool) AddNeed(c, cardIsSideboardOnly: false);
            foreach (var c in _deck.Resources) AddNeed(c, cardIsSideboardOnly: false);
            foreach (var c in _deck.Sideboard) AddNeed(c, cardIsSideboardOnly: true);
            AddNeed(candidateCard, cardIsSideboardOnly: isSideboardTarget);

            if (needsByKey.Count == 0) return true;

            int hazRemaining = Math.Max(0, (int)_numPlayDeckSize.Value - _deck.Hazards.Count);
            int hazNazAvail = Math.Min((int)_numHazNazgul.Value, hazRemaining);
            int hazSupAvail = Math.Min((int)_numHazNazgulSupport.Value, Math.Max(0, hazRemaining - hazNazAvail));
            int hazStdAvail = Math.Min((int)_numHazStandardCreatures.Value, Math.Max(0, hazRemaining - hazNazAvail - hazSupAvail));
            int hazDualAvail = Math.Min((int)_numHazDualCreatures.Value, Math.Max(0, hazRemaining - hazNazAvail - hazSupAvail - hazStdAvail));

            int sideRemaining = Math.Max(0, (int)_numSideboardSize.Value - _deck.Sideboard.Count - (isSideboardTarget ? 1 : 0));
            int sideNazAvail = Math.Min((int)_numSideNazgul.Value, sideRemaining);
            int sideSupAvail = Math.Min((int)_numSideNazgulSupport.Value, Math.Max(0, sideRemaining - sideNazAvail));
            int sideStdAvail = Math.Min((int)_numSideStandardCreatures.Value, Math.Max(0, sideRemaining - sideNazAvail - sideSupAvail));
            int sideDualAvail = Math.Min((int)_numSideDualCreatures.Value, Math.Max(0, sideRemaining - sideNazAvail - sideSupAvail - sideStdAvail));

            var activeSets = _getActiveSets();
            var heroDistinctHazards = _catalog.Cards
                .Where(c =>
                    (activeSets.Count == 0 || activeSets.Contains(c.Set)) &&
                    string.Equals(c.Primary, "Hazard", StringComparison.OrdinalIgnoreCase) &&
                    IsHeroPlayableAlignment(c.Alignment))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .ToList();

            bool hasHeroNazgul = heroDistinctHazards.Any(IsNazgulCard);

            var remainingNeeds = needsByKey.Values
                .Where(n => !(hasHeroNazgul &&
                              n.Species.Any(sp => CardFilterService.EqualsWithDiacriticFallback(sp, "Nazgûl")) &&
                              (n.NeedsHazardsOnly ? hazNazAvail > 0 : (hazNazAvail > 0 || sideNazAvail > 0))))
                .ToList();

            if (remainingNeeds.Count == 0) return true;

            var checkedSpecies = GetCheckedGridTags(_dgvCreatureSpecies);
            if (checkedSpecies.Count == 0) return false;

            bool PassesStep11Pool(Card c)
            {
                if (string.IsNullOrWhiteSpace(c.Race)) return false;
                var races = c.Race.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (!races.Any(r => checkedSpecies.Contains(r))) return false;

                var envReqs = _filterService.GetCardTagsForCategory(c.Id, "Environment Requirement");
                if (envReqs.Count > 0 &&
                    !envReqs.Any(req => CardFilterService.EqualsWithDiacriticFallback(req, "Doors of Night") && hasOrPlannedDoorsOfNight))
                {
                    return false;
                }

                return IsCreatureKeyableToSites(c, draftedRegionNames, draftedRegionTypes, allSitesInDeck, hasOrPlannedDoorsOfNight);
            }

            var stdPool = heroDistinctHazards.Where(c => IsStandardCreatureCard(c) && PassesStep11Pool(c)).ToList();
            var dualPool = heroDistinctHazards.Where(c => IsDualModeNonNazgulCreature(c) && PassesStep11Pool(c)).ToList();

            var remCopies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in stdPool.Concat(dualPool))
            {
                remCopies[c.Name] = string.Equals(c.Unique, "Unique", StringComparison.OrdinalIgnoreCase) ? 1 : 3;
            }

            Card PickMaxCover(List<Card> pool, List<(HashSet<string> Species, bool NeedsHazardsOnly)> targetNeeds)
            {
                Card best = null;
                int bestCount = 0;
                foreach (var c in pool)
                {
                    if (remCopies.GetValueOrDefault(c.Name, 0) <= 0) continue;
                    int count = targetNeeds.Count(n => n.Species.Any(sp => HasRaceToken(c, sp)));
                    if (count > bestCount)
                    {
                        bestCount = count;
                        best = c;
                    }
                }
                return best;
            }

            while (remainingNeeds.Count > 0)
            {
                Card picked = null;
                if (hazStdAvail > 0)
                {
                    picked = PickMaxCover(stdPool, remainingNeeds);
                    if (picked != null) hazStdAvail--;
                }
                if (picked == null && hazDualAvail > 0)
                {
                    picked = PickMaxCover(dualPool, remainingNeeds);
                    if (picked != null) hazDualAvail--;
                }
                if (picked == null && sideStdAvail > 0)
                {
                    var sideNeeds = remainingNeeds.Where(n => !n.NeedsHazardsOnly).ToList();
                    if (sideNeeds.Count > 0)
                    {
                        picked = PickMaxCover(stdPool, sideNeeds);
                        if (picked != null) sideStdAvail--;
                    }
                }
                if (picked == null && sideDualAvail > 0)
                {
                    var sideNeeds = remainingNeeds.Where(n => !n.NeedsHazardsOnly).ToList();
                    if (sideNeeds.Count > 0)
                    {
                        picked = PickMaxCover(dualPool, sideNeeds);
                        if (picked != null) sideDualAvail--;
                    }
                }

                if (picked == null) return false;

                remCopies[picked.Name]--;
                remainingNeeds.RemoveAll(n => n.Species.Any(sp => HasRaceToken(picked, sp)));
            }

            return true;
        }

        #region WORKBENCH_ELIGIBILITY_AUDIT

        private void RunWorkbenchEligibilityAudit()
        {
            var activeSets = _getActiveSets();
            var allCards = _catalog.Cards;

            var cardsInActiveSets = allCards
                .Where(c => activeSets.Count == 0 || activeSets.Contains(c.Set))
                .ToList();

            var allDistinctTitles = cardsInActiveSets
                .Where(c => !string.IsNullOrWhiteSpace(c.Name))
                .GroupBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var heroDistinctCards = allDistinctTitles
                .Select(g => g.Where(c => IsHeroPlayableAlignment(c.Alignment)).ToList())
                .Where(g => g.Count > 0)
                .Select(PickHeroPreferredFromGroup)
                .Where(c => c != null)
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase.WithNaturalSort())
                .ToList();

            int skippedNonHeroCount = allDistinctTitles.Count - heroDistinctCards.Count;

            // Build maximal world from Hero-playable cards in active sets
            var graph = _filterService.BuildRegionAdjacencyGraph(allCards);

            var allRegionsInWorld = heroDistinctCards
                .Where(c => string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var allRegionNames = new HashSet<string>(
                allRegionsInWorld.Select(r => r.Name.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var allRegionTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var reg in allRegionsInWorld)
            {
                foreach (var rt in DeckGenerationService.GetRegionTypesForCard(reg, allCards, _filterService))
                {
                    if (!string.IsNullOrWhiteSpace(rt))
                    {
                        allRegionTypes.Add(rt.Trim());
                    }
                }
            }

            var allSitesInWorld = heroDistinctCards
                .Where(c => string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var goldRingSites = allSitesInWorld
                .Where(s => string.Equals(s.GoldRing, "yes", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var allCharsInWorld = heroDistinctCards
                .Where(c => string.Equals(c.Primary, "Character", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var allHeroNonSiteCards = heroDistinctCards
                .Where(c => !string.Equals(c.Primary, "Site", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(c.Primary, "Region", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var allHeroHazardCards = heroDistinctCards
                .Where(c => string.Equals(c.Primary, "Hazard", StringComparison.OrdinalIgnoreCase))
                .ToList();

            bool hasGatesOfMorning = heroDistinctCards.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, "Gates of Morning"));
            bool hasDoorsOfNight = heroDistinctCards.Any(c => CardFilterService.EqualsWithDiacriticFallback(c.Name, "Doors of Night"));

            var allCheckedTerrains = new HashSet<string>(["Wilderness", "Border-land", "Free-domain", "Shadow-land", "Dark-domain", "Coastal Sea"], StringComparer.OrdinalIgnoreCase);
            var allCheckedHolds = new HashSet<string>(["Free-hold", "Border-hold", "Ruins & Lairs", "Shadow-hold", "Dark-hold"], StringComparer.OrdinalIgnoreCase);
            var (catalogRegionTypesByName, catalogSiteHoldByName) = BuildCatalogKeyingMaps();

            var worldCreatureSpecies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var cr in heroDistinctCards.Where(c => IsStandardCreatureCard(c) || IsDualModeNonNazgulCreature(c) || IsNazgulCard(c)))
            {
                if (string.IsNullOrWhiteSpace(cr.Race)) continue;
                foreach (var sp in cr.Race.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (!string.IsNullOrWhiteSpace(sp)) worldCreatureSpecies.Add(sp.Trim());
                }
            }

            var worldAutoAttackSpecies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in allSitesInWorld)
            {
                foreach (var aa in _filterService.GetCardTagsForCategory(s.Id, "Automatic Attack"))
                {
                    if (!string.IsNullOrWhiteSpace(aa)) worldAutoAttackSpecies.Add(aa.Trim());
                }
            }

            bool hasAnyRing = heroDistinctCards.Any(c =>
                string.Equals(c.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) ||
                IsSpecialRingItem(c) ||
                (IsItemCard(c) && HasRaceToken(c, "Ring")));
            bool hasAnyPalantir = heroDistinctCards.Any(IsPalantirItem);

            var blockedEntries = new List<(string Step, string CardLabel, string Reasons)>();
            var targetDeckOnlyWarnings = new List<(string Step, string CardLabel, string Reasons)>();
            var infoNotes = new List<(string Step, string CardLabel, string Note)>();

            List<string> CheckCharacterReqAndPrereqs(Card card, bool autoDraftPrereqs)
            {
                var reasons = new List<string>();
                if (!MatchesCharacterRequirement(card, allCharsInWorld))
                {
                    var cReqs = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                    reasons.Add($"Character Requirement unmatched ({string.Join("; ", cReqs)})");
                }

                if (autoDraftPrereqs)
                {
                    var dummy = new List<Card>();
                    if (!TryResolvePrerequisiteChain(
                        card,
                        allCards,
                        activeSets,
                        allSitesInWorld,
                        allCharsInWorld,
                        dummy,
                        new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                    {
                        var pTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                        reasons.Add($"Prerequisite chain unresolvable ({string.Join(" | ", pTags)})");
                    }
                }
                else if (!SatisfiesExistingPrerequisites(card, allHeroNonSiteCards))
                {
                    var pTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                    reasons.Add($"Prerequisite missing from active Hero cards ({string.Join(" | ", pTags)})");
                }

                return reasons;
            }

            List<string> CheckCommonResourceEventAndItemGuards(Card card, bool checkRole, bool checkSkill, bool checkSitePlayability)
            {
                var reasons = new List<string>();

                if (checkRole)
                {
                    var roles = _filterService.GetCardTagsForCategory(card.Id, "Role");
                    if (roles.Count == 0)
                    {
                        reasons.Add("Missing 'Role' tag (excluded from Role filter)");
                    }
                }

                if (!MatchesItemRegionRequirement(card, allRegionNames, allRegionTypes))
                {
                    var regReqs = _filterService.GetCardTagsForCategory(card.Id, "Region Requirement");
                    reasons.Add($"Region Requirement unmatched ({string.Join("; ", regReqs)})");
                }

                if (checkSitePlayability)
                {
                    var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                    if (siteReqs.Count > 0)
                    {
                        if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                        {
                            reasons.Add($"Site Requirement unmatched ({string.Join("; ", siteReqs)})");
                        }
                    }
                    else if (IsItemCard(card) && !MatchesItemSitePlayability(card, allSitesInWorld))
                    {
                        reasons.Add($"No playable site in active sets (Secondary='{card.Secondary}', Hoard='{card.Hoard}')");
                    }
                }
                else
                {
                    var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                    if (siteReqs.Count > 0 && !siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                    {
                        reasons.Add($"Site Requirement unmatched ({string.Join("; ", siteReqs)})");
                    }
                }

                if (checkSkill && !MatchesSkillRequirement(card, allCharsInWorld))
                {
                    var skReqs = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
                    reasons.Add($"Skill Requirement unmatched ({string.Join("; ", skReqs)})");
                }

                if (!MatchesItemTargetSpecies(card, allCharsInWorld, hasGatesOfMorning, hasDoorsOfNight))
                {
                    var ts = _filterService.GetCardTagsForCategory(card.Id, "Target Species");
                    reasons.Add($"Target Species unmatched ({string.Join("; ", ts)})");
                }

                return reasons;
            }

            foreach (var card in heroDistinctCards)
            {
                string label = $"{card.Name} ({card.Set}) [{card.Primary}/{card.Secondary}]";

                // 1. Regions
                if (string.Equals(card.Primary, "Region", StringComparison.OrdinalIgnoreCase))
                {
                    var rTypes = DeckGenerationService.GetRegionTypesForCard(card, allCards, _filterService);
                    if (!rTypes.Any(rt => allCheckedTerrains.Contains(rt.Trim())))
                    {
                        blockedEntries.Add(("1. Regions & Sites", label, "Missing or non-standard 'Region Type' tag"));
                    }
                    else if (!graph.TryGetValue(card.Name.Trim(), out var neighbors) || neighbors.Count == 0)
                    {
                        infoNotes.Add(("1. Regions & Sites", label, "No 'Adjacent Regions' edges (can only be drafted as Seed Region)"));
                    }
                    continue;
                }

                // 2. Sites
                if (string.Equals(card.Primary, "Site", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(card.Site, "Haven", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!HeroHavens.Any(h => CardFilterService.EqualsWithDiacriticFallback(h, card.Name)))
                        {
                            blockedEntries.Add(("1. Regions & Sites", label, "Haven not in automatic HeroHavens list (Rivendell/Lórien/Grey Havens/Edhellond)"));
                        }
                    }
                    else
                    {
                        var reasons = new List<string>();
                        if (string.IsNullOrWhiteSpace(card.Region) || !allRegionNames.Contains(card.Region.Trim()))
                        {
                            reasons.Add($"Site Region '{card.Region}' not found in active Regions");
                        }
                        if (string.IsNullOrWhiteSpace(card.Site) || !allCheckedHolds.Any(h => CardFilterService.MatchesSiteType(card.Site, h)))
                        {
                            reasons.Add($"Site hold '{card.Site}' not in Site Holds checklist");
                        }
                        var sTypes = DeckGenerationService.GetRegionTypesForCard(card, allCards, _filterService);
                        if (!sTypes.Any(rt => allCheckedTerrains.Contains(rt.Trim())))
                        {
                            reasons.Add("Site has no matching Region Type (direct or via Region card)");
                        }
                        if (reasons.Count > 0)
                        {
                            blockedEntries.Add(("1. Regions & Sites", label, string.Join("; ", reasons)));
                        }
                    }
                    continue;
                }

                // 3. Characters
                if (string.Equals(card.Primary, "Character", StringComparison.OrdinalIgnoreCase))
                {
                    if (IsAvatar(card))
                    {
                        if (!string.Equals(card.Race, "Wizard", StringComparison.OrdinalIgnoreCase))
                        {
                            blockedEntries.Add(("3. Wizards & Recruits", label, $"Avatar Race='{card.Race}' (Wizards & Recruits only drafts Race='Wizard')"));
                        }
                    }
                    else
                    {
                        if (!SatisfiesRecruitSiteRequirement(card, allSitesInWorld))
                        {
                            var sr = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                            blockedEntries.Add(("3. Wizards & Recruits", label, $"Recruit Site Requirement unmatched ({string.Join("; ", sr)})"));
                        }
                    }
                    continue;
                }

                // 4. Resources
                if (string.Equals(card.Primary, "Resource", StringComparison.OrdinalIgnoreCase))
                {
                    var charReqsNote = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                    if (charReqsNote.Count > 0)
                    {
                        infoNotes.Add(("Character Requirement", label, string.Join("; ", charReqsNote)));
                    }
                    else if (!string.IsNullOrWhiteSpace(card.Specific))
                    {
                        infoNotes.Add(("Cardnum Specific (Unmapped)", label, $"Specific='{card.Specific}' (ignored by Workbench; add Character Requirement or Prerequisite if needed)"));
                    }

                    var skillReqsNote = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
                    if (skillReqsNote.Count > 0)
                    {
                        infoNotes.Add(("Skill Requirement", label, string.Join("; ", skillReqsNote)));
                    }
                    else if (!string.IsNullOrWhiteSpace(card.Skill))
                    {
                        infoNotes.Add(("Cardnum Skill (Unmapped)", label, $"Skill='{card.Skill}' (ignored by Workbench; perk-only or race/spell lock)"));
                    }

                    var counteredReqs = _filterService.GetCardTagsForCategory(card.Id, "Countered Species");
                    if (counteredReqs.Count > 0)
                    {
                        infoNotes.Add(("Countered Species", label, string.Join("; ", counteredReqs)));

                        var envStance = _filterService.GetCardTagsForCategory(card.Id, "Environment Stance");
                        bool hasEnvFallback =
                            (hasGatesOfMorning && envStance.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Gates of Morning"))) ||
                            (hasDoorsOfNight && envStance.Any(t => CardFilterService.EqualsWithDiacriticFallback(t, "Doors of Night")));
                        bool hasTargetMatch = counteredReqs.Any(sp =>
                            worldCreatureSpecies.Any(cs => CardFilterService.EqualsWithDiacriticFallback(cs, sp)) ||
                            worldAutoAttackSpecies.Any(aa => CardFilterService.EqualsWithDiacriticFallback(aa, sp)));

                        if (!hasEnvFallback && !hasTargetMatch)
                        {
                            targetDeckOnlyWarnings.Add((
                                "Countered Species",
                                label,
                                $"No matching creature, site Automatic Attack, or fallback environment in active sets for Countered Species ({string.Join("; ", counteredReqs)})"));
                        }
                    }

                    if (string.Equals(card.Secondary, "Faction", StringComparison.OrdinalIgnoreCase))
                    {
                        var reasons = new List<string>();
                        var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                        if (siteReqs.Count == 0)
                        {
                            reasons.Add("Missing 'Site Requirement' tag (required for Factions)");
                        }
                        else if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                        {
                            reasons.Add($"Site Requirement unmatched ({string.Join("; ", siteReqs)})");
                        }
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: true));
                        if (reasons.Count > 0) blockedEntries.Add(("4. Factions", label, string.Join("; ", reasons)));
                        continue;
                    }

                    if (string.Equals(card.Secondary, "Ally", StringComparison.OrdinalIgnoreCase))
                    {
                        var reasons = new List<string>();
                        var siteReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                        if (siteReqs.Count == 0)
                        {
                            reasons.Add("Missing 'Site Requirement' tag (required for Allies)");
                        }
                        else if (!siteReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                        {
                            reasons.Add($"Site Requirement unmatched ({string.Join("; ", siteReqs)})");
                        }
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: true));
                        if (reasons.Count > 0) blockedEntries.Add(("5. Allies", label, string.Join("; ", reasons)));
                        continue;
                    }

                    if (IsQuestPackageCard(card))
                    {
                        var reasons = CheckCommonResourceEventAndItemGuards(card, checkRole: false, checkSkill: true, checkSitePlayability: true);
                        if (!MatchesCharacterRequirement(card, allCharsInWorld))
                        {
                            var cReqs = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                            reasons.Add($"Character Requirement unmatched ({string.Join("; ", cReqs)})");
                        }
                        var pTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                        if (pTags.Count > 0)
                        {
                            bool anyBranchOk = false;
                            foreach (var branch in pTags)
                            {
                                var terms = branch.Split("&&", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                                bool branchOk = terms.Length > 0 && terms.All(t =>
                                {
                                    if (CardFilterService.EqualsWithDiacriticFallback(t, "The One Ring"))
                                    {
                                        return goldRingSites.Count > 0 &&
                                               heroDistinctCards.Any(IsOneRingCard) &&
                                               heroDistinctCards.Any(g => string.Equals(g.Secondary, "Gold Ring Item", StringComparison.OrdinalIgnoreCase) && ScoreGoldRingForSpecials(g.Text, 1, 0, 0) > 0) &&
                                               heroDistinctCards.Any(a => HasSpecialAbility(a, "Gold Ring: Allow Test") && !HasSpecialAbility(a, "Gold Ring: Exclude One Ring"));
                                    }
                                    var pCard = heroDistinctCards.FirstOrDefault(hc => CardFilterService.EqualsWithDiacriticFallback(hc.Name, t));
                                    if (pCard == null) return false;
                                    return CheckCommonResourceEventAndItemGuards(pCard, checkRole: false, checkSkill: true, checkSitePlayability: true).Count == 0 &&
                                           MatchesCharacterRequirement(pCard, allCharsInWorld);
                                });
                                if (branchOk)
                                {
                                    anyBranchOk = true;
                                    break;
                                }
                            }
                            if (!anyBranchOk)
                            {
                                reasons.Add($"Prerequisite branch unresolvable ({string.Join(" | ", pTags)})");
                            }
                        }
                        if (reasons.Count > 0) blockedEntries.Add(("9. Quests", label, string.Join("; ", reasons)));
                        continue;
                    }

                    bool isRing = IsRingPackageCard(card);
                    bool isPalantir = IsPalantirPackageCard(card);
                    bool isBaseItem = IsEligibleBaseItem(card);

                    if (isRing)
                    {
                        var reasons = new List<string>();
                        if (goldRingSites.Count == 0)
                        {
                            reasons.Add("0 GoldRing='yes' sites in active sets");
                        }
                        if (IsDwarvenRingCard(card) || IsMagicRingCard(card))
                        {
                            var roles = _filterService.GetCardTagsForCategory(card.Id, "Role");
                            if (roles.Count == 0)
                            {
                                infoNotes.Add(("6. Rings", label, "No 'Role' tag (Role column displays '-')"));
                            }
                        }
                        bool enforceSpecies = !IsDwarvenRingCard(card);
                        bool checkStdFlags = IsStandardTierItem(card);
                        if (!MatchesItemRegionRequirement(card, allRegionNames, allRegionTypes))
                        {
                            reasons.Add("Region Requirement unmatched");
                        }
                        var sReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                        if (sReqs.Count > 0)
                        {
                            if (!sReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                            {
                                reasons.Add($"Site Requirement unmatched ({string.Join("; ", sReqs)})");
                            }
                        }
                        else if (checkStdFlags && !MatchesItemSitePlayability(card, allSitesInWorld))
                        {
                            reasons.Add("No playable site in active sets");
                        }
                        if (!MatchesSkillRequirement(card, allCharsInWorld))
                        {
                            var skReqs = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
                            reasons.Add($"Skill Requirement unmatched ({string.Join("; ", skReqs)})");
                        }
                        if (enforceSpecies && !MatchesItemTargetSpecies(card, allCharsInWorld))
                        {
                            reasons.Add("Target Species unmatched");
                        }
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: false));
                        if (reasons.Count > 0) blockedEntries.Add(("6. Rings", label, string.Join("; ", reasons)));
                    }

                    if (isPalantir)
                    {
                        var reasons = new List<string>();
                        if (IsPalantirItem(card))
                        {
                            var roles = _filterService.GetCardTagsForCategory(card.Id, "Role");
                            if (roles.Count == 0)
                            {
                                infoNotes.Add(("7. Palantíri", label, "No 'Role' tag (passes only because blank Role bypasses Palantír Role filter)"));
                            }
                            var sReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                            if (sReqs.Count > 0)
                            {
                                if (!sReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                                {
                                    reasons.Add($"Site Requirement unmatched ({string.Join("; ", sReqs)})");
                                }
                            }
                            else
                            {
                                bool needsHoard = string.Equals(card.Hoard, "yes", StringComparison.OrdinalIgnoreCase);
                                bool hasSite = allSitesInWorld.Any(s =>
                                    (!needsHoard || string.Equals(s.Hoard, "yes", StringComparison.OrdinalIgnoreCase)) &&
                                    (string.Equals(s.GreaterItem, "yes", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(s.Palantiri, "yes", StringComparison.OrdinalIgnoreCase)));
                                if (!hasSite) reasons.Add("No GreaterItem/Palantiri site in active sets");
                            }
                        }
                        else
                        {
                            var sReqs = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                            if (sReqs.Count > 0 && !sReqs.Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService)))
                            {
                                reasons.Add($"Site Requirement unmatched ({string.Join("; ", sReqs)})");
                            }
                        }
                        if (!MatchesItemRegionRequirement(card, allRegionNames, allRegionTypes)) reasons.Add("Region Requirement unmatched");
                        if (!MatchesSkillRequirement(card, allCharsInWorld))
                        {
                            var skReqs = _filterService.GetCardTagsForCategory(card.Id, "Skill Requirement");
                            reasons.Add($"Skill Requirement unmatched ({string.Join("; ", skReqs)})");
                        }
                        if (!MatchesItemTargetSpecies(card, allCharsInWorld)) reasons.Add("Target Species unmatched");
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: false));
                        if (reasons.Count > 0) blockedEntries.Add(("7. Palantíri", label, string.Join("; ", reasons)));
                    }

                    if (isBaseItem)
                    {
                        var reasons = CheckCommonResourceEventAndItemGuards(card, checkRole: true, checkSkill: true, checkSitePlayability: true);
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: false));
                        if (reasons.Count > 0) blockedEntries.Add(("8. Items", label, string.Join("; ", reasons)));
                    }

                    if (isRing || isPalantir || isBaseItem) continue;

                    if (IsFactionSupportEvent(card))
                    {
                        var reasons = CheckCommonResourceEventAndItemGuards(card, checkRole: false, checkSkill: true, checkSitePlayability: false);
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: false));
                        if (reasons.Count > 0) blockedEntries.Add(("4. Factions (Support)", label, string.Join("; ", reasons)));
                        continue;
                    }

                    if (CardFilterService.EqualsWithDiacriticFallback(card.Name, "Gates of Morning") ||
                        CardFilterService.EqualsWithDiacriticFallback(card.Name, "Twilight"))
                    {
                        continue;
                    }

                    if (IsEligibleBaseResourceEvent(card))
                    {
                        var reasons = CheckCommonResourceEventAndItemGuards(card, checkRole: true, checkSkill: true, checkSitePlayability: false);
                        var envReqs = _filterService.GetCardTagsForCategory(card.Id, "Environment Requirement");
                        if (envReqs.Count > 0)
                        {
                            bool envOk = envReqs.Any(req =>
                                (CardFilterService.EqualsWithDiacriticFallback(req, "Gates of Morning") && hasGatesOfMorning) ||
                                (CardFilterService.EqualsWithDiacriticFallback(req, "Doors of Night") && hasDoorsOfNight));
                            if (!envOk) reasons.Add($"Environment Requirement unmatched ({string.Join("; ", envReqs)})");
                        }
                        reasons.AddRange(CheckCharacterReqAndPrereqs(card, autoDraftPrereqs: false));
                        if (reasons.Count > 0) blockedEntries.Add(("10. Resource Events", label, string.Join("; ", reasons)));
                        continue;
                    }

                    blockedEntries.Add(("Unassigned (Resource)", label, "Not claimed by any Workbench step"));
                    continue;
                }

                // 5. Hazards
                if (string.Equals(card.Primary, "Hazard", StringComparison.OrdinalIgnoreCase))
                {
                    var hazCharReqs = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                    if (hazCharReqs.Count > 0)
                    {
                        infoNotes.Add(("Character Requirement", label, string.Join("; ", hazCharReqs)));
                    }

                    if (IsCreaturesTabCard(card))
                    {
                        if (IsNazgulCard(card))
                        {
                            continue;
                        }

                        if (IsNazgulSupportCard(card))
                        {
                            var supUnkReasons = new List<string>();
                            var supEnvReqs = _filterService.GetCardTagsForCategory(card.Id, "Environment Requirement");
                            if (supEnvReqs.Count > 0 &&
                                !supEnvReqs.Any(req =>
                                    (CardFilterService.EqualsWithDiacriticFallback(req, "Doors of Night") && hasDoorsOfNight) ||
                                    (CardFilterService.EqualsWithDiacriticFallback(req, "Gates of Morning") && hasGatesOfMorning)))
                            {
                                supUnkReasons.Add($"Environment Requirement unmatched ({string.Join("; ", supEnvReqs)})");
                            }
                            if (!SatisfiesExistingPrerequisites(card, allHeroHazardCards))
                            {
                                var pTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                                supUnkReasons.Add($"Prerequisite missing from Hazard cards ({string.Join(" | ", pTags)})");
                            }
                            if (supUnkReasons.Count > 0)
                            {
                                blockedEntries.Add(("11. Creatures (Nazgûl Support)", label, string.Join("; ", supUnkReasons)));
                            }
                            else
                            {
                                var supTargetReasons = new List<string>();
                                if (!MatchesTargetDeckRegionOrSite(card, allRegionNames, allRegionTypes, allSitesInWorld))
                                {
                                    supTargetReasons.Add("Region/Site Requirement unmatched in active sets");
                                }
                                if (!MatchesHazardTargetItem(card, hasAnyRing, hasAnyPalantir, hasDoorsOfNight, hasGatesOfMorning))
                                {
                                    var itemTags = _filterService.GetCardTagsForCategory(card.Id, "Target Item");
                                    supTargetReasons.Add($"Target Item unmatched ({string.Join("; ", itemTags)})");
                                }
                                if (supTargetReasons.Count > 0)
                                {
                                    targetDeckOnlyWarnings.Add(("11. Creatures (Nazgûl Support)", label, string.Join("; ", supTargetReasons)));
                                }
                            }
                            continue;
                        }

                        var unkReasons = new List<string>();
                        if (string.IsNullOrWhiteSpace(card.Race))
                        {
                            unkReasons.Add("Missing 'Race' attribute (excluded from Creature Race filter)");
                        }
                        var envReqs = _filterService.GetCardTagsForCategory(card.Id, "Environment Requirement");
                        if (envReqs.Count > 0 && !envReqs.Any(req => CardFilterService.EqualsWithDiacriticFallback(req, "Doors of Night") && hasDoorsOfNight))
                        {
                            unkReasons.Add($"Environment Requirement unmatched ({string.Join("; ", envReqs)})");
                        }
                        if (!PassesUnknownOpponentKeying(card, allCheckedTerrains, allCheckedHolds, catalogRegionTypesByName, catalogSiteHoldByName))
                        {
                            var rTags = _filterService.GetCardTagsForCategory(card.Id, "Region Requirement");
                            var sTags = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement");
                            unkReasons.Add($"Unknown-Opponent Keying unmatched (RegionReq=[{string.Join("; ", rTags)}], SiteReq=[{string.Join("; ", sTags)}])");
                        }

                        if (unkReasons.Count > 0)
                        {
                            blockedEntries.Add(("11. Creatures", label, string.Join("; ", unkReasons)));
                        }
                        else
                        {
                            bool hasRegionKey = _filterService.GetCardTagsForCategory(card.Id, "Region Requirement")
                                .Any(req => allRegionNames.Contains(req.Trim()) || allRegionTypes.Contains(req.Trim()));
                            bool hasSiteKey = _filterService.GetCardTagsForCategory(card.Id, "Site Requirement")
                                .Any(req => MatchesAnySiteRequirement(allSitesInWorld, req, _filterService));
                            if (!hasRegionKey && !hasSiteKey)
                            {
                                targetDeckOnlyWarnings.Add(("11. Creatures", label, "Keyable in Unknown Opponent mode, but 0 Region/Site Requirements match active-set Sites/Regions in Target Current Deck mode"));
                            }
                        }
                        continue;
                    }

                    if (CardFilterService.EqualsWithDiacriticFallback(card.Name, "Doors of Night") ||
                        CardFilterService.EqualsWithDiacriticFallback(card.Name, "Twilight"))
                    {
                        continue;
                    }

                    if (IsEligibleBaseHazardEvent(card))
                    {
                        var unkReasons = new List<string>();
                        var roles = _filterService.GetCardTagsForCategory(card.Id, "Role");
                        if (roles.Count == 0)
                        {
                            unkReasons.Add("Missing 'Role' tag (excluded from Role filter)");
                        }
                        var envReqs = _filterService.GetCardTagsForCategory(card.Id, "Environment Requirement");
                        if (envReqs.Count > 0)
                        {
                            bool envOk = envReqs.Any(req =>
                                (CardFilterService.EqualsWithDiacriticFallback(req, "Doors of Night") && hasDoorsOfNight) ||
                                (CardFilterService.EqualsWithDiacriticFallback(req, "Gates of Morning") && hasGatesOfMorning));
                            if (!envOk) unkReasons.Add($"Environment Requirement unmatched ({string.Join("; ", envReqs)})");
                        }
                        if (!PassesUnknownOpponentKeying(card, allCheckedTerrains, allCheckedHolds, catalogRegionTypesByName, catalogSiteHoldByName))
                        {
                            unkReasons.Add("Unknown-Opponent Keying unmatched");
                        }
                        if (!SatisfiesExistingPrerequisites(card, allHeroHazardCards))
                        {
                            var pTags = _filterService.GetCardTagsForCategory(card.Id, "Prerequisite");
                            unkReasons.Add($"Prerequisite missing from Hazard cards ({string.Join(" | ", pTags)})");
                        }
                        var speciesTags = _filterService.GetCardTagsForCategory(card.Id, "Target Species");
                        if (speciesTags.Count > 0)
                        {
                            bool unkSpeciesOk = speciesTags.Any(tag =>
                            {
                                if (CardFilterService.TryParsePredicate(tag, out _, out _, out _)) return true;
                                bool isHeroRace = HeroTargetSpecies.Any(hr => CardFilterService.EqualsWithDiacriticFallback(tag, hr));
                                if (!isHeroRace)
                                {
                                    return worldCreatureSpecies.Any(cs => CardFilterService.EqualsWithDiacriticFallback(cs, tag));
                                }
                                return true;
                            });
                            if (!unkSpeciesOk)
                            {
                                unkReasons.Add($"Target Species unmatched by active-set creatures ({string.Join("; ", speciesTags)})");
                            }
                        }

                        if (unkReasons.Count > 0)
                        {
                            blockedEntries.Add(("12. Hazard Events", label, string.Join("; ", unkReasons)));
                        }
                        else
                        {
                            var targetReasons = new List<string>();
                            if (!MatchesTargetDeckRegionOrSite(card, allRegionNames, allRegionTypes, allSitesInWorld))
                            {
                                targetReasons.Add("Region/Site Requirement unmatched in active sets");
                            }
                            if (!MatchesHazardTargetItem(card, hasAnyRing, hasAnyPalantir, hasDoorsOfNight, hasGatesOfMorning))
                            {
                                var itemTags = _filterService.GetCardTagsForCategory(card.Id, "Target Item");
                                targetReasons.Add($"Target Item unmatched ({string.Join("; ", itemTags)})");
                            }
                            if (speciesTags.Count > 0)
                            {
                                bool tgtSpeciesOk = speciesTags.Any(tag =>
                                {
                                    if (CardFilterService.TryParsePredicate(tag, out string predAttr, out string predOp, out string predVal))
                                    {
                                        if (string.Equals(predAttr, "Environment", StringComparison.OrdinalIgnoreCase) &&
                                            (predOp is "=" or "=="))
                                        {
                                            return (CardFilterService.EqualsWithDiacriticFallback(predVal, "Doors of Night") && hasDoorsOfNight) ||
                                                   (CardFilterService.EqualsWithDiacriticFallback(predVal, "Gates of Morning") && hasGatesOfMorning);
                                        }
                                        return allCharsInWorld.Any(ch => CardFilterService.MatchesPredicate(ch, tag, _filterService));
                                    }
                                    bool isHeroRace = HeroTargetSpecies.Any(hr => CardFilterService.EqualsWithDiacriticFallback(tag, hr));
                                    if (!isHeroRace)
                                    {
                                        return worldCreatureSpecies.Any(cs => CardFilterService.EqualsWithDiacriticFallback(cs, tag)) ||
                                               worldAutoAttackSpecies.Any(aa => CardFilterService.EqualsWithDiacriticFallback(aa, tag));
                                    }
                                    return allCharsInWorld.Any(ch => CardFilterService.MatchesCardnumCriterion(ch, "Race", tag));
                                });
                                if (!tgtSpeciesOk)
                                {
                                    targetReasons.Add($"Target Species unmatched ({string.Join("; ", speciesTags)})");
                                }
                            }
                            if (!MatchesCharacterRequirement(card, allCharsInWorld))
                            {
                                var cReqs = _filterService.GetCardTagsForCategory(card.Id, "Character Requirement");
                                targetReasons.Add($"Character Requirement unmatched ({string.Join("; ", cReqs)})");
                            }

                            if (targetReasons.Count > 0)
                            {
                                targetDeckOnlyWarnings.Add(("12. Hazard Events", label, string.Join("; ", targetReasons)));
                            }
                        }
                        continue;
                    }

                    blockedEntries.Add(("Unassigned (Hazard)", label, "Not claimed by any Workbench step"));
                    continue;
                }

                blockedEntries.Add(("Unassigned (Other)", label, $"Unhandled Primary='{card.Primary}'"));
            }

            var sb = new StringBuilder();
            string setNames = activeSets.Count > 0 ? string.Join(", ", activeSets.OrderBy(s => s, StringComparer.OrdinalIgnoreCase)) : "All Sets";
            sb.AppendLine("================================================================================");
            sb.AppendLine("WORKBENCH ELIGIBILITY AUDIT REPORT");
            sb.AppendLine("================================================================================");
            sb.AppendLine($"Active Sets:               {setNames}");
            sb.AppendLine($"Hero-Playable Titles:      {heroDistinctCards.Count} (Skipped non-Hero titles: {skippedNonHeroCount})");
            sb.AppendLine($"Undraftable (Blocked):     {blockedEntries.Count}");
            sb.AppendLine($"Target-Deck Mode Blocks:   {targetDeckOnlyWarnings.Count}");
            sb.AppendLine($"Cardnum / Tag Notes:       {infoNotes.Count}");
            sb.AppendLine();

            sb.AppendLine("=== 1. UNDRAFTABLE CARDS (BLOCKED IN WORKBENCH) ===");
            if (blockedEntries.Count == 0)
            {
                sb.AppendLine("  (None — 100% of Hero-playable titles pass Workbench eligibility!)");
            }
            else
            {
                foreach (var grp in blockedEntries.GroupBy(b => b.Step))
                {
                    sb.AppendLine($"  [{grp.Key}] ({grp.Count()})");
                    foreach (var (_, cardLabel, reasons) in grp)
                    {
                        sb.AppendLine($"    [BLOCKED] {cardLabel} -> {reasons}");
                    }
                    sb.AppendLine();
                }
            }

            sb.AppendLine();
            sb.AppendLine("=== 2. HAZARDS BLOCKED ONLY IN 'TAILOR HAZARDS TO CURRENT DECK' MODE ===");
            if (targetDeckOnlyWarnings.Count == 0)
            {
                sb.AppendLine("  (None)");
            }
            else
            {
                foreach (var grp in targetDeckOnlyWarnings.GroupBy(w => w.Step))
                {
                    sb.AppendLine($"  [{grp.Key}] ({grp.Count()})");
                    foreach (var (_, cardLabel, reasons) in grp)
                    {
                        sb.AppendLine($"    [TARGET-DECK ONLY] {cardLabel} -> {reasons}");
                    }
                    sb.AppendLine();
                }
            }

            sb.AppendLine();
            sb.AppendLine("=== 3. TAXONOMY & CARDNUM AUDIT SUMMARY (INFORMATIONAL) ===");
            if (infoNotes.Count == 0)
            {
                sb.AppendLine("  (None)");
            }
            else
            {
                foreach (var grp in infoNotes.GroupBy(n => n.Step))
                {
                    sb.AppendLine($"  [{grp.Key}] ({grp.Count()})");
                    foreach (var (_, cardLabel, note) in grp)
                    {
                        sb.AppendLine($"    [NOTE] {cardLabel} -> {note}");
                    }
                    sb.AppendLine();
                }
            }

            ShowAuditReportDialog(sb.ToString());
        }

        private void ShowAuditReportDialog(string reportText)
        {
            using var dlg = new Form
            {
                Text = "Workbench Eligibility Audit Report",
                ClientSize = new Size(860, 600),
                MinimumSize = new Size(640, 420),
                FormBorderStyle = FormBorderStyle.Sizable,
                StartPosition = FormStartPosition.CenterParent,
                ShowInTaskbar = false,
                Font = new Font("Segoe UI", 9.0f)
            };

            var rtb = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BackColor = Color.White,
                Font = new Font("Consolas", 9.0f),
                WordWrap = true,
                DetectUrls = false
            };

            var lines = reportText.Split(["\r\n", "\n"], StringSplitOptions.None);
            using var regularFont = new Font("Consolas", 9.0f, FontStyle.Regular);
            using var boldFont = new Font("Consolas", 9.0f, FontStyle.Bold);
            rtb.SuspendLayout();
            foreach (string line in lines)
            {
                Color color = Color.FromArgb(26, 32, 44);
                Font font = regularFont;
                if (line.StartsWith("===", StringComparison.Ordinal) || line.StartsWith("WORKBENCH ELIGIBILITY", StringComparison.Ordinal))
                {
                    color = Color.FromArgb(26, 54, 93);
                    font = boldFont;
                }
                else if (line.Contains("[BLOCKED]", StringComparison.Ordinal))
                {
                    color = Color.Firebrick;
                    font = boldFont;
                }
                else if (line.Contains("[TARGET-DECK ONLY]", StringComparison.Ordinal))
                {
                    color = Color.FromArgb(180, 83, 9);
                    font = boldFont;
                }
                else if (line.Contains("[NOTE]", StringComparison.Ordinal))
                {
                    color = Color.FromArgb(74, 85, 104);
                }

                rtb.SelectionStart = rtb.TextLength;
                rtb.SelectionLength = 0;
                rtb.SelectionColor = color;
                rtb.SelectionFont = font;
                rtb.AppendText(line + Environment.NewLine);
            }
            rtb.SelectionStart = 0;
            rtb.ScrollToCaret();
            rtb.ResumeLayout();

            var pnlHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 12, 12, 6)
            };
            pnlHost.Controls.Add(rtb);

            var pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46
            };

            var btnCopy = new Button
            {
                Text = "Copy Report",
                Location = new Point(12, 8),
                Size = new Size(115, 28)
            };
            btnCopy.Click += (s, e) =>
            {
                Clipboard.SetText(reportText);
                btnCopy.Text = "Copied!";
            };

            var btnClose = new Button
            {
                Text = "Close",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(768, 8),
                Size = new Size(80, 28),
                DialogResult = DialogResult.OK
            };

            pnlBottom.Controls.AddRange([btnCopy, btnClose]);
            dlg.Controls.AddRange([pnlHost, pnlBottom]);
            dlg.AcceptButton = btnClose;
            dlg.CancelButton = btnClose;
            dlg.ShowDialog(this);
        }

        #endregion
    }

    internal sealed class CharacterRowControls
    {
        public ComboBox CmbSkill { get; set; }
        public ComboBox CmbSpecies { get; set; }
        public TextBox TxtMind { get; set; }
        public TextBox TxtDI { get; set; }
        public TextBox TxtProwess { get; set; }
        public TextBox TxtBody { get; set; }
        public CheckBox ChkBackup { get; set; }
        public Button BtnClear { get; set; }

        public bool IsActive =>
            CmbSkill.SelectedIndex > 0 ||
            CmbSpecies.SelectedIndex > 0 ||
            !string.IsNullOrWhiteSpace(TxtMind.Text) ||
            !string.IsNullOrWhiteSpace(TxtDI.Text) ||
            !string.IsNullOrWhiteSpace(TxtProwess?.Text) ||
            !string.IsNullOrWhiteSpace(TxtBody?.Text);

        public void Clear()
        {
            CmbSkill.SelectedIndex = 0;
            CmbSpecies.SelectedIndex = 0;
            TxtMind.Text = string.Empty;
            TxtDI.Text = string.Empty;
            if (TxtProwess != null) TxtProwess.Text = string.Empty;
            if (TxtBody != null) TxtBody.Text = string.Empty;
            if (ChkBackup != null) ChkBackup.Checked = false;
        }
    }

    public sealed class EnvModifierCountSetting
    {
        public int PlayCount { get; set; }
        public int SideboardCount { get; set; }
        public int? SitesCount { get; set; }
    }

    public sealed class CharacterRowSettings
    {
        public string Skill { get; set; } = "Any";
        public string Species { get; set; } = "Any";
        public string Mind { get; set; } = string.Empty;
        public string DI { get; set; } = string.Empty;
        public string Prowess { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool BackupInResources { get; set; }
    }

    public sealed class DeckAssemblySettings
    {
        public string Version { get; set; } = "1.0";
        public string DeckTitle { get; set; } = "New Deck";
        public int PlayDeckSize { get; set; } = 30;
        public int SideboardSize { get; set; } = 20;
        public int DecksBeforeCouncil { get; set; } = 1;
        public string DraftVariety { get; set; } = "Variety First (Max Variety)";
        public bool TailorHazardsToCurrentDeck { get; set; }

        // Tab 2: Regions & Sites
        public string SeedRegion { get; set; } = "Random";
        public int RegionCount { get; set; } = 5;
        public int MaxSiteCount { get; set; } = 12;
        public bool RequireHavenInRegionGroup { get; set; }
        public List<string> SelectedRegionTypes { get; set; } = [];
        public List<string> SelectedSiteTypes { get; set; } = [];
        public Dictionary<string, EnvModifierCountSetting> EnvModifierCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // Tab 3: Starting Company
        public List<CharacterRowSettings> StarterRows { get; set; } = [];
        public Dictionary<string, int> StarterMinSpecies { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> StarterMinSkills { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // Tab 4: Wizards & Recruits
        public string PrimaryWizard { get; set; } = "Random";
        public int PrimaryWizardCopies { get; set; } = 2;
        public string SecondaryWizard { get; set; } = "Random";
        public int SecondaryWizardCopies { get; set; } = 1;
        public string SecondaryWizardDestination { get; set; } = "Sideboard";
        public int OpenRecruitCount { get; set; }
        public List<CharacterRowSettings> RecruitRows { get; set; } = [];
        public Dictionary<string, int> RecruitMinSpecies { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> RecruitMinSkills { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<CharacterRowSettings> ReserveRows { get; set; } = [];

        // Tab 5: Factions
        public int ResourceFactionCount { get; set; } = 1;
        public int SideboardFactionCount { get; set; } = 0;
        public int ResourceFactionSupportCount { get; set; } = 0;
        public int SideboardFactionSupportCount { get; set; } = 0;

        // Tab 6: Allies
        public int ResourceAllyCount { get; set; } = 1;
        public int SideboardAllyCount { get; set; } = 0;

        // Tab 7: Items
        public int PoolMinorItemCount { get; set; } = 2;
        public int ResourceMinorItemCount { get; set; } = 1;
        public int SideboardMinorItemCount { get; set; } = 0;
        public int ResourceMajorItemCount { get; set; } = 1;
        public int SideboardMajorItemCount { get; set; } = 1;
        public int ResourceGreaterItemCount { get; set; } = 1;
        public int SideboardGreaterItemCount { get; set; } = 0;
        public int ResourceSpecialItemCount { get; set; } = 0;
        public int SideboardSpecialItemCount { get; set; } = 0;
        public List<string> ExcludedItemRoles { get; set; } = [];
        public List<string> PrioritizedItemRoles { get; set; } = [];

        // Tab 8: Rings
        public Dictionary<string, EnvModifierCountSetting> GoldRingCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, EnvModifierCountSetting> AllowRingTestCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, EnvModifierCountSetting> DwarvenRingCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, EnvModifierCountSetting> MagicRingCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, EnvModifierCountSetting> RingAnchorCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        // Tab 9: Palantiri
        public int ResourcePalantirCount { get; set; } = 0;
        public int SideboardPalantirCount { get; set; } = 0;
        public int ResourceAllowPalantirUseCount { get; set; } = 0;
        public int SideboardAllowPalantirUseCount { get; set; } = 0;
        public List<string> ExcludedPalantirRoles { get; set; } = [];
        public List<string> PrioritizedPalantirRoles { get; set; } = [];

        // Tab 10: Quests
        public int ResourceQuestCount { get; set; } = 0;
        public int SideboardQuestCount { get; set; } = 0;
        public bool AutoDraftOneRingPackage { get; set; } = true;
        public List<string> ExcludedQuestRoles { get; set; } = [];
        public List<string> PrioritizedQuestRoles { get; set; } = [];

        // Tab 11: Resource Events
        public int ResourceGatesOfMorningCount { get; set; } = 0;
        public int SideboardGatesOfMorningCount { get; set; } = 0;
        public int ResourceTwilightCount { get; set; } = 0;
        public int SideboardTwilightCount { get; set; } = 0;
        public int SideboardResourceEventCount { get; set; } = 4;
        public List<string> ExcludedResourceEventRoles { get; set; } = [];
        public List<string> PrioritizedResourceEventRoles { get; set; } = [];

        // Tab 12: Creatures
        public int HazardNazgulCount { get; set; } = 0;
        public int SideboardNazgulCount { get; set; } = 0;
        public int HazardNazgulSupportCount { get; set; } = 0;
        public int SideboardNazgulSupportCount { get; set; } = 0;
        public int HazardStandardCreatureCount { get; set; } = 12;
        public int SideboardStandardCreatureCount { get; set; } = 2;
        public int HazardDualCreatureCount { get; set; } = 0;
        public int SideboardDualCreatureCount { get; set; } = 0;
        public List<string> ExcludedCreatureSpecies { get; set; } = [];
        public List<string> PrioritizedCreatureSpecies { get; set; } = [];
        public List<string> SelectedCreatureRegionTypes { get; set; }
        public List<string> SelectedCreatureSiteTypes { get; set; }

        // Tab 13: Hazard Events
        public int HazardDoorsOfNightCount { get; set; } = 0;
        public int SideboardDoorsOfNightCount { get; set; } = 0;
        public int HazardTwilightCount { get; set; } = 0;
        public int SideboardHazardTwilightCount { get; set; } = 0;
        public int SideboardHazardEventCount { get; set; } = 4;
        public List<string> ExcludedHazardEventRoles { get; set; } = [];
        public List<string> PrioritizedHazardEventRoles { get; set; } = [];
        public List<string> SelectedHazardEventRegionTypes { get; set; }
        public List<string> SelectedHazardEventSiteTypes { get; set; }
    }
}

