using System.Diagnostics;
using System.Security.Principal;
using System.Xml.Linq;

namespace LaptopWakeScheduler;

public sealed class MainForm : Form
{
    private const string TaskName = "Laptop Wake Scheduler";
    private readonly DateTimePicker datePicker = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dddd, dd MMMM yyyy",
        Width = 270
    };
    private readonly DateTimePicker timePicker = new()
    {
        Format = DateTimePickerFormat.Time,
        ShowUpDown = true,
        Width = 130
    };
    private readonly RadioButton onceRadio = new() { Text = "One time", Checked = true, AutoSize = true };
    private readonly RadioButton dailyRadio = new() { Text = "Every day", AutoSize = true };
    private readonly CheckBox allowBatteryWake = new() { Text = "Allow wake while running on battery", Checked = true, AutoSize = true };
    private readonly Label statusLabel = new()
    {
        AutoSize = false,
        Height = 62,
        Dock = DockStyle.Top,
        TextAlign = ContentAlignment.MiddleLeft
    };

    public MainForm()
    {
        Text = "Laptop Wake Scheduler";
        Width = 570;
        Height = 430;
        MinimumSize = new Size(540, 400);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(248, 249, 251);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 6
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        var heading = new Label
        {
            Text = "Wake your laptop automatically",
            Font = new Font("Segoe UI Semibold", 18F),
            AutoSize = true,
            ForeColor = Color.FromArgb(30, 41, 59),
            Margin = new Padding(0, 0, 0, 8)
        };
        root.Controls.Add(heading);

        var intro = new Label
        {
            Text = "Set a time for Windows to wake the laptop from Sleep.",
            AutoSize = true,
            ForeColor = Color.FromArgb(90, 100, 115),
            Margin = new Padding(0, 0, 0, 22)
        };
        root.Controls.Add(intro);

        var scheduleGroup = new GroupBox
        {
            Text = "Schedule",
            Dock = DockStyle.Top,
            Height = 180,
            Padding = new Padding(14),
            Margin = new Padding(0, 0, 0, 14)
        };
        root.Controls.Add(scheduleGroup);

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        scheduleGroup.Controls.Add(grid);

        grid.Controls.Add(new Label { Text = "Repeat", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        var radios = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
        radios.Controls.Add(onceRadio);
        radios.Controls.Add(dailyRadio);
        grid.Controls.Add(radios, 1, 0);

        grid.Controls.Add(new Label { Text = "First date", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        grid.Controls.Add(datePicker, 1, 1);
        grid.Controls.Add(new Label { Text = "Wake time", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        grid.Controls.Add(timePicker, 1, 2);
        grid.Controls.Add(new Label { Text = "Power", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 3);
        grid.Controls.Add(allowBatteryWake, 1, 3);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 2, 0, 12)
        };
        var createButton = new Button
        {
            Text = "Create schedule",
            AutoSize = true,
            Padding = new Padding(14, 8, 14, 8),
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        createButton.FlatAppearance.BorderSize = 0;
        createButton.Click += (_, _) => CreateSchedule();

        var deleteButton = new Button
        {
            Text = "Remove schedule",
            AutoSize = true,
            Padding = new Padding(14, 8, 14, 8)
        };
        deleteButton.Click += (_, _) => DeleteSchedule();

        buttons.Controls.Add(createButton);
        buttons.Controls.Add(deleteButton);
        root.Controls.Add(buttons);

        var note = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Sleep: supported when Windows and firmware allow wake timers. Hibernate: may work on supported hardware, but is not guaranteed. " +
                   "Battery wake is requested by the task setting, but Windows power policy and laptop firmware can still block it. " +
                   "This cannot wake a fully shut down laptop.",
            ForeColor = Color.FromArgb(90, 100, 115),
            AutoSize = false
        };
        root.Controls.Add(note);

        statusLabel.Text = "Ready. No schedule has been changed yet.";
        statusLabel.ForeColor = Color.FromArgb(30, 90, 60);
        root.Controls.Add(statusLabel);

        datePicker.MinDate = DateTime.Today;
        datePicker.Value = DateTime.Today.AddDays(1);
        timePicker.Value = DateTime.Today.AddHours(7);
    }

    private void CreateSchedule()
    {
        DateTime scheduled = datePicker.Value.Date + timePicker.Value.TimeOfDay;
        if (scheduled <= DateTime.Now)
        {
            MessageBox.Show("Please choose a future date and time.", "Invalid schedule",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            string xml = BuildTaskXml(scheduled, dailyRadio.Checked, allowBatteryWake.Checked);
            string tempFile = Path.Combine(Path.GetTempPath(), $"wake-task-{Guid.NewGuid():N}.xml");
            File.WriteAllText(tempFile, xml, new System.Text.UTF8Encoding(false));

            try
            {
                RunSchtasks($"/Create /TN \"{TaskName}\" /XML \"{tempFile}\" /F");
            }
            finally
            {
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }

            statusLabel.Text = dailyRadio.Checked
                ? $"Daily wake schedule created. First wake: {scheduled:g}."
                : $"One-time wake schedule created for {scheduled:g}.";
            statusLabel.ForeColor = Color.FromArgb(30, 90, 60);
            MessageBox.Show("Windows wake schedule created successfully.\n\n" +
                            "You can close this app. Put the laptop into Sleep (or supported Hibernate) before the scheduled time. " +
                            (allowBatteryWake.Checked ? "The task is configured to allow battery operation, if the laptop supports it." : "The task is configured not to run on battery."),
                "Schedule created", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Could not create the schedule.";
            statusLabel.ForeColor = Color.Firebrick;
            MessageBox.Show("Windows could not create the wake schedule:\n\n" + ex.Message,
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSchedule()
    {
        try
        {
            RunSchtasks($"/Delete /TN \"{TaskName}\" /F", allowFailure: true);
            statusLabel.Text = "Wake schedule removed (if one existed).";
            statusLabel.ForeColor = Color.FromArgb(30, 90, 60);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not remove the schedule:\n\n" + ex.Message,
                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string BuildTaskXml(DateTime scheduled, bool daily, bool allowOnBattery)
    {
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";
        string start = scheduled.ToString("yyyy-MM-dd'T'HH:mm:ss");

        XElement trigger = daily
            ? new XElement(ns + "CalendarTrigger",
                new XElement(ns + "StartBoundary", start),
                new XElement(ns + "Enabled", "true"),
                new XElement(ns + "ScheduleByDay",
                    new XElement(ns + "DaysInterval", "1")))
            : new XElement(ns + "TimeTrigger",
                new XElement(ns + "StartBoundary", start),
                new XElement(ns + "Enabled", "true"));

        string user = WindowsIdentity.GetCurrent().Name;

        var task = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XElement(ns + "Task",
                new XAttribute("version", "1.4"),
                new XElement(ns + "RegistrationInfo",
                    new XElement(ns + "Description", "Wake the laptop from Sleep using Windows wake timers.")),
                new XElement(ns + "Triggers", trigger),
                new XElement(ns + "Principals",
                    new XElement(ns + "Principal",
                        new XAttribute("id", "Author"),
                        new XElement(ns + "UserId", user),
                        new XElement(ns + "LogonType", "InteractiveToken"),
                        new XElement(ns + "RunLevel", "LeastPrivilege"))),
                new XElement(ns + "Settings",
                    new XElement(ns + "MultipleInstancesPolicy", "IgnoreNew"),
                    new XElement(ns + "DisallowStartIfOnBatteries", allowOnBattery ? "false" : "true"),
                    new XElement(ns + "StopIfGoingOnBatteries", allowOnBattery ? "false" : "true"),
                    new XElement(ns + "AllowHardTerminate", "true"),
                    new XElement(ns + "StartWhenAvailable", "true"),
                    new XElement(ns + "Enabled", "true"),
                    new XElement(ns + "Hidden", "false"),
                    new XElement(ns + "WakeToRun", "true"),
                    new XElement(ns + "ExecutionTimeLimit", "PT1M"),
                    new XElement(ns + "Priority", "7")),
                new XElement(ns + "Actions",
                    new XAttribute("Context", "Author"),
                    new XElement(ns + "Exec",
                        new XElement(ns + "Command", Environment.GetEnvironmentVariable("COMSPEC") ?? @"C:\Windows\System32\cmd.exe"),
                        new XElement(ns + "Arguments", "/c exit")))));

        return task.ToString(SaveOptions.DisableFormatting);
    }

    private static void RunSchtasks(string arguments, bool allowFailure = false)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };

        process.Start();
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0 && !allowFailure)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);
    }
}
