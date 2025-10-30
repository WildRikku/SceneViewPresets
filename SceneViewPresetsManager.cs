// Created by WildRikku for Unity 2022
using System;

/// <summary>
/// This singleton manager class helps ensure that all scene view preset overlays get refreshed when one is changed.
/// </summary>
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
