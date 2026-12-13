using System;

namespace LeBaoSimulator
{
    public enum SimulationMode
    {
        GuidedTutorial,
        FreeEvaluation
    }

    public enum TutorialStep
    {
        EquipPpe = 0,
        PneumaticCheck = 1,
        OvenPowerAndPid = 2,
        WaitThermalAndLoad = 3,
        ThermalTransfer = 4,
        BimanualCycle = 5,
        InspectAndClassify = 6
    }

    public enum BottleDefectType
    {
        Approved,
        Pearlescence,
        CrystallizationBlowout,
        UnevenThickness,
        TransferCoolingDeformation,
        InsufficientPressure,
        BurnedJam
    }

    public enum BlowCycleStage
    {
        Idle,
        MoldClosing,
        SealingAndStretching,
        PreBlow,
        HighPressureBlow,
        Exhaust,
        MoldOpening,
        CycleComplete,
        EmergencyStopped
    }

    public enum InteractableType
    {
        PidButton,
        PidPanel,
        OvenKnob,
        PreformSpindle,
        ColdPreformBin,
        MoldStation,
        BlowStartButton,
        EmergencyStopButton,
        Bf541Key,
        PressureGauge,
        PressureRegulator,
        ClassificationApprovedBin,
        ClassificationScrapBin,
        BlownBottle,
        PpeGloveStation
    }

    public enum HeldItemKind
    {
        None,
        ColdPreform,
        HotPreform,
        FinishedBottle
    }

    public enum HandSide
    {
        Left,
        Right
    }
}
