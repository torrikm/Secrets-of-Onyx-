using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class SettingsController : MonoBehaviour
{
    private VisualElement settingsPanel;
    private VisualElement rootElement;

    private Button settingsBackButton;
    private Button settingsResetButton;

    private Label descriptionTitle;
    private Label descriptionText;
    private Label descriptionHint;

    private VisualElement selectedRow;
    private List<VisualElement> allSettingRows = new List<VisualElement>();

    private int masterVolume = 100;
    private int musicVolume = 80;
    private int sfxVolume = 100;

    private int qualityIndex = 2;
    private readonly string[] qualityOptions = { "Низкое", "Среднее", "Высокое", "Ультра" };

    private int resolutionIndex = 0;
    private Resolution[] availableResolutions;

    private int fullscreenIndex = 0;
    private readonly string[] fullscreenOptions = { "Оконный", "Без рамки", "Полный экран" };

    private int vsyncIndex = 1;
    private readonly string[] vsyncOptions = { "Выкл", "Вкл" };

    private int fpsLimit = 60;
    private readonly int[] fpsOptions = { 30, 60, 90, 120, 144, 165, 240, 0 };
    private int fpsIndex = 1;

    private int showFpsIndex = 0;
    private readonly string[] toggleOptions = { "Выкл", "Вкл" };

    private Dictionary<string, Label> valueLabels = new Dictionary<string, Label>();

    private Dictionary<string, (string title, string description, string hint)> settingDescriptions = new Dictionary<string, (string, string, string)>
    {
        { "master-vol", ("Общая громкость", "Регулирует общий уровень громкости всех звуков в игре. Влияет на музыку, эффекты, голоса и окружение одновременно.", "Рекомендуется: 70-100%") },
        { "music-vol", ("Музыка", "Громкость фоновой музыки и музыкальных тем. Уменьшите, если хотите лучше слышать звуки окружения.", "Рекомендуется: 50-80%") },
        { "sfx-vol", ("Звуковые эффекты", "Громкость игровых звуков: шаги, удары, взаимодействия с предметами и другие эффекты.", "Рекомендуется: 80-100%") },
        
        { "quality", ("Качество графики", "Общий пресет качества графики. Влияет на детализацию текстур, дальность прорисовки, качество освещения и эффектов.", "Низкое — для слабых ПК\nВысокое — баланс качества и производительности\nУльтра — максимальное качество") },
        { "resolution", ("Разрешение экрана", "Разрешение, в котором рендерится игра. Более высокое разрешение даёт чёткую картинку, но требует больше ресурсов.", "Рекомендуется: нативное разрешение вашего монитора") },
        { "fullscreen", ("Режим экрана", "Оконный — игра в окне\nБез рамки — окно на весь экран без рамок\nПолный экран — эксклюзивный полноэкранный режим", "Полный экран обычно даёт лучшую производительность") },
        { "vsync", ("Вертикальная синхронизация", "Синхронизирует частоту кадров с частотой обновления монитора. Устраняет разрывы изображения, но может добавить задержку ввода.", "Включите при разрывах картинки") },
        { "fps", ("Лимит FPS", "Ограничивает максимальную частоту кадров. Полезно для снижения нагрузки на систему и уменьшения нагрева.", "60 — стандарт, Без лимита — для мощных ПК") },
        { "show-fps", ("Показывать FPS", "Отображает счётчик FPS поверх игры. Полезно для тестирования производительности.", "Обычно включают только для отладки") },
    };

    public void Initialize(VisualElement root)
    {
        rootElement = root;
        settingsPanel = root.Q<VisualElement>("settings-panel");
        if (settingsPanel == null) return;

        settingsBackButton = root.Q<Button>("btn-settings-back");
        settingsResetButton = root.Q<Button>("btn-settings-reset");

        descriptionTitle = root.Q<Label>("description-title");
        descriptionText = root.Q<Label>("description-text");
        descriptionHint = root.Q<Label>("description-hint");

        if (settingsResetButton != null) settingsResetButton.clicked += ResetToDefaults;

        InitializeResolutions();
        LoadSettings();
        SetupSteppers(root);
        SetupRowClickHandlers(root);
        UpdateAllLabels();
    }

    private void InitializeResolutions()
    {
        availableResolutions = Screen.resolutions;
        if (availableResolutions.Length == 0)
        {
            availableResolutions = new Resolution[] { Screen.currentResolution };
        }

        for (int i = 0; i < availableResolutions.Length; i++)
        {
            if (availableResolutions[i].width == Screen.currentResolution.width &&
                availableResolutions[i].height == Screen.currentResolution.height)
            {
                resolutionIndex = i;
                break;
            }
        }
    }

    private void SetupSteppers(VisualElement root)
    {
        SetupStepper(root, "master-vol", () => masterVolume, v => masterVolume = v, 0, 100, 10, v => v + "%");
        SetupStepper(root, "music-vol", () => musicVolume, v => musicVolume = v, 0, 100, 10, v => v + "%");
        SetupStepper(root, "sfx-vol", () => sfxVolume, v => sfxVolume = v, 0, 100, 10, v => v + "%");

        SetupOptionStepper(root, "quality", () => qualityIndex, v => qualityIndex = v, qualityOptions);
        SetupResolutionStepper(root);
        SetupOptionStepper(root, "fullscreen", () => fullscreenIndex, v => fullscreenIndex = v, fullscreenOptions);
        SetupOptionStepper(root, "vsync", () => vsyncIndex, v => vsyncIndex = v, vsyncOptions);
        SetupFpsStepper(root);

        SetupOptionStepper(root, "show-fps", () => showFpsIndex, v => showFpsIndex = v, toggleOptions);
    }

    private void SetupStepper(VisualElement root, string name, System.Func<int> getter, System.Action<int> setter, int min, int max, int step, System.Func<int, string> formatter)
    {
        var decBtn = root.Q<Button>(name + "-dec");
        var incBtn = root.Q<Button>(name + "-inc");
        var valueLabel = root.Q<Label>(name + "-value");

        if (valueLabel != null) valueLabels[name] = valueLabel;

        if (decBtn != null)
        {
            decBtn.clicked += () =>
            {
                int val = getter();
                if (val > min)
                {
                    setter(val - step);
                    if (valueLabel != null) valueLabel.text = formatter(getter());
                }
            };
        }

        if (incBtn != null)
        {
            incBtn.clicked += () =>
            {
                int val = getter();
                if (val < max)
                {
                    setter(val + step);
                    if (valueLabel != null) valueLabel.text = formatter(getter());
                }
            };
        }
    }

    private void SetupOptionStepper(VisualElement root, string name, System.Func<int> getter, System.Action<int> setter, string[] options)
    {
        var decBtn = root.Q<Button>(name + "-dec");
        var incBtn = root.Q<Button>(name + "-inc");
        var valueLabel = root.Q<Label>(name + "-value");

        if (valueLabel != null) valueLabels[name] = valueLabel;

        if (decBtn != null)
        {
            decBtn.clicked += () =>
            {
                int val = getter();
                if (val > 0)
                {
                    setter(val - 1);
                    if (valueLabel != null) valueLabel.text = options[getter()];
                }
            };
        }

        if (incBtn != null)
        {
            incBtn.clicked += () =>
            {
                int val = getter();
                if (val < options.Length - 1)
                {
                    setter(val + 1);
                    if (valueLabel != null) valueLabel.text = options[getter()];

                    if (name == "show-fps")
                        ApplyShowFpsImmediately();
                }
            };
        }

        if (name == "show-fps")
        {
            if (decBtn != null)
            {
                decBtn.clicked += ApplyShowFpsImmediately;
            }
        }
    }

    private void SetupFpsStepper(VisualElement root)
    {
        var decBtn = root.Q<Button>("fps-dec");
        var incBtn = root.Q<Button>("fps-inc");
        var valueLabel = root.Q<Label>("fps-value");

        if (valueLabel != null) valueLabels["fps"] = valueLabel;

        if (decBtn != null)
        {
            decBtn.clicked += () =>
            {
                if (fpsIndex > 0)
                {
                    fpsIndex--;
                    fpsLimit = fpsOptions[fpsIndex];
                    UpdateFpsLabel(valueLabel);
                }
            };
        }

        if (incBtn != null)
        {
            incBtn.clicked += () =>
            {
                if (fpsIndex < fpsOptions.Length - 1)
                {
                    fpsIndex++;
                    fpsLimit = fpsOptions[fpsIndex];
                    UpdateFpsLabel(valueLabel);
                }
            };
        }
    }

    private void UpdateFpsLabel(Label label)
    {
        if (label == null) return;
        label.text = fpsLimit == 0 ? "Без лимита" : fpsLimit.ToString();
    }

    private void ApplyShowFpsImmediately()
    {
        PlayerPrefs.SetInt(FpsOverlayBootstrap.PrefKeyShowFps, showFpsIndex);
        PlayerPrefs.Save();

        FpsOverlayBootstrap.Ensure();
        FpsOverlayBootstrap.ApplyFromPrefs();
    }

    private void SetupResolutionStepper(VisualElement root)
    {
        var decBtn = root.Q<Button>("resolution-dec");
        var incBtn = root.Q<Button>("resolution-inc");
        var valueLabel = root.Q<Label>("resolution-value");

        if (valueLabel != null) valueLabels["resolution"] = valueLabel;

        if (decBtn != null)
        {
            decBtn.clicked += () =>
            {
                if (resolutionIndex > 0)
                {
                    resolutionIndex--;
                    UpdateResolutionLabel(valueLabel);
                }
            };
        }

        if (incBtn != null)
        {
            incBtn.clicked += () =>
            {
                if (resolutionIndex < availableResolutions.Length - 1)
                {
                    resolutionIndex++;
                    UpdateResolutionLabel(valueLabel);
                }
            };
        }
    }

    private void UpdateResolutionLabel(Label label)
    {
        if (label == null || availableResolutions == null || availableResolutions.Length == 0) return;
        var res = availableResolutions[resolutionIndex];
        label.text = res.width + "×" + res.height;
    }

    private void SetupRowClickHandlers(VisualElement root)
    {
        string[] rowNames = {
            "row-master-vol", "row-music-vol", "row-sfx-vol",
            "row-quality", "row-resolution", "row-fullscreen", "row-vsync",
            "row-fps", "row-show-fps"
        };

        foreach (var rowName in rowNames)
        {
            var row = root.Q<VisualElement>(rowName);
            if (row != null)
            {
                allSettingRows.Add(row);
                string settingKey = rowName.Replace("row-", "");
                row.RegisterCallback<ClickEvent>(evt => OnSettingRowClicked(row, settingKey));
            }
        }
    }

    private void OnSettingRowClicked(VisualElement row, string settingKey)
    {
        if (selectedRow != null)
            selectedRow.RemoveFromClassList("setting-row--selected");

        selectedRow = row;
        row.AddToClassList("setting-row--selected");

        if (settingDescriptions.TryGetValue(settingKey, out var desc))
        {
            if (descriptionTitle != null) descriptionTitle.text = desc.title;
            if (descriptionText != null) descriptionText.text = desc.description;
            if (descriptionHint != null)
            {
                descriptionHint.text = desc.hint;
                descriptionHint.style.display = string.IsNullOrEmpty(desc.hint) ? DisplayStyle.None : DisplayStyle.Flex;
            }
        }
    }

    public void ClearSelection()
    {
        if (selectedRow != null)
        {
            selectedRow.RemoveFromClassList("setting-row--selected");
            selectedRow = null;
        }

        if (descriptionTitle != null) descriptionTitle.text = "Выберите настройку";
        if (descriptionText != null) descriptionText.text = "Нажмите на любую настройку слева, чтобы увидеть её подробное описание и рекомендации.";
        if (descriptionHint != null) descriptionHint.style.display = DisplayStyle.None;
    }

    private void UpdateAllLabels()
    {
        if (valueLabels.TryGetValue("master-vol", out var l)) l.text = masterVolume + "%";
        if (valueLabels.TryGetValue("music-vol", out l)) l.text = musicVolume + "%";
        if (valueLabels.TryGetValue("sfx-vol", out l)) l.text = sfxVolume + "%";

        if (valueLabels.TryGetValue("quality", out l)) l.text = qualityOptions[qualityIndex];
        if (valueLabels.TryGetValue("resolution", out l)) UpdateResolutionLabel(l);
        if (valueLabels.TryGetValue("fullscreen", out l)) l.text = fullscreenOptions[fullscreenIndex];
        if (valueLabels.TryGetValue("vsync", out l)) l.text = vsyncOptions[vsyncIndex];
        if (valueLabels.TryGetValue("fps", out l)) UpdateFpsLabel(l);
        if (valueLabels.TryGetValue("show-fps", out l)) l.text = toggleOptions[showFpsIndex];
    }

    public void ApplySettings()
    {
        QualitySettings.SetQualityLevel(qualityIndex, true);

        if (availableResolutions != null && resolutionIndex < availableResolutions.Length)
        {
            var res = availableResolutions[resolutionIndex];
            FullScreenMode mode = fullscreenIndex switch
            {
                0 => FullScreenMode.Windowed,
                1 => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.ExclusiveFullScreen
            };
            Screen.SetResolution(res.width, res.height, mode);
        }

        QualitySettings.vSyncCount = vsyncIndex;
        Application.targetFrameRate = fpsLimit == 0 ? -1 : fpsLimit;

        SaveSettings();

        if (SoundManager.Instance != null)
            SoundManager.Instance.ApplyFromPrefs();

        FpsOverlayBootstrap.Ensure();
        FpsOverlayBootstrap.ApplyFromPrefs();
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetInt("settings_master_vol", masterVolume);
        PlayerPrefs.SetInt("settings_music_vol", musicVolume);
        PlayerPrefs.SetInt("settings_sfx_vol", sfxVolume);

        PlayerPrefs.SetInt("settings_quality", qualityIndex);
        PlayerPrefs.SetInt("settings_resolution", resolutionIndex);
        PlayerPrefs.SetInt("settings_fullscreen", fullscreenIndex);
        PlayerPrefs.SetInt("settings_vsync", vsyncIndex);
        PlayerPrefs.SetInt("settings_fps", fpsIndex);
        PlayerPrefs.SetInt(FpsOverlayBootstrap.PrefKeyShowFps, showFpsIndex);

        PlayerPrefs.Save();
    }

    public void LoadSettings()
    {
        masterVolume = PlayerPrefs.GetInt("settings_master_vol", 100);
        musicVolume = PlayerPrefs.GetInt("settings_music_vol", 80);
        sfxVolume = PlayerPrefs.GetInt("settings_sfx_vol", 100);

        qualityIndex = PlayerPrefs.GetInt("settings_quality", 2);
        resolutionIndex = PlayerPrefs.GetInt("settings_resolution", resolutionIndex);
        fullscreenIndex = PlayerPrefs.GetInt("settings_fullscreen", 2);
        vsyncIndex = PlayerPrefs.GetInt("settings_vsync", 1);
        fpsIndex = PlayerPrefs.GetInt("settings_fps", 1);
        fpsLimit = fpsOptions[Mathf.Clamp(fpsIndex, 0, fpsOptions.Length - 1)];
        showFpsIndex = PlayerPrefs.GetInt(FpsOverlayBootstrap.PrefKeyShowFps, 0);

        if (resolutionIndex >= availableResolutions.Length)
            resolutionIndex = availableResolutions.Length - 1;
    }

    public void ResetToDefaults()
    {
        masterVolume = 100;
        musicVolume = 80;
        sfxVolume = 100;

        qualityIndex = 2;
        fullscreenIndex = 2;
        vsyncIndex = 1;
        fpsIndex = 1;
        fpsLimit = 60;
        showFpsIndex = 0;
        UpdateAllLabels();

        ApplyShowFpsImmediately();
    }

    public Button GetBackButton() => settingsBackButton;
}
