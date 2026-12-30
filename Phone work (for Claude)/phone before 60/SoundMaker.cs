using System;
using UnityEngine;

// Makes simple sounds with numbers: the engine, the water, a coin, a splash. No sound files needed!
public static class SoundMaker
{
    const int Rate = 44100;

    static AudioClip Clip(string name, float seconds, bool loop, Func<float, int, float> wave)
    {
        int count = (int)(Rate * seconds), extra = loop ? (int)(Rate * 0.25f) : 0;
        float[] all = new float[count + extra], sound = new float[count];
        for (int i = 0; i < all.Length; i++) all[i] = wave(i / (float)Rate, i);
        Array.Copy(all, sound, count);
        for (int i = 0; i < extra; i++) { float t = i / (float)extra; sound[i] = all[i] * Mathf.Sqrt(t) + all[count + i] * Mathf.Sqrt(1f - t); } // the end flows into the beginning
        float top = 0.001f;
        foreach (float one in sound) top = Mathf.Max(top, Mathf.Abs(one));
        for (int i = 0; i < count; i++) sound[i] *= 0.85f / top;
        AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(sound, 0);
        return clip;
    }

    // A deep motor. The script makes the pitch higher when you go faster.
    public static AudioClip Engine()
    {
        System.Random dice = new System.Random(4);
        float low = 0f, rumble = 0f;
        return Clip("Engine", 2f, false, (t, i) =>
        {
            float noise = (float)dice.NextDouble() * 2f - 1f, sum = 0f;
            const float f = 62f;
            for (int h = 1; h <= 9; h++) sum += Mathf.Sin(2f * Mathf.PI * f * h * t + h * h * 0.7f) / Mathf.Pow(h, 0.85f) * (h % 2 == 0 ? 1f : 0.7f);
            low += (noise - low) * 0.12f;
            rumble += (low - rumble) * 0.2f;
            float beat = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 31f * t);
            return (float)Math.Tanh(sum * beat * 0.9f) * 0.7f + rumble * 0.25f * Mathf.Sin(Mathf.PI * t / 2f);
        });
    }

    public static AudioClip Water()
    {
        System.Random dice = new System.Random(5);
        float a = 0f, b = 0f;
        return Clip("Water", 3f, true, (t, i) =>
        {
            float noise = (float)dice.NextDouble() * 2f - 1f;
            a += (noise - a) * 0.35f; b += (a - b) * 0.04f;
            return (a - b) * (0.75f + 0.25f * Mathf.Sin(t * 4.3f) * Mathf.Sin(t * 7.1f));
        });
    }

    public static AudioClip Splash()
    {
        System.Random dice = new System.Random(6);
        float a = 0f, b = 0f;
        return Clip("Splash", 0.9f, false, (t, i) =>
        {
            float noise = (float)dice.NextDouble() * 2f - 1f;
            float open = Mathf.Lerp(0.5f, 0.05f, Mathf.Clamp01(t * 1.6f));
            a += (noise - a) * open; b += (a - b) * 0.02f;
            return (a - b * 0.5f) * Mathf.Exp(-t * 4.5f) * Mathf.Clamp01(t * 90f) + Mathf.Sin(2f * Mathf.PI * (75f - 40f * t) * t) * Mathf.Exp(-t * 14f) * 0.5f;
        });
    }

    public static AudioClip CoinSound() { return Clip("Coin", 0.45f, false, (t, i) => (Mathf.Sin(2f * Mathf.PI * (t < 0.07f ? 1318f : 1976f) * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 3952f * t)) * Mathf.Exp(-t * 9f)); }

    public static AudioClip Boost()
    {
        System.Random dice = new System.Random(7);
        float a = 0f;
        return Clip("Boost", 1.1f, false, (t, i) =>
        {
            float noise = (float)dice.NextDouble() * 2f - 1f;
            a += (noise - a) * Mathf.Lerp(0.03f, 0.4f, Mathf.Clamp01(t * 3f));
            return a * Mathf.Clamp01(t * 12f) * Mathf.Exp(-t * 2.6f) + Mathf.Sin(2f * Mathf.PI * (90f + 160f * t) * t) * 0.25f * Mathf.Exp(-t * 3f);
        });
    }

    public static AudioClip Crash()
    {
        System.Random dice = new System.Random(8);
        float a = 0f;
        return Clip("Crash", 0.6f, false, (t, i) =>
        {
            float noise = (float)dice.NextDouble() * 2f - 1f;
            a += (noise - a) * 0.3f;
            return a * Mathf.Exp(-t * 13f) + Mathf.Sin(2f * Mathf.PI * 88f * t) * Mathf.Exp(-t * 16f) + 0.25f * Mathf.Sin(2f * Mathf.PI * 733f * t) * Mathf.Exp(-t * 22f);
        });
    }

    public static AudioClip Beep(float tone, float seconds) { return Clip("Beep", seconds, false, (t, i) => (Mathf.Sin(2f * Mathf.PI * tone * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * tone * t)) * Mathf.Clamp01(t * 200f) * Mathf.Clamp01((seconds - t) * 20f)); }

    static float Noise(System.Random dice) { return (float)dice.NextDouble() * 2f - 1f; }
    static float Tone(float f, float t) { return Mathf.Sin(2f * Mathf.PI * f * t); }

    // ---------------------------------------------------------------- the menu

    // The mouse goes over a button: a very short, soft tick.
    public static AudioClip Hover() { return Clip("Hover", 0.09f, false, (t, i) => (Tone(1250f + 900f * t, t) + 0.4f * Tone(2500f, t)) * Mathf.Exp(-t * 60f)); }

    // You press a button: a deep drum and a drop of water.
    public static AudioClip Press()
    {
        System.Random dice = new System.Random(11);
        return Clip("Press", 0.4f, false, (t, i) => Tone(150f - 190f * Mathf.Min(t, 0.4f), t) * Mathf.Exp(-t * 17f) + Noise(dice) * 0.35f * Mathf.Exp(-t * 90f)
            + 0.45f * Mathf.Sin(2f * Mathf.PI * (620f * t + 1500f * t * t)) * Mathf.Exp(-Mathf.Abs(t - 0.07f) * 26f));
    }

    // You buy something: four notes that go up.
    public static AudioClip Buy()
    {
        float[] notes = { 523.25f, 659.26f, 783.99f, 1046.5f };
        return Clip("Buy", 1.3f, false, (t, i) =>
        {
            float sum = 0f;
            for (int n = 0; n < 4; n++) { float at = t - n * 0.085f; if (at > 0f) sum += (Tone(notes[n], at) + 0.35f * Tone(notes[n] * 2.01f, at) + 0.15f * Tone(notes[n] * 3f, at)) * Mathf.Exp(-at * 4.2f) * Mathf.Clamp01(at * 300f); }
            return sum;
        });
    }

    // A wave rolls in when a new page opens.
    public static AudioClip Whoosh()
    {
        System.Random dice = new System.Random(12);
        float a = 0f, b = 0f;
        return Clip("Whoosh", 0.75f, false, (t, i) =>
        {
            float hill = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.75f));
            a += (Noise(dice) - a) * (0.04f + 0.30f * hill); b += (a - b) * 0.03f;
            return (a - b) * hill * hill;
        });
    }

    // Cool, quiet music for the menu: a drum, a bass, soft chords and icy bells. 8 bars, then again.
    public static AudioClip MenuMusic()
    {
        const float beat = 60f / 104f;
        float[] roots = { 110f, 87.31f, 130.81f, 98f };                 // A, F, C, G
        float[][] chords = { new[] { 220f, 261.63f, 329.63f, 392f }, new[] { 174.61f, 220f, 261.63f, 329.63f }, new[] { 196f, 261.63f, 329.63f, 392f }, new[] { 196f, 246.94f, 293.66f, 392f } };
        int[] bells = { 0, 2, 3, 1, 2, 3, 0, 2 };
        System.Random dice = new System.Random(13);
        float hat = 0f, low = 0f, echo; int bars = 8, back = (int)(Rate * beat * 0.75f);
        float[] memory = new float[back];
        return Clip("Menu Music", beat * 4f * bars, true, (t, i) =>
        {
            float where = t / beat % (4f * bars), inBeat = where % 1f, sec = inBeat * beat;
            int bar = (int)(where / 4f), part = bar % 4; bool full = bar >= 2;
            float[] chord = chords[part];
            float drum = Mathf.Sin(2f * Mathf.PI * (48f * sec + 7f * (1f - Mathf.Exp(-sec * 28f)))) * Mathf.Exp(-sec * 7.5f) * 0.9f;
            float noise = Noise(dice); hat += (noise - hat) * 0.55f;
            float half = where * 2f % 1f / 2f * beat;
            float tick = (noise - hat) * Mathf.Exp(-half * 55f) * ((int)(where * 2f) % 2 == 1 ? 0.24f : 0.08f);
            float clap = (int)where % 2 == 1 && full ? (noise - hat * 0.6f) * Mathf.Exp(-sec * 19f) * 0.32f : 0f;
            float duck = 0.35f + 0.65f * Mathf.Clamp01(sec * 5f);
            float eighth = where * 2f % 1f / 2f * beat, b = roots[part] * 0.5f * ((int)(where * 2f) % 4 == 3 ? 2f : 1f);
            float bass = (Tone(b, t) + 0.45f * Tone(b * 2f, t) + 0.2f * Tone(b * 3f, t)) * Mathf.Exp(-eighth * 5f) * 0.42f * duck;
            float pad = 0f;
            for (int n = 0; n < 4; n++) pad += Tone(chord[n], t + 0.0004f * Mathf.Sin(t * 3f + n)) + 0.4f * Tone(chord[n] * 1.004f, t);
            low += (pad - low) * 0.25f; pad = low * 0.05f * duck;
            float sixth = where * 4f % 1f / 4f * beat; int step = (int)(where * 4f) % 8;
            float bell = full && step % 3 != 2 ? (Tone(chord[bells[step]] * 4f, sixth) + 0.3f * Tone(chord[bells[step]] * 8f, sixth)) * Mathf.Exp(-sixth * 15f) * 0.11f : 0f;
            echo = memory[i % back]; memory[i % back] = bell + echo * 0.45f;
            return drum + tick + clap + bass + pad + bell + echo * 0.6f;
        });
    }

    // ---------------------------------------------------------------- water, close to you

    // The strong jet behind the vehicle: a deep roar with a hiss, and drops that fall back on the water.
    public static AudioClip Jet()
    {
        System.Random dice = new System.Random(14);
        float a = 0f, b = 0f, c = 0f, drop = 0f, tone = 500f, age = 1f;
        return Clip("Jet", 4f, true, (t, i) =>
        {
            float noise = Noise(dice);
            a += (noise - a) * 0.5f; b += (a - b) * 0.09f; c += (b - c) * 0.012f;
            if (dice.NextDouble() < 0.0011) { drop = 0.12f + 0.25f * (float)dice.NextDouble(); tone = 350f + 1100f * (float)dice.NextDouble(); age = 0f; }
            age += 1f / Rate;
            float wobble = 0.75f + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 1.75f) + 0.10f * Mathf.Sin(t * 2f * Mathf.PI * 5.25f);
            return ((b - c) * 1.5f + (a - b) * 0.32f) * wobble + drop * Mathf.Sin(2f * Mathf.PI * tone * age * (1f + age * 5f)) * Mathf.Exp(-age * 38f) * 0.5f;
        });
    }

    // The big arctic sea in the menu: slow waves.
    public static AudioClip Sea()
    {
        System.Random dice = new System.Random(15);
        float a = 0f, b = 0f;
        return Clip("Sea", 12f, true, (t, i) =>
        {
            float wave = 0.25f + 0.75f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 6f), 2f) ;
            a += (Noise(dice) - a) * (0.03f + 0.10f * wave); b += (a - b) * 0.006f;
            return (a - b) * wave;
        });
    }
}
