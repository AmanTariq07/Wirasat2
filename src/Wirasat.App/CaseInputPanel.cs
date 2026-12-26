using Wirasat.Core;

namespace Wirasat.App;

/// <summary>Collects a case from the user. It reads and writes models and does no calculation.</summary>
public sealed class CaseInputPanel : UserControl
{
    private readonly TableLayoutPanel _table = new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        ColumnCount = 2,
        Padding = new Padding(14, 4, 10, 16)
    };

    private readonly TextBox _name = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _gender = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    private readonly CheckBox _husband = new() { Text = "Husband is alive", AutoSize = true };
    private readonly NumericUpDown _wives = Counter(Family.MaxWives);
    private readonly NumericUpDown _sons = Counter(Family.MaxRelatives);
    private readonly NumericUpDown _daughters = Counter(Family.MaxRelatives);
    private readonly CheckBox _father = new() { Text = "Father is alive", AutoSize = true };
    private readonly CheckBox _mother = new() { Text = "Mother is alive", AutoSize = true };
    private readonly NumericUpDown _brothers = Counter(Family.MaxRelatives);
    private readonly NumericUpDown _sisters = Counter(Family.MaxRelatives);
    private readonly DataGridView _lines = new()
    {
        Height = 110,
        Dock = DockStyle.Fill,
        RowHeadersWidth = 26,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Theme.Page,
        BorderStyle = BorderStyle.None
    };
    private readonly CheckBox _halfSiblings = new() { Text = "Half-brothers or half-sisters", AutoSize = true };
    private readonly CheckBox _grandparent = new() { Text = "A grandparent", AutoSize = true };
    private readonly CheckBox _otherMales = new() { Text = "Nephews, uncles or cousins", AutoSize = true };
    private readonly NumericUpDown _assets = Money();
    private readonly NumericUpDown _funeral = Money();
    private readonly NumericUpDown _debts = Money();
    private readonly NumericUpDown _bequest = Money();
    private readonly CheckBox _approved = new() { Text = "Heirs approve a will above 1/3", AutoSize = true };

    private string _description = "";
    private bool _loading;

    /// <summary>Raised whenever the user edits any detail.</summary>
    public event Action? CaseEdited;

    public CaseInputPanel()
    {
        AutoScroll = true;
        BackColor = Theme.Card;
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));

        _gender.Items.AddRange(new object[] { "Man", "Woman" });
        _gender.SelectedIndex = 0;

        _lines.Columns.Add(new DataGridViewComboBoxColumn { HeaderText = "Died", Items = { "Son", "Daughter" } });
        _lines.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sons" });
        _lines.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Daughters" });
        _lines.DefaultValuesNeeded += (_, e) =>
        {
            e.Row.Cells[0].Value = "Son";
            e.Row.Cells[1].Value = "0";
            e.Row.Cells[2].Value = "1";
        };

        Heading("The person who died");
        Row("Case name", _name);
        Row("Was a", _gender);

        Heading("Living relatives");
        Wide(_husband);
        Row("Wives", _wives);
        Row("Sons", _sons);
        Row("Daughters", _daughters);
        Wide(_father);
        Wide(_mother);
        Row("Full brothers", _brothers);
        Row("Full sisters", _sisters);

        Heading("Children who died earlier");
        Wide(new Label { Text = "Add a row for each, with their children.", AutoSize = true, ForeColor = Theme.Muted });
        Wide(_lines);

        Heading("Money (rupees)");
        Row("Total assets", _assets);
        Row("Funeral costs", _funeral);
        Row("Debts", _debts);
        Row("Will (non-heirs)", _bequest);
        Wide(_approved);

        Heading("Also alive (not calculated)");
        Wide(_halfSiblings);
        Wide(_grandparent);
        Wide(_otherMales);

        Controls.Add(_table);
        UpdateSpouseControls();
        WatchForEdits();
    }

    /// <summary>Saves a half-typed table cell before an action such as Save or Export.</summary>
    public void CommitEdits() => _lines.EndEdit();

    public InheritanceCase ReadCase()
    {
        bool male = _gender.SelectedIndex == 0;

        var family = new Family
        {
            DeceasedGender = male ? Gender.Male : Gender.Female,
            HusbandAlive = !male && _husband.Checked,
            Wives = male ? (int)_wives.Value : 0,
            Sons = (int)_sons.Value,
            Daughters = (int)_daughters.Value,
            FatherAlive = _father.Checked,
            MotherAlive = _mother.Checked,
            FullBrothers = (int)_brothers.Value,
            FullSisters = (int)_sisters.Value,
            HalfSiblingsAlive = _halfSiblings.Checked,
            GrandparentAlive = _grandparent.Checked,
            OtherPaternalRelativesAlive = _otherMales.Checked
        };

        foreach (DataGridViewRow row in _lines.Rows)
        {
            if (row.IsNewRow) continue;
            family.PredeceasedChildren.Add(new PredeceasedChild
            {
                Gender = Convert.ToString(row.Cells[0].Value) == "Daughter" ? Gender.Female : Gender.Male,
                Sons = ParseCount(row.Cells[1].Value),
                Daughters = ParseCount(row.Cells[2].Value)
            });
        }

        return new InheritanceCase
        {
            Name = string.IsNullOrWhiteSpace(_name.Text) ? "Untitled case" : _name.Text.Trim(),
            Description = _description,
            Family = family,
            Estate = new Estate
            {
                Assets = _assets.Value,
                FuneralExpenses = _funeral.Value,
                Debts = _debts.Value,
                Bequest = _bequest.Value,
                HeirsApproveExcessBequest = _approved.Checked
            }
        };
    }

    /// <summary>Shows a validated case in the form without raising <see cref="CaseEdited"/>.</summary>
    public void ShowCase(InheritanceCase c)
    {
        _loading = true;
        try
        {
            var f = c.Family;
            _lines.CancelEdit();
            _description = c.Description;
            _name.Text = c.Name;
            _gender.SelectedIndex = f.DeceasedGender == Gender.Male ? 0 : 1;
            UpdateSpouseControls();
            _husband.Checked = f.HusbandAlive;
            _wives.Value = f.Wives;
            _sons.Value = f.Sons;
            _daughters.Value = f.Daughters;
            _father.Checked = f.FatherAlive;
            _mother.Checked = f.MotherAlive;
            _brothers.Value = f.FullBrothers;
            _sisters.Value = f.FullSisters;
            _halfSiblings.Checked = f.HalfSiblingsAlive;
            _grandparent.Checked = f.GrandparentAlive;
            _otherMales.Checked = f.OtherPaternalRelativesAlive;

            _lines.Rows.Clear();
            foreach (var child in f.PredeceasedChildren)
                _lines.Rows.Add(child.Gender == Gender.Male ? "Son" : "Daughter",
                    child.Sons.ToString(), child.Daughters.ToString());

            _assets.Value = c.Estate.Assets;
            _funeral.Value = c.Estate.FuneralExpenses;
            _debts.Value = c.Estate.Debts;
            _bequest.Value = c.Estate.Bequest;
            _approved.Checked = c.Estate.HeirsApproveExcessBequest;
            AutoScrollPosition = Point.Empty;
        }
        finally
        {
            _loading = false;
        }
    }

    private void WatchForEdits()
    {
        _gender.SelectedIndexChanged += (_, _) =>
        {
            UpdateSpouseControls();
            Edited();
        };
        foreach (var box in new[] { _husband, _father, _mother, _halfSiblings, _grandparent, _otherMales, _approved })
            box.CheckedChanged += (_, _) => Edited();
        foreach (var number in new[]
                 { _wives, _sons, _daughters, _brothers, _sisters, _assets, _funeral, _debts, _bequest })
            number.ValueChanged += (_, _) => Edited();

        _name.TextChanged += (_, _) => Edited();
        _lines.CellValueChanged += (_, _) => Edited();
        _lines.RowsRemoved += (_, _) => Edited();
        _lines.CurrentCellDirtyStateChanged += (_, _) =>
        {
            // Commit a drop-down choice at once, without waiting for the cell to lose focus.
            if (_lines.CurrentCell is DataGridViewComboBoxCell && _lines.IsCurrentCellDirty)
                _lines.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
    }

    private void Edited()
    {
        if (_loading) return;
        _description = "";
        CaseEdited?.Invoke();
    }

    private static int ParseCount(object? value)
    {
        string text = Convert.ToString(value)?.Trim() ?? "";
        if (text.Length == 0) return 0;
        return int.TryParse(text, out int number)
            ? number
            : throw new InvalidFamilyException($"'{text}' is not a whole number.");
    }

    private void UpdateSpouseControls()
    {
        bool male = _gender.SelectedIndex == 0;
        _wives.Enabled = male;
        _husband.Enabled = !male;
        if (male) _husband.Checked = false;
        else _wives.Value = 0;
    }

    private void Heading(string text) => Wide(new Label
    {
        Text = text,
        AutoSize = true,
        Font = Theme.Bold,
        ForeColor = Theme.Accent,
        Margin = new Padding(0, 14, 3, 4)
    });

    private void Row(string label, Control control)
    {
        int row = _table.RowCount++;
        _table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        _table.Controls.Add(control, 1, row);
    }

    private void Wide(Control control)
    {
        int row = _table.RowCount++;
        _table.Controls.Add(control, 0, row);
        _table.SetColumnSpan(control, 2);
    }

    private static NumericUpDown Counter(int max) => new() { Minimum = 0, Maximum = max, Dock = DockStyle.Fill };

    private static NumericUpDown Money() => new()
    {
        Minimum = 0,
        Maximum = Estate.MaxAmount,
        ThousandsSeparator = true,
        Increment = 10000,
        Dock = DockStyle.Fill
    };
}
