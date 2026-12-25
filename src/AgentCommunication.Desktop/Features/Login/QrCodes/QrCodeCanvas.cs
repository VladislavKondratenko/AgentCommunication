using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AgentCommunication.Desktop.Features.Login.QrCodes;

/// <summary>Малює QR-код; кольори сталі в обох темах, бо камера читає темне на світлому.</summary>
internal sealed class QrCodeCanvas : Control
{
    public static readonly StyledProperty<QrMatrix?> MatrixProperty =
        AvaloniaProperty.Register<QrCodeCanvas, QrMatrix?>(nameof(Matrix));
    public static readonly StyledProperty<IBrush?> CellBrushProperty =
        AvaloniaProperty.Register<QrCodeCanvas, IBrush?>(nameof(CellBrush));

    static QrCodeCanvas()
    {
        AffectsRender<QrCodeCanvas>(MatrixProperty, CellBrushProperty);
    }

    public QrMatrix? Matrix
    {
        get => GetValue(MatrixProperty);
        set => SetValue(MatrixProperty, value);
    }

    public IBrush? CellBrush
    {
        get => GetValue(CellBrushProperty);
        set => SetValue(CellBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Matrix is not { } matrix || CellBrush is not { } brush)
        {
            return;
        }

        // Ціла кількість точок на клітинку: дробова дає розмиті краї, і камера читає код гірше.
        double available = Math.Min(Bounds.Width, Bounds.Height);
        double cell = Math.Floor(available / matrix.Size);
        double margin = (available - (cell * matrix.Size)) / 2;
        double offset = Math.Floor(margin);

        for (int index = 0; index < matrix.DarkCells.Count; index++)
        {
            if (matrix.DarkCells[index])
            {
                double left = offset + (index % matrix.Size * cell);
                double top = offset + (index / matrix.Size * cell);
                Rect area = new(left, top, cell, cell);
                context.FillRectangle(brush, area);
            }
        }
    }
}
