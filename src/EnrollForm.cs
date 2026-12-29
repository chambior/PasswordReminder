namespace PasswordReminder;

/// <summary>Asks for the passphrase twice and hands over its fingerprint.</summary>
internal sealed class EnrollForm : Dialog
{
    private readonly PassphraseBox _first = new();
    private readonly PassphraseBox _second = new();
    private readonly Action<string> _enrolled;

    public EnrollForm(Icon icon, Action<string> enrolled) : base("Enregistrer la passphrase", icon)
    {
        _enrolled = enrolled;
        StartPosition = FormStartPosition.CenterScreen;
        AddRows(
            Caption("Tape ta passphrase deux fois. Elle n'est jamais enregistrée : seuls 2 octets de son empreinte sont gardés pour repérer les fautes de frappe."),
            _first,
            _second,
            Message,
            SubmitButton("Enregistrer", Submit));
    }

    private void Submit()
    {
        if (_first.TextLength == 0) return;

        string? fingerprint = _first.Read(first =>
        {
            // A lambda cannot capture a span, hence this short-lived copy.
            char[] copy = GC.AllocateArray<char>(first.Length, pinned: true);
            first.CopyTo(copy);
            try
            {
                return _second.Read(second => second.SequenceEqual(copy) ? Fingerprint.Compute(second) : null);
            }
            finally
            {
                Array.Clear(copy);
            }
        });

        _first.Wipe();
        _second.Wipe();

        if (fingerprint is null)
        {
            Message.Text = "Les deux saisies sont différentes. Recommence.";
            _first.Focus();
            return;
        }
        _enrolled(fingerprint);
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _first.Wipe();
        _second.Wipe();
        base.OnFormClosing(e);
    }
}
