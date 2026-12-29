using System.Drawing.Drawing2D;

namespace PasswordReminder;

/// <summary>The tray icon and its menu; decides when to show the reminder.</summary>
internal sealed class TrayApp : ApplicationContext
{
    private const int CheckIntervalMs = 30_000;

    private readonly StateStore _store;
    private readonly Icon _idleIcon = DrawIcon(Color.SteelBlue);
    private readonly Icon _dueIcon = DrawIcon(Color.DarkOrange);
    private readonly NotifyIcon _tray = new() { Visible = true };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = CheckIntervalMs };
    private readonly ToolStripMenuItem _typeItem = new("Taper ma passphrase");
    private readonly ToolStripMenuItem _startupItem = new("Lancer à l'ouverture de session");

    private State? _state;
    private ReminderForm? _reminder;
    private EnrollForm? _enroll;

    public TrayApp(StateStore store)
    {
        _store = store;
        _state = store.Load();

        _typeItem.Click += (_, _) => OpenByHand();
        _startupItem.Click += (_, _) => Startup.Enabled = !Startup.Enabled;

        var menu = new ContextMenuStrip();
        menu.Items.AddRange(
            _typeItem,
            new ToolStripMenuItem("Réenregistrer…", null, (_, _) => ConfirmEnroll()),
            _startupItem,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Quitter", null, (_, _) => ExitThread()));
        menu.Opening += (_, _) =>
        {
            _typeItem.Enabled = _state is not null;
            _startupItem.Checked = Startup.Enabled;
        };
        _tray.ContextMenuStrip = menu;
        _tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) OpenByHand(); };

        _timer.Tick += (_, _) => Check();
        _timer.Start();

        if (_state is null) ShowEnroll();
        Check();
    }

    private bool IsDue => _state is not null && DateTime.Now >= _state.NextDue;

    private void Check()
    {
        _tray.Icon = IsDue ? _dueIcon : _idleIcon;
        _tray.Text = _state is null ? "Aucune passphrase enregistrée"
            : IsDue ? "Tape ta passphrase"
            : $"Prochain rappel : {_state.NextDue:g}";

        if (IsDue && _reminder is null && _enroll is null && !Fullscreen.IsActive()) ShowReminder();
    }

    private void OpenByHand()
    {
        if (_enroll is not null) _enroll.Activate();
        else if (_state is null) ShowEnroll();
        else
        {
            if (_reminder is null) ShowReminder();
            _reminder!.WindowState = FormWindowState.Normal;
            _reminder.Activate();
        }
    }

    private void ShowReminder()
    {
        bool practice = !IsDue;
        _reminder = new ReminderForm(practice ? _idleIcon : _dueIcon, practice, fingerprint => Answer(fingerprint, practice));
        _reminder.FormClosed += (_, _) =>
        {
            _reminder = null;
            Check();
        };
        _reminder.Show();
    }

    private bool Answer(string fingerprint, bool practice)
    {
        bool correct = fingerprint == _state!.Fingerprint;
        if (!practice)
        {
            Update(correct
                ? Schedule.AfterSuccess(_state, DateTime.Now)
                : _state with { FailedAttempts = _state.FailedAttempts + 1 });
        }
        return correct;
    }

    private void ConfirmEnroll()
    {
        if (_enroll is null && _state is not null)
        {
            DialogResult answer = MessageBox.Show(
                "Enregistrer une nouvelle passphrase ? Les rappels repartiront du rythme quotidien.",
                "PasswordReminder", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;
        }
        if (_enroll is null) ShowEnroll();
        else _enroll.Activate();
    }

    private void ShowEnroll()
    {
        _enroll = new EnrollForm(_idleIcon, fingerprint =>
        {
            Update(Schedule.Enroll(fingerprint, DateTime.Now, _state?.ReminderHour ?? State.DefaultReminderHour));
            _reminder?.Dismiss();
        });
        _enroll.FormClosed += (_, _) =>
        {
            _enroll = null;
            Check();
        };
        _enroll.Show();
        _enroll.Activate();
    }

    private void Update(State state)
    {
        _state = state;
        _store.Save(state);
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _tray.Visible = false;
        _reminder?.Dismiss();
        _enroll?.Close();
        base.ExitThreadCore();
    }

    /// <summary>A rounded square with three dots, like a masked field.</summary>
    private static Icon DrawIcon(Color color)
    {
        using var bitmap = new Bitmap(32, 32);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        using (var background = new SolidBrush(color))
        using (var shape = new GraphicsPath())
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            shape.AddRoundedRectangle(new Rectangle(1, 1, 30, 30), new Size(12, 12));
            graphics.FillPath(background, shape);
            foreach (int x in new[] { 5, 13, 21 }) graphics.FillEllipse(Brushes.White, x, 13, 6, 6);
        }
        return Icon.FromHandle(bitmap.GetHicon()); // Lives as long as the app.
    }
}
