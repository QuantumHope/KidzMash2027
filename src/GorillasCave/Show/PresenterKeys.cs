using Avalonia.Input;

namespace GorillasCave.Show;

/// <summary>What a key press should do during the show.</summary>
public enum PresenterAction
{
    /// <summary>Not a presenter key: let it through (for typing in the golem room).</summary>
    None,

    /// <summary>A key a clicker might send by accident (B, period, F5). Swallow it and do nothing.</summary>
    Ignore,

    Next,
    Back,
    Map,
    Title,
    Reset,
    JumpToLevel,
    ToggleHelp,
    ToggleFullScreen,

    /// <summary>Escape: close the help or leave the text box. Never leaves full screen.</summary>
    Dismiss,

    ToggleSound,
    Music,
    Timing,
    Notes,
    ChangePace,
    AreaRoute,
    Vault,
    Crowd,
    VolumeDown,
    VolumeUp,
}

/// <summary>
/// The presenter's keyboard map, kept apart from the window so it can be tested.
/// Stage safety: presentation clickers send keys like Escape, B, period and F5. None of them
/// may drop out of full screen or step back a room, so they're swallowed instead.
/// Only F11 (or F) changes full screen.
/// </summary>
public static class PresenterKeys
{
    public readonly record struct Command(PresenterAction Action, int Level = -1);

    /// <param name="typing">True while a text box has focus, so letters and numbers type instead of steering the show.</param>
    public static Command Map(Key key, bool typing)
    {
        switch (key)
        {
            // Keys that can't be typed work everywhere.
            case Key.F11: return new(PresenterAction.ToggleFullScreen);
            case Key.Escape: return new(PresenterAction.Dismiss);
            case Key.F2: return new(PresenterAction.Notes);
            case Key.F1: return new(PresenterAction.ToggleHelp);
            case Key.PageDown: return new(PresenterAction.Next);
            case Key.PageUp: return new(PresenterAction.Back);
            case Key.F5: return new(PresenterAction.Ignore);
        }

        if (typing) return new(PresenterAction.None);

        return key switch
        {
            Key.Right or Key.Space or Key.Enter or Key.N => new(PresenterAction.Next),
            Key.Left or Key.Back => new(PresenterAction.Back),
            Key.M => new(PresenterAction.Map),
            Key.Home => new(PresenterAction.Title),
            Key.R => new(PresenterAction.Reset),
            Key.F => new(PresenterAction.ToggleFullScreen),
            Key.H => new(PresenterAction.ToggleHelp),
            Key.U => new(PresenterAction.Music),
            Key.T => new(PresenterAction.Timing),
            Key.A => new(PresenterAction.AreaRoute),
            Key.P => new(PresenterAction.ChangePace),
            Key.V => new(PresenterAction.Vault),
            Key.C => new(PresenterAction.Crowd),
            Key.S => new(PresenterAction.ToggleSound),
            Key.OemMinus or Key.Subtract => new(PresenterAction.VolumeDown),
            Key.OemPlus or Key.Add => new(PresenterAction.VolumeUp),
            Key.B or Key.OemPeriod or Key.Decimal => new(PresenterAction.Ignore),
            >= Key.D1 and <= Key.D9 => new(PresenterAction.JumpToLevel, key - Key.D0),
            >= Key.NumPad1 and <= Key.NumPad9 => new(PresenterAction.JumpToLevel, key - Key.NumPad0),
            _ => new(PresenterAction.None),
        };
    }
}
