using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Lime730.PSXSkyboxes
{
    /// <summary>
    /// Demo scene controller for PSX Skyboxes: one valley, every sky.
    ///   1 - 9: sky 1 - 9 of the current bank     Tab: next bank of 9 skies     Left / Right: previous / next sky
    ///   Space: animated version on / off         V: next camera view            P: PS1 screen (low-res + dither)
    ///   Right mouse + mouse: look   WASD / Q E: move   Shift: fast   F1: hide the help
    /// Switching a sky sets RenderSettings.skybox and the scene light: sun direction and color, ambient light and fog
    /// (fog color = the sky's horizon). Lightning skies flash the sun and ambient light in sync with the sky shader.
    /// The scene camera renders into a low resolution texture (point filtered, <see cref="pixelSize"/> screen pixels
    /// per texel) shown full screen through the PSX screen material (15 bit color dither per virtual pixel).
    /// </summary>
    public class PSXSDemo : MonoBehaviour
    {
        [Serializable]
        public struct View
        {
            public string name;
            public Vector3 position;
            public Vector3 target;
        }

        [Serializable]
        public class SkyEntry
        {
            public string name;
            public Material sky;
            [Tooltip("Animated version (empty for static only skies).")]
            public Material animated;
            [Tooltip("Direction towards the sun / moon painted in the sky.")]
            public Vector3 sunDirection = Vector3.up;
            public Color sunColor = Color.white;
            public float sunIntensity = 1f;
            public Color ambientColor = Color.gray;
            public Color fogColor = Color.gray;
            public float fogDensity = 0.01f;
            [Tooltip("Scene light flash of the animated version (lightning), 0 = none.")]
            public float flash;
            public float flashInterval = 5f;
        }

        public const int Bank = 9;
        const float FlashLight = 2.5f;
        const float FlashAmbient = 1.5f;
        static readonly int TimeOverrideId = Shader.PropertyToID("_PSXS_TimeOverride");
        static readonly int SkyCubeId = Shader.PropertyToID("_SkyCube");
        static readonly int ColorDepthId = Shader.PropertyToID("_ColorDepth");
        static readonly int DitherStrengthId = Shader.PropertyToID("_DitherStrength");

        public Camera sceneCamera;
        public Light sun;
        public Material screenMaterial;
        [Tooltip("Mirrors the current sky (gets the sky's cube map).")]
        public Renderer water;
        [Min(1)] public int pixelSize = 3;
        public int startSky;
        public bool startAnimated = true;
        public List<SkyEntry> skies = new List<SkyEntry>();
        public List<View> views = new List<View>();

        public int Current { get; private set; }
        public bool Animated { get; private set; }
        /// <summary>Time that drives the animated skies (and their lightning); scripts may set it.</summary>
        public float SkyTime { get; set; }

        RenderTexture _target;
        RawImage _image;
        Text _help;
        Text _name;
        int _view;
        bool _helpVisible = true;
        bool _psxScreen = true;
        Material _waterMaterial;

        void OnEnable()
        {
            BuildScreen();
            if (skies.Count > 0)
                SetSky(startSky, startAnimated);
        }

        void OnDisable()
        {
            Shader.SetGlobalVector(TimeOverrideId, Vector4.zero);
            if (sceneCamera != null)
                sceneCamera.targetTexture = null;
            if (_target != null)
            {
                _target.Release();
                Destroy(_target);
                _target = null;
            }
        }

        void OnDestroy()
        {
            if (_waterMaterial != null)
                Destroy(_waterMaterial);
        }

        /// <summary>Shows sky <paramref name="index"/> (static or animated version) with its scene light and fog.</summary>
        public void SetSky(int index, bool animated)
        {
            if (skies.Count == 0)
                return;
            Current = (index % skies.Count + skies.Count) % skies.Count;
            var e = skies[Current];
            Animated = animated;
            RenderSettings.skybox = animated && e.animated != null ? e.animated : e.sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = e.ambientColor;
            RenderSettings.fog = e.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = e.fogColor;
            RenderSettings.fogDensity = e.fogDensity;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.LookRotation(-e.sunDirection,
                    Mathf.Abs(e.sunDirection.y) < 0.99f ? Vector3.up : Vector3.forward);
                sun.color = e.sunColor;
            }
            ApplyLight(0f);
            if (water != null && e.sky != null)
            {
                if (_waterMaterial == null)
                {
                    // An instance: switching skies never modifies the material asset.
                    _waterMaterial = new Material(water.sharedMaterial);
                    water.sharedMaterial = _waterMaterial;
                }
                _waterMaterial.SetTexture(SkyCubeId, e.sky.GetTexture(SkyCubeId));
            }
            UpdateHelp();
        }

        public bool HasAnimation(int index) => index >= 0 && index < skies.Count && skies[index].animated != null;

        void ApplyLight(float flash)
        {
            var e = skies[Current];
            if (sun != null)
                sun.intensity = e.sunIntensity + flash * FlashLight;
            RenderSettings.ambientLight = e.ambientColor * (1f + flash * FlashAmbient);
        }

        /// <summary>Lightning envelope, the same function as psx_sky_flash() in PSXS_Sky.shader.</summary>
        public static float SkyFlash(float t, float interval)
        {
            float k = Mathf.Floor(t / interval);
            double r = k * 0.6180339887 + 0.31;
            float dt = t - k * interval - (float)(r - Math.Floor(r)) * interval * 0.6f;
            float f = dt >= 0f ? Mathf.Exp(-dt * 9f) : 0f;
            float d2 = dt - 0.18f;
            f += d2 >= 0f ? 0.7f * Mathf.Exp(-d2 * 12f) : 0f;
            return Mathf.Min(f, 1f);
        }

        void BuildScreen()
        {
            if (_image != null)
                return;
            // An empty camera keeps the screen cleared; the scene itself is drawn by the canvas below.
            var displayGo = new GameObject("PSXS Display Camera");
            displayGo.transform.SetParent(transform, false);
            var display = displayGo.AddComponent<Camera>();
            display.cullingMask = 0;
            display.clearFlags = CameraClearFlags.SolidColor;
            display.backgroundColor = Color.black;
            display.depth = (sceneCamera != null ? sceneCamera.depth : 0f) + 1f;

            var canvasGo = new GameObject("PSXS Screen");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            var imageGo = new GameObject("Image");
            imageGo.transform.SetParent(canvasGo.transform, false);
            _image = imageGo.AddComponent<RawImage>();
            // A copy, so the switches never modify the material asset.
            if (screenMaterial != null)
                _image.material = new Material(screenMaterial);
            _image.raycastTarget = false;
            Stretch(_image.rectTransform);

            var uiGo = new GameObject("PSXS Help");
            uiGo.transform.SetParent(transform, false);
            var ui = uiGo.AddComponent<Canvas>();
            ui.renderMode = RenderMode.ScreenSpaceOverlay;
            ui.sortingOrder = 100;
            _help = AddText(uiGo.transform, 18, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(980f, 120f));
            _name = AddText(uiGo.transform, 30, new Vector2(0f, 0f), new Vector2(16f, 60f), new Vector2(900f, 44f));
            ResizeTarget();
        }

        static Text AddText(Transform parent, int size, Vector2 anchor, Vector2 position, Vector2 box)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = new Color(0.92f, 0.9f, 0.84f);
            text.raycastTarget = false;
            go.AddComponent<Outline>().effectColor = Color.black;
            var rt = text.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = box;
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        void ResizeTarget()
        {
            if (sceneCamera == null || _image == null)
                return;
            int pixel = _psxScreen ? Mathf.Max(1, pixelSize) : 1;
            int w = Mathf.Max(1, Screen.width / pixel);
            int h = Mathf.Max(1, Screen.height / pixel);
            if (_target != null && _target.width == w && _target.height == h)
                return;
            if (_target != null)
            {
                sceneCamera.targetTexture = null;
                _target.Release();
                Destroy(_target);
            }
            _target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "PSXS Low Res" };
            sceneCamera.targetTexture = _target;
            _image.texture = _target;
        }

        void UpdateHelp()
        {
            if (_help == null || skies.Count == 0)
                return;
            int bank = Current / Bank;
            int banks = (skies.Count + Bank - 1) / Bank;
            int first = bank * Bank;
            int last = Mathf.Min(first + Bank, skies.Count) - 1;
            string anim = HasAnimation(Current) ? (Animated ? "on" : "off") : "-";
            _help.text = $"PSX Skyboxes - {skies.Count} skies\n" +
                         $"1-{last - first + 1}: sky {first + 1}-{last + 1} (bank {bank + 1}/{banks})   Tab: next bank   Left/Right: prev/next\n" +
                         $"Space: animation {anim}   V: next view   P: PS1 screen {(_psxScreen ? "on" : "off")}\n" +
                         "Right mouse: look   WASD / Q E: move   Shift: fast   F1: hide";
            _help.enabled = _helpVisible;
            _name.text = $"{Current + 1}. {skies[Current].name}{(Animated && HasAnimation(Current) ? "  (animated)" : "")}";
        }

        void Update()
        {
            ResizeTarget();
            if (skies.Count == 0)
                return;
            SkyTime += Time.deltaTime;
            Shader.SetGlobalVector(TimeOverrideId, new Vector4(SkyTime, 1f, 0f, 0f));
            var e = skies[Current];
            float flash = Animated && HasAnimation(Current) && e.flash > 0f ? SkyFlash(SkyTime, e.flashInterval) * e.flash * 0.5f : 0f;
            ApplyLight(flash);
            HandleKeys();
        }

        void HandleKeys()
        {
            for (int k = 0; k < Bank; k++)
            {
                if (!PSXSInput.Pressed(PSXSInput.Key.One + k))
                    continue;
                int i = Current / Bank * Bank + k;
                if (i < skies.Count)
                    SetSky(i, Animated);
            }
            if (PSXSInput.Pressed(PSXSInput.Key.Tab))
            {
                int banks = (skies.Count + Bank - 1) / Bank;
                SetSky((Current / Bank + 1) % banks * Bank, Animated);
            }
            if (PSXSInput.Pressed(PSXSInput.Key.Right)) SetSky(Current + 1, Animated);
            if (PSXSInput.Pressed(PSXSInput.Key.Left)) SetSky(Current - 1, Animated);
            if (PSXSInput.Pressed(PSXSInput.Key.Space)) SetSky(Current, !Animated);
            if (PSXSInput.Pressed(PSXSInput.Key.V)) ShowView(_view + 1);
            if (PSXSInput.Pressed(PSXSInput.Key.F1)) { _helpVisible = !_helpVisible; UpdateHelp(); }
            if (PSXSInput.Pressed(PSXSInput.Key.P))
            {
                _psxScreen = !_psxScreen;
                if (_image != null && _image.material != null)
                {
                    _image.material.SetFloat(DitherStrengthId, _psxScreen ? 1f : 0f);
                    _image.material.SetFloat(ColorDepthId, _psxScreen ? 32f : 256f);
                }
                ResizeTarget();
                UpdateHelp();
            }
        }

        /// <summary>Moves the scene camera to the view with the given index.</summary>
        public void ShowView(int index)
        {
            if (views.Count == 0 || sceneCamera == null)
                return;
            _view = (index % views.Count + views.Count) % views.Count;
            var fly = sceneCamera.GetComponent<PSXSFlyCamera>();
            if (fly != null)
                fly.LookFrom(views[_view].position, views[_view].target);
            else
                sceneCamera.transform.SetPositionAndRotation(views[_view].position,
                    Quaternion.LookRotation(views[_view].target - views[_view].position, Vector3.up));
        }
    }
}
