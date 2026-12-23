using InfimaGames.LowPolyShooterPack;
using UnityEngine;

/// <summary>
/// Displays an in-game pause/settings panel when the cursor is unlocked (Esc)
/// to adjust CameraLook sensitivity, track mouse DPI/eDPI, and persist preferences.
/// </summary>
public class SensitivitySettingsMenu : MonoBehaviour
{
    private const string DpiPreferenceKey = "CameraLook.DPI";
    private const string LegacyDpiPreferenceKey = "VRMouseLook.DPI";
    private const float SensitivityStep = 0.05f;

    [SerializeField] private CameraLook cameraLook;
    [SerializeField] private int mouseDpi = 800;

    private CharacterBehaviour playerCharacter;
    private string mouseDpiInput = "800";
    private bool hasUnsavedChanges;
    private bool wasCursorLocked = true;

    public static SensitivitySettingsMenu EnsureAttached(CameraLook look, CharacterBehaviour character)
    {
        if (look == null)
        {
            return null;
        }

        SensitivitySettingsMenu menu = look.GetComponent<SensitivitySettingsMenu>();
        if (menu == null)
        {
            menu = look.gameObject.AddComponent<SensitivitySettingsMenu>();
        }

        menu.Bind(look, character);
        return menu;
    }

    public void Bind(CameraLook look, CharacterBehaviour character)
    {
        cameraLook = look;
        playerCharacter = character;
        if (playerCharacter != null)
        {
            wasCursorLocked = playerCharacter.IsCursorLocked();
        }
    }

    private void Awake()
    {
        int savedDpi = PlayerPrefs.HasKey(DpiPreferenceKey)
            ? PlayerPrefs.GetInt(DpiPreferenceKey, mouseDpi)
            : PlayerPrefs.GetInt(LegacyDpiPreferenceKey, mouseDpi);

        mouseDpi = Mathf.Clamp(savedDpi, 100, 32000);
        mouseDpiInput = mouseDpi.ToString();
    }

    private void Update()
    {
        if (playerCharacter == null)
        {
            return;
        }

        bool isLocked = playerCharacter.IsCursorLocked();
        if (!wasCursorLocked && isLocked)
        {
            SaveSettings();
        }

        wasCursorLocked = isLocked;
    }

    private void OnDisable()
    {
        SaveSettings();
    }

    private void OnApplicationQuit()
    {
        SaveSettings();
    }

    private void OnGUI()
    {
        if (cameraLook == null || playerCharacter == null || playerCharacter.IsCursorLocked())
        {
            return;
        }

        const float panelWidth = 420f;
        const float panelHeight = 260f;
        float width = Mathf.Min(panelWidth, Screen.width - 24f);
        float height = Mathf.Min(panelHeight, Screen.height - 24f);
        Rect panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        GUI.Box(panel, "遊戲設定");
        GUILayout.BeginArea(new Rect(panel.x + 16f, panel.y + 32f, panel.width - 32f, panel.height - 44f));

        GUILayout.BeginHorizontal();
        GUILayout.Label("滑鼠 DPI", GUILayout.Width(100f));
        mouseDpiInput = GUILayout.TextField(mouseDpiInput, 6, GUILayout.Width(90f));
        if (int.TryParse(mouseDpiInput, out int enteredDpi))
        {
            int clampedDpi = Mathf.Clamp(enteredDpi, 100, 32000);
            if (clampedDpi != mouseDpi)
            {
                mouseDpi = clampedDpi;
                hasUnsavedChanges = true;
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label("遊戲內靈敏度");

        float currentSens = cameraLook.Sensitivity;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-", GUILayout.Width(28f)))
        {
            cameraLook.SetSensitivity(currentSens - SensitivityStep);
            currentSens = cameraLook.Sensitivity;
            hasUnsavedChanges = true;
            SaveSettings();
        }

        float sliderSens = GUILayout.HorizontalSlider(currentSens, cameraLook.MinSensitivity, cameraLook.MaxSensitivity);
        if (!Mathf.Approximately(sliderSens, currentSens))
        {
            cameraLook.SetSensitivity(sliderSens);
            currentSens = cameraLook.Sensitivity;
            hasUnsavedChanges = true;
        }

        if (GUILayout.Button("+", GUILayout.Width(28f)))
        {
            cameraLook.SetSensitivity(currentSens + SensitivityStep);
            currentSens = cameraLook.Sensitivity;
            hasUnsavedChanges = true;
            SaveSettings();
        }

        GUILayout.Label(currentSens.ToString("0.00"), GUILayout.Width(44f));
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.Label($"eDPI：{mouseDpi * currentSens:0.##}（{mouseDpi} × {currentSens:0.00}）");
        GUILayout.Label("DPI 請填入滑鼠目前設定值；eDPI 僅供換算參考。");

        GUILayout.FlexibleSpace();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("重設預設值"))
        {
            cameraLook.ResetSensitivity();
            hasUnsavedChanges = true;
            SaveSettings();
        }

        if (GUILayout.Button("返回遊戲 (Esc)"))
        {
            SaveSettings();
            playerCharacter.SetCursorLocked(true);
        }
        GUILayout.EndHorizontal();

        GUILayout.EndArea();

        if (hasUnsavedChanges && Event.current.type == EventType.MouseUp)
        {
            SaveSettings();
        }
    }

    private void SaveSettings()
    {
        if (!hasUnsavedChanges || cameraLook == null)
        {
            return;
        }

        PlayerPrefs.SetFloat(CameraLook.SensitivityPreferenceKey, cameraLook.Sensitivity);
        PlayerPrefs.SetInt(DpiPreferenceKey, mouseDpi);
        PlayerPrefs.Save();
        hasUnsavedChanges = false;
    }
}
