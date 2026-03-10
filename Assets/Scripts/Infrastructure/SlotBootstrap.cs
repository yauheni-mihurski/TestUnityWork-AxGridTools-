using AxGrid.Tools.Binders;
using Core.Configs;
using Core.Models;
using Core.Presenters;
using Core.Services;
using Core.UseCases;
using Core.Views;
using Core.Interfaces;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Core.Infrastructure
{
    [RequireComponent(typeof(SlotPresenter))]
    [RequireComponent(typeof(SlotButtonBridge))]
    public class SlotBootstrap : MonoBehaviour
    {
        [SerializeField] private float _itemHeight = 180f;
        [SerializeField] private int _symbolsPerReel = 6;
        [SerializeField] private Color[] _symbolColors = new Color[] { Color.red, Color.green, Color.blue, Color.yellow, Color.magenta, Color.cyan };
        [Tooltip("Спрайт для символов слота (fallback, если конфиг не задан или нет спрайта по индексу).")]
        [SerializeField] private Sprite _symbolSprite;

        [Inject] SlotSymbolsConfig _symbolsConfig;
        [Inject] IReelFactory _reelFactory;
        [Inject] ReelStopEffectPrefabProvider _reelStopEffectPrefabProvider;
        private Canvas _canvasRef;
        private static int s_effectLayer = -1;

        /// <summary>Слой для 3D-эффектов (CFXR и т.п.), чтобы рисовать их поверх UI. Создай слой "Effects" в Tags & Layers.</summary>
        private static int GetOrCreateEffectLayer()
        {
            if (s_effectLayer >= 0) return s_effectLayer;
            s_effectLayer = LayerMask.NameToLayer("Effects");
            return s_effectLayer;
        }

        void Awake()
        {
            _canvasRef = FindFirstObjectByType<Canvas>();
            if (_canvasRef == null) return;

            SetupCanvasAndEffectCamera();

            var canvasRt = _canvasRef.GetComponent<RectTransform>();
            if (canvasRt != null && canvasRt.localScale == Vector3.zero)
                canvasRt.localScale = Vector3.one;

            var scaler = _canvasRef.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(800, 600);
                scaler.matchWidthOrHeight = 0.5f;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            }

            if (_symbolSprite == null)
            {
                _symbolSprite = Resources.Load<Sprite>("TASK3/Sprites/clipboard_image_9ba75a36becedfd631e625f8953ac07f");
                if (_symbolSprite == null)
                {
                    var tex = Resources.Load<Texture2D>("TASK3/Sprites/clipboard_image_9ba75a36becedfd631e625f8953ac07f");
                    if (tex != null)
                        _symbolSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
            }
        }

        /// <summary>Переводит канву в Screen Space - Camera и создаёт камеру для слоя эффектов, чтобы 3D-эффекты (CFXR) рисовались поверх UI.</summary>
        private void SetupCanvasAndEffectCamera()
        {
            int effectLayer = GetOrCreateEffectLayer();
            if (effectLayer < 0) return;

            var mainCam = Camera.main;
            if (mainCam == null) return;

            var canvas = _canvasRef;
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCam;
                canvas.planeDistance = 100f;
            }

            if (mainCam.GetComponentInChildren<EffectsOverlayCamera>() != null)
                return;

            var effectsCamGo = new GameObject("EffectsOverlayCamera");
            effectsCamGo.transform.SetParent(mainCam.transform, false);
            effectsCamGo.transform.localPosition = Vector3.zero;
            effectsCamGo.transform.localRotation = Quaternion.identity;
            effectsCamGo.transform.localScale = Vector3.one;
            var effectsCam = effectsCamGo.AddComponent<Camera>();
            effectsCam.CopyFrom(mainCam);
            effectsCam.depth = mainCam.depth + 1f;
            effectsCam.clearFlags = CameraClearFlags.Depth;
            effectsCam.cullingMask = 1 << effectLayer;
            effectsCamGo.AddComponent<EffectsOverlayCamera>();

            mainCam.cullingMask &= ~(1 << effectLayer);
        }

        void Start()
        {
            if (_canvasRef == null) return;

            var slotPresenter = GetComponent<SlotPresenter>() as ISlotPresenter;
            var rt = GetComponent<RectTransform>();
            if (rt == null) rt = gameObject.AddComponent<RectTransform>();

            rt.SetParent(_canvasRef.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one;

            var reelsContainer = new GameObject("ReelsContainer");
            var reelsRect = reelsContainer.AddComponent<RectTransform>();
            reelsRect.SetParent(rt, false);
            reelsRect.anchorMin = new Vector2(0f, 0.5f);
            reelsRect.anchorMax = new Vector2(1f, 0.5f);
            reelsRect.sizeDelta = new Vector2(0f, 700f);
            reelsRect.anchoredPosition = Vector2.zero;

            var reelsImage = reelsContainer.AddComponent<UnityEngine.UI.Image>();
            reelsImage.sprite = _symbolsConfig != null ? _symbolsConfig.BackgroundImage : null;
            reelsImage.color = _symbolsConfig != null ? _symbolsConfig.BackgroundImageColor : Color.white;
            reelsImage.raycastTarget = false;

            var hlg = reelsContainer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var reelPresenters = new ISlotReelPresenter[3];
            for (int r = 0; r < 3; r++)
            {
                var (reelGo, presenter) = CreateReel(r, reelsRect, 100f);
                reelPresenters[r] = presenter;
            }
            slotPresenter?.SetReels(reelPresenters);

            var buttonsGo = new GameObject("Buttons");
            var buttonsRect = buttonsGo.AddComponent<RectTransform>();
            buttonsRect.SetParent(rt, false);
            buttonsRect.anchorMin = new Vector2(0.5f, 0.15f);
            buttonsRect.anchorMax = new Vector2(0.5f, 0.15f);
            buttonsRect.sizeDelta = new Vector2(400f, 80f);
            buttonsRect.anchoredPosition = Vector2.zero;

            var btnHg = buttonsGo.AddComponent<HorizontalLayoutGroup>();
            btnHg.spacing = 40f;
            btnHg.childAlignment = TextAnchor.MiddleCenter;
            btnHg.childControlWidth = true;
            btnHg.childControlHeight = true;

            var startBtn = CreateButton("Start", buttonsRect);
            var stopBtn = CreateButton("Stop", buttonsRect);

            ConfigureButton(startBtn, "Start");
            ConfigureButton(stopBtn, "Stop");

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private void LateUpdate()
        {
            if (_canvasRef == null) return;
            var canvasRt = _canvasRef.GetComponent<RectTransform>();
            if (canvasRt != null && canvasRt.localScale == Vector3.zero)
                canvasRt.localScale = Vector3.one;
            _canvasRef = null;
        }

        private (GameObject go, ISlotReelPresenter presenter) CreateReel(int index, Transform parent, float preciseStopSpeedThreshold)
        {
            var reelGo = new GameObject($"Reel_{index}");
            var reelRect = reelGo.AddComponent<RectTransform>();
            reelRect.SetParent(parent, false);
            reelRect.sizeDelta = new Vector2(_itemHeight * 0.9f, _itemHeight * 3f);

            var layout = reelGo.AddComponent<LayoutElement>();
            layout.preferredWidth = _itemHeight * 0.9f;
            layout.preferredHeight = _itemHeight * 3f;
            layout.flexibleWidth = 0f;
            layout.flexibleHeight = 0f;

            var centerWindowGo = new GameObject("CenterMask");
            var centerWindowRect = centerWindowGo.AddComponent<RectTransform>();
            centerWindowRect.SetParent(reelRect, false);
            centerWindowRect.anchorMin = new Vector2(0.5f, 0.5f);
            centerWindowRect.anchorMax = new Vector2(0.5f, 0.5f);
            centerWindowRect.pivot = new Vector2(0.5f, 1f);
            centerWindowRect.sizeDelta = new Vector2(_itemHeight * 0.9f, _itemHeight);
            centerWindowRect.anchoredPosition = new Vector2(0f, _itemHeight * 0.5f);
            var rectMask = centerWindowGo.AddComponent<RectMask2D>();
            rectMask.softness = new Vector2Int(0, 50);

            var effectAnchorGo = new GameObject("ReelEffectAnchor");
            var effectAnchorRect = effectAnchorGo.AddComponent<RectTransform>();
            effectAnchorRect.SetParent(reelRect, false);
            effectAnchorRect.anchorMin = new Vector2(0.5f, 0.5f);
            effectAnchorRect.anchorMax = new Vector2(0.5f, 0.5f);
            effectAnchorRect.pivot = new Vector2(0.5f, 0.5f);
            effectAnchorRect.sizeDelta = Vector2.zero;
            effectAnchorRect.anchoredPosition = new Vector2(0f, _itemHeight * 0.5f);
            effectAnchorRect.localScale = Vector3.one;

            var contentGo = new GameObject("Content");
            var contentRect = contentGo.AddComponent<RectTransform>();
            contentRect.SetParent(centerWindowRect, false);
            contentRect.anchorMin = new Vector2(0.5f, 1f);
            contentRect.anchorMax = new Vector2(0.5f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(_itemHeight * 0.85f, _itemHeight * _symbolsPerReel);
            contentRect.anchoredPosition = Vector2.zero;

            int[] symbolIndices = GetShuffledSymbolIndices(_symbolsPerReel);
            var availableSprites = _symbolsConfig != null ? _symbolsConfig.GetAvailableSprites() : null;
            bool useMultipleSprites = availableSprites != null && availableSprites.Count > 1;
            Color symbolColor = _symbolsConfig != null ? _symbolsConfig.BackgroundImageColor : Color.white;

            for (int i = 0; i < _symbolsPerReel; i++)
            {
                var imgGo = new GameObject($"Symbol_{i}");
                var imgRect = imgGo.AddComponent<RectTransform>();
                imgRect.SetParent(contentRect, false);
                imgRect.anchorMin = new Vector2(0.5f, 1f);
                imgRect.anchorMax = new Vector2(0.5f, 1f);
                imgRect.pivot = new Vector2(0.5f, 1f);
                imgRect.sizeDelta = new Vector2(_itemHeight * 0.85f, _itemHeight - 4f);
                imgRect.anchoredPosition = new Vector2(0f, -i * _itemHeight);
                var img = imgGo.AddComponent<Image>();
                Sprite sprite = null;
                if (useMultipleSprites)
                    sprite = availableSprites[symbolIndices[i] % availableSprites.Count];
                if (sprite == null)
                    sprite = _symbolsConfig != null ? _symbolsConfig.GetSprite(symbolIndices[i]) : null;
                if (sprite == null) sprite = _symbolSprite;
                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.color = symbolColor;
                }
                else
                {
                    img.color = _symbolColors[i % _symbolColors.Length];
                }
            }

            var reelView = reelGo.AddComponent<SlotReelView>();
            reelView.SetMaskAndContent(centerWindowRect, contentRect, _itemHeight);

            var (model, useCase) = _reelFactory.Create(index, _itemHeight, reelView.SymbolCount, preciseStopSpeedThreshold);

            var presenter = reelGo.AddComponent<SlotReelPresenter>();
            presenter.Initialize(reelView, model, useCase);

            var stopEffect = CreateReelStopEffect(reelRect, centerWindowRect);
            if (stopEffect != null)
                presenter.SetStopEffect(stopEffect);

            var reelEffectPrefab = _symbolsConfig != null ? _symbolsConfig.ReelEffectPrefab : null;
            if (reelEffectPrefab != null)
            {
                var effectInstance = Instantiate(reelEffectPrefab, effectAnchorRect, false);
                effectInstance.name = reelEffectPrefab.name;
                var scale = _symbolsConfig != null ? _symbolsConfig.ReelEffectScale : new Vector3(100f, 300f, 1f);
                var position = _symbolsConfig != null ? _symbolsConfig.ReelEffectPosition : new Vector3(0f, -100f, 0f);
                var effectRect = effectInstance.GetComponent<RectTransform>();
                if (effectRect != null)
                {
                    effectRect.anchorMin = new Vector2(0.5f, 0.5f);
                    effectRect.anchorMax = new Vector2(0.5f, 0.5f);
                    effectRect.pivot = new Vector2(0.5f, 0.5f);
                    effectRect.anchoredPosition = new Vector2(position.x, position.y);
                    effectRect.sizeDelta = Vector2.zero;
                    effectRect.localScale = scale;
                }
                else
                {
                    effectInstance.transform.localPosition = position;
                    effectInstance.transform.localScale = scale;
                }

                effectInstance.SetActive(false);

                int effectLayer = GetOrCreateEffectLayer();
                if (effectLayer >= 0)
                    SetLayerRecursively(effectInstance.transform, effectLayer);

                presenter.SetReelEffect(effectInstance);
            }

            return (reelGo, presenter);
        }

        /// <summary>
        /// Creates a rectangular ripple particle effect sized like the reel's visible symbol area. Uses prefab from scope if assigned, else code-generated.
        /// </summary>
        private ParticleSystem CreateReelStopEffect(RectTransform reelRoot, RectTransform symbolArea)
        {
            int effectLayer = GetOrCreateEffectLayer();
            var prefab = _reelStopEffectPrefabProvider?.Prefab;
            if (prefab != null)
            {
                var effectGo = Instantiate(prefab, reelRoot, false);
                effectGo.name = "ReelStopEffect";
                var effectRect = effectGo.GetComponent<RectTransform>();
                if (effectRect == null)
                    effectRect = effectGo.AddComponent<RectTransform>();
                effectRect.anchorMin = new Vector2(0.5f, 0.5f);
                effectRect.anchorMax = new Vector2(0.5f, 0.5f);
                effectRect.pivot = new Vector2(0.5f, 0.5f);
                effectRect.sizeDelta = symbolArea.sizeDelta;
                effectRect.anchoredPosition = Vector2.zero;
                effectRect.localScale = new Vector3(100f, 100f, 100f);

                if (effectLayer >= 0)
                    SetLayerRecursively(effectGo.transform, effectLayer);

                var ps = effectGo.GetComponentInChildren<ParticleSystem>();
                if (ps != null)
                    return ps;
                ps = effectGo.GetComponent<ParticleSystem>();
                return ps;
            }

            var go = new GameObject("ReelStopEffect");
            go.transform.SetParent(reelRoot, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = symbolArea.sizeDelta;
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(100f, 100f, 100f);

            var particleSystem = go.AddComponent<ParticleSystem>();
            var main = particleSystem.main;
            main.loop = false;
            main.playOnAwake = false;
            float symbolH = symbolArea.sizeDelta.y;
            main.startLifetime = 0.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(symbolH * 0.15f, symbolH * 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(symbolH * 0.25f, symbolH * 0.55f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            var emission = particleSystem.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24, 32) });

            var shape = particleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1f, 1f, 1f);

            var colorOverLifetime = particleSystem.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.9f, 1f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            AssignParticleMaterial(go);

            if (effectLayer >= 0)
                SetLayerRecursively(go.transform, effectLayer);

            return particleSystem;
        }

        /// <summary>
        /// Assigns a valid material to the ParticleSystemRenderer so particles are not pink (missing shader).
        /// </summary>
        private static void SetLayerRecursively(Transform root, int layer)
        {
            if (root == null) return;
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
                SetLayerRecursively(root.GetChild(i), layer);
        }

        private static void AssignParticleMaterial(GameObject particleGo)
        {
            var renderer = particleGo.GetComponent<ParticleSystemRenderer>();
            if (renderer == null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Legacy Shaders/Particles/Additive")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Color");
            if (shader != null)
            {
                renderer.material = new Material(shader);
                if (shader.name.Contains("Additive") || shader.name.Contains("Particles"))
                    renderer.material.SetColor("_Color", Color.white);
            }
        }

        private static int[] GetShuffledSymbolIndices(int count)
        {
            var indices = new int[count];
            for (int i = 0; i < count; i++)
                indices[i] = i;
            for (int i = count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }
            return indices;
        }

        private static Sprite s_roundedButtonSprite;

        private static Sprite GetRoundedButtonSprite()
        {
            if (s_roundedButtonSprite != null) return s_roundedButtonSprite;
            const int w = 64;
            const int h = 64;
            const int r = 12;
            var tex = new Texture2D(w, h);
            var fill = Color.white;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int dx = x < r ? r - x : (x >= w - r ? x - (w - 1 - r) : 0);
                int dy = y < r ? r - y : (y >= h - r ? y - (h - 1 - r) : 0);
                bool inside = (dx == 0 && dy == 0) || (dx * dx + dy * dy <= r * r);
                tex.SetPixel(x, y, inside ? fill : Color.clear);
            }
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            s_roundedButtonSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return s_roundedButtonSprite;
        }

        private GameObject CreateButton(string label, Transform parent)
        {
            var go = new GameObject(label + "Button");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(160f, 60f);

            var img = go.AddComponent<Image>();
            img.sprite = GetRoundedButtonSprite();
            img.type = Image.Type.Sliced;
            img.color = label == "Start" ? new Color(0.2f, 0.7f, 0.3f) : new Color(0.8f, 0.2f, 0.2f);

            var btn = go.AddComponent<Button>();

            var textGo = new GameObject("Text");
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.SetParent(rt, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 28;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;

            return go;
        }

        private void ConfigureButton(GameObject go, string buttonName)
        {
            var bind = go.AddComponent<UIButtonDataBind>();
            bind.buttonName = buttonName;
            bind.enableField = $"Btn{buttonName}Enable";
            bind.defaultEnable = buttonName == "Start";
        }
    }
}
