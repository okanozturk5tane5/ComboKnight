using Godot;

namespace ComboKnight.Game;

/// <summary>
/// Geliştirici argümanları (Godot'ta "--" sonrasına yazılır). Her sahne kendine özgü argümanları
/// <c>apply</c> ile işler; ortak olan --screenshot=yol.png birkaç kare sonra ekran görüntüsü alıp çıkar.
/// </summary>
public static class DevArgs
{
    public static async Task Run(Node scene, Action<string[]> apply)
    {
        var args = OS.GetCmdlineUserArgs();
        if (args.Length == 0) return;
        apply(args);

        var shot = args.FirstOrDefault(a => a.StartsWith("--screenshot="))?.Split('=', 2)[1];
        if (shot is null) return;
        var frames = int.TryParse(args.FirstOrDefault(a => a.StartsWith("--frames="))?.Split('=', 2)[1], out var f) ? f : 30;
        for (var i = 0; i < frames; i++) await scene.ToSignal(scene.GetTree(), SceneTree.SignalName.ProcessFrame);
        scene.GetViewport().GetTexture().GetImage().SavePng(shot);
        scene.GetTree().Quit();
    }
}
