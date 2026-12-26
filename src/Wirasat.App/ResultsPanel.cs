using System.Text;
using Wirasat.Core;

namespace Wirasat.App;

/// <summary>The right-hand side of the window: headline figures, four views and the explanation.</summary>
public sealed class ResultsPanel : UserControl
{
    private static readonly string[] PageNames = { "Overview", "Family tree", "How it works", "Compare rules" };
    private static readonly string[] RuleNames = { "Classical Hanafi", "Pakistan law" };

    private readonly StatTile _estateTile = new("To be shared", Theme.Accent);
    private readonly StatTile _heirsTile = new("People who inherit", Theme.Gold);
    private readonly StatTile _excludedTile = new("People excluded", Theme.Danger);
    private readonly StatTile _willTile = new("Will paid", Theme.Series(2));

    private readonly Button[] _pageButtons = new Button[4];
    private readonly Button[] _ruleButtons = new Button[2];
    private readonly Control[] _pages = new Control[4];

    private readonly Label _banner = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(12, 0, 8, 0),
        Margin = new Padding(6, 2, 6, 4),
        AutoEllipsis = true,
        Font = Theme.Bold
    };

    private readonly DonutChart _chart = new() { Dock = DockStyle.Fill };
    private readonly HeirCardsView _cards = new() { Dock = DockStyle.Fill };
    private readonly FamilyTreeControl _tree = new() { Dock = DockStyle.Fill };
    private readonly StepsView _steps = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AllowUserToAddRows = false,
        AllowUserToResizeRows = false,
        RowHeadersVisible = false,
        MultiSelect = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Theme.Card,
        BorderStyle = BorderStyle.None,
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor = Theme.Line,
        EnableHeadersVisualStyles = false,
        ColumnHeadersHeight = 40,
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
    };

    private readonly Label _whyTitle = new()
    {
        Dock = DockStyle.Top, Height = 24, Font = Theme.Bold, ForeColor = Theme.Primary
    };
    private readonly TextBox _whyText = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        BorderStyle = BorderStyle.None,
        BackColor = Theme.Card,
        ForeColor = Theme.Ink,
        ScrollBars = ScrollBars.Vertical
    };

    private CaseResult? _result;
    private IReadOnlyList<ComparisonRow> _rows = Array.Empty<ComparisonRow>();
    private int _rule;
    private string _selected = "";

    public ResultsPanel()
    {
        BackColor = Theme.Page;
        BuildLayout();
        BuildGridStyle();

        _cards.RelativeClicked += Explain;
        _tree.RelativeClicked += Explain;
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Rows[e.RowIndex].Tag is ComparisonRow row) Explain(row);
        };
        ShowPage(0);
    }

    /// <summary>Shows a new result.</summary>
    public void Display(CaseResult result)
    {
        _result = result;
        _rows = result.Compare();
        _banner.Text = ResultInsights.Headline(result);
        bool same = ResultInsights.Differences(result).Count == 0 && result.Outcomes.All(o => o.Error is null);
        _banner.BackColor = same ? Color.FromArgb(224, 242, 234) : Color.FromArgb(253, 240, 210);
        _banner.ForeColor = same ? Theme.Primary : Color.FromArgb(122, 82, 10);
        FillGrid();
        RefreshViews();
    }

    /// <summary>Clears the views and explains why there is no result.</summary>
    public void DisplayProblem(string message)
    {
        _result = null;
        _rows = Array.Empty<ComparisonRow>();
        _selected = "";
        _banner.Text = message;
        _banner.BackColor = Color.FromArgb(251, 228, 228);
        _banner.ForeColor = Theme.Danger;
        foreach (var tile in new[] { _estateTile, _heirsTile, _excludedTile, _willTile }) tile.Display("-");
        _chart.Display(Array.Empty<Slice>(), 0);
        _cards.Display(Array.Empty<RelativeView>(), "", "Correct the details on the left to see the shares.");
        _tree.Display(Array.Empty<RelativeView>());
        _steps.Display(Array.Empty<CalculationStep>());
        _grid.Rows.Clear();
        _whyTitle.Text = "";
        _whyText.Text = "";
    }

    private void RefreshViews()
    {
        if (_result is null) return;
        for (int i = 0; i < _ruleButtons.Length; i++) Mark(_ruleButtons[i], i == _rule, Theme.Gold);

        var views = RelativeView.From(_rows, _rule);
        string problem = _result.Outcomes[_rule].Error ?? "No relatives to show.";

        _estateTile.Display(Theme.Rupees(_result.Estate.Distributable));
        bool answered = _result.Outcomes[_rule].Distribution is not null;
        _heirsTile.Display(answered ? ResultInsights.PeopleInheriting(_result, _rule).ToString() : "-");
        _excludedTile.Display(answered ? ResultInsights.PeopleExcluded(_result, _rule).ToString() : "-");
        _willTile.Display(Theme.Rupees(_result.Estate.BequestPaid));

        _chart.Display(views.Where(v => v.Cell.Inherits)
            .Select(v => new Slice(v.Title, v.GroupShare, v.GroupAmount, v.Color))
            .ToList(), _result.Estate.Distributable);

        if (views.All(v => v.Row.Relation != _selected))
            _selected = views.Count > 0 ? views[0].Row.Relation : "";

        _cards.Display(views, _selected, problem);
        _tree.Display(views);
        _steps.Display(ResultInsights.Steps(_result, _rule));

        var row = _rows.FirstOrDefault(r => r.Relation == _selected);
        if (row is not null) Explain(row);
        else
        {
            _whyTitle.Text = "No answer from this rule set";
            _whyText.Text = problem;
        }
    }

    private void Explain(ComparisonRow row)
    {
        if (_result is null) return;
        _selected = row.Relation;
        _cards.Highlight(_selected);
        _whyTitle.Text = $"Why? {row.Relation}";

        var text = new StringBuilder();
        for (int i = 0; i < row.Cells.Count; i++)
        {
            var cell = row.Cells[i];
            if (cell is not null) text.AppendLine($"{_result.Outcomes[i].RulesName}: {cell.Reason}");
        }
        foreach (var note in _result.Outcomes[_rule].Distribution?.Notes ?? Array.Empty<string>())
            text.AppendLine(note);
        text.Append("Educational only. Not a fatwa or legal advice.");
        _whyText.Text = text.ToString();
    }

    private void FillGrid()
    {
        _grid.Rows.Clear();
        foreach (var row in _rows)
        {
            var values = new List<object> { row.Relation, row.Count };
            foreach (var cell in row.Cells)
            {
                values.Add(cell?.PerPerson.ToString() ?? "-");
                values.Add(cell is null ? "-" : Theme.Rupees(cell.AmountEach));
            }

            int index = _grid.Rows.Add(values.ToArray());
            _grid.Rows[index].Tag = row;
            bool differs = row.Cells[0] is not null && row.Cells[1] is not null
                           && row.Cells[0]!.PerPerson != row.Cells[1]!.PerPerson;
            if (differs) _grid.Rows[index].DefaultCellStyle.BackColor = Color.FromArgb(253, 240, 210);
        }
        _grid.ClearSelection();
    }

    private void BuildGridStyle()
    {
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Primary;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Primary;
        _grid.ColumnHeadersDefaultCellStyle.Font = Theme.Bold;
        _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(204, 232, 224);
        _grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
        _grid.DefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
        _grid.RowTemplate.Height = 34;

        foreach (var header in new[]
                 { "Relative", "People", "Hanafi share", "Hanafi (each)", "Pakistan share", "Pakistan (each)" })
            _grid.Columns.Add(header, header);
        _grid.Columns[0].FillWeight = 180;
        _grid.Columns[1].FillWeight = 60;
    }

    private void BuildLayout()
    {
        var tiles = Row(4);
        for (int i = 0; i < 4; i++) tiles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        tiles.Controls.Add(_estateTile, 0, 0);
        tiles.Controls.Add(_heirsTile, 1, 0);
        tiles.Controls.Add(_excludedTile, 2, 0);
        tiles.Controls.Add(_willTile, 3, 0);

        var navigation = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(2, 4, 2, 0) };
        for (int i = 0; i < PageNames.Length; i++)
        {
            int page = i;
            _pageButtons[i] = Theme.FlatButton(PageNames[i], Theme.Card, Theme.Ink);
            _pageButtons[i].Click += (_, _) => ShowPage(page);
            navigation.Controls.Add(_pageButtons[i]);
        }

        var rules = new FlowLayoutPanel
        {
            AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0, 4, 4, 0)
        };
        for (int i = 0; i < RuleNames.Length; i++)
        {
            int rule = i;
            _ruleButtons[i] = Theme.FlatButton(RuleNames[i], Theme.Card, Theme.Ink);
            _ruleButtons[i].Click += (_, _) => { _rule = rule; RefreshViews(); };
            rules.Controls.Add(_ruleButtons[i]);
        }

        var bar = Row(2);
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bar.Controls.Add(navigation, 0, 0);
        bar.Controls.Add(rules, 1, 0);

        var overview = Row(2);
        overview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        overview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        _chart.Margin = new Padding(6);
        _cards.Margin = new Padding(0);
        overview.Controls.Add(_chart, 0, 0);
        overview.Controls.Add(_cards, 1, 0);

        _pages[0] = overview;
        _pages[1] = _tree;
        _pages[2] = _steps;
        _pages[3] = _grid;
        var host = new Panel { Dock = DockStyle.Fill, Margin = new Padding(6, 2, 6, 2) };
        foreach (var page in _pages)
        {
            page.Dock = DockStyle.Fill;
            host.Controls.Add(page);
        }

        var why = new Panel
        {
            Dock = DockStyle.Fill, BackColor = Theme.Card, Padding = new Padding(12, 8, 8, 6),
            Margin = new Padding(6, 4, 6, 8)
        };
        why.Controls.Add(_whyText);
        why.Controls.Add(_whyTitle);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        root.Controls.Add(tiles, 0, 0);
        root.Controls.Add(bar, 0, 1);
        root.Controls.Add(_banner, 0, 2);
        root.Controls.Add(host, 0, 3);
        root.Controls.Add(why, 0, 4);
        Controls.Add(root);
    }

    private static TableLayoutPanel Row(int columns)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = columns, RowCount = 1, Margin = new Padding(0)
        };
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return table;
    }

    private void ShowPage(int index)
    {
        for (int i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visible = i == index;
            Mark(_pageButtons[i], i == index, Theme.Primary);
        }
    }

    private static void Mark(Button button, bool selected, Color highlight)
    {
        button.BackColor = selected ? highlight : Theme.Card;
        button.ForeColor = selected ? Color.White : Theme.Ink;
    }
}
