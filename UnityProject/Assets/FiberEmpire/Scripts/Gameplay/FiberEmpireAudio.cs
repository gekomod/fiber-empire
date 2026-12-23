using UnityEngine;

namespace FiberEmpire.Gameplay
{
    // Engines and effects are synthesised at start-up; footsteps are Kenney's CC0 recordings.
    public sealed partial class FiberEmpireBootstrap
    {
        private const int Rate = 22050;
        private AudioSource ambientAudio, engineAudio, workAudio, effectAudio;
        private AudioClip vanClip, dieselClip, drillClip, successClip, clickClip, sparkClip, coinClip;
        private bool soundOn = true;
        private float stepDistance;
        private AudioSource stepAudio;
        private readonly AudioClip[] grassSteps = new AudioClip[5], hardSteps = new AudioClip[5];
        private int stepIndex;
        private Vector3 lastStepAt;

        private static AudioClip MakeClip(string name, float seconds, System.Func<float, System.Random, float> wave)
        {
            int count = (int)(seconds * Rate);
            var data = new float[count];
            var random = new System.Random(name.Length * 31 + count);
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(wave((float)i / Rate, random), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Tone(float t, float hz) { return Mathf.Sin(t * hz * Mathf.PI * 2f); }
        private static float Noise(System.Random r) { return (float)r.NextDouble() * 2f - 1f; }

        private AudioSource Source(bool loop, float volume, AudioClip clip = null)
        {
            var source = new GameObject("Audio").AddComponent<AudioSource>();
            source.loop = loop; source.volume = volume; source.clip = clip;
            source.spatialBlend = 0f; source.playOnAwake = false;
            return source;
        }

        private void BuildAudio()
        {
            soundOn = PlayerPrefs.GetInt("fe_sound", 1) == 1;
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();

            float low = 0f;
            // Whole numbers of cycles per second keep the loops seamless.
            vanClip = MakeClip("van", 1f, (t, r) =>
            {
                low += (Noise(r) - low) * .12f;
                float firing = .65f + .35f * Tone(t, 24f);
                return (Tone(t, 48f) * .45f + Tone(t, 96f) * .22f + Tone(t, 144f) * .1f + low * .35f) * firing;
            });
            float rumble = 0f;
            dieselClip = MakeClip("diesel", 1f, (t, r) =>
            {
                rumble += (Noise(r) - rumble) * .3f;
                float knock = Mathf.Pow(Mathf.Max(0f, Tone(t, 16f)), 6f);
                return Tone(t, 32f) * .4f + Tone(t, 64f) * .2f + rumble * (.15f + knock * .8f);
            });
            drillClip = MakeClip("drill", .5f, (t, r) => (Tone(t, 176f) * .3f + Tone(t, 352f) * .18f + Noise(r) * .25f) * (.7f + .3f * Tone(t, 28f)));
            successClip = MakeClip("success", .9f, (t, r) =>
            {
                float[] notes = { 523f, 659f, 784f, 1047f };
                int i = Mathf.Min(3, (int)(t / .13f));
                return (Tone(t, notes[i]) + .3f * Tone(t, notes[i] * 2f)) * .4f * Mathf.Exp(-(t - i * .13f) * 4f);
            });
            clickClip = MakeClip("click", .06f, (t, r) => Tone(t, 900f) * Mathf.Exp(-t * 80f) * .6f);
            coinClip = MakeClip("coin", .35f, (t, r) => Tone(t, t < .07f ? 988f : 1319f) * Mathf.Exp(-t * 9f) * .5f);
            float spit = 0f;
            sparkClip = MakeClip("spark", .5f, (t, r) =>
            {
                if (r.NextDouble() < .02) spit = 1f;
                spit *= .96f;
                return Noise(r) * spit * .7f + (t > .32f ? Tone(t, 1760f) * .25f : 0f);
            });

            float wind = 0f, chirp = -1f, pitch = 3000f;
            var ambient = MakeClip("countryside", 12f, (t, r) =>
            {
                wind += (Noise(r) - wind) * .015f;
                if (chirp < 0f && r.NextDouble() < .00006) { chirp = 0f; pitch = 2600f + (float)r.NextDouble() * 1800f; }
                float bird = 0f;
                if (chirp >= 0f)
                {
                    bird = Tone(chirp, pitch + Mathf.Sin(chirp * 55f) * 320f) * Mathf.Max(0f, Mathf.Sin(chirp * 28f)) * .18f;
                    chirp += 1f / Rate;
                    if (chirp > .45f) chirp = -1f;
                }
                float edge = Mathf.Clamp01(Mathf.Min(t, 12f - t) * 2f);
                return (wind * 1.3f + bird) * edge;
            });

            ambientAudio = Source(true, .35f, ambient);
            engineAudio = Source(true, .5f, vanClip);
            workAudio = Source(true, .25f, drillClip);
            effectAudio = Source(false, .8f);
            stepAudio = Source(false, .45f);
            for (int i = 0; i < 5; i++)
            {
                grassSteps[i] = Resources.Load<AudioClip>("FiberEmpire/Sounds/step_grass_" + i);
                hardSteps[i] = Resources.Load<AudioClip>("FiberEmpire/Sounds/step_concrete_" + i);
            }
            ApplySound();
        }

        private void ApplySound()
        {
            AudioListener.volume = soundOn ? 1f : 0f;
            if (ambientAudio && !ambientAudio.isPlaying) ambientAudio.Play();
        }

        private void ToggleSound()
        {
            soundOn = !soundOn;
            PlayerPrefs.SetInt("fe_sound", soundOn ? 1 : 0);
            ApplySound();
        }

        private void PlaySound(AudioClip clip)
        {
            if (effectAudio && clip) effectAudio.PlayOneShot(clip);
        }

        private void SetLoop(AudioSource source, bool on)
        {
            if (!source) return;
            if (on && !source.isPlaying) source.Play();
            else if (!on && source.isPlaying) source.Stop();
        }

        private void UpdateAudio()
        {
            bool engine = started && (driving || operating);
            SetLoop(engineAudio, engine);
            var motor = operating ? dieselClip : vanClip;
            if (engineAudio && engineAudio.clip != motor) { engineAudio.Stop(); engineAudio.clip = motor; if (engine) engineAudio.Play(); }
            if (engine)
            {
                float load = Mathf.Abs(vanSpeed) / TopSpeed;
                // Three gears: the revs climb and fall back as the van speeds up.
                float gear = load * 3f - Mathf.Floor(Mathf.Min(load * 3f, 2f));
                engineAudio.pitch = .8f + gear * .75f + load * .5f;
                engineAudio.volume = .35f + load * .3f;
                if (operating) { engineAudio.pitch = Working ? 1.35f : 1f + load; engineAudio.volume = .55f; }
            }
            SetLoop(workAudio, started && (boring > 0f || Working && !operating));

            if (!started || driving || onLadder || !player) return;
            var at = player.transform.position;
            var moved = at - lastStepAt; moved.y = 0f;
            lastStepAt = at;
            if (moved.magnitude > 1f) return;   // teleport
            stepDistance += moved.magnitude;
            if (stepDistance < (running ? 1.25f : .78f)) return;
            stepDistance = 0f;
            var bank = Paved(at.x, at.z) ? hardSteps : grassSteps;
            // Never the same recording twice in a row, with a slightly different pitch.
            stepIndex = (stepIndex + 1 + UnityEngine.Random.Range(0, 3)) % bank.Length;
            stepAudio.pitch = .92f + UnityEngine.Random.Range(0, 100) * .0016f;
            if (bank[stepIndex]) stepAudio.PlayOneShot(bank[stepIndex]);
        }
    }
}
