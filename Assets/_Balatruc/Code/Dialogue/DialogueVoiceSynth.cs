using System.Collections.Generic;
using Balatruc.Core.Dialogue;
using Balatruc.Run;
using UnityEngine;

namespace Balatruc.Dialogue
{
    /// <summary>
    /// Generador ligero de sonidos vocales estilizados ("blips" tipo Animal Crossing / Paper Mario)
    /// y timbres de UI en memoria. No requiere WAV externos y respeta los volúmenes de GameplaySettings.
    /// </summary>
    public sealed class DialogueVoiceSynth : MonoBehaviour
    {
        private const int SampleRate = 22050;

        private static DialogueVoiceSynth instance;
        private static readonly Dictionary<DialogueVoiceStyle, AudioClip> VoiceClips = new Dictionary<DialogueVoiceStyle, AudioClip>();
        private static AudioClip selectClip;
        private static AudioClip confirmClip;
        private static AudioClip rewardClip;
        private static AudioClip deniedClip;

        private AudioSource source;
        private float lastBlipTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            VoiceClips.Clear();
            selectClip = null;
            confirmClip = null;
            rewardClip = null;
            deniedClip = null;
        }

        private static DialogueVoiceSynth Ensure()
        {
            if (instance != null) return instance;
            var go = new GameObject("DialogueVoiceSynth");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DialogueVoiceSynth>();
            instance.source = go.AddComponent<AudioSource>();
            instance.source.playOnAwake = false;
            instance.source.spatialBlend = 0f;
            return instance;
        }

        private static float EffectiveVolume(float gain) =>
            Mathf.Clamp01(GameplaySettings.MasterVolume * GameplaySettings.SfxVolume * gain);

        public static void PlayVoiceBlip(DialogueVoiceStyle style, float basePitch, char letter, DialogueEmotion emotion)
        {
            var synth = Ensure();
            float now = Time.unscaledTime;
            float minGap = style == DialogueVoiceStyle.Dog ? 0.095f : 0.048f;
            if (now - synth.lastBlipTime < minGap) return;
            synth.lastBlipTime = now;

            float vol = EffectiveVolume(style == DialogueVoiceStyle.Narrator ? 0.16f : 0.24f);
            if (vol <= 0.001f) return;

            var clip = GetOrCreateVoiceClip(style);
            float emotionShift = emotion switch
            {
                DialogueEmotion.Happy => 1.08f,
                DialogueEmotion.Surprised => 1.15f,
                DialogueEmotion.Confident => 0.96f,
                DialogueEmotion.Worried => 0.91f,
                DialogueEmotion.Defeated => 0.85f,
                DialogueEmotion.Curious => 1.05f,
                _ => 1f
            };
            float letterJitter = 0.94f + ((letter * 17) % 13) * 0.01f;
            synth.source.pitch = Mathf.Clamp(basePitch * emotionShift * letterJitter, 0.55f, 1.95f);
            synth.source.PlayOneShot(clip, vol);
        }

        public static void PlaySelect()
        {
            var synth = Ensure();
            float vol = EffectiveVolume(0.22f);
            if (vol <= 0.001f) return;
            if (selectClip == null) selectClip = BuildToneClip("Dlg_Select", 520f, 640f, 0.045f, 0.35f, false);
            synth.source.pitch = 1f;
            synth.source.PlayOneShot(selectClip, vol);
        }

        public static void PlayConfirm()
        {
            var synth = Ensure();
            float vol = EffectiveVolume(0.28f);
            if (vol <= 0.001f) return;
            if (confirmClip == null) confirmClip = BuildToneClip("Dlg_Confirm", 540f, 820f, 0.085f, 0.40f, false);
            synth.source.pitch = 1f;
            synth.source.PlayOneShot(confirmClip, vol);
        }

        public static void PlayReward()
        {
            var synth = Ensure();
            float vol = EffectiveVolume(0.32f);
            if (vol <= 0.001f) return;
            if (rewardClip == null) rewardClip = BuildArpeggioClip("Dlg_Reward", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.065f);
            synth.source.pitch = 1f;
            synth.source.PlayOneShot(rewardClip, vol);
        }

        public static void PlayDenied()
        {
            var synth = Ensure();
            float vol = EffectiveVolume(0.24f);
            if (vol <= 0.001f) return;
            if (deniedClip == null) deniedClip = BuildToneClip("Dlg_Denied", 230f, 175f, 0.11f, 0.35f, true);
            synth.source.pitch = 1f;
            synth.source.PlayOneShot(deniedClip, vol);
        }

        private static AudioClip GetOrCreateVoiceClip(DialogueVoiceStyle style)
        {
            if (VoiceClips.TryGetValue(style, out var existing) && existing != null) return existing;

            AudioClip clip = style switch
            {
                DialogueVoiceStyle.Energetic => BuildToneClip("Voice_Energetic", 390f, 470f, 0.060f, 0.36f, true),
                DialogueVoiceStyle.Mischievous => BuildToneClip("Voice_Mischievous", 440f, 560f, 0.055f, 0.32f, true),
                DialogueVoiceStyle.Wise => BuildToneClip("Voice_Wise", 250f, 235f, 0.075f, 0.34f, false),
                DialogueVoiceStyle.Dog => BuildToneClip("Voice_Dog", 320f, 590f, 0.085f, 0.42f, true),
                DialogueVoiceStyle.Narrator => BuildToneClip("Voice_Narrator", 310f, 300f, 0.045f, 0.25f, false),
                _ => BuildToneClip("Voice_Soft", 350f, 390f, 0.058f, 0.32f, false)
            };

            VoiceClips[style] = clip;
            return clip;
        }

        private static AudioClip BuildToneClip(string clipName, float freqStart, float freqEnd, float seconds, float amp, bool warmHarmonic)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(SampleRate * seconds));
            var samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                float freq = Mathf.Lerp(freqStart, freqEnd, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI); // ataque y caída suaves sin clics
                float wave = Mathf.Sin(phase);
                if (warmHarmonic) wave = wave * 0.72f + Mathf.Sin(phase * 2f) * 0.20f + Mathf.Sin(phase * 3f) * 0.08f;
                samples[i] = wave * env * amp;
            }

            var clip = AudioClip.Create(clipName, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }

        private static AudioClip BuildArpeggioClip(string clipName, float[] freqs, float noteSeconds)
        {
            int perNote = Mathf.RoundToInt(SampleRate * noteSeconds);
            int total = perNote * freqs.Length;
            var samples = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                float phase = 0f;
                float f = freqs[n];
                for (int i = 0; i < perNote; i++)
                {
                    float t = i / (float)(perNote - 1);
                    phase += 2f * Mathf.PI * f / SampleRate;
                    float env = Mathf.Sin(t * Mathf.PI);
                    samples[n * perNote + i] = (Mathf.Sin(phase) * 0.78f + Mathf.Sin(phase * 2f) * 0.22f) * env * 0.36f;
                }
            }

            var clip = AudioClip.Create(clipName, total, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.DontSave;
            return clip;
        }
    }
}
