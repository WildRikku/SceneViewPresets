using System;

public sealed class SceneViewPresetsManager {
    public void Register(SceneViewPresets svp) {
        svp.Invalidated += () => { SceneViewsInvalidated?.Invoke(svp.containerWindow.GetInstanceID()); };
    }

    public Action<int> SceneViewsInvalidated;

    private static readonly Lazy<SceneViewPresetsManager> Lazy = new(() => new());

    public static SceneViewPresetsManager Instance => Lazy.Value;

    private SceneViewPresetsManager() {
    }
}
