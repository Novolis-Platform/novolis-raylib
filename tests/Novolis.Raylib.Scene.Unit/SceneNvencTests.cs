using Novolis.Raylib.Scene;

namespace Novolis.Raylib.Scene.Unit;

public class SceneNvencTests
{
    [Test]
    public async Task IsAvailable_does_not_throw_when_the_helper_is_missing_or_present()
    {
        var available = SceneNvenc.IsAvailable;
        await Assert.That(available || !available).IsTrue();
    }
}
