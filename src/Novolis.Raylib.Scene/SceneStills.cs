namespace Novolis.Raylib.Scene;

/// <summary>Render one batch of named PNG views with one scene upload and lighting bake.</summary>
public static class SceneStills
{
    /// <summary>Write each view to a same-named PNG in <paramref name="folder"/>.</summary>
    public static void Render(string folder, SceneDocument scene, IReadOnlyList<SceneCamera> views, int width, int height, int scale = 1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(views);
        if (views.Count == 0)
            return;

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var view in views)
        {
            if (string.IsNullOrWhiteSpace(view.Name) || view.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !names.Add(view.Name))
                throw new ArgumentException("Invalid or duplicate capture name: " + view.Name, nameof(views));
        }

        Directory.CreateDirectory(folder);
        using var renderer = new GpuSceneRenderer(scene, folder, width, height, scale);
        var pixels = new byte[checked(width * height * 4)];
        foreach (var view in views)
        {
            renderer.Draw(view, pixels);
            ScenePng.Write(Path.Combine(folder, view.Name + ".png"), pixels, width, height);
        }
    }
}
