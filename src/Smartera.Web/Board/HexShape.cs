using System.Globalization;
using System.Text;

namespace Smartera.Web.Board;

public static class HexShape
{
    public static readonly string Tile = Path(0.453f, 0.1f);
    public static readonly string Instance = Path(0.475f, 0.07f);
    public static readonly string Badge = Path(0.155f, 0.035f);

    public static string Number(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    // World y points up, SVG y points down.
    public static string Translate(float x, float y) => $"translate({Number(x)} {Number(-y)})";

    // A flat-topped hexagon around (0,0) whose corners are rounded, starting `corner` before each vertex.
    private static string Path(float radius, float corner)
    {
        (float X, float Y) Vertex(int i) => (radius * MathF.Cos(i * MathF.PI / 3f), radius * MathF.Sin(i * MathF.PI / 3f));
        var path = new StringBuilder();
        for (int i = 0; i < 6; i++)
        {
            var (previous, vertex, next) = (Vertex(i - 1), Vertex(i), Vertex(i + 1));
            string Toward((float X, float Y) other) =>
                $"{Number(vertex.X + (other.X - vertex.X) * corner / radius)} {Number(vertex.Y + (other.Y - vertex.Y) * corner / radius)}";
            path.Append($"{(i == 0 ? 'M' : 'L')}{Toward(previous)}Q{Number(vertex.X)} {Number(vertex.Y)} {Toward(next)}");
        }
        return path.Append('Z').ToString();
    }
}
