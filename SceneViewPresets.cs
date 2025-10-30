// Created by WildRikku for Unity 2022
// based on a script by Bunny83 https://discussions.unity.com/u/Bunny83
// TODO: Save Gizmo settings, too
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

[Overlay(typeof(SceneView), "SVCP", true)]
public class SceneViewPresets : Overlay {
    public Action Invalidated;

    [Serializable]
    public class Preset {
        public string name;
        public Vector3 pos;
        public Vector3 rot;
        public Vector3 pivot;
        public float size;
        public bool twoD;
        public bool ortho;
        public bool IsEditing { get; set; }

        public Preset Save(SceneView aView) {
            pos = aView.camera.transform.position;
            pivot = aView.pivot;
            rot = aView.rotation.eulerAngles;
            size = aView.size;
            twoD = aView.in2DMode;
            ortho = aView.orthographic;
            return this;
        }

        public void Restore(SceneView aView) {
            aView.in2DMode = twoD;
            aView.LookAt(pivot, Quaternion.Euler(rot), size, ortho);
        }

        public override string ToString() {
            return name;
        }
    }

    [Serializable]
    public class Settings {
        public List<Preset> presets = new();
        public bool expanded; // TODO: save per scene view
    }

#if UNITY_2020_1_OR_NEWER
    private readonly string _settingsPath = Application.dataPath + Path.DirectorySeparatorChar + ".." + Path.DirectorySeparatorChar + "UserSettings" + Path.DirectorySeparatorChar + "sceneViewPresets.json";
#else
        private readonly string _settingsPath = Application.dataPath + Path.DirectorySeparatorChar + "sceneViewPresets.json";
#endif

    private bool _initialized;
    private int _instanceId;
    private Settings _settings = new();

    private void Initialize() {
        LoadSettings();

        SceneViewPresetsManager.Instance.Register(this);
        SceneViewPresetsManager.Instance.SceneViewsInvalidated += otherInstance => {
            if (otherInstance != _instanceId) {
                LoadSettings();
                collapsed = !collapsed;
                collapsed = !collapsed;
            }
        };

        _initialized = true;
    }

    private void LoadSettings() {
        string data = File.Exists(_settingsPath) ? File.ReadAllText(_settingsPath) : "";

        if (data != "") {
            _settings = JsonUtility.FromJson<Settings>(data);
        }
    }

    private void SaveSettings() {
        File.WriteAllText(_settingsPath, JsonUtility.ToJson(_settings));
        // hack to re-draw panel
        collapsed = !collapsed;
        collapsed = !collapsed;
        Invalidated?.Invoke();
    }

    private void ShowContextMenu(Preset p) {
        GenericMenu menu = new();
        menu.AddItem(new("Save current position"), false, () => {
            if (containerWindow is SceneView sceneView) {
                p.Save(sceneView);
                SaveSettings();
            }
        });
        menu.AddItem(new("Rename preset"), false, () => {
            p.IsEditing = true;
            _settings.expanded = true;
            SaveSettings();
        });
        menu.AddSeparator("");
        menu.AddItem(new("Settings/Export to file"), false, () => {
            string file = EditorUtility.SaveFilePanel("SceneViewPresetSettings", "", "SceneViewPresets", "json");
            if (!string.IsNullOrEmpty(file)) {
                File.WriteAllText(file, JsonUtility.ToJson(_settings));
            }
        });
        menu.AddItem(new("Settings/Import from file"), false, () => {
            string file = EditorUtility.OpenFilePanel("SceneViewPresetSettings", "", "json");
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) {
                return;
            }

            Settings newSettings = JsonUtility.FromJson<Settings>(File.ReadAllText(file));
            if (newSettings == null) {
                Debug.LogError("Settings file could not be loaded. Error in the file");
                return;
            }

            _settings = newSettings;
            SaveSettings();
        });
        menu.AddItem(new("Settings/Import Presets from file (keep current presets)"), false, () => {
            string file = EditorUtility.OpenFilePanel("SceneViewPresetSettings", "", "json");
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) {
                return;
            }

            Settings newSettings = JsonUtility.FromJson<Settings>(File.ReadAllText(file));
            if (newSettings == null) {
                Debug.LogError("Settings file could not be loaded. Error in the file");
                return;
            }

            _settings.presets.AddRange(newSettings.presets);
            SaveSettings();
        });
        menu.AddSeparator("");
        menu.AddItem(new("Delete Preset"), false, () => {
            _settings.presets.Remove(p);
            SaveSettings();
        });
        menu.ShowAsContext();
    }

    public override VisualElement CreatePanelContent() {
        _instanceId = containerWindow.GetInstanceID();
        if (containerWindow is SceneView sceneView) {
            // it should be a SceneView but we have to be sure
            if (!_initialized) {
                Initialize();
            }

            VisualElement root = new() { name = "SceneViewPanelRoot" };

            Button expandBtn = new() {
                text = _settings.expanded ? "Collapse" : "Expand",
            };
            expandBtn.clicked += () => {
                _settings.expanded = !_settings.expanded;
                SaveSettings();
            };
            expandBtn.style.marginBottom = new(12);
            root.Add(expandBtn);

            for (int i = 0; i < _settings.presets.Count; i++) {
                Preset p = _settings.presets[i];
                if (p.IsEditing) {
                    VisualElement container = new() {
                        style = {
                            flexDirection = new(FlexDirection.Row)
                        }
                    };
                    TextField tf = new() {
                        value = p.name,
                        selectAllOnFocus = true
                    };

                    // this is awfully complicated but it's the best way to tell Unity to focus the text field
                    // it works because we already use collapsing to redraw the overlay
                    void OncollapsedChanged(bool state) {
                        if (!state) {
                            tf.Focus();
                            collapsedChanged -= OncollapsedChanged;
                        }
                    }

                    collapsedChanged += OncollapsedChanged;

                    void SavePreset() {
                        // save new name
                        p.name = tf.text;
                        p.IsEditing = false;
                        SaveSettings();
                    }

                    tf.RegisterCallback<KeyUpEvent>(e => {
                        if (e.keyCode == KeyCode.Return) {
                            SavePreset();
                        }
                    });

                    container.Add(tf);

                    Button saveBtn = new() {
                        text = "Save",
                    };
                    saveBtn.clickable.activators.Add(new() {
                        button = MouseButton.RightMouse
                    });
                    saveBtn.clickable.clickedWithEventInfo += eventBase => {
                        if (eventBase is MouseUpEvent mouseUpEvent) {
                            switch (mouseUpEvent.button) {
                                case 0:
                                    SavePreset();
                                    break;
                                case 1:
                                    // cancel rename
                                    p.IsEditing = false;
                                    SaveSettings();
                                    break;
                            }
                        }
                    };

                    container.Add(saveBtn);
                    root.Add(container);
                }
                else {
                    Button btn = new() {
                        text = _settings.expanded ? p.name : i.ToString(),
                    };
                    btn.clickable.activators.Add(new() {
                        button = MouseButton.RightMouse
                    });
                    btn.clickable.clickedWithEventInfo += eventBase => {
                        if (eventBase is MouseUpEvent mouseUpEvent) {
                            switch (mouseUpEvent.button) {
                                case 0:
                                    p.Restore(sceneView);
                                    break;
                                case 1:
                                    ShowContextMenu(p);
                                    break;
                            }
                        }
                    };
                    root.Add(btn);
                }
            }

            if (_settings.expanded) {
                Button newBtn = new() {
                    text = "New"
                };
                newBtn.clickable.clicked += () => {
                    _settings.presets.Add(new Preset { name = "new", IsEditing = true }.Save(sceneView));
                    SaveSettings();
                };
                newBtn.style.marginTop = new(12);
                root.Add(newBtn);
            }

            return root;
        }

        return null;
    }
}
