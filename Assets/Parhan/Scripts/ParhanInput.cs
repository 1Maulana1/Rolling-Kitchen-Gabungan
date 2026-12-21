using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Proyek gabungan: pengganti UnityEngine.Input (Input lama) untuk script versi kota, dengan nama
/// fungsi yang sama (GetKey, GetKeyDown, GetMouseButtonDown, ...). Isinya membaca Input System,
/// sama seperti versi lokal, sehingga seluruh game memakai satu sistem input.
/// </summary>
public static class ParhanInput
{
    public static bool GetKey(KeyCode code)
    {
        var k = Control(code);
        return k != null && k.isPressed;
    }

    public static bool GetKeyDown(KeyCode code)
    {
        var k = Control(code);
        return k != null && k.wasPressedThisFrame;
    }

    public static bool GetKeyUp(KeyCode code)
    {
        var k = Control(code);
        return k != null && k.wasReleasedThisFrame;
    }

    public static bool GetMouseButton(int button)
    {
        var b = MouseButton(button);
        return b != null && b.isPressed;
    }

    public static bool GetMouseButtonDown(int button)
    {
        var b = MouseButton(button);
        return b != null && b.wasPressedThisFrame;
    }

    public static bool GetMouseButtonUp(int button)
    {
        var b = MouseButton(button);
        return b != null && b.wasReleasedThisFrame;
    }

    public static Vector3 mousePosition
    {
        get
        {
            var m = Mouse.current;
            return m != null ? (Vector3)m.position.ReadValue() : Vector3.zero;
        }
    }

    private static ButtonControl MouseButton(int button)
    {
        // Tombol mouse yang dipetakan ke KeyCode.Mouse0..2 juga lewat sini.
        var m = Mouse.current;
        if (m == null) return null;
        switch (button)
        {
            case 0: return m.leftButton;
            case 1: return m.rightButton;
            case 2: return m.middleButton;
            default: return null;
        }
    }

    private static ButtonControl Control(KeyCode code)
    {
        if (code >= KeyCode.Mouse0 && code <= KeyCode.Mouse2) return MouseButton(code - KeyCode.Mouse0);
        var kb = Keyboard.current;
        if (kb == null) return null;
        Key key = ToKey(code);
        return key == Key.None ? null : kb[key];
    }

    /// <summary>KeyCode (Input lama) ke Key (Input System). Tombol yang tidak dikenal = Key.None.</summary>
    public static Key ToKey(KeyCode code)
    {
        if (code >= KeyCode.A && code <= KeyCode.Z) return Key.A + (code - KeyCode.A);
        if (code >= KeyCode.Alpha1 && code <= KeyCode.Alpha9) return Key.Digit1 + (code - KeyCode.Alpha1);
        if (code >= KeyCode.Keypad0 && code <= KeyCode.Keypad9) return Key.Numpad0 + (code - KeyCode.Keypad0);
        if (code >= KeyCode.F1 && code <= KeyCode.F12) return Key.F1 + (code - KeyCode.F1);

        switch (code)
        {
            case KeyCode.Alpha0: return Key.Digit0;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.Return: return Key.Enter;
            case KeyCode.KeypadEnter: return Key.NumpadEnter;
            case KeyCode.Space: return Key.Space;
            case KeyCode.Tab: return Key.Tab;
            case KeyCode.Backspace: return Key.Backspace;
            case KeyCode.Delete: return Key.Delete;
            case KeyCode.UpArrow: return Key.UpArrow;
            case KeyCode.DownArrow: return Key.DownArrow;
            case KeyCode.LeftArrow: return Key.LeftArrow;
            case KeyCode.RightArrow: return Key.RightArrow;
            case KeyCode.LeftShift: return Key.LeftShift;
            case KeyCode.RightShift: return Key.RightShift;
            case KeyCode.LeftControl: return Key.LeftCtrl;
            case KeyCode.RightControl: return Key.RightCtrl;
            case KeyCode.LeftAlt: return Key.LeftAlt;
            case KeyCode.RightAlt: return Key.RightAlt;
            case KeyCode.Home: return Key.Home;
            case KeyCode.End: return Key.End;
            case KeyCode.PageUp: return Key.PageUp;
            case KeyCode.PageDown: return Key.PageDown;
            case KeyCode.Insert: return Key.Insert;
            case KeyCode.Comma: return Key.Comma;
            case KeyCode.Period: return Key.Period;
            case KeyCode.Slash: return Key.Slash;
            case KeyCode.Backslash: return Key.Backslash;
            case KeyCode.Semicolon: return Key.Semicolon;
            case KeyCode.Quote: return Key.Quote;
            case KeyCode.LeftBracket: return Key.LeftBracket;
            case KeyCode.RightBracket: return Key.RightBracket;
            case KeyCode.Minus: return Key.Minus;
            case KeyCode.Equals: return Key.Equals;
            case KeyCode.BackQuote: return Key.Backquote;
            default: return Key.None;
        }
    }
}
