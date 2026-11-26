using System.Windows.Forms;

namespace YMH219_KeyEventLogger.Models;

public enum KeyEventType { KeyDown, KeyUp }

public enum KeyCategory
{
    Letter,      // A-Z
    Digit,       // 0-9, NumPad0-9
    Special,     // Punctuation, symbols
    Modifier,    // Ctrl, Shift, Alt, Win
    Navigation,  // Arrows, Home, End, PgUp, PgDn
    Function,    // F1-F12
    Combination  // Ctrl+C, Alt+Tab, etc.
}

public class KeyLogEntry
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public KeyEventType EventType { get; set; }
    public Keys KeyCode { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string Modifiers { get; set; } = "—";
    public long IntervalMs { get; set; }
    public KeyCategory Category { get; set; }

    // Tuşun saf modifier tuşu olup olmadığını kontrol eder
    public static bool IsModifierKey(Keys keyCode) =>
        keyCode is Keys.ControlKey or Keys.LControlKey or Keys.RControlKey
                or Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey
                or Keys.Menu or Keys.LMenu or Keys.RMenu
                or Keys.LWin or Keys.RWin;

    public static KeyCategory DetermineCategory(Keys keyCode, string modifiersStr)
    {
        if (IsModifierKey(keyCode)) return KeyCategory.Modifier;

        bool hasModifier = modifiersStr != "—" && !string.IsNullOrEmpty(modifiersStr);
        if (hasModifier) return KeyCategory.Combination;

        if (keyCode >= Keys.A && keyCode <= Keys.Z) return KeyCategory.Letter;

        if ((keyCode >= Keys.D0 && keyCode <= Keys.D9) ||
            (keyCode >= Keys.NumPad0 && keyCode <= Keys.NumPad9))
            return KeyCategory.Digit;

        if (keyCode >= Keys.F1 && keyCode <= Keys.F12) return KeyCategory.Function;

        if (keyCode is Keys.Left or Keys.Right or Keys.Up or Keys.Down
                    or Keys.Home or Keys.End or Keys.Prior or Keys.Next
                    or Keys.Insert or Keys.Delete)
            return KeyCategory.Navigation;

        return KeyCategory.Special;
    }

    public static string GetDisplayName(Keys keyCode) => keyCode switch
    {
        Keys.Back          => "Backspace",
        Keys.Return        => "Enter",
        Keys.Space         => "Space",
        Keys.Tab           => "Tab",
        Keys.Escape        => "Esc",
        Keys.Delete        => "Delete",
        Keys.Insert        => "Insert",
        Keys.Capital       => "CapsLock",
        Keys.Left          => "Sol←",
        Keys.Right         => "Sağ→",
        Keys.Up            => "Yukarı↑",
        Keys.Down          => "Aşağı↓",
        Keys.Home          => "Home",
        Keys.End           => "End",
        Keys.Prior         => "PageUp",
        Keys.Next          => "PageDown",
        Keys.PrintScreen   => "PrtSc",
        Keys.Scroll        => "ScrollLock",
        Keys.Pause         => "Pause",
        Keys.NumLock       => "NumLock",
        Keys.ControlKey or Keys.LControlKey or Keys.RControlKey => "Ctrl",
        Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey       => "Shift",
        Keys.Menu or Keys.LMenu or Keys.RMenu                   => "Alt",
        Keys.LWin or Keys.RWin                                  => "Win",
        Keys.Apps          => "AppMenu",
        Keys.OemMinus      => "-",
        Keys.Oemplus       => "=",
        Keys.OemOpenBrackets => "[",
        Keys.OemCloseBrackets => "]",
        Keys.OemPipe       => "\\",
        Keys.OemSemicolon  => ";",
        Keys.OemQuotes     => "'",
        Keys.Oemcomma      => ",",
        Keys.OemPeriod     => ".",
        Keys.OemQuestion   => "/",
        Keys.Oemtilde      => "`",
        Keys.Add           => "Num+",
        Keys.Subtract      => "Num-",
        Keys.Multiply      => "Num*",
        Keys.Divide        => "Num/",
        Keys.Decimal       => "Num.",
        _                  => keyCode.ToString()
    };

    public static string GetModifiersString(Keys modifiers)
    {
        var parts = new List<string>();
        if ((modifiers & Keys.Control) != 0) parts.Add("Ctrl");
        if ((modifiers & Keys.Alt) != 0) parts.Add("Alt");
        if ((modifiers & Keys.Shift) != 0) parts.Add("Shift");
        return parts.Count > 0 ? string.Join("+", parts) : "—";
    }

    public override string ToString() =>
        $"[{Timestamp:HH:mm:ss.fff}] {EventType,-7} | {KeyName,-15} | Mod: {Modifiers,-12} | +{IntervalMs,5}ms | {Category}";
}
