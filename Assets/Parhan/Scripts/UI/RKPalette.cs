using UnityEngine;

/// <summary>
/// Rolling Kitchen UI palette (see rolling-kitchen-uiux guide). Use only these five colours in UI.
/// Text on Gold or Cream must be Prussian. Red is reserved for alerts, expenses and MISS.
/// </summary>
public static class RKPalette
{
    /// <summary>#FCBF49 Warm Golden Yellow: primary CTA, frames, highlights, combos.</summary>
    public static readonly Color Gold = new Color32(0xFC, 0xBF, 0x49, 0xFF);
    /// <summary>#003049 Deep Prussian Blue: panels, text on gold/cream, hard shadows.</summary>
    public static readonly Color Prussian = new Color32(0x00, 0x30, 0x49, 0xFF);
    /// <summary>#D62828 Vibrant Crimson Red: alerts, expenses, MISS.</summary>
    public static readonly Color Crimson = new Color32(0xD6, 0x28, 0x28, 0xFF);
    /// <summary>#F77F00 Tangerine Orange: heat gauges, GOOD, hover.</summary>
    public static readonly Color Tangerine = new Color32(0xF7, 0x7F, 0x00, 0xFF);
    /// <summary>#EAE2B7 Warm Cream: body text on Prussian panels, cards.</summary>
    public static readonly Color Cream = new Color32(0xEA, 0xE2, 0xB7, 0xFF);

    /// <summary>Prussian at reduced alpha, for full-screen modal backdrops.</summary>
    public static Color Backdrop(float alpha = 0.6f) => new Color(Prussian.r, Prussian.g, Prussian.b, alpha);
}
