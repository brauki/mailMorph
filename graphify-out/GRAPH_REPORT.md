# Graph Report - mailMorph  (2026-09-25)

## Corpus Check
- 22 files · ~25,861 words
- Verdict: corpus is large enough that graph structure adds value.

## Summary
- 73 nodes · 78 edges · 10 communities (5 shown, 5 thin omitted)
- Extraction: 100% EXTRACTED · 0% INFERRED · 0% AMBIGUOUS
- Token cost: 0 input · 0 output

## Graph Freshness
- Built from commit: `7e0c1035`
- Run `git rev-parse HEAD` and compare to check if the graph is stale.
- Run `graphify update .` after code changes (no API cost).

## Community Hubs (Navigation)
- Window
- Changelog / Versionshistorie
- MainWindow
- mailMorph.csproj
- ToggleButton
- border
- arrow
- ContentSite
- DropDown
- Popup

## God Nodes (most connected - your core abstractions)
1. `Window` - 47 edges
2. `MainWindow` - 8 edges
3. `Changelog / Versionshistorie` - 5 edges
4. `[v1.1.0] - 2026-09-24` - 3 edges
5. `ToggleButton` - 3 edges
6. `[v1.2.1] - 2026-09-25` - 2 edges
7. `[v1.2.0] - 2026-09-24` - 2 edges
8. `[v1.0.0] - 2026-01-02` - 2 edges
9. `border` - 2 edges
10. `Border` - 2 edges

## Surprising Connections (you probably didn't know these)
- `Window` --references--> `MainWindow`  [EXTRACTED]
  MainWindow.xaml → MainWindow.xaml.cs
- `Window` --references--> `MainViewModel`  [EXTRACTED]
  MainWindow.xaml → ViewModels/MainViewModel.cs

## Import Cycles
- None detected.

## Communities (10 total, 5 thin omitted)

### Community 0 - "Window"
Cohesion: 0.06
Nodes (32): AppVersion, CanCancel, CancelCommand, CanSelectOutputFolder, ClearListCommand, BoolToVisConverter, CustomOutputDirectory, CustomOutputDirectoryEnabled (+24 more)

### Community 1 - "Changelog / Versionshistorie"
Cohesion: 0.18
Nodes (10): Changelog / Versionshistorie, Geändert & Optimiert, Hinzugefügt, Hinzugefügt, Hinzugefügt, Initiale Veröffentlichung, [v1.0.0] - 2026-01-02, [v1.1.0] - 2026-09-24 (+2 more)

### Community 3 - "mailMorph.csproj"
Cohesion: 0.29
Nodes (6): net8.0-windows, MimeKit (4.18.1), MsgKit (3.0.5), MsgReader (6.1.2), System.Text.Encoding.CodePages (8.0.0), Microsoft.NET.Sdk

### Community 4 - "ToggleButton"
Cohesion: 0.67
Nodes (3): IsDropDownOpen, ToggleButton, ToggleButton

### Community 5 - "border"
Cohesion: 0.67
Nodes (3): border, itemBorder, Border

## Knowledge Gaps
- **48 isolated node(s):** `Hinzugefügt`, `Hinzugefügt`, `Hinzugefügt`, `Geändert & Optimiert`, `Initiale Veröffentlichung` (+43 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 50 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **5 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Window` connect `Window` to `MainWindow`, `ToggleButton`, `border`, `arrow`, `ContentSite`, `DropDown`, `Popup`?**
  _High betweenness centrality (0.549) - this node is a cross-community bridge._
- **Why does `ToggleButton` connect `ToggleButton` to `Window`?**
  _High betweenness centrality (0.041) - this node is a cross-community bridge._
- **Why does `arrow` connect `arrow` to `Window`?**
  _High betweenness centrality (0.021) - this node is a cross-community bridge._
- **What connects `Hinzugefügt`, `Hinzugefügt`, `Hinzugefügt` to the rest of the system?**
  _48 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Window` be split into smaller, more focused modules?**
  _Cohesion score 0.06060606060606061 - nodes in this community are weakly interconnected._