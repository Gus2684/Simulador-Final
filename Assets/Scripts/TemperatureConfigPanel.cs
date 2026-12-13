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
    }
}
