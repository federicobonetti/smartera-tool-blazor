using System.Collections.Generic;
using System.Linq;

public class BoardTile
{
    public string Code { get; }
    public float X { get; }
    public float Y { get; }
    public string Color { get; }

    public BoardTile(string code, int column, int halfRow, string color)
    {
        Code = code;
        X = column * HexGrid.ColumnWidth;
        Y = -halfRow * HexGrid.RowHeight / 2f;
        Color = color;
    }
}

// The fixed board: positions and colours of the ingredient tiles in Unity's SampleScene.
public static class BoardLayout
{
    public const string All = "all";
    public const int AllIngredientsColumns = 4; // AggregatedView: columns -4..4

    // In entrance order: top to bottom, right to left (BoardView.EntryAnimation).
    public static readonly IReadOnlyList<BoardTile> Tiles = new[]
    {
        new BoardTile("sustainability", 0, 0, "#A3B18A"),
        new BoardTile("political", 1, 1, "#E49575"),
        new BoardTile("communication", -1, 1, "#7EB5AF"),
        new BoardTile("knowledge", 2, 2, "#F9DA78"),
        new BoardTile("people", 0, 2, "#2C503F"),
        new BoardTile("legal", -2, 2, "#8B7EBF"),
        new BoardTile("digital", 1, 3, "#D16D6A"),
        new BoardTile("hardware", -1, 3, "#E7B6D3"),
        new BoardTile("economic", 2, 4, "#9DC384"),
        new BoardTile("equipment", 0, 4, "#F3AF55"),
        new BoardTile("data", -2, 4, "#C8DA95"),
        new BoardTile("incentives", 1, 5, "#5383EC"),
        new BoardTile("smartness", -1, 5, "#71C6CA"),
        new BoardTile(All, 0, 6, "#000000")
    };

    // Codes are compared through Ingredient.GetCode, so "smartness", "further" and old full names all match.
    public static Ingredient FindIngredient(SIP sip, BoardTile tile) =>
        sip.GetIngredients().Find(i => i?.name != null && Ingredient.GetCode(i.name) == Ingredient.GetCode(tile.Code));

    public static string ColorOf(string ingredientName) =>
        Tiles.FirstOrDefault(t => Ingredient.GetCode(t.Code) == Ingredient.GetCode(ingredientName ?? ""))?.Color ?? "#959595";
}
