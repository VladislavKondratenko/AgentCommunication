using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace AgentCommunication.Desktop.Tests.Screens;

/// <summary>Шукає написи, які не вмістилися: обрізані трикрапкою, ширші за своє місце або за край вікна.</summary>
internal static class TextFit
{
    private const double RoundingTolerance = 1;

    public static IReadOnlyList<string> FindCutTexts(Window window)
    {
        return
        [
            .. window.GetVisualDescendants()
                .OfType<TextBlock>()
                .Where(block => block.IsEffectivelyVisible && string.IsNullOrEmpty(block.Text) is false)
                .Where(block => IsCut(block, window))
                .Select(block => block.Text ?? string.Empty),
        ];
    }

    private static bool IsCut(TextBlock block, Window window)
    {
        bool isTrimmed = block.TextLayout.TextLines.Any(line => line.HasCollapsed);
        bool isOverflowing = block.TextLayout.Width > block.Bounds.Width + RoundingTolerance;
        Point? end = block.TranslatePoint(block.Bounds.BottomRight - block.Bounds.Position, window);
        bool isOutside = end is null || end.Value.X > window.Bounds.Width + RoundingTolerance;
        return isTrimmed || isOverflowing || isOutside;
    }
}
