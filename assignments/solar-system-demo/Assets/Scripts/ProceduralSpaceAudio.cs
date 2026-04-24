using UnityEngine;

public static class ProceduralSpaceAudio
{
    private const int SampleRate = 44100;

    public static AudioClip CreateFocusClip()
    {
        const float duration = 0.9f;
        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] samples = new float[sampleCount];

        float noteA = NoteFrequency(72); // C5
        float noteB = NoteFrequency(79); // G5
        float noteC = NoteFrequency(84); // C6

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float progress = t / duration;

            float body = BellTone(noteA, t, 1f)
                + BellTone(noteB, t, 0.68f)
                + BellTone(noteC, t, 0.42f);

            float shimmer = Mathf.Sin(2f * Mathf.PI * (noteC * 2f) * t) * 0.03f * Mathf.Exp(-t * 7f);
            float env = SoftEnvelope(progress, 0.02f, 2.6f);

            samples[i] = (body * 0.2f + shimmer) * env;
        }

        Normalize(samples, 0.55f);
        return BuildClip("FocusClip", samples);
    }

    public static AudioClip CreateBackClip()
    {
        const float duration = 0.7f;
        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] samples = new float[sampleCount];

        float noteA = NoteFrequency(79); // G5
        float noteB = NoteFrequency(74); // D5
        float noteC = NoteFrequency(72); // C5

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float progress = t / duration;

            float sweep = Mathf.Lerp(noteA, noteC, progress);
            float body = BellTone(sweep, t, 1f)
                + BellTone(noteB, t, 0.55f);

            float env = SoftEnvelope(progress, 0.03f, 2.9f);
            samples[i] = body * 0.18f * env;
        }

        Normalize(samples, 0.48f);
        return BuildClip("BackClip", samples);
    }

    public static AudioClip CreateAmbientClip()
    {
        const float duration = 10f;
        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] samples = new float[sampleCount];

        float droneA = NoteFrequency(36); // C2
        float droneB = NoteFrequency(43); // G2
        float droneC = NoteFrequency(48); // C3

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float loopProgress = t / duration;

            float layerA = WarmPad(droneA, t, 0.9f);
            float layerB = WarmPad(droneB, t, 0.65f);
            float layerC = WarmPad(droneC, t, 0.38f);

            float air = Mathf.Sin(2f * Mathf.PI * (210f + Mathf.Sin(t * 0.31f) * 4f) * t) * 0.0025f;
            float pulse = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.07f * t);
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(loopProgress / 0.08f, (1f - loopProgress) / 0.08f));

            samples[i] = ((layerA + layerB + layerC) * 0.03f + air) * pulse * fade;
        }

        Normalize(samples, 0.18f);
        return BuildClip("AmbientClip", samples);
    }

    private static float BellTone(float frequency, float time, float weight)
    {
        float fundamental = Mathf.Sin(2f * Mathf.PI * frequency * time);
        float harmonic2 = Mathf.Sin(2f * Mathf.PI * frequency * 2f * time) * 0.28f;
        float harmonic3 = Mathf.Sin(2f * Mathf.PI * frequency * 3.01f * time) * 0.12f;
        float decay = Mathf.Exp(-time * 3.6f);
        return (fundamental + harmonic2 + harmonic3) * decay * weight;
    }

    private static float WarmPad(float frequency, float time, float weight)
    {
        float detune = Mathf.Sin(2f * Mathf.PI * (frequency * 1.003f) * time);
        float core = Mathf.Sin(2f * Mathf.PI * frequency * time);
        float upper = Mathf.Sin(2f * Mathf.PI * frequency * 2f * time) * 0.18f;
        float movement = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.11f * time);
        return (core * 0.7f + detune * 0.2f + upper) * movement * weight;
    }

    private static float SoftEnvelope(float progress, float attack, float decayStrength)
    {
        float attackValue = Mathf.Clamp01(progress / Mathf.Max(attack, 0.0001f));
        float decayValue = Mathf.Exp(-progress * decayStrength);
        return attackValue * decayValue;
    }

    private static float NoteFrequency(int midiNote)
    {
        return 440f * Mathf.Pow(2f, (midiNote - 69) / 12f);
    }

    private static void Normalize(float[] samples, float targetPeak)
    {
        float max = 0f;

        for (int i = 0; i < samples.Length; i++)
        {
            float abs = Mathf.Abs(samples[i]);
            if (abs > max)
            {
                max = abs;
            }
        }

        if (max < 0.0001f)
        {
            return;
        }

        float scale = targetPeak / max;
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] *= scale;
        }
    }

    private static AudioClip BuildClip(string name, float[] samples)
    {
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
