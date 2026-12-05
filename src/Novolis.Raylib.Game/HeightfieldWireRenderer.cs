using System.Drawing;
using System.Numerics;

namespace Novolis.Raylib.Game;

internal static class HeightfieldWireRenderer
{
    internal static void Draw(
        ReadOnlySpan<Vector3> vertices,
        int cellsX,
        int cellsZ,
        Color cellDiagonalColor,
        Color gridLineColor,
        Action<Vector3, Vector3, Color> drawSegment)
    {
        DrawCellDiagonals(vertices, cellsX, cellsZ, cellDiagonalColor, drawSegment);
        DrawGridLines(vertices, cellsX, cellsZ, gridLineColor, drawSegment);
    }

    private static void DrawCellDiagonals(
        ReadOnlySpan<Vector3> vertices,
        int cellsX,
        int cellsZ,
        Color color,
        Action<Vector3, Vector3, Color> drawSegment)
    {
        var stride = cellsX + 1;
        for (var z = 0; z < cellsZ; z++)
        {
            for (var x = 0; x < cellsX; x++)
            {
                var i00 = z * stride + x;
                drawSegment(vertices[i00], vertices[i00 + 1], color);
                drawSegment(vertices[i00], vertices[i00 + stride], color);
            }
        }
    }

    private static void DrawGridLines(
        ReadOnlySpan<Vector3> vertices,
        int cellsX,
        int cellsZ,
        Color color,
        Action<Vector3, Vector3, Color> drawSegment)
    {
        var stride = cellsX + 1;
        for (var x = 0; x <= cellsX; x++)
        {
            for (var z = 0; z < cellsZ; z++)
            {
                var a = vertices[z * stride + x];
                var b = vertices[(z + 1) * stride + x];
                drawSegment(a, b, color);
            }
        }
    }
}