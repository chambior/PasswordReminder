namespace PasswordReminder;

/// <summary>
/// The reminder. It appears without taking the focus and is never topmost. While a reminder is due,
/// closing it only minimizes it: typing the right passphrase is what makes it go away.
/// </summary>
internal sealed class ReminderForm : Dialog
{
    private readonly PassphraseBox _box = new();
    private readonly Func<string, bool> _check;
    private readonly bool _isPractice;
    private bool _done;

    /// <param name="check">Receives the fingerprint of what was typed; returns whether it is right.</param>
    /// <param name="isPractice">Opened by hand with nothing due: can simply be closed.</param>
    public ReminderForm(Icon icon, bool isPractice, Func<string, bool> check)
        : base(isPractice ? "Entraînement passphrase" : "Tape ta passphrase pour me fermer", icon)
    {
        _check = check;
        _isPractice = isPractice;
        StartPosition = FormStartPosition.Manual;
        AddRows(
            Caption(isPractice
                ? "Entraînement : ça ne change rien au calendrier des rappels."
                : "C'est l'heure de retaper ta passphrase. Pas pressé : réduis-moi, je reste dans la barre des tâches."),
            _box,
            Message,
            SubmitButton("Vérifier", Submit));
    }

    // Practice is opened on purpose, so it may take the focus.
    protected override bool ShowWithoutActivation => !_isPractice;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Rectangle area = Screen.PrimaryScreen!.WorkingArea;
        Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
    }

    private void Submit()
    {
        if (_box.TextLength == 0) return;

        string fingerprint = _box.Read(Fingerprint.Compute);
        _box.Wipe();

        if (_check(fingerprint))
        {
            _done = true;
            Close();
        }
        else
        {
            Message.Text = "Ce n'est pas ça. Réessaie.";
            _box.Focus();
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _box.Wipe();
        if (!_done && !_isPractice && e.CloseReason != CloseReason.WindowsShutDown)
        {
            e.Cancel = true;
            WindowState = FormWindowState.Minimized;
        }
        base.OnFormClosing(e);
    }

    /// <summary>Closes the window without an answer (enrolling again, quitting).</summary>
    public void Dismiss()
    {
        _done = true;
        Close();
    }
}
