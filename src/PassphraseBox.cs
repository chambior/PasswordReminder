using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace PasswordReminder;

/// <summary>
/// Masked text box read through a buffer we can erase. Never use <c>Text</c>, not even to set it:
/// both read the content into a string, which stays in memory until that space is reused.
/// </summary>
internal sealed class PassphraseBox : TextBox
{
    private const int WM_SETTEXT = 0x000C;
    private const int WM_GETTEXT = 0x000D;
    private const int WM_GETTEXTLENGTH = 0x000E;
    private const int WM_PASTE = 0x0302;

    public PassphraseBox()
    {
        UseSystemPasswordChar = true;
        ShortcutsEnabled = false; // No context menu, no clipboard shortcuts.
        MaxLength = 1024;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
    }

    /// <summary>Passes the typed characters to <paramref name="use"/>, then erases the buffer.</summary>
    public T Read<T>(Func<ReadOnlySpan<char>, T> use)
    {
        int length = (int)SendMessage(Handle, WM_GETTEXTLENGTH, 0, 0);
        char[] buffer = GC.AllocateArray<char>(length + 1, pinned: true);
        try
        {
            int copied = (int)SendMessage(Handle, WM_GETTEXT, buffer.Length,
                Marshal.UnsafeAddrOfPinnedArrayElement(buffer, 0));
            return use(buffer.AsSpan(0, copied));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(buffer.AsSpan()));
        }
    }

    /// <summary>Best effort: overwrites the control's own buffer before emptying it.</summary>
    public void Wipe()
    {
        SendMessage(Handle, WM_SETTEXT, 0, new string('*', TextLength));
        SendMessage(Handle, WM_SETTEXT, 0, "");
        ClearUndo();
    }

    protected override void WndProc(ref Message m)
    {
        // The point is to type the passphrase, and it has no business in the clipboard.
        if (m.Msg == WM_PASTE) return;
        base.WndProc(ref m);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint window, int message, nint wParam, string lParam);
}
