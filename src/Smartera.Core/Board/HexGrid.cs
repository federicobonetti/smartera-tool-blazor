using System;
using System.Collections.Generic;
using UnityEngine;

// Flat-topped hexagon grid with odd columns half a row higher. Same maths as Unity's GridSnap, so the
// positions stored in existing saves stay valid.
public static class HexGrid
{
    public const float ColumnWidth = 0.75f;
    public static readonly float RowHeight = MathF.Sqrt(3f) * 0.5f;

    public static Vector2 Snap(float x, float y)
    {
        int column = (int)MathF.Round(x / ColumnWidth);
        float row = MathF.Round(y / RowHeight);
        float shift = column % 2 == 0 ? 0f : RowHeight / 2f;
        return new Vector2(column * ColumnWidth, row * RowHeight + shift);
    }

    // Rows of columns left..right, from the first row below the centre downwards (InstanceView.LayoutHexagonsHorizontal).
    public static List<Vector2> LayoutRows(int count, int left, int right)
    {
        var places = new List<Vector2>(count);
        int columns = right - left + 1;
        for (int i = 0; i < count; i++)
            places.Add(Snap((left + i % columns) * ColumnWidth, (-1 - i / columns) * RowHeight));
        return places;
    }
}
