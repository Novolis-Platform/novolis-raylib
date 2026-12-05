namespace Novolis.Raylib.Loaders;

internal static class ObjFaceTriangulator
{
    internal static void AddCorners(int[] vIndices, List<int> indices)
    {
        var cornerCount = vIndices.Length;
        switch (cornerCount)
        {
            case 3:
                AddTri(vIndices[0], vIndices[1], vIndices[2], indices);
                break;
            case 4:
                AddTri(vIndices[0], vIndices[1], vIndices[2], indices);
                AddTri(vIndices[0], vIndices[2], vIndices[3], indices);
                break;
            default:
                for (var i = 1; i < cornerCount - 1; i++)
                    AddTri(vIndices[0], vIndices[i], vIndices[i + 1], indices);
                break;
        }
    }

    private static void AddTri(int a, int b, int c, List<int> indices)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
    }
}