using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LeBaoSimulator
{
    [Serializable]
    public class TemperatureZoneCardUi
    {
        public Image CardBackground;
        public TMP_Text ZoneTitleText;
        public TMP_Text PvValueText;
        public TMP_Text SvValueText;
        public Button MinusButton;
        public Button PlusButton;
        public Slider SvSlider;
    }

    public class TemperatureConfigPanel : MonoBehaviour
    {
        public GameObject ModalRoot;
        public TMP_Text HeaderStatusText;
        public TemperatureZoneCardUi[] ZoneCards = new TemperatureZoneCardUi[12];
        public Button ApplyOptimalButton;
        public Button RaiseAllButton;
        public Button LowerAllButton;
        public Button CloseButton;

        public bool IsOpen { get; private set; }

        public event Action OnPanelClosed;

        private OvenThermalSystem ovenSystem;
        private IndustrialAudioManager audioManager;
        private int highlightedZoneIndex = -1;
        private bool suppressSliderEvents;
        private float refreshTimer;

        public void Initialize(OvenThermalSystem oven, IndustrialAudioManager audio)
        {
            ovenSystem = oven;
            audioManager = audio;
            BindControls();
            if (ModalRoot != null)
            {
                ModalRoot.SetActive(false);
            }

            IsOpen = false;
        }

        private void BindControls()
        {
            if (ZoneCards != null)
            {
                for (int i = 0; i < ZoneCards.Length && i < 12; i++)
                {
                    int zoneIdx = i;
                    TemperatureZoneCardUi card = ZoneCards[i];
                    if (card == null)
                    {
                        continue;
                    }

                    if (card.MinusButton != null)
                    {
                        card.MinusButton.onClick.RemoveAllListeners();
                        card.MinusButton.onClick.AddListener(() => AdjustSingleZone(zoneIdx, -1f));
                    }

                    if (card.PlusButton != null)
                    {
                        card.PlusButton.onClick.RemoveAllListeners();
                        card.PlusButton.onClick.AddListener(() => AdjustSingleZone(zoneIdx, 1f));
                    }

                    if (card.SvSlider != null)
                    {
                        card.SvSlider.minValue = 60f;
                        card.SvSlider.maxValue = 150f;
                        card.SvSlider.wholeNumbers = true;
                        card.SvSlider.onValueChanged.RemoveAllListeners();
                        card.SvSlider.onValueChanged.AddListener(val => OnZoneSliderChanged(zoneIdx, val));
                    }
                }
            }

            if (ApplyOptimalButton != null)
            {
                ApplyOptimalButton.onClick.RemoveAllListeners();
                ApplyOptimalButton.onClick.AddListener(ApplyOptimal105Profile);
            }

            if (RaiseAllButton != null)
            {
                RaiseAllButton.onClick.RemoveAllListeners();
                RaiseAllButton.onClick.AddListener(() => ShiftAllZones(5f));
            }

            if (LowerAllButton != null)
            {
                LowerAllButton.onClick.RemoveAllListeners();
                LowerAllButton.onClick.AddListener(() => ShiftAllZones(-5f));
            }

            if (CloseButton != null)
            {
                CloseButton.onClick.RemoveAllListeners();
                CloseButton.onClick.AddListener(Close);
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            refreshTimer += Time.deltaTime;
            if (refreshTimer >= 0.1f)
            {
                refreshTimer = 0f;
                RefreshCards();
            }
        }

        public void Open(int focusZoneIndex)
        {
            highlightedZoneIndex = focusZoneIndex;
            IsOpen = true;
            if (ModalRoot != null)
            {
                ModalRoot.SetActive(true);
            }

            RefreshCards();
            audioManager?.PlayClick();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (ModalRoot != null)
            {
                ModalRoot.SetActive(false);
            }

            audioManager?.PlayClick();
            OnPanelClosed?.Invoke();
        }

        private void AdjustSingleZone(int zoneIndex, float delta)
        {
            if (ovenSystem == null || zoneIndex < 0 || zoneIndex >= 12)
            {
                return;
            }

            PidZoneRuntime zone = ovenSystem.PidZones[zoneIndex];
            if (zone == null)
            {
                return;
            }

            ovenSystem.SetZoneSetValue(zoneIndex, zone.SetValue + delta);
            audioManager?.PlayClick();
            RefreshCards();
        }

        private void OnZoneSliderChanged(int zoneIndex, float newValue)
        {
            if (suppressSliderEvents || ovenSystem == null)
            {
                return;
            }

            ovenSystem.SetZoneSetValue(zoneIndex, newValue);
            RefreshCards();
        }

        private void ApplyOptimal105Profile()
        {
            if (ovenSystem == null)
            {
                return;
            }

            ovenSystem.SetAllZonesSetValue(105f);
            audioManager?.PlaySuccess();
            RefreshCards();
        }

        private void ShiftAllZones(float delta)
        {
            if (ovenSystem == null)
            {
                return;
            }

            ovenSystem.ShiftAllZonesSetValue(delta);
            audioManager?.PlayClick();
            RefreshCards();
        }

        private void RefreshCards()
        {
            if (ovenSystem == null || ZoneCards == null)
            {
                return;
            }

            if (HeaderStatusText != null)
            {
                string stateStr = ovenSystem.HeatersEnabled
                    ? (ovenSystem.IsThermallyStabilized() ? "<color=#44FF88>ESTABLE</color>" : "<color=#FFCC33>CALENTANDO</color>")
                    : "<color=#FF7766>CALEFACTORES APAGADOS (Perilla 1)</color>";
                HeaderStatusText.text = $"Promedio PV: <b>{ovenSystem.GetAveragePv():0.1} C</b>  |  Promedio SV: <b>{ovenSystem.GetAverageSv():0.1} C</b>  |  Estado: {stateStr}";
            }

            suppressSliderEvents = true;
            for (int i = 0; i < 12 && i < ZoneCards.Length; i++)
            {
                TemperatureZoneCardUi card = ZoneCards[i];
                PidZoneRuntime zone = ovenSystem.PidZones[i];
                if (card == null || zone == null)
                {
                    continue;
                }

                string section = i < 4 ? "Cuello" : (i < 8 ? "Cuerpo" : "Base");
                if (card.ZoneTitleText != null)
                {
                    card.ZoneTitleText.text = $"ZONA {zone.ZoneLetter} ({section})";
                }

                if (card.PvValueText != null)
                {
                    string pvColor = zone.ProcessValue > 125f
                        ? "#FF4444"
                        : (ovenSystem.HeatersEnabled && Mathf.Abs(zone.ProcessValue - zone.SetValue) <= 3.5f ? "#44FF88" : "#FFBB33");
                    card.PvValueText.text = $"PV: <color={pvColor}><b>{zone.ProcessValue:0.1} C</b></color>";
                }

                if (card.SvValueText != null)
                {
                    card.SvValueText.text = $"SV: <color=#55EEFF><b>{zone.SetValue:0.0} C</b></color>";
                }

                if (card.SvSlider != null)
                {
                    card.SvSlider.SetValueWithoutNotify(Mathf.Round(zone.SetValue));
                }

                if (card.CardBackground != null)
                {
                    card.CardBackground.color = i == highlightedZoneIndex
                        ? new Color(0.11f, 0.24f, 0.36f, 0.96f)
                        : new Color(0.08f, 0.12f, 0.19f, 0.94f);
                }
            }

            suppressSliderEvents = false;
        }

        public static TemperatureConfigPanel CreateRuntimeModal(Transform canvasTransform, TMP_FontAsset font)
        {
            GameObject modalBackdrop = CreatePanel(canvasTransform, "TemperatureConfigModal_Runtime", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.07f, 0.78f));
            TemperatureConfigPanel panelComp = modalBackdrop.AddComponent<TemperatureConfigPanel>();
            panelComp.ModalRoot = modalBackdrop;
            panelComp.ZoneCards = new TemperatureZoneCardUi[12];

            GameObject window = CreateBorderedPanel(
                modalBackdrop.transform,
                "TemperatureWindow",
                new Vector2(0.08f, 0.07f),
                new Vector2(0.92f, 0.93f),
                new Color(0.05f, 0.09f, 0.15f, 0.98f),
                new Color(0.24f, 0.82f, 0.98f, 0.90f));

            TMP_Text title = CreateText(window.transform, "TempModalTitle", font, 26f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.91f), new Vector2(0.97f, 0.98f), Color.white, true);
            title.text = "CONFIGURACION DE TEMPERATURAS DEL HORNO LEBAO (12 ZONAS PID)";

            panelComp.HeaderStatusText = CreateText(window.transform, "TempModalStatus", font, 19f, TextAlignmentOptions.Center, new Vector2(0.03f, 0.845f), new Vector2(0.97f, 0.91f), new Color(0.86f, 0.93f, 0.98f, 1f), false);

            GameObject gridHost = new GameObject("ZonesGrid");
            gridHost.transform.SetParent(window.transform, false);
            RectTransform gridRt = gridHost.AddComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.025f, 0.15f);
            gridRt.anchorMax = new Vector2(0.975f, 0.83f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    int idx = row * 4 + col;
                    float xMin = col * 0.25f + 0.008f;
                    float xMax = (col + 1) * 0.25f - 0.008f;
                    float yMax = 1f - row * 0.333f - 0.012f;
                    float yMin = 1f - (row + 1) * 0.333f + 0.012f;

                    GameObject cardObj = CreateBorderedPanel(
                        gridHost.transform,
                        $"ZoneCard_{(char)('A' + idx)}",
                        new Vector2(xMin, yMin),
                        new Vector2(xMax, yMax),
                        new Color(0.08f, 0.12f, 0.19f, 0.95f),
                        new Color(0.24f, 0.44f, 0.64f, 0.72f));

                    TemperatureZoneCardUi card = new TemperatureZoneCardUi
                    {
                        CardBackground = cardObj.GetComponent<Image>(),
                        ZoneTitleText = CreateText(cardObj.transform, "Title", font, 18f, TextAlignmentOptions.Center, new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.96f), new Color(1f, 0.86f, 0.34f, 1f), true),
                        PvValueText = CreateText(cardObj.transform, "PV", font, 18f, TextAlignmentOptions.Left, new Vector2(0.06f, 0.50f), new Vector2(0.52f, 0.74f), Color.white, true),
                        SvValueText = CreateText(cardObj.transform, "SV", font, 18f, TextAlignmentOptions.Right, new Vector2(0.48f, 0.50f), new Vector2(0.94f, 0.74f), Color.white, true),
                        MinusButton = CreateButton(cardObj.transform, "BtnMinus", "-", font, 24f, new Vector2(0.05f, 0.12f), new Vector2(0.21f, 0.44f), new Color(0.58f, 0.20f, 0.18f, 1f)),
                        PlusButton = CreateButton(cardObj.transform, "BtnPlus", "+", font, 24f, new Vector2(0.79f, 0.12f), new Vector2(0.95f, 0.44f), new Color(0.16f, 0.52f, 0.28f, 1f)),
                        SvSlider = CreateSlider(cardObj.transform, "SliderSV", new Vector2(0.24f, 0.18f), new Vector2(0.76f, 0.38f))
                    };

                    panelComp.ZoneCards[idx] = card;
                }
            }

            panelComp.ApplyOptimalButton = CreateButton(window.transform, "BtnOptimal105", "Aplicar perfil óptimo (105 C)", font, 18f, new Vector2(0.03f, 0.03f), new Vector2(0.32f, 0.125f), new Color(0.14f, 0.54f, 0.32f, 1f));
            panelComp.RaiseAllButton = CreateButton(window.transform, "BtnRaiseAll", "Subir todas +5 C", font, 18f, new Vector2(0.34f, 0.03f), new Vector2(0.53f, 0.125f), new Color(0.68f, 0.34f, 0.10f, 1f));
            panelComp.LowerAllButton = CreateButton(window.transform, "BtnLowerAll", "Bajar todas -5 C", font, 18f, new Vector2(0.55f, 0.03f), new Vector2(0.74f, 0.125f), new Color(0.18f, 0.40f, 0.66f, 1f));
            panelComp.CloseButton = CreateButton(window.transform, "BtnCloseTempModal", "CERRAR (ESC)", font, 20f, new Vector2(0.76f, 0.03f), new Vector2(0.97f, 0.125f), new Color(0.62f, 0.16f, 0.16f, 1f));

            modalBackdrop.SetActive(false);
            return panelComp;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return obj;
        }

        private static GameObject CreateBorderedPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color fill, Color border)
        {
            GameObject obj = CreatePanel(parent, name, aMin, aMax, fill);
            Outline o = obj.AddComponent<Outline>();
            o.effectColor = border;
            o.effectDistance = new Vector2(2f, -2f);
            return obj;
        }

        private static TMP_Text CreateText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Color col, bool bold)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                tmp.font = font;
            }

            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = col;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, TMP_FontAsset font, float size, Vector2 aMin, Vector2 aMax, Color bg)
        {
            GameObject obj = CreateBorderedPanel(parent, name, aMin, aMax, bg, new Color(1f, 1f, 1f, 0.35f));
            Button btn = obj.AddComponent<Button>();
            TMP_Text txt = CreateText(obj.transform, "Text", font, size, TextAlignmentOptions.Center, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), Color.white, true);
            txt.text = label;
            return btn;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            GameObject sliderObj = new GameObject(name);
            sliderObj.transform.SetParent(parent, false);
            RectTransform rt = sliderObj.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            CreatePanel(sliderObj.transform, "Background", new Vector2(0f, 0.25f), new Vector2(1f, 0.75f), new Color(0.18f, 0.24f, 0.34f, 1f));

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;
            GameObject fill = CreatePanel(fillArea.transform, "Fill", Vector2.zero, Vector2.one, new Color(0.22f, 0.78f, 0.96f, 1f));

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = Vector2.zero;
            haRt.offsetMax = Vector2.zero;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            Image handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 28f);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.targetGraphic = handleImg;
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = hRt;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 60f;
            slider.maxValue = 150f;
            slider.wholeNumbers = true;
            slider.value = 108f;
            return slider;
        }
    }
}
