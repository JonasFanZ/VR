using UnityEngine;
using UnityEngine.InputSystem;

public class VRMouseLook : MonoBehaviour
{
    private const string SensitivityPreferenceKey = "VRMouseLook.Sensitivity";
    private const string DpiPreferenceKey = "VRMouseLook.DPI";

    [Header("視角靈敏度 (Sensitivity)")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float minMouseSensitivity = 0.02f;
    [SerializeField] private float maxMouseSensitivity = 0.5f;
    [SerializeField] private int mouseDpi = 800;

    [Header("上下仰角限制 (Clamp Pitch)")]
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    [Header("左右視角限制 (Clamp Yaw)")]
    [SerializeField] private bool clampYaw = true;
    [SerializeField] private float minYaw = -90f;
    [SerializeField] private float maxYaw = 90f;

    private float pitch = 0f;
    private float yaw = 0f;
    private float initialYaw = 0f;
    private float yawOffset = 0f;
    private bool hasUnsavedSensitivity;
    private bool hasUnsavedDpi;
    private string mouseDpiInput = "800";

    private void Start()
    {
        mouseSensitivity = Mathf.Clamp(
            PlayerPrefs.GetFloat(SensitivityPreferenceKey, mouseSensitivity),
            minMouseSensitivity,
            maxMouseSensitivity);
        mouseDpi = Mathf.Clamp(PlayerPrefs.GetInt(DpiPreferenceKey, mouseDpi), 100, 32000);
        mouseDpiInput = mouseDpi.ToString();

        LockCursor();

        // Keep the camera's starting angle instead of snapping it to zero.
        Vector3 rot = transform.localEulerAngles;
        pitch = rot.x > 180f ? rot.x - 360f : rot.x;
        yaw = rot.y;
        initialYaw = yaw;
        yawOffset = 0f;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                UnlockCursor();
            }
            else
            {
                SaveSettings();
                LockCursor();
            }
        }

        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        if (clampYaw)
        {
            yawOffset = Mathf.Clamp(
                yawOffset + mouseDelta.x * mouseSensitivity,
                Mathf.Min(minYaw, maxYaw),
                Mathf.Max(minYaw, maxYaw));
            yaw = initialYaw + yawOffset;
        }
        else
        {
            yaw += mouseDelta.x * mouseSensitivity;
        }
        pitch -= mouseDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void OnGUI()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            return;
        }

        const float panelWidth = 360f;
        const float panelHeight = 205f;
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
                PlayerPrefs.SetInt(DpiPreferenceKey, mouseDpi);
                hasUnsavedDpi = true;
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.Label("遊戲內靈敏度");
        GUILayout.BeginHorizontal();
        float newSensitivity = GUILayout.HorizontalSlider(mouseSensitivity, minMouseSensitivity, maxMouseSensitivity);
        GUILayout.Label(newSensitivity.ToString("0.00"), GUILayout.Width(42f));
        GUILayout.EndHorizontal();

        if (!Mathf.Approximately(newSensitivity, mouseSensitivity))
        {
            mouseSensitivity = newSensitivity;
            PlayerPrefs.SetFloat(SensitivityPreferenceKey, mouseSensitivity);
            hasUnsavedSensitivity = true;
        }

        GUILayout.Label($"eDPI：{mouseDpi * mouseSensitivity:0.##}（{mouseDpi} × {mouseSensitivity:0.00}）");
        GUILayout.Label("DPI 請填入滑鼠目前設定值；eDPI 僅供換算參考。");

        if (GUILayout.Button("返回遊戲 (Esc)"))
        {
            SaveSettings();
            LockCursor();
        }

        GUILayout.EndArea();

        if ((hasUnsavedSensitivity || hasUnsavedDpi) && Event.current.type == EventType.MouseUp)
        {
            SaveSettings();
        }
    }

    private void SaveSettings()
    {
        if (!hasUnsavedSensitivity && !hasUnsavedDpi)
        {
            return;
        }

        PlayerPrefs.SetFloat(SensitivityPreferenceKey, mouseSensitivity);
        PlayerPrefs.SetInt(DpiPreferenceKey, mouseDpi);
        PlayerPrefs.Save();
        hasUnsavedSensitivity = false;
        hasUnsavedDpi = false;
    }

    private void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
