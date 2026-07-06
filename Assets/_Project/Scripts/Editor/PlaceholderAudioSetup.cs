using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SurfAndSubmerge.Core.Enums;
using SurfAndSubmerge.Data.Audio;

namespace SurfAndSubmerge.Editor
{
    /// <summary>
    /// Synthesizes a complete placeholder soundscape from code — no audio assets required.
    /// Writes WAVs (SFX blips/splashes, loopable ambience beds, simple chord-loop music) into
    /// Audio/Placeholders, fills the SfxLibrary directly, then runs AmbienceSetup and
    /// MusicSetup so their keyword auto-assign wires the rest. Existing files and filled
    /// library rows are never overwritten — drop real recordings over the placeholders (same
    /// names) or assign them in the assets whenever they're ready.
    /// </summary>
    public static class PlaceholderAudioSetup
    {
        private const int Rate = 44100;
        private const string Folder = "Assets/_Project/Audio/Placeholders";
        private const string SfxLibraryPath = "Assets/_Project/Data/Audio/SfxLibrary.asset";

        [MenuItem("Surf & Submerge/Setup/Placeholder Audio (synthesized)")]
        private static void Setup() => Run();

        internal static void Run()
        {
            EnsureFolder();

            // ---- SFX (assigned straight into the SfxLibrary) ----
            var sfxPaths = new Dictionary<SfxEvent, string>
            {
                { SfxEvent.CoinCollect, Wav("sfx_coin", CoinBlip()) },
                { SfxEvent.PearlCollect, Wav("sfx_pearl", PearlBell()) },
                { SfxEvent.PowerUpPickup, Wav("sfx_powerup", RisingArp()) },
                { SfxEvent.Jump, Wav("sfx_jump", Sweep(0.2f, 250f, 620f, 9f)) },
                { SfxEvent.Slide, Wav("sfx_slide", Sweep(0.25f, 520f, 190f, 8f)) },
                { SfxEvent.LaneChange, Wav("sfx_lane_swish", Swish()) },
                { SfxEvent.Crash, Wav("sfx_crash", Crash()) },
                { SfxEvent.TsunamiWarning, Wav("sfx_tsunami_siren", Siren()) },
                { SfxEvent.WhirlpoolEnter, Wav("sfx_whirlpool", Whirl()) },
                { SfxEvent.Dive, Wav("sfx_dive_splash", Splash(0.6f, false)) },
                { SfxEvent.Surface, Wav("sfx_surface_splash", Splash(0.45f, true)) },
                { SfxEvent.DailyReward, Wav("sfx_daily_reward", RewardArp()) },
                { SfxEvent.AchievementUnlocked, Wav("sfx_achievement", Fanfare()) },
                { SfxEvent.MenuClick, Wav("sfx_menu_click", Click()) },
            };

            // ---- Ambience beds (names feed AmbienceSetup's keyword auto-assign) ----
            Wav("placeholder_wave_loop", NoiseLoop(8f, cutoff: 0.045f, swells: 2, depth: 0.4f, gain: 0.55f));
            Wav("placeholder_wind_loop", NoiseLoop(8f, cutoff: 0.02f, swells: 1, depth: 0.5f, gain: 0.5f));
            Wav("placeholder_foam_loop", NoiseLoop(4f, cutoff: 0.25f, swells: 4, depth: 0.3f, gain: 0.3f));
            Wav("placeholder_gull_cry", GullCry());
            Wav("placeholder_bird_chirp", BirdChirp());
            Wav("placeholder_boat_motor", BoatMotor());
            // "water", not "sea" — "sea" is a Waves-row keyword and the auto-assign would race.
            Wav("placeholder_muffled_water_loop", NoiseLoop(8f, cutoff: 0.012f, swells: 2, depth: 0.35f, gain: 0.6f));
            Wav("placeholder_deep_drone_loop", DeepDrone());
            Wav("placeholder_bubble_loop", BubbleLoop());
            Wav("placeholder_whale_call", WhaleCall());

            // ---- Music (names carry a track keyword + the "music" hint MusicSetup prefers) ----
            Wav("placeholder_menu_music", MusicLoop(Maj(131f), Maj(175f), Min(220f), Maj(196f), bpm: 84f, arp: 0.5f, dark: 0.10f));
            Wav("placeholder_day_music", MusicLoop(Maj(131f), Maj(196f), Min(220f), Maj(175f), bpm: 122f, arp: 1f, dark: 0.18f));
            Wav("placeholder_sunset_music", MusicLoop(Min(220f), Maj(175f), Maj(131f), Maj(196f), bpm: 96f, arp: 0.35f, dark: 0.07f));
            Wav("placeholder_night_music", MusicLoop(Min(110f), Maj(87f), Maj(98f), Min(147f), bpm: 108f, arp: 1f, dark: 0.06f));
            Wav("placeholder_storm_music", MusicLoop(Min(147f), Min(98f), Min(147f), Maj(110f), bpm: 132f, arp: 0.8f, dark: 0.05f));
            Wav("placeholder_tsunami_music", MusicLoop(Min(165f), Min(123f), Min(165f), Min(196f), bpm: 152f, arp: 1f, dark: 0.09f));
            Wav("placeholder_mystery_music", MusicLoop(Maj(65f), Min(82f), Maj(65f), Min(73f), bpm: 60f, arp: 0f, dark: 0.03f));

            AssetDatabase.Refresh();
            FillSfxLibrary(sfxPaths);
            AssetDatabase.SaveAssets();

            // Their keyword auto-assign picks up the files written above.
            AmbienceSetup.Run();
            MusicSetup.Run();

            Debug.Log($"[PlaceholderAudioSetup] Synthesized placeholder audio in {Folder}, filled the SfxLibrary and " +
                      "re-ran Ambience/Music setup. Replace any .wav with a real recording of the same name whenever ready. " +
                      "Note: no placeholder was generated for 'Beach Children' — assign a real crowd clip later.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Audio"))
                AssetDatabase.CreateFolder("Assets/_Project", "Audio");
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Audio", "Placeholders");
        }

        // ================= WAV plumbing =================

        /// <summary>Writes 16-bit mono PCM; existing files win so real recordings survive re-runs.</summary>
        private static string Wav(string name, float[] samples)
        {
            string path = $"{Folder}/{name}.wav";
            if (File.Exists(path))
                return path;

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            int bytes = samples.Length * 2;
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + bytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));
            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);          // PCM
            writer.Write((short)1);          // mono
            writer.Write(Rate);
            writer.Write(Rate * 2);          // byte rate
            writer.Write((short)2);          // block align
            writer.Write((short)16);         // bits
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(bytes);
            foreach (float s in samples)
                writer.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));

            File.WriteAllBytes(path, stream.ToArray());
            return path;
        }

        private static float[] Render(float seconds, Func<float, float> sample)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
                data[i] = sample(i / (float)Rate);
            return data;
        }

        private static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);

        /// <summary>Blends the tail into the head so loops close without a click.</summary>
        private static float[] Seamless(float[] data, float fadeSeconds = 0.05f)
        {
            int fade = Mathf.Min((int)(fadeSeconds * Rate), data.Length / 4);
            for (int k = 0; k < fade; k++)
            {
                float w = k / (float)fade;
                data[data.Length - fade + k] = Mathf.Lerp(data[data.Length - fade + k], data[k], w);
            }
            return data;
        }

        private static float[] Normalize(float[] data, float peak = 0.8f)
        {
            float max = 0.0001f;
            foreach (float s in data)
                max = Mathf.Max(max, Mathf.Abs(s));
            float k = peak / max;
            for (int i = 0; i < data.Length; i++)
                data[i] *= k;
            return data;
        }

        // ================= SFX =================

        private static float[] CoinBlip() => Render(0.15f, t =>
            Sine(t, Mathf.Lerp(900f, 1450f, t / 0.15f)) * Mathf.Exp(-t * 18f) * 0.7f);

        private static float[] PearlBell() => Render(0.35f, t =>
            (Sine(t, 1318f) * Mathf.Exp(-t * 9f) +
             (t > 0.09f ? Sine(t, 1760f) * Mathf.Exp(-(t - 0.09f) * 9f) : 0f)) * 0.45f);

        private static float[] RisingArp()
        {
            float[] notes = { 523f, 659f, 784f, 1046f };
            return Render(0.4f, t =>
            {
                int i = Mathf.Min((int)(t / 0.1f), notes.Length - 1);
                return Sine(t, notes[i]) * Mathf.Exp(-(t - i * 0.1f) * 14f) * 0.6f;
            });
        }

        private static float[] Sweep(float dur, float from, float to, float decay) =>
            Render(dur, t => Sine(t, Mathf.Lerp(from, to, t / dur)) * Mathf.Exp(-t * decay) * 0.6f);

        private static float[] Swish()
        {
            var rng = new System.Random(1);
            float state = 0f;
            return Render(0.12f, t =>
            {
                float noise = (float)rng.NextDouble() * 2f - 1f;
                state += 0.35f * (noise - state); // bright hiss
                return state * Mathf.Sin(Mathf.PI * t / 0.12f) * 1.6f; // swell in-out
            });
        }

        private static float[] Crash()
        {
            var rng = new System.Random(2);
            float state = 0f;
            return Render(0.5f, t =>
            {
                float noise = (float)rng.NextDouble() * 2f - 1f;
                state += 0.2f * (noise - state);
                return (state * Mathf.Exp(-t * 8f) + Sine(t, 75f) * Mathf.Exp(-t * 6f) * 0.8f) * 0.9f;
            });
        }

        private static float[] Siren() => Render(1.2f, t =>
            Sine(t, 190f + 45f * Sine(t, 1.6f)) * Mathf.Min(t * 6f, 1f) * Mathf.Min((1.2f - t) * 4f, 1f) * 0.55f);

        private static float[] Whirl() => Render(0.8f, t =>
            Sine(t, Mathf.Lerp(620f, 140f, t / 0.8f)) * (0.65f + 0.35f * Sine(t, 26f)) * Mathf.Exp(-t * 3f) * 0.6f);

        private static float[] Splash(float dur, bool riseOut)
        {
            var rng = new System.Random(3);
            float state = 0f;
            return Render(dur, t =>
            {
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float cutoff = riseOut ? Mathf.Lerp(0.05f, 0.3f, t / dur) : Mathf.Lerp(0.3f, 0.04f, t / dur);
                state += cutoff * (noise - state);
                float env = riseOut ? Mathf.Sin(Mathf.PI * t / dur) : Mathf.Exp(-t * 5f);
                return state * env * 1.7f;
            });
        }

        private static float[] RewardArp()
        {
            float[] notes = { 523f, 659f, 784f, 1046f, 1318f };
            return Render(0.6f, t =>
            {
                int i = Mathf.Min((int)(t / 0.12f), notes.Length - 1);
                return Sine(t, notes[i]) * Mathf.Exp(-(t - i * 0.12f) * 10f) * 0.55f;
            });
        }

        private static float[] Fanfare() => Render(0.7f, t =>
        {
            bool second = t > 0.3f;
            float root = second ? 784f : 523f;
            float env = Mathf.Exp(-(second ? t - 0.3f : t) * 6f);
            return (Sine(t, root) + Sine(t, root * 1.26f) + Sine(t, root * 1.5f)) * env * 0.28f;
        });

        private static float[] Click() => Render(0.05f, t => Sine(t, 2000f) * Mathf.Exp(-t * 70f) * 0.6f);

        // ================= Ambience =================

        private static float[] NoiseLoop(float dur, float cutoff, int swells, float depth, float gain)
        {
            var rng = new System.Random(4);
            float state = 0f;
            return Seamless(Render(dur, t =>
            {
                float noise = (float)rng.NextDouble() * 2f - 1f;
                state += cutoff * (noise - state);
                float swell = 1f - depth + depth * (0.5f + 0.5f * Sine(t, swells / dur));
                return state * swell * gain * 3.5f;
            }));
        }

        private static float[] GullCry() => Render(0.7f, t =>
            Sine(t, 1050f + 260f * Sine(t, 6f)) * Mathf.Sin(Mathf.PI * t / 0.7f) * Mathf.Exp(-t * 1.5f) * 0.45f);

        private static float[] BirdChirp() => Render(0.4f, t =>
        {
            float phase = (t % 0.2f) / 0.2f;
            return Sine(t, Mathf.Lerp(1800f, 2600f, phase)) * Mathf.Exp(-phase * 8f) * 0.4f;
        });

        private static float[] BoatMotor()
        {
            var rng = new System.Random(5);
            float state = 0f;
            return Render(2.5f, t =>
            {
                float noise = (float)rng.NextDouble() * 2f - 1f;
                state += 0.03f * (noise - state);
                float hum = Sine(t, 55f) * 0.5f + Sine(t, 110f) * 0.3f;
                float fade = Mathf.Min(t * 2f, 1f) * Mathf.Min((2.5f - t) * 2f, 1f);
                return (hum * (0.8f + 0.2f * Sine(t, 3f)) + state) * fade * 0.5f;
            });
        }

        private static float[] DeepDrone() => Seamless(Render(8f, t =>
            (Sine(t, 55f) * 0.45f + Sine(t, 57f) * 0.35f + Sine(t, 41f) * 0.3f) *
            (0.8f + 0.2f * Sine(t, 2f / 8f))));

        private static float[] BubbleLoop()
        {
            int count = (int)(6f * Rate);
            var data = new float[count];
            var rng = new System.Random(6);

            // Scatter ~30 rising blips across the loop.
            for (int b = 0; b < 30; b++)
            {
                int start = rng.Next(count);
                float f = Mathf.Lerp(600f, 1600f, (float)rng.NextDouble());
                int len = (int)(0.09f * Rate);
                for (int i = 0; i < len && start + i < count; i++)
                {
                    float t = i / (float)Rate;
                    data[start + i] += Sine(t, f * (1f + t * 3f)) * Mathf.Exp(-t * 30f) * 0.35f;
                }
            }

            return Seamless(data);
        }

        private static float[] WhaleCall() => Render(1.8f, t =>
            Sine(t, Mathf.Lerp(230f, 95f, t / 1.8f) + 6f * Sine(t, 4f)) *
            Mathf.Sin(Mathf.PI * t / 1.8f) * 0.5f);

        // ================= Music =================

        private static float[] Maj(float root) => new[] { root, root * 1.26f, root * 1.5f };
        private static float[] Min(float root) => new[] { root, root * 1.19f, root * 1.5f };

        /// <summary>
        /// Four bars, one chord each: soft pad + beat-pulsed bass + optional eighth-note arp,
        /// through a one-pole low-pass (`dark` = cutoff). Simple, loopable, unmistakably a
        /// placeholder — but it carries the mood until real tracks arrive.
        /// </summary>
        private static float[] MusicLoop(float[] c1, float[] c2, float[] c3, float[] c4,
            float bpm, float arp, float dark)
        {
            float[][] chords = { c1, c2, c3, c4 };
            float beat = 60f / bpm;
            float bar = beat * 4f;
            float total = bar * chords.Length;
            int count = (int)(total * Rate);
            var data = new float[count];
            float state = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                int chordIndex = Mathf.Min((int)(t / bar), chords.Length - 1);
                var chord = chords[chordIndex];
                float tc = t - chordIndex * bar;

                // Pad: chord tones with a soft attack and release at the bar edges.
                float padEnv = Mathf.Min(tc * 3f, 1f) * Mathf.Min((bar - tc) * 3f + 0.15f, 1f);
                float pad = 0f;
                foreach (float f in chord)
                    pad += Sine(t, f) + 0.4f * Sine(t, f * 2f);
                pad *= 0.10f * padEnv;

                // Bass: root an octave down, pulsing on the beat.
                float bass = Sine(t, chord[0] * 0.5f) * Mathf.Exp(-(tc % beat) * 3f) * 0.3f;

                // Arp: eighth notes cycling the chord an octave up.
                float sample = pad + bass;
                if (arp > 0f)
                {
                    float step = beat * 0.5f;
                    int noteIndex = (int)(t / step);
                    float tn = t - noteIndex * step;
                    sample += Sine(t, chord[noteIndex % chord.Length] * 2f) *
                              Mathf.Exp(-tn * 7f) * 0.16f * arp;
                }

                state += dark * (sample - state); // low-pass sets how murky the mix is
                data[i] = state;
            }

            return Seamless(Normalize(data, 0.7f), 0.1f);
        }

        // ================= SfxLibrary =================

        private static void FillSfxLibrary(Dictionary<SfxEvent, string> paths)
        {
            var library = AssetDatabase.LoadAssetAtPath<SfxLibrary>(SfxLibraryPath);
            if (library == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Project/Data/Audio"))
                    AssetDatabase.CreateFolder("Assets/_Project/Data", "Audio");
                library = ScriptableObject.CreateInstance<SfxLibrary>();
                AssetDatabase.CreateAsset(library, SfxLibraryPath);
            }

            var merged = new List<SfxLibrary.Entry>(library.Entries ?? new SfxLibrary.Entry[0]);
            foreach (var pair in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(pair.Value);
                if (clip == null)
                    continue;

                var row = merged.Find(r => r != null && r.Event == pair.Key);
                if (row == null)
                    merged.Add(new SfxLibrary.Entry { Event = pair.Key, Clips = new[] { clip } });
                else if (row.Clips == null || row.Clips.Length == 0)
                    row.Clips = new[] { clip }; // hand-assigned takes always win
            }

            library.EditorSetEntries(merged.ToArray());
            EditorUtility.SetDirty(library);
        }
    }
}
