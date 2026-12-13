using System;
using UnityEngine;

namespace LeBaoSimulator
{
    [Serializable]
    public class PreformThermalData
    {
        public float NeckTemp = 24f;
        public float BodyTemp = 24f;
        public float BaseTemp = 24f;
        public float UpperLowerSpread;
        public float HeatingProgress;
        public float InitialTempAtPickup;
        public float TransferElapsedSeconds;
        public float CoolingAsymmetry;
        public bool IsHot;
        public bool IsCrooked;
        public bool IsJammed;
        public bool IsBurned;
        public bool LoadedBeforeStabilized;
        public bool HandledWithoutGloves;

        public float AverageTemp => (NeckTemp + BodyTemp + BaseTemp) / 3f;
        public float MaxTemp => Mathf.Max(NeckTemp, Mathf.Max(BodyTemp, BaseTemp));
        public float MinTemp => Mathf.Min(NeckTemp, Mathf.Min(BodyTemp, BaseTemp));

        public PreformThermalData Clone()
        {
            return new PreformThermalData
            {
                NeckTemp = NeckTemp,
                BodyTemp = BodyTemp,
                BaseTemp = BaseTemp,
                UpperLowerSpread = UpperLowerSpread,
                HeatingProgress = HeatingProgress,
                InitialTempAtPickup = InitialTempAtPickup,
                TransferElapsedSeconds = TransferElapsedSeconds,
                CoolingAsymmetry = CoolingAsymmetry,
                IsHot = IsHot,
                IsCrooked = IsCrooked,
                IsJammed = IsJammed,
                IsBurned = IsBurned,
                LoadedBeforeStabilized = LoadedBeforeStabilized,
                HandledWithoutGloves = HandledWithoutGloves
            };
        }

        public void ResetToAmbient(float ambientTemp)
        {
            NeckTemp = ambientTemp;
            BodyTemp = ambientTemp;
            BaseTemp = ambientTemp;
            UpperLowerSpread = 0f;
            HeatingProgress = 0f;
            InitialTempAtPickup = ambientTemp;
            TransferElapsedSeconds = 0f;
            CoolingAsymmetry = 0f;
            IsHot = false;
            IsCrooked = false;
            IsJammed = false;
            IsBurned = false;
            LoadedBeforeStabilized = false;
            HandledWithoutGloves = false;
        }
    }

    [Serializable]
    public class BottleInspectionResult
    {
        public BottleDefectType DefectType;
        public bool IsApproved;
        public string Title;
        public string RootCause;
        public string CorrectiveAction;
        public int QualityPoints;
        public int TimePoints;
        public int SafetyDelta;
        public float NeckTemp;
        public float BodyTemp;
        public float BaseTemp;
        public float TransferSeconds;
        public float LowPressureMpa;
        public float HighPressureMpa;
        public float PidZoneSpread;
        public bool HandledWithoutGloves;
    }
}
