using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.Managers;

    /// <summary>
    /// Generator file audio WAV prosedural berkualitas tinggi untuk AR Klinik Nusantara.
    /// Menghasilkan efek suara ramah anak (SFX) 16-bit 44.1kHz:
    /// 1. sfx_button_click.wav (Pop gelembung/kayu lembut)
    /// 2. sfx_correct_action.wav (Chime sukses nada mayor ceria)
    /// 3. sfx_wrong_action.wav (Boop lembut edukatif 'uh-oh')
    /// 4. sfx_level_complete.wav (Fanfare kesembuhan pasien)
    /// 5. sfx_collect.wav (Chime kristal/bintang eksplorasi)
    /// 6. sfx_heartbeat.wav (Detak jantung stetoskop pemeriksaan)
    /// </summary>
    public static class AudioClipGenerator
    {
        private const string AUDIO_DIR = "Assets/Resources/Audio";
        private const int SAMPLE_RATE = 44100;

        [MenuItem("Klinik Nusantara/Generate Sound Effects (WAV)")]
        public static void GenerateAllSFX()
        {
            Debug.Log("[AudioClipGenerator] Memulai sintesis audio procedural WAV...");

            EnsureFolder();

            // 1. Generate 7 File WAV (6 SFX + 1 Calming BGM)
            GenerateWavFile("sfx_button_click.wav", CreateButtonClickSamples());
            GenerateWavFile("sfx_correct_action.wav", CreateCorrectActionSamples());
            GenerateWavFile("sfx_wrong_action.wav", CreateWrongActionSamples());
            GenerateWavFile("sfx_level_complete.wav", CreateLevelCompleteSamples());
            GenerateWavFile("sfx_collect.wav", CreateCollectSamples());
            GenerateWavFile("sfx_heartbeat.wav", CreateHeartbeatSamples());
            GenerateWavFile("bgm_clinic_calm.wav", CreateCalmBgmSamples());

            AssetDatabase.Refresh();

            // 2. Sambungkan ke AudioManager
            LinkAudioClipsToManager();

            Debug.Log("[AudioClipGenerator] Sukses! Seluruh sound effects telah dibuat dan ditautkan ke AudioManager.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            {
                AssetDatabase.CreateFolder("Assets", "Resources");
            }
            if (!AssetDatabase.IsValidFolder(AUDIO_DIR))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Audio");
            }
        }

        #region Sound Synthesizers

        // 1. Button Pop: Gelembung nada cepat yang memuaskan
        private static float[] CreateButtonClickSamples()
        {
            float duration = 0.08f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float progress = t / duration;

                // Frekuensi turun dari 880Hz ke 440Hz
                float freq = Mathf.Lerp(880f, 440f, progress);
                float env = Mathf.Exp(-progress * 7f); // Decay cepat

                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f +
                             Mathf.Sin(4f * Mathf.PI * freq * t) * 0.2f;

                samples[i] = wave * env;
            }
            return samples;
        }

        // 2. Correct Action: Arpeggio nada mayor (C5 -> E5 -> G5)
        private static float[] CreateCorrectActionSamples()
        {
            float duration = 0.5f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            float[] freqs = new float[] { 523.25f, 659.25f, 783.99f }; // C5, E5, G5
            float noteDur = duration / freqs.Length;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                int noteIdx = Mathf.Clamp((int)(t / noteDur), 0, freqs.Length - 1);
                float noteT = t - (noteIdx * noteDur);

                float freq = freqs[noteIdx];
                float env = Mathf.Exp(-noteT * 6f) * (1f - (t / duration) * 0.2f);

                // Nada bel kristal lembut
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f +
                             Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f +
                             Mathf.Sin(6f * Mathf.PI * freq * t) * 0.10f;

                samples[i] = wave * env * 0.85f;
            }
            return samples;
        }

        // 3. Wrong Action: Nada kartun lembut E4 -> C4 (Uh-Oh bersahabat)
        private static float[] CreateWrongActionSamples()
        {
            float duration = 0.38f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            float[] freqs = new float[] { 349.23f, 261.63f }; // F4 -> C4
            float noteDur = duration / freqs.Length;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                int noteIdx = Mathf.Clamp((int)(t / noteDur), 0, freqs.Length - 1);
                float noteT = t - (noteIdx * noteDur);

                float freq = freqs[noteIdx];
                float env = Mathf.Exp(-noteT * 7f);

                // Gelombang marimba bulat lembut (tidak bising / tidak menakuti anak)
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f +
                             Mathf.Sin(4f * Mathf.PI * freq * t) * 0.15f;

                samples[i] = wave * env * 0.75f;
            }
            return samples;
        }

        // 4. Level Complete: Fanfare kemenangan 4 nada gembira (C5 -> E5 -> G5 -> C6)
        private static float[] CreateLevelCompleteSamples()
        {
            float duration = 0.95f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            float[] freqs = new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
            float[] durations = new float[] { 0.15f, 0.15f, 0.15f, 0.50f };

            float accumulated = 0f;
            for (int note = 0; note < freqs.Length; note++)
            {
                int startSample = (int)(accumulated * SAMPLE_RATE);
                int noteSampleCount = (int)(durations[note] * SAMPLE_RATE);
                int endSample = Mathf.Min(startSample + noteSampleCount, count);

                for (int i = startSample; i < endSample; i++)
                {
                    float t = (float)i / SAMPLE_RATE;
                    float noteT = t - accumulated;
                    float freq = freqs[note];

                    float decayRate = note == freqs.Length - 1 ? 3f : 7f;
                    float env = Mathf.Exp(-noteT * decayRate);

                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f +
                                 Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f +
                                 Mathf.Sin(6f * Mathf.PI * freq * t) * 0.15f;

                    samples[i] = wave * env * 0.85f;
                }
                accumulated += durations[note];
            }
            return samples;
        }

        // 5. Collect Sparkle: Nada bintang gemerlap naik (G5 -> C6)
        private static float[] CreateCollectSamples()
        {
            float duration = 0.28f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float progress = t / duration;

                // Frekuensi naik dengan nada gemerlap
                float freq = Mathf.Lerp(784f, 1568f, Mathf.Sqrt(progress));
                float env = Mathf.Sin(progress * Mathf.PI) * Mathf.Exp(-progress * 2.5f);

                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f +
                             Mathf.Sin(3f * Mathf.PI * freq * t) * 0.3f;

                samples[i] = wave * env * 0.8f;
            }
            return samples;
        }

        // 6. Heartbeat: Detak stetoskop lembut 'lub-dub'
        private static float[] CreateHeartbeatSamples()
        {
            float duration = 0.65f;
            int count = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[count];

            // Thud 1 (Lub) di t=0.05s, Thud 2 (Dub) di t=0.22s
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float val = 0f;

                // Lub
                if (t >= 0.04f && t < 0.18f)
                {
                    float lt = t - 0.04f;
                    val += Mathf.Sin(2f * Mathf.PI * 75f * lt) * Mathf.Exp(-lt * 28f) * 0.9f;
                }
                // Dub
                if (t >= 0.22f && t < 0.38f)
                {
                    float dt = t - 0.22f;
                    val += Mathf.Sin(2f * Mathf.PI * 65f * dt) * Mathf.Exp(-dt * 26f) * 0.8f;
                }

                samples[i] = Mathf.Clamp(val, -1f, 1f);
            }
            return samples;
        }

        // 7. BGM Klinik Tenang: Melodi arpeggio pentatonik santai untuk anak
        private static float[] CreateCalmBgmSamples()
        {
            float duration = 12.0f;
            int totalSamples = (int)(SAMPLE_RATE * duration);
            float[] samples = new float[totalSamples];

            float[] noteFrequencies = new float[] {
                261.63f, 329.63f, 392.00f, 523.25f,
                246.94f, 293.66f, 392.00f, 493.88f,
                220.00f, 261.63f, 329.63f, 440.00f,
                174.61f, 220.00f, 261.63f, 349.23f
            };

            float noteDuration = 0.75f;
            int noteCount = noteFrequencies.Length;

            for (int n = 0; n < noteCount; n++)
            {
                float freq = noteFrequencies[n];
                int startSample = (int)(n * noteDuration * SAMPLE_RATE);
                int noteLength = (int)(2.2f * SAMPLE_RATE);

                for (int i = 0; i < noteLength; i++)
                {
                    int idx = (startSample + i) % totalSamples;
                    float t = (float)i / SAMPLE_RATE;
                    float env = Mathf.Exp(-3.2f * t);

                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f
                               + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.12f
                               + Mathf.Sin(2f * Mathf.PI * freq * 4.2f * t) * 0.05f;

                    samples[idx] += wave * env * 0.22f;
                }
            }

            return samples;
        }

        #endregion

        #region WAV File Encoder
        private static void GenerateWavFile(string filename, float[] samples)
        {
            string fullPath = Path.Combine(AUDIO_DIR, filename);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            using (var writer = new BinaryWriter(stream))
            {
                int byteRate = SAMPLE_RATE * 2; // 1 channel * 16-bit / 8
                int dataSize = samples.Length * 2;

                // RIFF Header
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataSize);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));

                // fmt Subchunk
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16); // Subchunk size (16 for PCM)
                writer.Write((short)1); // AudioFormat 1 = PCM
                writer.Write((short)1); // NumChannels = 1 (Mono)
                writer.Write(SAMPLE_RATE);
                writer.Write(byteRate);
                writer.Write((short)2); // BlockAlign
                writer.Write((short)16); // BitsPerSample

                // data Subchunk
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataSize);

                for (int i = 0; i < samples.Length; i++)
                {
                    short sampleInt = (short)Mathf.Clamp(samples[i] * 32767f, -32768f, 32767f);
                    writer.Write(sampleInt);
                }
            }

            Debug.Log($"[AudioClipGenerator] Dihasilkan file: {fullPath}");
        }
        #endregion

        #region Link To AudioManager
        public static void LinkAudioClipsToManager()
        {
            var audioMgr = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            if (audioMgr == null)
            {
                var mgrObj = GameObject.Find("--- MANAGERS ---");
                if (mgrObj != null) audioMgr = mgrObj.GetComponent<AudioManager>();
            }

            if (audioMgr == null) return;

            var sfxCollect = Resources.Load<AudioClip>("Audio/sfx_collect");
            var sfxCorrect = Resources.Load<AudioClip>("Audio/sfx_correct_action");
            var sfxWrong = Resources.Load<AudioClip>("Audio/sfx_wrong_action");
            var sfxLevel = Resources.Load<AudioClip>("Audio/sfx_level_complete");

            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(AudioManager).GetField("sfxCollect", flags)?.SetValue(audioMgr, sfxCollect);
            typeof(AudioManager).GetField("sfxCorrectAction", flags)?.SetValue(audioMgr, sfxCorrect);
            typeof(AudioManager).GetField("sfxWrongAction", flags)?.SetValue(audioMgr, sfxWrong);
            typeof(AudioManager).GetField("sfxLevelComplete", flags)?.SetValue(audioMgr, sfxLevel);

            EditorUtility.SetDirty(audioMgr);
            Debug.Log("[AudioClipGenerator] Seluruh AudioClip berhasil ditautkan ke AudioManager!");
        }
        #endregion
    }
}
