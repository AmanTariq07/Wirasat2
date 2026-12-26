using Wirasat.Core;
using Wirasat.Core.Persistence;
using Wirasat.Core.Reports;

namespace Wirasat.App;

/// <summary>The main window. It connects the input panel, the core library and the results.</summary>
public sealed class MainForm : Form
{
    private readonly CaseCalculator _calculator = new();
    private readonly JsonCaseRepository _repository = new();
    private readonly IReportWriter[] _reportWriters = { new HtmlReportWriter(), new CsvReportWriter() };

    private readonly CaseInputPanel _input = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly ResultsPanel _results = new() { Dock = DockStyle.Fill, Margin = new Padding(0) };
    private readonly ComboBox _scenarios = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList, Width = 290, Font = Theme.Body, Margin = new Padding(4, 3, 4, 0)
    };

    // Waits for a short pause in typing before recalculating.
    private readonly System.Windows.Forms.Timer _recalculate = new() { Interval = 300 };

    private CaseResult? _result;

    public MainForm()
    {
        Text = "Wirasat: inheritance shares, explained";
        Font = Theme.Body;
        BackColor = Theme.Page;
        Size = new Size(1220, 720);
        MinimumSize = new Size(1080, 660);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;

        BuildLayout();

        _recalculate.Tick += (_, _) =>
        {
            _recalculate.Stop();
            Recalculate();
        };
        _input.CaseEdited += () =>
        {
            _recalculate.Stop();
            _recalculate.Start();
        };
        _scenarios.SelectedIndexChanged += (_, _) => Run(LoadSelectedScenario);
        Load += (_, _) => Run(LoadScenarioList);
    }

    private void BuildLayout()
    {
        var title = new Label
        {
            Text = "Wirasat", Font = Theme.Title, ForeColor = Color.White, AutoSize = true, Location = new Point(14, 6)
        };
        var subtitle = new Label
        {
            Text = "Inheritance shares, explained", ForeColor = Color.FromArgb(190, 222, 214), AutoSize = true,
            Location = new Point(18, 42)
        };
        var brand = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0) };
        brand.Controls.Add(title);
        brand.Controls.Add(subtitle);

        var tools = new FlowLayoutPanel
        {
            AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0, 0, 10, 0)
        };
        tools.Controls.Add(_scenarios);
        tools.Controls.Add(ToolButton("Load Demo", LoadSelectedScenario, Theme.Gold));
        tools.Controls.Add(ToolButton("New", NewCase, Theme.Accent));
        tools.Controls.Add(ToolButton("Open", OpenCase, Theme.Accent));
        tools.Controls.Add(ToolButton("Save", SaveCase, Theme.Accent));
        tools.Controls.Add(ToolButton("Export report", ExportReport, Theme.Accent));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Primary, Margin = new Padding(0)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        header.Controls.Add(brand, 0, 0);
        header.Controls.Add(tools, 1, 0);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(header, 0, 0);
        root.SetColumnSpan(header, 2);
        root.Controls.Add(_input, 0, 1);
        root.Controls.Add(_results, 1, 1);
        Controls.Add(root);
    }

    private Button ToolButton(string text, Action action, Color colour)
    {
        var button = Theme.FlatButton(text, colour, Color.White);
        button.Click += (_, _) => Run(action);
        return button;
    }

    /// <summary>Every button goes through here, so errors are shown instead of crashing.</summary>
    private void Run(Action action)
    {
        try
        {
            action();
        }
        catch (WirasatException ex)
        {
            _results.DisplayProblem(ex.Message);
            MessageBox.Show(this, ex.Message, "Wirasat", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Recalculates quietly; while the user is editing, problems appear in the banner.</summary>
    private void Recalculate()
    {
        try
        {
            _result = _calculator.Calculate(_input.ReadCase());
            _results.Display(_result);
        }
        catch (WirasatException ex)
        {
            _result = null;
            _results.DisplayProblem(ex.Message);
        }
    }

    private void LoadScenarioList()
    {
        var cases = _repository.LoadFolder(Path.Combine(AppContext.BaseDirectory, "data"));
        _scenarios.DisplayMember = nameof(InheritanceCase.Name);
        foreach (var c in cases) _scenarios.Items.Add(c);

        // Selecting an item loads it through SelectedIndexChanged.
        if (_scenarios.Items.Count > 0) _scenarios.SelectedIndex = 0;
        else Recalculate();
    }

    private void LoadSelectedScenario()
    {
        if (_scenarios.SelectedItem is not InheritanceCase chosen) return;
        Present(chosen);
    }

    private void Present(InheritanceCase inheritanceCase)
    {
        _recalculate.Stop();
        _input.ShowCase(inheritanceCase);
        Recalculate();
    }

    private void NewCase() => Present(new InheritanceCase { Name = "New case" });

    private void OpenCase()
    {
        using var dialog = new OpenFileDialog { Filter = "Case files (*.json)|*.json" };
        if (dialog.ShowDialog(this) == DialogResult.OK) Present(_repository.Load(dialog.FileName));
    }

    private void SaveCase()
    {
        _input.CommitEdits();
        using var dialog = new SaveFileDialog { Filter = "Case files (*.json)|*.json", FileName = "case.json" };
        if (dialog.ShowDialog(this) == DialogResult.OK) _repository.Save(_input.ReadCase(), dialog.FileName);
    }

    private void ExportReport()
    {
        // Recalculate first so the report matches what is on the form.
        _input.CommitEdits();
        _recalculate.Stop();
        Recalculate();
        if (_result is null) return;

        using var dialog = new SaveFileDialog
        {
            Filter = "Web page (*.html)|*.html|Spreadsheet (*.csv)|*.csv",
            FileName = "wirasat-report"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        _reportWriters[dialog.FilterIndex - 1].Save(_result, dialog.FileName);
        MessageBox.Show(this, "Report saved.", "Wirasat");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _recalculate.Dispose();
        base.Dispose(disposing);
    }
}
