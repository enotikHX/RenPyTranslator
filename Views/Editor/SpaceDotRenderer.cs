using Avalonia;
using Avalonia.Media;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using RenPyTranslator.Services;
using System;

namespace RenPyTranslator.Views.Editor;

public class SpaceDotRenderer : IBackgroundRenderer
{
    private static readonly IBrush DotBrush = new SolidColorBrush(Color.FromArgb(140, 128, 128, 128));

    public KnownLayer Layer => KnownLayer.Text;

    public void Draw(TextView tv, DrawingContext drawingContext)
    {
        if (!AppSettings.Instance.EditorShowSpaces || tv.Document is null)
        {
            return;
        }

        tv.EnsureVisualLines();
        double halfSpace = tv.WideSpaceWidth / 2.0;

        foreach (var line in tv.VisualLines)
        {
            if (line.IsDisposed)
            {
                continue;
            }

            int lineStart = line.FirstDocumentLine.Offset;
            int lineEnd = line.LastDocumentLine.EndOffset;
            string text = tv.Document.GetText(lineStart, lineEnd - lineStart);

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != ' ')
                {
                    continue;
                }

                var segment = new TextSegment { StartOffset = lineStart + i, Length = 1 };
                foreach (var rect in BackgroundGeometryBuilder.GetRectsForSegment(tv, segment))
                {
                    double offsetX = Math.Min(rect.Width / 2.0, halfSpace);
                    var center = new Point(rect.X + offsetX, rect.Y + rect.Height / 2.0);
                    drawingContext.DrawEllipse(DotBrush, null, center, 1.3, 1.3);
                }
            }
        }
    }
}
