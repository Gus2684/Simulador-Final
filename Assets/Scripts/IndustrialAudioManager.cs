using UnityEngine;

namespace LeBaoSimulator
{
    public class IndustrialAudioManager : MonoBehaviour
    {
        public Transform OvenAudioOrigin;
        public Transform BlowMolderAudioOrigin;

        [Range(0f, 1f)] public float MasterVolume = 0.85f;
        [Range(0f, 1f)] public float AmbientCompressorVolume = 0.32f;
        [Range(0f, 1f)] public float OvenHumMaxVolume = 0.36f;
        [Range(0f, 1f)] public float SfxVolume = 0.78f;

        public bool IsMuted { get; private set; }

        private AudioSource ambientCompressorSource;
        private AudioSource ovenHumSource;
        private AudioSource blowMolderSpatialSource;
        private AudioSource uiAndFeedbackSource;

        private AudioClip compressorLoopClip;
        private AudioClip ovenHumLoopClip;
        private AudioClip buttonClickClip;
        private AudioClip rotarySwitchClip;
        private AudioClip moldImpactClip;
        private AudioClip stretchActuatorClip;
        private AudioClip preBlowClip;
        private AudioClip highPressureBlowClip;
        private AudioClip exhaustDumpClip;
        private AudioClip blowoutBurstClip;
        private AudioClip safetyAlertClip;
        private AudioClip successChimeClip;
        private AudioClip handExtendClip;

        private float targetOvenHumFactor;
        private float currentOvenHumFactor;

        private void Awake()
        {
            BuildProceduralClips();
            SetupAudioSources();
        }

        private void Start()
        {
            if (ambientCompressorSource != null && compressorLoopClip != null)
            {
                ambientCompressorSource.clip = compressorLoopClip;
                ambientCompressorSource.Play();
            }

            if (ovenHumSource != null && ovenHumLoopClip != null)
            {
                ovenHumSource.clip = ovenHumLoopClip;
                ovenHumSource.Play();
            }

            ApplyVolumeState();
        }

        private void Update()
        {
            currentOvenHumFactor = Mathf.Lerp(currentOvenHumFactor, targetOvenHumFactor, Time.deltaTime * 3.5f);
            if (ovenHumSource != null)
            {
                ovenHumSource.volume = IsMuted ? 0f : currentOvenHumFactor * OvenHumMaxVolume * MasterVolume;
            }
        }

        public void SetOvenThermalActivity(bool heatersOn, float averageTemperature)
        {
            if (!heatersOn)
            {
                targetOvenHumFactor = Mathf.Clamp01((averageTemperature - 45f) / 90f) * 0.25f;
                return;
            }

            float heatRatio = Mathf.Clamp01((averageTemperature - 24f) / 90f);
            targetOvenHumFactor = 0.45f + heatRatio * 0.55f;
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            ApplyVolumeState();
        }

        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            ApplyVolumeState();
        }

        public void PlayClick()
        {
            PlayUiOneShot(buttonClickClip, 0.52f);
        }

        public void PlaySwitch()
        {
            PlayUiOneShot(rotarySwitchClip, 0.65f);
        }

        public void PlayHandExtend()
        {
            PlayUiOneShot(handExtendClip, 0.32f);
        }

        public void PlayMoldClose()
        {
            PlayBlowMolderOneShot(moldImpactClip, 0.85f);
        }

        public void PlayMoldOpen()
        {
            PlayBlowMolderOneShot(moldImpactClip, 0.72f);
        }

        public void PlayStretchActuator()
        {
            PlayBlowMolderOneShot(stretchActuatorClip, 0.58f);
        }

        public void PlayPreBlow()
        {
            PlayBlowMolderOneShot(preBlowClip, 0.72f);
        }

        public void PlayHighBlow()
        {
            PlayBlowMolderOneShot(highPressureBlowClip, 0.95f);
        }

        public void PlayExhaust()
        {
            PlayBlowMolderOneShot(exhaustDumpClip, 0.88f);
        }

        public void PlayBlowout()
        {
            PlayBlowMolderOneShot(blowoutBurstClip, 1.0f);
            PlayUiOneShot(safetyAlertClip, 0.65f);
        }

        public void PlayAlarm()
        {
            PlayUiOneShot(safetyAlertClip, 0.76f);
        }

        public void PlaySuccess()
        {
            PlayUiOneShot(successChimeClip, 0.68f);
        }

        private void SetupAudioSources()
        {
            ambientCompressorSource = gameObject.AddComponent<AudioSource>();
            ambientCompressorSource.playOnAwake = false;
            ambientCompressorSource.loop = true;
            ambientCompressorSource.spatialBlend = 0f;

            uiAndFeedbackSource = gameObject.AddComponent<AudioSource>();
            uiAndFeedbackSource.playOnAwake = false;
            uiAndFeedbackSource.spatialBlend = 0f;

            GameObject ovenHost = new GameObject("OvenSpatialAudio");
            if (OvenAudioOrigin != null)
            {
                ovenHost.transform.SetParent(OvenAudioOrigin, false);
                ovenHost.transform.localPosition = Vector3.zero;
            }
            else
            {
                ovenHost.transform.SetParent(transform, false);
                ovenHost.transform.position = new Vector3(-0.55f, 1.0f, 0f);
            }

            ovenHumSource = ovenHost.AddComponent<AudioSource>();
            ovenHumSource.playOnAwake = false;
            ovenHumSource.loop = true;
            ovenHumSource.spatialBlend = 1f;
            ovenHumSource.rolloffMode = AudioRolloffMode.Logarithmic;
            ovenHumSource.minDistance = 1.2f;
            ovenHumSource.maxDistance = 9.0f;

            GameObject blowHost = new GameObject("BlowMolderSpatialAudio");
            if (BlowMolderAudioOrigin != null)
            {
                blowHost.transform.SetParent(BlowMolderAudioOrigin, false);
                blowHost.transform.localPosition = Vector3.zero;
            }
            else
            {
                blowHost.transform.SetParent(transform, false);
                blowHost.transform.position = new Vector3(0.8f, 1.0f, 0.25f);
            }

            blowMolderSpatialSource = blowHost.AddComponent<AudioSource>();
            blowMolderSpatialSource.playOnAwake = false;
            blowMolderSpatialSource.spatialBlend = 0.85f;
            blowMolderSpatialSource.rolloffMode = AudioRolloffMode.Logarithmic;
            blowMolderSpatialSource.minDistance = 1.6f;
            blowMolderSpatialSource.maxDistance = 12.0f;
        }

        private void ApplyVolumeState()
        {
            if (ambientCompressorSource != null)
            {
                ambientCompressorSource.volume = IsMuted ? 0f : AmbientCompressorVolume * MasterVolume;
            }

            if (ovenHumSource != null)
            {
                ovenHumSource.volume = IsMuted ? 0f : currentOvenHumFactor * OvenHumMaxVolume * MasterVolume;
            }

            if (uiAndFeedbackSource != null)
            {
                uiAndFeedbackSource.volume = IsMuted ? 0f : SfxVolume * MasterVolume;
            }

            if (blowMolderSpatialSource != null)
            {
                blowMolderSpatialSource.volume = IsMuted ? 0f : SfxVolume * MasterVolume;
            }
        }

        private void PlayUiOneShot(AudioClip clip, float scale)
        {
            if (IsMuted || uiAndFeedbackSource == null || clip == null)
            {
                return;
            }

            uiAndFeedbackSource.PlayOneShot(clip, scale * SfxVolume * MasterVolume);
        }

        private void PlayBlowMolderOneShot(AudioClip clip, float scale)
        {
            if (IsMuted || blowMolderSpatialSource == null || clip == null)
            {
                return;
            }

            blowMolderSpatialSource.PlayOneShot(clip, scale * SfxVolume * MasterVolume);
        }

        private void BuildProceduralClips()
        {
            compressorLoopClip = CreateCompressorAmbientLoop(4.0f);
            ovenHumLoopClip = CreateOvenThermalHumLoop(2.0f);
            buttonClickClip = CreateToneSweep("ButtonClick", 0.045f, 1280f, 840f, 0.36f);
            rotarySwitchClip = CreateToneSweep("RotarySwitch", 0.085f, 440f, 220f, 0.48f);
            handExtendClip = CreateFilteredNoise("HandExtend", 0.14f, 0.24f, 0.35f, 0.15f);
            moldImpactClip = CreateMechanicalImpact("MoldImpact", 0.48f);
            stretchActuatorClip = CreateFilteredNoise("StretchActuator", 0.55f, 0.36f, 0.48f, 0.25f);
            preBlowClip = CreateFilteredNoise("PreBlow", 0.85f, 0.48f, 0.62f, 0.12f);
            highPressureBlowClip = CreateHighPressureBlast("HighPressureBlow", 1.35f);
            exhaustDumpClip = CreateExhaustDump("ExhaustDump", 0.92f);
            blowoutBurstClip = CreateBlowoutBurst("BlowoutBurst", 0.90f);
            safetyAlertClip = CreateSafetyAlert("SafetyAlert", 0.46f);
            successChimeClip = CreateSuccessChime("SuccessChime", 0.48f);
        }

        private AudioClip CreateCompressorAmbientLoop(float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(104729);
            float lp1 = 0f;
            float lp2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float pulse = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 3.0f * t);
                float piston = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 6.0f * t);
                float lowHum = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.46f
                    + Mathf.Sin(2f * Mathf.PI * 104f * t) * 0.24f
                    + Mathf.Sin(2f * Mathf.PI * 156f * t) * 0.11f;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, white, 0.08f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.12f);
                float airNoise = lp2 * 0.34f;

                data[i] = Mathf.Clamp((lowHum * pulse * piston + airNoise) * 0.55f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("IndustrialCompressorLoop", count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateOvenThermalHumLoop(float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(55109);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float buzz = Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.38f
                    + Mathf.Sin(2f * Mathf.PI * 200f * t) * 0.18f
                    + Mathf.Sin(2f * Mathf.PI * 300f * t) * 0.08f;
                float shimmer = 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * 1.5f * t);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.15f);
                data[i] = Mathf.Clamp((buzz * shimmer + lp * 0.14f) * 0.5f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("OvenThermalHumLoop", count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateToneSweep(string clipName, float duration, float fStart, float fEnd, float amplitude)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float freq = Mathf.Lerp(fStart, fEnd, p);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = (1f - p) * (1f - p);
                data[i] = Mathf.Sin(phase) * env * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateMechanicalImpact(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(7731);
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float t = (float)i / sampleRate;
                float servo = Mathf.Sin(2f * Mathf.PI * 92f * t) * Mathf.Sin(p * Mathf.PI) * 0.28f;
                float impactPhase = Mathf.Clamp01((p - 0.62f) / 0.38f);
                float thump = 0f;
                if (p >= 0.62f)
                {
                    float env = Mathf.Exp(-impactPhase * 11f);
                    float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                    lp = Mathf.Lerp(lp, white, 0.35f);
                    float metal = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(160f, 54f, impactPhase) * t);
                    thump = (metal * 0.72f + lp * 0.45f) * env * 0.85f;
                }

                data[i] = Mathf.Clamp(servo + thump, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateFilteredNoise(string clipName, float duration, float amplitude, float brightness, float attackRatio)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(clipName.GetHashCode());
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float attack = attackRatio > 0.001f ? Mathf.Clamp01(p / attackRatio) : 1f;
                float decay = 1f - p * 0.65f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float filtered = Mathf.Lerp(prev, white, brightness);
                prev = filtered;
                data[i] = filtered * attack * decay * amplitude;
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateHighPressureBlast(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(90817);
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(p * 14f) * Mathf.Lerp(1f, 0.68f, p);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hiss = white - prev * 0.42f;
                prev = white;
                float whistle = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(1450f, 1850f, p) * t) * 0.14f;
                data[i] = Mathf.Clamp((hiss * 0.68f + whistle) * env * 0.72f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateExhaustDump(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(44219);
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float env = Mathf.Clamp01(p * 26f) * Mathf.Exp(-p * 3.4f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = white - prev * 0.58f;
                prev = white;
                data[i] = Mathf.Clamp(hp * env * 0.85f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateBlowoutBurst(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];
            System.Random rng = new System.Random(918273);

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float t = (float)i / sampleRate;
                float burstEnv = Mathf.Exp(-p * 6.0f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(165f, 34f, p) * t);
                data[i] = Mathf.Clamp((noise * 0.78f + boom * 0.72f) * burstEnv, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSafetyAlert(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float t = (float)i / sampleRate;
                float gate = (p < 0.40f || (p > 0.54f && p < 0.94f)) ? 1f : 0f;
                float freq = p < 0.5f ? 920f : 680f;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * gate * 0.48f;
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip CreateSuccessChime(string clipName, float duration)
        {
            int sampleRate = 22050;
            int count = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float p = (float)i / count;
                float t = (float)i / sampleRate;
                float freq = p < 0.42f ? 587.33f : 880f;
                float env = 1f - p * 0.65f;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.42f;
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
