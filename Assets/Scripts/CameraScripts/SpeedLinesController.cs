using System;
using UnityEngine;
using UnityEngine.Rendering;

// Drives full-screen speed line materials from player speed.
//   Below Appear Speed           -> lines fade out to each property's Off Value
//   Appear Speed -> Full Speed   -> properties go from Min Value to Max Value
//   Above Full Speed             -> Max Value
// The Full Screen Pass renderer feature uses the material assets directly, so this edits the assets
// at runtime and restores their original values when disabled (e.g. leaving Play mode).
public class SpeedLinesController : MonoBehaviour
{
    [Serializable]
    public class DrivenProperty
    {
        [Tooltip("Shader property Reference name from the Shader Graph blackboard (e.g. _Alpha), not the display name.")]
        public string reference;
        [Tooltip("Value when speed lines are off.")]
        public float offValue;
        [Tooltip("Value when lines first appear (at Appear Speed).")]
        public float minValue;
        [Tooltip("Value at Full Speed and above.")]
        public float maxValue = 1f;

        [NonSerialized] public int id;
        [NonSerialized] public bool valid;
        [NonSerialized] public float original;
    }

    [Serializable]
    public class DrivenMaterial
    {
        [Tooltip("The same material asset that's in the Full Screen Pass renderer feature.")]
        public Material material;
        [Tooltip("Reference of the 'Enabled' toggle (property or keyword). Switched off when lines are fully faded out so the shader can skip work. Leave empty to ignore.")]
        public string enabledReference = "_enabled";
        public DrivenProperty[] properties = Array.Empty<DrivenProperty>();

        [Tooltip("Float property the shader uses as its scroll position in place of Time × Speed (e.g. _Scroll_Time). The script adds scroll speed × deltaTime every frame, so speed changes never make the lines jump. Leave empty if the shader scrolls on its own.")]
        public string scrollTimeReference = "_Scroll_Time";
        [Tooltip("Scroll speed when lines are off.")]
        public float scrollSpeedOff = 1f;
        [Tooltip("Scroll speed when lines first appear (at Appear Speed).")]
        public float scrollSpeedMin = 1f;
        [Tooltip("Scroll speed at Full Speed and above.")]
        public float scrollSpeedMax = 2.5f;

        [NonSerialized] public bool scrollValid;
        [NonSerialized] public int scrollId;
        [NonSerialized] public float scrollOriginal;
        [NonSerialized] public double scrollTime;

        [NonSerialized] public bool enabledIsProperty;
        [NonSerialized] public int enabledId;
        [NonSerialized] public float enabledOriginalValue;
        [NonSerialized] public bool enabledIsKeyword;
        [NonSerialized] public LocalKeyword enabledKeyword;
        [NonSerialized] public bool enabledOriginalKeyword;
    }

    [Header("References")]
    [SerializeField] private PlayerController playerController;
    [Tooltip("Optional. Uses Effects Scale as an accessibility multiplier. Empty = always full strength.")]
    [SerializeField] private CameraSettings cameraSettings;

    [Header("Speed Thresholds")]
    [Tooltip("Speed lines appear at this speed (m/s).")]
    [SerializeField, Min(0)] private float appearSpeed = 12f;
    [Tooltip("Speed lines reach max intensity at this speed (m/s).")]
    [SerializeField, Min(0)] private float fullSpeed = 20f;
    [Tooltip("Lines only hide once speed drops this far below Appear Speed. Stops flickering when hovering at the threshold.")]
    [SerializeField, Min(0)] private float hideHysteresis = 1f;
    [Tooltip("Include vertical speed (falling) or horizontal only.")]
    [SerializeField] private bool useTotalSpeed;

    [Header("Smoothing")]
    [Tooltip("Seconds to fade in when lines appear.")]
    [SerializeField, Min(0.01f)] private float fadeInTime = 0.15f;
    [Tooltip("Seconds to fade out when lines disappear.")]
    [SerializeField, Min(0.01f)] private float fadeOutTime = 0.4f;
    [Tooltip("How fast intensity follows speed between min and max. Higher = snappier.")]
    [SerializeField, Min(0)] private float intensitySmoothRate = 6f;

    [Header("Materials")]
    [SerializeField] private DrivenMaterial[] materials = Array.Empty<DrivenMaterial>();

    [Header("Tuning Preview")]
    [Tooltip("Ignore player speed and show the effect at Preview Intensity. Use in Play mode to tune values live.")]
    [SerializeField] private bool preview;
    [Tooltip("0 = Min Values (just appeared), 1 = Max Values (full speed).")]
    [SerializeField, Range(0, 1)] private float previewIntensity = 1f;

    [Header("Debug (read only)")]
    [SerializeField] private float debugSpeed;
    [SerializeField] private float debugVisibility;
    [SerializeField] private float debugIntensity;

    private bool _active;
    private float _visibility;
    private float _intensity;
    private bool? _lastEnabledState;

    // Runs when the component is added (or Reset from the ⋮ menu): fills in a starting setup
    private void Reset()
    {
        playerController = FindAnyObjectByType<PlayerController>();

        materials = new[]
        {
            new DrivenMaterial
            {
                material = FindMaterial("FS_Speed"),
                enabledReference = "_enabled",
                properties = new[]
                {
                    new DrivenProperty { reference = "_Alpha",     offValue = 0f,   minValue = 0.3f, maxValue = 1f },
                    new DrivenProperty { reference = "_Mask_Size", offValue = 0.8f, minValue = 0.7f, maxValue = 0.45f },
                },
                scrollTimeReference = "_Scroll_Time",
                scrollSpeedOff = 1f, scrollSpeedMin = 1f, scrollSpeedMax = 2.5f,
            },
            new DrivenMaterial
            {
                material = FindMaterial("FS_Speed_Distortion"),
                enabledReference = "_enabled",
                properties = new[]
                {
                    new DrivenProperty { reference = "_Distortion_Strength", offValue = 0f,   minValue = 0.5f,  maxValue = 3f },
                    new DrivenProperty { reference = "_Mask_Size",           offValue = 0.8f, minValue = 0.75f, maxValue = 0.5f },
                },
                scrollTimeReference = "_Scroll_Time",
                scrollSpeedOff = 1f, scrollSpeedMin = 1f, scrollSpeedMax = 2.5f,
            },
        };
    }

    private static Material FindMaterial(string exactName)
    {
#if UNITY_EDITOR
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets(exactName + " t:Material"))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == exactName)
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
        }
#endif
        return null;
    }

    private void OnEnable()
    {
        CacheAndValidate();
    }

    private void OnDisable()
    {
        Restore();
    }

    private void Update()
    {
        float speed = useTotalSpeed ? playerController.TotalSpeed : playerController.HorizontalSpeed;
        float fx = cameraSettings != null ? cameraSettings.EffectsScale : 1f;

        // On/off with hysteresis
        if (!_active && speed >= appearSpeed)
            _active = true;
        else if (_active && speed < appearSpeed - hideHysteresis)
            _active = false;

        // Visibility fades between off and on
        float targetVisibility = _active ? fx : 0f;
        float fadeTime = targetVisibility > _visibility ? fadeInTime : fadeOutTime;
        _visibility = Mathf.MoveTowards(_visibility, targetVisibility, Time.deltaTime / fadeTime);

        // Intensity goes 0 -> 1 between appearSpeed and fullSpeed
        float targetIntensity = Mathf.InverseLerp(appearSpeed, fullSpeed, speed);
        _intensity = Mathf.Lerp(_intensity, targetIntensity, 1f - Mathf.Exp(-intensitySmoothRate * Time.deltaTime));

        // Exponential smoothing never lands exactly on the target, so snap once it's close enough
        if (Mathf.Abs(_intensity - targetIntensity) < 0.0001f)
            _intensity = targetIntensity;

        // Tuning preview: lock the effect on at a chosen intensity (no fading, no smoothing)
        if (preview)
        {
            _active = true;
            _visibility = fx;
            _intensity = previewIntensity;
        }

        Apply();

        debugSpeed = speed;
        debugVisibility = _visibility;
        debugIntensity = _intensity;
    }

    private void Apply()
    {
        bool shouldBeEnabled = _visibility > 0.001f;
        bool toggleChanged = _lastEnabledState != shouldBeEnabled;
        _lastEnabledState = shouldBeEnabled;

        foreach (DrivenMaterial m in materials)
        {
            if (m.material == null) continue;

            foreach (DrivenProperty p in m.properties)
            {
                if (!p.valid) continue;

                float onValue = Mathf.Lerp(p.minValue, p.maxValue, _intensity);
                m.material.SetFloat(p.id, Mathf.Lerp(p.offValue, onValue, _visibility));
            }

            // Scroll position is accumulated, so changing scroll speed changes the rate, never the position
            if (m.scrollValid)
            {
                float onSpeed = Mathf.Lerp(m.scrollSpeedMin, m.scrollSpeedMax, _intensity);
                float scrollSpeed = Mathf.Lerp(m.scrollSpeedOff, onSpeed, _visibility);
                m.scrollTime += scrollSpeed * Time.deltaTime;
                m.material.SetFloat(m.scrollId, (float)m.scrollTime);
            }

            if (toggleChanged)
                SetEnabled(m, shouldBeEnabled);
        }
    }

    private static void SetEnabled(DrivenMaterial m, bool on)
    {
        if (m.enabledIsProperty)
            m.material.SetFloat(m.enabledId, on ? 1f : 0f);
        else if (m.enabledIsKeyword)
            m.material.SetKeyword(m.enabledKeyword, on);
    }

    private void CacheAndValidate()
    {
        _lastEnabledState = null;

        foreach (DrivenMaterial m in materials)
        {
            if (m.material == null)
            {
                Debug.LogWarning($"[SpeedLines] A material slot on {name} is empty.", this);
                continue;
            }

            foreach (DrivenProperty p in m.properties)
            {
                p.valid = !string.IsNullOrEmpty(p.reference) && m.material.HasProperty(p.reference);
                if (!p.valid)
                {
                    Debug.LogWarning($"[SpeedLines] '{p.reference}' not found on {m.material.name}. Use the Reference name from the Shader Graph blackboard.", this);
                    continue;
                }

                p.id = Shader.PropertyToID(p.reference);
                p.original = m.material.GetFloat(p.id);
            }

            m.scrollValid = false;
            m.scrollTime = 0;
            if (!string.IsNullOrEmpty(m.scrollTimeReference))
            {
                if (m.material.HasProperty(m.scrollTimeReference))
                {
                    m.scrollValid = true;
                    m.scrollId = Shader.PropertyToID(m.scrollTimeReference);
                    m.scrollOriginal = m.material.GetFloat(m.scrollId);
                }
                else
                {
                    Debug.LogWarning($"[SpeedLines] Scroll property '{m.scrollTimeReference}' not found on {m.material.name}. Add it to the Shader Graph (see setup), or clear the field to let the shader scroll on its own.", this);
                }
            }

            m.enabledIsProperty = false;
            m.enabledIsKeyword = false;

            if (string.IsNullOrEmpty(m.enabledReference)) continue;

            if (m.material.HasProperty(m.enabledReference))
            {
                m.enabledIsProperty = true;
                m.enabledId = Shader.PropertyToID(m.enabledReference);
                m.enabledOriginalValue = m.material.GetFloat(m.enabledId);
            }
            else
            {
                // FindKeyword returns an invalid keyword without logging an error (the LocalKeyword constructor logs one)
                LocalKeyword keyword = m.material.shader.keywordSpace.FindKeyword(m.enabledReference);
                if (keyword.isValid)
                {
                    m.enabledIsKeyword = true;
                    m.enabledKeyword = keyword;
                    m.enabledOriginalKeyword = m.material.IsKeywordEnabled(keyword);
                }
                else
                {
                    Debug.LogWarning($"[SpeedLines] Enabled toggle '{m.enabledReference}' not found on {m.material.name} as a property or keyword.", this);
                }
            }
        }
    }

    private void Restore()
    {
        foreach (DrivenMaterial m in materials)
        {
            if (m.material == null) continue;

            foreach (DrivenProperty p in m.properties)
                if (p.valid)
                    m.material.SetFloat(p.id, p.original);

            if (m.scrollValid)
                m.material.SetFloat(m.scrollId, m.scrollOriginal);

            if (m.enabledIsProperty)
                m.material.SetFloat(m.enabledId, m.enabledOriginalValue);
            else if (m.enabledIsKeyword)
                m.material.SetKeyword(m.enabledKeyword, m.enabledOriginalKeyword);
        }
    }
}