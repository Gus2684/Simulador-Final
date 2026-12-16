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
        InspectAndClassify = 6,
        FaultLowPressure = 7,
        FaultPidSpread = 8,
        FaultPidOverheat = 9,
        FaultUnderheatPearlescence = 10,
        FaultOvenJam = 11,
        FaultTransferAndHumanErrors = 12
    }

    public enum ActiveFaultKind
    {
        LowPressure,
        EmergencyStop,
        Bf541ManualMode,
        PidOverheat,
        PidUnderheat,
        PidSpread,
        OvenJam,
        OvenHeatersOff,
        OvenConveyorOff,
        MissingGloves,
        TransferDelay,
        NeckOverheat,
        BaseScorch
    }

    public enum BottleDefectType
    {
        Approved,
        Pearlescence,
        CrystallizationBlowout,
        UnevenThickness,
        TransferCoolingDeformation,
        InsufficientPressure,
        BurnedJam,
        NeckSpoutDeformation,
        ScorchedBase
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
        PidButton = 0,
        OvenKnob = 1,
        PreformSpindle = 2,
        ColdPreformBin = 3,
        MoldStation = 4,
        BlowStartButton = 5,
        EmergencyStopButton = 6,
        Bf541Key = 7,
        PressureGauge = 8,
        PressureRegulator = 9,
        ClassificationApprovedBin = 10,
        ClassificationScrapBin = 11,
        BlownBottle = 12,
        PidPanel = 13,
        PpeGloveStation = 14,
        CooledPreformBin = 15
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
