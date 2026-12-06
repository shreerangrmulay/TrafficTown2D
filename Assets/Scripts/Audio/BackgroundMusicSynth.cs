using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Audio
{
    public enum BgmTrackId
    {
        MenuAndQuiz = 0,
        Level1 = 1,
        Level2 = 2,
        Level3 = 3,
        Level4 = 4,
        Level5 = 5,
        Level6 = 6,
        Level7 = 7,
        Level8 = 8,
        Level9 = 9,
        Level10 = 10,
        Level11 = 11,
        Level12 = 12,
        Level13 = 13,
        Level14 = 14
    }

    /// <summary>
    /// Synthesizes warm, seamless-looping, category-matched background music clips
    /// for MainMenu/Quiz and Levels 1-10 using low-fatigue harmonic envelopes and tail wrap.
    /// </summary>
    public static class BackgroundMusicSynth
    {
        private const int SampleRate = 22050;
        private static readonly Dictionary<BgmTrackId, AudioClip> CachedClips = new Dictionary<BgmTrackId, AudioClip>();

        private struct TrackRecipe
        {
            public float bpm;
            public int bars;
            public int[][] chords;
            public int[] bassRoot;
            public int[] melodySteps;
            public string style; // "marimba_menu", "lofi_marimba", "acoustic_pop", "city_ep", "funk_synth", "jazz_rhodes", "weather_pad", "highway_pulse", "railway_ostinato"
        }

        public static AudioClip GetOrCreateTrack(BgmTrackId id)
        {
            if (CachedClips.TryGetValue(id, out AudioClip existing) && existing != null)
            {
                return existing;
            }

            TrackRecipe recipe = GetRecipe(id);
            AudioClip clip = RenderRecipe(id, recipe);
            CachedClips[id] = clip;
            return clip;
        }

        private static TrackRecipe GetRecipe(BgmTrackId id)
        {
            switch (id)
            {
                case BgmTrackId.MenuAndQuiz:
                    return new TrackRecipe
                    {
                        bpm = 108f,
                        bars = 4,
                        style = "marimba_menu",
                        chords = new[]
                        {
                            new[] { 60, 64, 67, 72 }, // C
                            new[] { 55, 59, 62, 67 }, // G
                            new[] { 57, 60, 64, 69 }, // Am
                            new[] { 53, 57, 60, 65 }  // F
                        },
                        bassRoot = new[] { 48, 43, 45, 41 },
                        melodySteps = new[] { 72, -1, 76, 79, 76, -1, 74, 72, 74, -1, 79, 76, 74, 72, 69, -1, 69, -1, 72, 76, 74, -1, 72, 69, 69, 72, 74, 76, 72, -1, 67, -1 }
                    };

                case BgmTrackId.Level1:
                    return new TrackRecipe
                    {
                        bpm = 96f,
                        bars = 4,
                        style = "lofi_marimba",
                        chords = new[]
                        {
                            new[] { 53, 57, 60, 64 }, // Fmaj7
                            new[] { 55, 59, 62, 64 }, // G6
                            new[] { 52, 55, 59, 62 }, // Em7
                            new[] { 57, 60, 64, 67 }  // Am7
                        },
                        bassRoot = new[] { 41, 43, 40, 45 },
                        melodySteps = new[] { 69, -1, 72, -1, 76, -1, 72, 69, 71, -1, 74, -1, 71, -1, 67, -1, 67, -1, 71, -1, 74, -1, 72, 71, 69, -1, 72, -1, 64, -1, -1, -1 }
                    };

                case BgmTrackId.Level2:
                    return new TrackRecipe
                    {
                        bpm = 96f,
                        bars = 4,
                        style = "lofi_marimba",
                        chords = new[]
                        {
                            new[] { 55, 59, 62, 66 }, // Gmaj7
                            new[] { 54, 57, 62, 66 }, // D/F#
                            new[] { 52, 55, 59, 62 }, // Em7
                            new[] { 48, 55, 59, 64 }  // Cmaj7
                        },
                        bassRoot = new[] { 43, 42, 40, 36 },
                        melodySteps = new[] { 71, -1, 74, 78, 74, -1, 71, -1, 69, -1, 74, -1, 73, 74, 69, -1, 67, -1, 71, 74, 71, -1, 67, -1, 72, -1, 71, 67, 64, -1, -1, -1 }
                    };

                case BgmTrackId.Level3:
                    return new TrackRecipe
                    {
                        bpm = 102f,
                        bars = 4,
                        style = "acoustic_pop",
                        chords = new[]
                        {
                            new[] { 50, 57, 62, 66 }, // D
                            new[] { 57, 61, 64, 69 }, // A
                            new[] { 59, 62, 66, 71 }, // Bm
                            new[] { 55, 59, 62, 67 }  // G
                        },
                        bassRoot = new[] { 38, 45, 47, 43 },
                        melodySteps = new[] { 74, 78, -1, 76, 74, -1, 69, -1, 73, 76, -1, 74, 73, -1, 69, -1, 71, 74, -1, 78, 74, -1, 71, -1, 74, 71, -1, 67, 69, -1, -1, -1 }
                    };

                case BgmTrackId.Level4:
                    return new TrackRecipe
                    {
                        bpm = 102f,
                        bars = 4,
                        style = "acoustic_pop",
                        chords = new[]
                        {
                            new[] { 51, 55, 58, 62 }, // Ebmaj7
                            new[] { 58, 62, 65, 67 }, // Bb6
                            new[] { 48, 55, 58, 63 }, // Cm7
                            new[] { 56, 60, 63, 67 }  // Abmaj7
                        },
                        bassRoot = new[] { 39, 46, 36, 44 },
                        melodySteps = new[] { 70, -1, 74, -1, 75, 74, 70, -1, 69, -1, 70, 74, 70, -1, 65, -1, 67, -1, 70, -1, 72, 70, 67, -1, 68, -1, 72, -1, 70, -1, -1, -1 }
                    };

                case BgmTrackId.Level5:
                    return new TrackRecipe
                    {
                        bpm = 108f,
                        bars = 4,
                        style = "city_ep",
                        chords = new[]
                        {
                            new[] { 50, 57, 60, 65 }, // Dm7
                            new[] { 55, 59, 62, 65 }, // G7
                            new[] { 48, 55, 60, 64 }, // Cmaj7
                            new[] { 57, 60, 64, 67 }  // Am7
                        },
                        bassRoot = new[] { 38, 43, 36, 45 },
                        melodySteps = new[] { 69, 72, -1, 74, 72, -1, 69, -1, 71, -1, 74, 77, 74, -1, 71, -1, 72, 76, -1, 72, 67, -1, 64, -1, 69, 72, -1, 76, 72, -1, -1, -1 }
                    };

                case BgmTrackId.Level7:
                    return new TrackRecipe
                    {
                        bpm = 112f,
                        bars = 4,
                        style = "funk_synth",
                        chords = new[]
                        {
                            new[] { 57, 60, 64, 67 }, // Am7
                            new[] { 50, 54, 57, 60 }, // D7
                            new[] { 53, 57, 60, 64 }, // Fmaj7
                            new[] { 52, 57, 59, 64 }  // E7sus4
                        },
                        bassRoot = new[] { 45, 38, 41, 40 },
                        melodySteps = new[] { 69, -1, 72, 76, -1, 72, 69, -1, 74, -1, 72, 69, -1, 66, 62, -1, 69, -1, 72, 76, -1, 74, 72, -1, 71, -1, 69, 67, 64, -1, -1, -1 }
                    };

                case BgmTrackId.Level9:
                    return new TrackRecipe
                    {
                        bpm = 110f,
                        bars = 4,
                        style = "jazz_rhodes",
                        chords = new[]
                        {
                            new[] { 53, 57, 60, 64, 67 }, // Fmaj9
                            new[] { 52, 55, 59, 62, 66 }, // Em9
                            new[] { 50, 53, 57, 60, 64 }, // Dm9
                            new[] { 55, 60, 62, 65, 69 }  // G13sus
                        },
                        bassRoot = new[] { 41, 40, 38, 43 },
                        melodySteps = new[] { 72, -1, 76, 79, 76, -1, 72, -1, 71, -1, 74, 78, 74, -1, 71, -1, 69, -1, 72, 76, 72, -1, 69, -1, 71, 72, 74, -1, 69, -1, -1, -1 }
                    };

                case BgmTrackId.Level6:
                    return new TrackRecipe
                    {
                        bpm = 114f,
                        bars = 4,
                        style = "weather_pad",
                        chords = new[]
                        {
                            new[] { 50, 53, 57, 60 }, // Dm7
                            new[] { 46, 53, 58, 62 }, // Bbmaj7
                            new[] { 48, 55, 60, 64 }, // C
                            new[] { 45, 52, 57, 60 }  // Am7
                        },
                        bassRoot = new[] { 38, 34, 36, 33 },
                        melodySteps = new[] { 62, -1, 65, -1, 69, -1, 65, -1, 62, -1, 65, -1, 70, -1, 69, -1, 64, -1, 67, -1, 72, -1, 67, -1, 64, -1, 69, -1, 67, -1, 64, -1 }
                    };

                case BgmTrackId.Level8:
                    return new TrackRecipe
                    {
                        bpm = 118f,
                        bars = 4,
                        style = "highway_pulse",
                        chords = new[]
                        {
                            new[] { 52, 55, 59, 64 }, // Em
                            new[] { 48, 55, 60, 64 }, // C
                            new[] { 50, 57, 62, 66 }, // D
                            new[] { 47, 54, 59, 62 }  // Bm
                        },
                        bassRoot = new[] { 40, 36, 38, 35 },
                        melodySteps = new[] { 64, -1, 67, 71, -1, 67, 64, -1, 64, -1, 67, 72, -1, 67, 64, -1, 66, -1, 69, 74, -1, 69, 66, -1, 62, -1, 66, 71, -1, 66, 62, -1 }
                    };

                case BgmTrackId.Level10:
                    return new TrackRecipe
                    {
                        bpm = 120f,
                        bars = 4,
                        style = "railway_ostinato",
                        chords = new[]
                        {
                            new[] { 48, 51, 55, 60 }, // Cm
                            new[] { 44, 51, 56, 60 }, // Ab
                            new[] { 41, 48, 53, 56 }, // Fm
                            new[] { 43, 50, 55, 59 }  // G
                        },
                        bassRoot = new[] { 36, 44, 41, 43 },
                        // Soft low-mid ostinato leaving high frequencies clear for crossing bells & train horns
                        melodySteps = new[] { 60, 63, 67, 63, 60, 63, 67, 63, 56, 60, 63, 60, 56, 60, 63, 60, 53, 56, 60, 56, 53, 56, 60, 56, 55, 59, 62, 59, 55, 59, 62, 59 }
                    };

                case BgmTrackId.Level11:
                    return new TrackRecipe
                    {
                        bpm = 116f,
                        bars = 4,
                        style = "city_ep",
                        chords = new[]
                        {
                            new[] { 57, 60, 64, 67 }, // Am7
                            new[] { 53, 57, 60, 64 }, // Fmaj7
                            new[] { 48, 55, 60, 64 }, // Cmaj7
                            new[] { 55, 59, 62, 67 }  // G6
                        },
                        bassRoot = new[] { 45, 41, 36, 43 },
                        melodySteps = new[] { 69, -1, 72, 76, 72, -1, 69, -1, 69, -1, 72, 77, 72, -1, 69, -1, 72, -1, 76, 79, 76, -1, 72, -1, 71, 74, 71, -1, 67, -1, -1, -1 }
                    };

                case BgmTrackId.Level12:
                    return new TrackRecipe
                    {
                        bpm = 118f,
                        bars = 4,
                        style = "highway_pulse",
                        chords = new[]
                        {
                            new[] { 50, 53, 57, 62 }, // Dm
                            new[] { 46, 53, 58, 62 }, // Bb
                            new[] { 48, 55, 60, 64 }, // C
                            new[] { 45, 52, 57, 61 }  // A
                        },
                        bassRoot = new[] { 38, 34, 36, 33 },
                        melodySteps = new[] { 62, -1, 65, 69, -1, 65, 62, -1, 62, -1, 65, 70, -1, 65, 62, -1, 64, -1, 67, 72, -1, 67, 64, -1, 61, -1, 64, 69, -1, 64, 61, -1 }
                    };

                case BgmTrackId.Level13:
                    return new TrackRecipe
                    {
                        bpm = 114f,
                        bars = 4,
                        style = "city_ep",
                        chords = new[]
                        {
                            new[] { 52, 55, 59, 64 }, // Em7
                            new[] { 48, 55, 60, 64 }, // Cmaj7
                            new[] { 55, 59, 62, 67 }, // G6
                            new[] { 50, 57, 62, 66 }  // D
                        },
                        bassRoot = new[] { 40, 36, 43, 38 },
                        melodySteps = new[] { 71, -1, 74, 76, -1, 74, 71, -1, 72, -1, 76, 79, -1, 76, 72, -1, 74, -1, 79, 76, -1, 74, 71, -1, 74, -1, 71, 69, -1, 66, -1, -1 }
                    };

                case BgmTrackId.Level14:
                default:
                    return new TrackRecipe
                    {
                        bpm = 120f,
                        bars = 4,
                        style = "highway_pulse",
                        chords = new[]
                        {
                            new[] { 45, 52, 57, 60 }, // Am
                            new[] { 53, 57, 60, 65 }, // F
                            new[] { 48, 55, 60, 64 }, // C
                            new[] { 55, 59, 62, 67 }  // G
                        },
                        bassRoot = new[] { 33, 41, 36, 43 },
                        melodySteps = new[] { 69, -1, 72, 76, -1, 72, 69, -1, 69, -1, 72, 77, -1, 72, 69, -1, 72, -1, 76, 79, -1, 76, 72, -1, 71, -1, 74, 79, -1, 74, 71, -1 }
                    };
            }
        }

        private static AudioClip RenderRecipe(BgmTrackId id, TrackRecipe r)
        {
            float beatSec = 60f / r.bpm;
            int totalBeats = r.bars * 4; // 16 beats
            float totalSec = totalBeats * beatSec;
            int totalSamples = Mathf.CeilToInt(SampleRate * totalSec);
            int padTailSamples = Mathf.RoundToInt(SampleRate * 0.25f);
            float[] buf = new float[totalSamples + padTailSamples];

            bool highFreqClear = (r.style == "weather_pad" || r.style == "highway_pulse" || r.style == "railway_ostinato");
            int stepsPerBar = r.melodySteps.Length / r.bars; // 8 eighth-notes per bar

            for (int bar = 0; bar < r.bars; bar++)
            {
                float barStartSec = bar * 4 * beatSec;
                int[] chord = r.chords[bar % r.chords.Length];
                float bassFreq = MidiToFreq(r.bassRoot[bar % r.bassRoot.Length]);

                // 1. Warm Chord Layer (bar duration + gentle envelope + cross-bar smooth sustain)
                RenderWarmChord(buf, barStartSec, 4 * beatSec, chord, highFreqClear, r.style);

                // 2. Bassline & Rhythmic Percussion per beat/eighth
                for (int step = 0; step < stepsPerBar; step++)
                {
                    float stepSec = barStartSec + step * 0.5f * beatSec;
                    bool isQuarter = (step % 2 == 0);
                    int beatIdx = step / 2;

                    // Bass pattern
                    if (r.style == "highway_pulse")
                    {
                        float bFreq = (step % 2 == 0) ? bassFreq : bassFreq * 2f * 0.5f;
                        RenderSoftBass(buf, stepSec, 0.44f * beatSec, bFreq, 0.19f);
                    }
                    else if (r.style == "funk_synth" && (step == 0 || step == 3 || step == 4 || step == 6))
                    {
                        RenderSoftBass(buf, stepSec, 0.42f * beatSec, bassFreq, 0.20f);
                    }
                    else if (isQuarter && (beatIdx == 0 || beatIdx == 2 || r.style == "jazz_rhodes"))
                    {
                        float oct = (beatIdx == 2 && r.style != "weather_pad") ? bassFreq * 1.498f : bassFreq;
                        RenderSoftBass(buf, stepSec, 0.85f * beatSec, oct, 0.18f);
                    }

                    // Soft Percussion (no piercing hi-hats in highFreqClear levels)
                    if (isQuarter && (beatIdx == 0 || beatIdx == 2))
                    {
                        RenderSoftKick(buf, stepSec, highFreqClear ? 0.14f : 0.11f);
                    }
                    if (isQuarter && (beatIdx == 1 || beatIdx == 3))
                    {
                        RenderWarmRim(buf, stepSec, highFreqClear ? 0.04f : 0.07f, highFreqClear);
                    }
                    else if (!highFreqClear && !isQuarter)
                    {
                        RenderBrushShaker(buf, stepSec, 0.03f);
                    }

                    // 3. Melodic Pluck / Marimba / Ostinato
                    int globalStep = bar * stepsPerBar + step;
                    if (globalStep < r.melodySteps.Length && r.melodySteps[globalStep] > 0)
                    {
                        float mFreq = MidiToFreq(r.melodySteps[globalStep]);
                        RenderLeadVoice(buf, stepSec, 0.48f * beatSec, mFreq, r.style, highFreqClear);
                    }
                }
            }

            // Overlap-add tail back onto start so the loop wraps cleanly with zero click/pop
            for (int i = 0; i < padTailSamples && i < totalSamples; i++)
            {
                buf[i] += buf[totalSamples + i];
            }

            float[] loopData = new float[totalSamples];
            float peak = 0.001f;
            for (int i = 0; i < totalSamples; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > peak) peak = a;
            }
            float norm = 0.72f / Mathf.Max(0.72f, peak);
            for (int i = 0; i < totalSamples; i++)
            {
                loopData[i] = Mathf.Clamp(buf[i] * norm, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create($"BGM_{id}", totalSamples, 1, SampleRate, false);
            clip.SetData(loopData, 0);
            return clip;
        }

        private static void RenderWarmChord(float[] buf, float startSec, float durSec, int[] midiNotes, bool darkFiltered, string style)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt((durSec + 0.16f) * SampleRate);
            float padGain = (style == "weather_pad" ? 0.11f : 0.085f) / Mathf.Max(1, midiNotes.Length);

            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.12f);
                float release = Mathf.Clamp01((durSec + 0.16f - t) / 0.24f);
                float env = attack * release;

                float sum = 0f;
                for (int n = 0; n < midiNotes.Length; n++)
                {
                    float f = MidiToFreq(midiNotes[n]);
                    float tone = Mathf.Sin(2f * Mathf.PI * f * t);
                    if (!darkFiltered)
                    {
                        tone += 0.18f * Mathf.Sin(2f * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 1.4f);
                    }
                    sum += tone;
                }
                buf[startIdx + i] += sum * env * padGain;
            }
        }

        private static void RenderSoftBass(float[] buf, float startSec, float durSec, float freq, float gain)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt(durSec * SampleRate);
            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.015f);
                float decay = Mathf.Exp(-t * 4.2f) * Mathf.Clamp01((durSec - t) / 0.04f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.78f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.22f * Mathf.Exp(-t * 8f);
                buf[startIdx + i] += wave * attack * decay * gain;
            }
        }

        private static void RenderLeadVoice(float[] buf, float startSec, float durSec, float freq, string style, bool warmDark)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt((durSec + 0.08f) * SampleRate);
            float gain = warmDark ? 0.10f : 0.12f;

            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.008f);
                float decayRate = (style == "marimba_menu" || style == "lofi_marimba" || style == "railway_ostinato") ? 7.5f : 5.2f;
                float env = attack * Mathf.Exp(-t * decayRate) * Mathf.Clamp01((durSec + 0.08f - t) / 0.03f);

                // Triangle-warm sine core; minimal upper overtones when warmDark == true
                float s1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float s2 = warmDark ? 0.08f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t)
                                    : 0.22f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t) + 0.08f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t);
                buf[startIdx + i] += (s1 + s2) * env * gain;
            }
        }

        private static void RenderSoftKick(float[] buf, float startSec, float gain)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt(0.14f * SampleRate);
            float phase = 0f;
            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float f = Mathf.Lerp(118f, 46f, Mathf.Clamp01(t / 0.08f));
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.Exp(-t * 24f) * Mathf.Clamp01((0.14f - t) / 0.02f);
                buf[startIdx + i] += Mathf.Sin(phase) * env * gain;
            }
        }

        private static void RenderWarmRim(float[] buf, float startSec, float gain, bool mutedLow)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt(0.08f * SampleRate);
            float baseF = mutedLow ? 190f : 340f;
            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 48f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseF * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * (baseF * 1.5f) * t) * 0.3f;
                buf[startIdx + i] += tone * env * gain;
            }
        }

        private static void RenderBrushShaker(float[] buf, float startSec, float gain)
        {
            int startIdx = Mathf.Max(0, Mathf.RoundToInt(startSec * SampleRate));
            int len = Mathf.RoundToInt(0.045f * SampleRate);
            uint state = (uint)(startIdx + 7919);
            float prev = 0f;
            for (int i = 0; i < len && startIdx + i < buf.Length; i++)
            {
                state = state * 1664525u + 1013904223u;
                float rnd = ((state & 0xFFFF) / 32768f) - 1f;
                float hp = rnd - prev * 0.75f;
                prev = rnd;
                float env = Mathf.Exp(-(i / (float)SampleRate) * 75f);
                buf[startIdx + i] += hp * env * gain * 0.45f;
            }
        }

        private static float MidiToFreq(int midi)
        {
            return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        }
    }
}
