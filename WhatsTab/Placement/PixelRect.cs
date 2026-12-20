using System.Text.Json.Serialization;

namespace WhatsTab.Placement;

/// <summary>Rectángulo en píxeles físicos del escritorio virtual.</summary>
internal readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    [JsonIgnore] public int Width => Right - Left;
    [JsonIgnore] public int Height => Bottom - Top;

    public static PixelRect From(NativeMethods.RECT rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);

    public static PixelRect FromSize(int left, int top, int width, int height) =>
        new(left, top, left + width, top + height);
}
