using UnityEngine;

namespace MooBox
{
    /// <summary>What a player sees and hears of one box: eyes that roll, flapping ears, the mouth, the lamp and the sounds.</summary>
    internal sealed class CowLook
    {
        /// <summary>A value on a spring: it follows with a wobble.</summary>
        struct Spring
        {
            internal float At;
            float speed;
            internal float To(float target, float stiff, float damp, float dt)
            {
                dt = Mathf.Min(dt, .033f);
                speed += ((target - At) * stiff - speed * damp) * dt;
                return At += speed * dt;
            }
            internal void Kick(float v) => speed += v;
        }

        // The way the red button sinks, from the model (it sits 1.08 rad to the cow's left).
        static readonly Vector3 press = new Vector3(Mathf.Sin(1.08f), 0, -Mathf.Cos(1.08f)) * .006f;
        const float Loud = 3f, Far = 28f, CutTime = .2f;

        readonly MooItem item;
        readonly Transform root, jaw, lidL, lidR, pupilL, pupilR, earL, earR, button;
        readonly Vector3 rest, buttonRest;
        readonly Material lamp;
        readonly Light glow;
        readonly AudioSource voice, small;
        Spring eyeX, eyeY, ears;
        Clip playing, waiting;
        float waitUntil, pitch = 1, cutAt = -1, blinkAt, mouth;

        internal CowLook(MooItem item, Transform look)
        {
            this.item = item;
            root = look;
            rest = look.localPosition;
            jaw = look.Find("Jaw");
            lidL = look.Find("LidL"); lidR = look.Find("LidR");
            pupilL = look.Find("PupilL"); pupilR = look.Find("PupilR");
            earL = look.Find("EarL"); earR = look.Find("EarR");
            button = look.Find("Button");
            buttonRest = button.localPosition;
            var led = look.Find("Led");
            lamp = led.GetComponent<Renderer>().material;
            lamp.EnableKeyword("_EMISSION");
            glow = led.gameObject.AddComponent<Light>();
            glow.color = new Color(1, .12f, .06f);
            glow.range = .7f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            blinkAt = Time.time + Random.Range(1f, 5f);
            var sources = item.GetComponents<AudioSource>(); // the last two are ours, see MooPrefab.AddSounds
            voice = Source(sources[sources.Length - 2]);
            small = Source(sources[sources.Length - 1]);
        }

        static AudioSource Source(AudioSource a)
        {
            a.spatialBlend = 1;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = Loud;
            a.maxDistance = Far;
            a.dopplerLevel = 0;
            a.playOnAwake = false;
            if (AudioManager.instance && AudioManager.instance.SoundMasterGroup) a.outputAudioMixerGroup = AudioManager.instance.SoundMasterGroup;
            return a;
        }

        internal void Dispose() { if (lamp) Object.Destroy(lamp); }

        internal void Play(Cue cue, float at)
        {
            switch (cue)
            {
                case Cue.Moo:
                    pitch = at;
                    waiting = item.Tape != null && ModConfig.PlayTapes.Value ? item.Tape.Clip : Clip.Moo;
                    waitUntil = Time.time + 1;
                    cutAt = -1;
                    ears.Kick(260);
                    break;
                case Cue.Cut:
                    waiting = null;
                    if (voice.isPlaying) cutAt = Time.time;
                    break;
                case Cue.Recharge:
                    if (Clip.Wheeze.Ready) small.PlayOneShot(Clip.Wheeze.Audio, ModConfig.Volume.Value);
                    break;
            }
        }

        void Sound()
        {
            if (waiting != null)
            {
                if (waiting.Ready)
                {
                    playing = waiting;
                    waiting = null;
                    voice.clip = playing.Audio;
                    voice.Play();
                }
                else if (Time.time > waitUntil) waiting = null;
            }
            if (!voice.isPlaying) { playing = null; cutAt = -1; mouth = 0; return; }
            float left = cutAt < 0 ? 1 : 1 - (Time.time - cutAt) / CutTime;
            if (left <= 0) { voice.Stop(); return; }
            // Turned back too soon, it chokes: the pitch falls with the breath.
            voice.pitch = pitch * (.55f + .45f * left);
            voice.volume = Mathf.Clamp01(ModConfig.Volume.Value) * left;
            var shape = playing?.Mouth;
            int k = (int)(voice.time * 50);
            mouth = shape != null && k < shape.Length ? shape[k] * left : 0;
        }

        internal void Tick(float dt)
        {
            Sound();
            var down = root.InverseTransformDirection(Vector3.down);
            float over = Mathf.Clamp01((down.y + 1) * .5f), shake = mouth * Mathf.Sin(Time.time * 95);

            // Loose pupils: they roll to the lowest point of the eye.
            float x = eyeX.To(Mathf.Lerp(5, -38, over), 160, 9, dt) + 3 * shake, y = eyeY.To(34 * down.x, 160, 9, dt);
            pupilL.localRotation = Quaternion.Euler(x, y, 0);
            pupilR.localRotation = Quaternion.Euler(x + 4 * shake, y, 0);

            float blink = 0;
            if (Time.time > blinkAt)
            {
                float t = (Time.time - blinkAt) / .16f;
                blink = t < 1 ? Mathf.Sin(Mathf.PI * t) : 0;
                if (t >= 1) blinkAt = Time.time + Random.Range(2f, 6f);
            }
            float lid = Mathf.Lerp(Mathf.Lerp(0, -32, over), 36, blink);
            lidL.localRotation = lidR.localRotation = Quaternion.Euler(lid, 0, 0);

            float flap = ears.To(20 * over, 130, 6, dt) + 7 * shake;
            earL.localRotation = Quaternion.Euler(0, 0, flap);
            earR.localRotation = Quaternion.Euler(0, 0, -flap);

            jaw.localRotation = Quaternion.Euler(24 * mouth, 0, 0);
            root.localPosition = rest + new Vector3(.0018f * shake, 0, 0);
            root.localScale = new Vector3(1 - .02f * mouth, 1 + .035f * mouth, 1 - .02f * mouth);

            bool on = item.Recording;
            button.localPosition = on ? buttonRest + press : buttonRest;
            bool lit = on && Mathf.Repeat(Time.time, .5f) < .34f;
            if (glow.enabled != lit)
            {
                glow.enabled = lit;
                lamp.SetColor("_EmissionColor", lit ? new Color(3.2f, .25f, .12f) : Color.black);
            }
        }
    }
}
