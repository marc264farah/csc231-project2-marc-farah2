using UnityEngine;
using System.Collections.Generic;
using Cue = NeonVeil.NeonAudio.Cue;

namespace NeonVeil
{
    // Short suit, scanner and machinery sounds. Precompute once per chapter.
    internal sealed class SignalBank
    {
        private readonly Dictionary<Cue, AudioClip> clips = new();
        public AudioClip Get(Cue cue) => clips.TryGetValue(cue, out var clip) ? clip : null;

        public SignalBank()
        {
            Add(Cue.ShieldOn, .24f, 270, 660, .22f);
            Add(Cue.Absorb, .22f, 480, 96, .29f, .34f);
            Add(Cue.BreakReady, .38f, 660, 660, .21f, 0, 1.5f);
            Add(Cue.Scan, .35f, 392, 392, .18f, 0, 1.26f);
            Add(Cue.Alarm, .82f, 180, 380, .19f, .07f);
            Add(Cue.Motor, .56f, 66, 142, .23f, .26f);
            Add(Cue.HazardWarning, .24f, 325, 515, .22f, .03f, 1.5f);
            Add(Cue.Press, .27f, 130, 48, .35f, .58f);
            Add(Cue.Blue, .16f, 460, 550, .25f);
            Add(Cue.BlueTwo, .16f, 620, 760, .25f);
            Add(Cue.Sweep, .21f, 850, 72, .32f, .25f);
            Add(Cue.Rift, .74f, 80, 290, .25f, .10f, 1.06f);
            Add(Cue.Rumble, .66f, 148, 38, .42f, .33f);
        }

        private void Add(Cue id, float duration, float from, float to, float gain, float grit = 0, float harmony = 0)
        {
            const int rate = 24000;
            float[] data = new float[Mathf.RoundToInt(duration * rate)];
            var rng = new System.Random((int)id);
            float phase = 0, noise = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                phase += 2 * Mathf.PI * Mathf.Lerp(from, to, t) / rate;
                noise = Mathf.Lerp(noise, (float)rng.NextDouble() * 2 - 1, .25f);
                float voice = Mathf.Sin(phase) + .27f * Mathf.Sin(phase * 2.01f) + .5f * Mathf.Sin(phase * harmony);
                float env = Mathf.Min(1, i / 180f) * (1 - t) * (1 - t);
                data[i] = gain * env * (voice + 3 * grit * noise);
            }
            var clip = AudioClip.Create(id.ToString(), data.Length, 1, rate, false);
            clip.SetData(data, 0);
            clips.Add(id, clip);
        }
        public void Release() { foreach (var clip in clips.Values) Object.Destroy(clip); }
    }
}
