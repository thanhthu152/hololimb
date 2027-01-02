using UnityEngine;

namespace HoloLimb.MagicPiano
{
    // One precomputed PCM clip per note. The short attack and the faster decay of upper
    // partials give each strike a hammer transient and a softer, sustained body.
    public sealed class PianoAudio
    {
        public static readonly float[] Hertz = { 261.6256f, 293.6648f, 329.6276f, 349.2282f, 391.9954f, 440f, 493.8833f };
        const int Rate = 32000;
        const int Samples = Rate * 2;
        readonly AudioClip[] clips = new AudioClip[7];
        readonly AudioSource[] voices = new AudioSource[5];
        int cursor;

        public PianoAudio(GameObject host)
        {
            var samples = new float[Samples];
            for (int i = 0; i < clips.Length; i++)
            {
                Synthesize(Hertz[i], samples);
                clips[i] = AudioClip.Create(PianoSession.Notes[i] + "4", Samples, 1, Rate, false);
                clips[i].SetData(samples, 0);
            }
            for (int i = 0; i < voices.Length; i++)
            {
                var voice = host.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0;
                voices[i] = voice;
            }
        }

        static void Synthesize(float frequency, float[] samples)
        {
            System.Array.Clear(samples, 0, samples.Length);
            AddPartial(samples, frequency, .51f, 2.1);
            AddPartial(samples, frequency * 1.0021f, .14f, 2.6);
            AddPartial(samples, frequency * 2.0008f, .18f, 3.2);
            AddPartial(samples, frequency * 3.003f, .105f, 4.5);
            AddPartial(samples, frequency * 4.008f, .055f, 6.7);
            AddPartial(samples, frequency * 6.023f, .07f, 25);
            for (int i = 0; i < samples.Length; i++)
            {
                float attack = Mathf.Min(1, i / (Rate * .005f));
                float release = Mathf.Min(1, (samples.Length - 1 - i) / (Rate * .13f));
                samples[i] *= attack * release * .90f;
            }
        }

        static void AddPartial(float[] samples, double hz, double amplitude, double damping)
        {
            double phase = hz * 2 * System.Math.PI / Rate;
            double decay = System.Math.Exp(-damping / Rate);
            double c = System.Math.Cos(phase) * decay, s = System.Math.Sin(phase) * decay;
            double x = amplitude, y = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] += (float)y;
                double next = x * c - y * s;
                y = x * s + y * c;
                x = next;
            }
        }

        public void Play(int key, float volume)
        {
            var voice = voices[cursor];
            cursor = (cursor + 1) % voices.Length;
            voice.clip = clips[key];
            voice.volume = Mathf.Clamp(volume, 0, .20f); // five simultaneous voices stay below full scale
            voice.Play();
        }

        public void Stop()
        {
            foreach (var voice in voices) voice.Stop();
        }

        public void Dispose()
        {
            foreach (var clip in clips) Object.Destroy(clip);
        }
    }
}
