using System.Text.Json;

namespace ColonyDriverHub;

public sealed class MainForm : Form
{
    private readonly Label _summary = new();
    private readonly Label _computer = new();
    private readonly Label _status = new();
    private readonly ListView _devices = new();
    private readonly Button _scan = new();
    private readonly Button _export = new();
    private ScanReport? _report;

    public MainForm()
    {
        Text = "COLONY DRIVER HUB";
        MinimumSize = new Size(900, 620);
        Size = new Size(1120, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(12, 12, 12);
        ForeColor = Color.FromArgb(242, 237, 224);
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), RowCount = 6, ColumnCount = 1, BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        Controls.Add(root);

        var heading = new Label { Text = "COLONY  DRIVER HUB", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = Color.FromArgb(216, 180, 91), TextAlign = ContentAlignment.MiddleLeft };
        root.Controls.Add(heading, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 12, 0, 0) };
        _scan.Text = "Scan this PC";
        StyleButton(_scan);
        _scan.Width = 160;
        _scan.Click += async (_, _) => await RunScanAsync();
        _export.Text = "Save report";
        StyleButton(_export);
        _export.Enabled = false;
        _export.Width = 130;
        _export.Click += (_, _) => ExportReport();
        actions.Controls.AddRange([_scan, _export]);
        root.Controls.Add(actions, 0, 1);

        _summary.Dock = DockStyle.Fill;
        _summary.Text = "Ready to inspect your Windows devices.";
        _summary.ForeColor = Color.Gainsboro;
        _summary.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(_summary, 0, 2);

        _devices.Dock = DockStyle.Fill;
        _devices.View = View.Details;
        _devices.FullRowSelect = true;
        _devices.GridLines = true;
        _devices.HideSelection = false;
        _devices.BackColor = Color.FromArgb(25, 25, 25);
        _devices.ForeColor = Color.WhiteSmoke;
        _devices.Columns.Add("Device", 310);
        _devices.Columns.Add("Status", 120);
        _devices.Columns.Add("Problem code", 110);
        _devices.Columns.Add("Driver provider", 190);
        _devices.Columns.Add("Driver version", 150);
        root.Controls.Add(_devices, 0, 3);

        _computer.Dock = DockStyle.Fill;
        _computer.ForeColor = Color.Silver;
        _computer.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(_computer, 0, 4);

        _status.Text = "Read-only scan. No drivers or Windows settings are changed.";
        _status.ForeColor = Color.Gray;
        _status.Dock = DockStyle.Fill;
        root.Controls.Add(_status, 0, 5);
    }

    private static void StyleButton(Button button)
    {
        button.Height = 42;
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.FromArgb(216, 180, 91);
        button.ForeColor = Color.FromArgb(20, 17, 10);
        button.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private async Task RunScanAsync()
    {
        _scan.Enabled = false;
        _export.Enabled = false;
        _scan.Text = "Scanning...";
        _status.Text = "Reading Windows Plug and Play information...";
        _devices.Items.Clear();
        try
        {
            _report = await Task.Run(DeviceScanner.Scan);
            foreach (var d in _report.Devices)
            {
                var state = d.Category switch { "missing" => "DRIVER MISSING", "problem" => "DEVICE ISSUE", "unknown" => "CHECK STATUS", _ => "WORKING" };
                var item = new ListViewItem(d.Name);
                item.SubItems.Add(state);
                item.SubItems.Add(d.ProblemCode?.ToString() ?? "Unknown");
                item.SubItems.Add(d.DriverProvider ?? "—");
                item.SubItems.Add(d.DriverVersion ?? "—");
                if (d.Category == "missing") item.ForeColor = Color.Salmon;
                else if (d.Category == "problem") item.ForeColor = Color.Khaki;
                else if (d.Category == "unknown") item.ForeColor = Color.LightGray;
                _devices.Items.Add(item);
            }
            int working = _report.Devices.Count(x => x.Category == "working");
            int missing = _report.Devices.Count(x => x.Category == "missing");
            int problem = _report.Devices.Count(x => x.Category == "problem");
            int unknown = _report.Devices.Count(x => x.Category == "unknown");
            _summary.Text = $"Scanned {_report.Devices.Count} devices     •     Working: {working}     •     Missing: {missing}     •     Issues: {problem}     •     Unclear: {unknown}";
            _computer.Text = $"{_report.Computer.Name}  |  {_report.Computer.Manufacturer} {_report.Computer.Model}  |  {_report.Computer.Windows}  |  {_report.Computer.Architecture}";
            _status.Text = $"Scan completed at {_report.ScannedAt.LocalDateTime:g}. No system settings were changed.";
            _export.Enabled = true;
        }
        catch (Exception ex)
        {
            _status.Text = "The scan could not be completed.";
            MessageBox.Show(this, "COLONY DRIVER HUB couldn't read device information.\n\n" + ex.Message,
                "Scan error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _scan.Enabled = true;
            _scan.Text = "Scan again";
        }
    }

    private void ExportReport()
    {
        if (_report is null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Save COLONY DRIVER HUB report",
            FileName = "colony-driver-report.json",
            Filter = "JSON report (*.json)|*.json",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var json = JsonSerializer.Serialize(_report, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(dialog.FileName, json);
        _status.Text = "Report saved: " + dialog.FileName;
    }
}
