using System.Collections.Generic;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>Every sound effect in the game. Most are files in Resources/Audio/Sfx (named in lower_snake_case).</summary>
    public enum Sfx
    {
        ButtonClick,
        PickUp,
        PutDown,
        PlacedRight,
        Hm,
        Command,
        Faster,
        TimerTick,
        WrongMove,
        TimeUp,
        Saved,
        Streak,
        Badge,
        Fail,
        CardOpen,
        CardClose,
        RecordScratch,
        PillPlop,
        StripDip,
        SprayClatter,
        ArrowStep,
        StepDone,

        // Made in code (no file): see Synth below.
        SprayHiss,
        PhoneRing
    }

    public enum MusicTrack
    {
        None,
        Party,    // Resources/Audio/Music/party_theme
        Rounds,   // Resources/Audio/Music/rounds_theme
        GameOver  // Resources/Audio/Music/game_over_theme
    }

    /// <summary>
    /// Music and sound effects. Builds itself the first time anything plays.
    /// Music crossfades between tracks. M toggles mute (saved between visits).
    /// To change a sound, replace the file in Resources/Audio with one of the same name.
    /// </summary>
    public class Sound : MonoBehaviour
    {
        private const float MusicVolume = 0.45f;
        private const float RoundsMusicVolume = 0.28f; // quieter while playing so effects stand out
        private const float SfxVolume = 0.8f;
        private const int Voices = 10;
        private const int SampleRate = 44100;
        private const string MutedKey = "MonsterRescue.Muted";

        private static Sound instance;

        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private readonly Dictionary<char, AudioClip> dtmf = new Dictionary<char, AudioClip>();
        private AudioSource[] voices;
        private int nextVoice;

        private AudioSource musicA;
        private AudioSource musicB;
        private MusicTrack track = MusicTrack.None;
        private float fadeSpeed = 1f;
        private float targetA;
        private float targetB;
        private bool muted;
        private bool aIsCurrent;
        private AudioSource pendingMusic;
        private readonly Dictionary<MusicTrack, AudioClip> musicClips = new Dictionary<MusicTrack, AudioClip>();

        public static bool Muted
        {
            get => Instance.muted;
            set
            {
                Instance.muted = value;
                AudioListener.volume = value ? 0f : 1f;
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
            }
        }

        private static Sound Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Sound");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<Sound>();
                    instance.Build();
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            _ = Instance;
        }

        /// <summary>Plays a sound effect. delay is in seconds.</summary>
        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f, float delay = 0f)
        {
            Instance.PlayClip(Instance.Clip(sfx), volume, pitch, delay);
        }

        /// <summary>Phone keypad tone for a digit (0-9, * or #).</summary>
        public static void KeyTone(char digit)
        {
            var self = Instance;
            if (!self.dtmf.TryGetValue(digit, out var clip))
            {
                clip = Synth.Dtmf(digit);
                self.dtmf[digit] = clip;
            }
            self.PlayClip(clip, 0.6f, 1f, 0f);
        }

        /// <summary>Crossfades to a music track. Does nothing if it is already playing.</summary>
        public static void Music(MusicTrack next, float fadeSeconds = 0.8f)
        {
            Instance.SwitchMusic(next, fadeSeconds);
        }

        /// <summary>Fades the music out.</summary>
        public static void StopMusic(float fadeSeconds = 0.5f)
        {
            Instance.SwitchMusic(MusicTrack.None, fadeSeconds);
        }

        private void Build()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>(); // the code-built camera has none
            }

            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = NewSource(false);
            }
            musicA = NewSource(true);
            musicB = NewSource(true);

            muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            AudioListener.volume = muted ? 0f : 1f;

            // In a web build, sounds load in the background. Start loading every one now, so the first time
            // each plays it is ready (otherwise that first play is silent).
            foreach (Sfx sfx in System.Enum.GetValues(typeof(Sfx)))
            {
                Clip(sfx)?.LoadAudioData();
            }
            foreach (MusicTrack t in System.Enum.GetValues(typeof(MusicTrack)))
            {
                if (t != MusicTrack.None)
                {
                    MusicClip(t)?.LoadAudioData();
                }
            }
        }

        private AudioSource NewSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        private AudioClip Clip(Sfx sfx)
        {
            if (clips.TryGetValue(sfx, out var clip))
            {
                return clip;
            }

            switch (sfx)
            {
                case Sfx.SprayHiss: clip = Synth.Hiss(); break;
                case Sfx.PhoneRing: clip = Synth.Ring(); break;
                default:
                    clip = Resources.Load<AudioClip>("Audio/Sfx/" + FileName(sfx.ToString()));
                    if (clip == null)
                    {
                        Debug.LogWarning("[Monster Rescue] Missing sound: Resources/Audio/Sfx/" + FileName(sfx.ToString()));
                    }
                    break;
            }

            clips[sfx] = clip;
            return clip;
        }

        /// <summary>"RecordScratch" -> "record_scratch".</summary>
        private static string FileName(string name)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsUpper(c) && i > 0)
                {
                    sb.Append('_');
                }
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        private void PlayClip(AudioClip clip, float volume, float pitch, float delay)
        {
            if (clip == null)
            {
                return;
            }
            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData(); // still loading (web build): skip this one rather than play nothing
                return;
            }

            // Use a free voice, or the oldest one if all are busy.
            AudioSource source = null;
            for (int i = 0; i < Voices; i++)
            {
                var candidate = voices[(nextVoice + i) % Voices];
                if (!candidate.isPlaying)
                {
                    source = candidate;
                    break;
                }
            }
            if (source == null)
            {
                source = voices[nextVoice];
            }
            nextVoice = (nextVoice + 1) % Voices;

            source.Stop();
            source.clip = clip;
            source.volume = SfxVolume * volume;
            source.pitch = pitch;
            if (delay > 0f)
            {
                source.PlayDelayed(delay);
            }
            else
            {
                source.Play();
            }
        }

        private void SwitchMusic(MusicTrack next, float fadeSeconds)
        {
            if (next == track)
            {
                return;
            }
            track = next;
            fadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);

            // The current source fades out; the other one starts the new track and fades in.
            var outgoing = aIsCurrent ? musicA : musicB;
            var incoming = aIsCurrent ? musicB : musicA;

            SetTarget(outgoing, 0f);
            if (next == MusicTrack.None)
            {
                return;
            }

            if (pendingMusic == outgoing)
            {
                pendingMusic = null;
            }

            var clip = MusicClip(next);
            if (clip == null)
            {
                Debug.LogWarning("[Monster Rescue] Missing music: Resources/Audio/Music/" + MusicFile(next));
                SetTarget(incoming, 0f);
                return;
            }

            incoming.clip = clip;
            incoming.volume = 0f;
            if (clip.loadState == AudioDataLoadState.Loaded)
            {
                incoming.Play();
                pendingMusic = null;
            }
            else
            {
                clip.LoadAudioData();
                pendingMusic = incoming; // Update starts it once it has loaded
            }
            aIsCurrent = incoming == musicA;
            SetTarget(incoming, next == MusicTrack.Rounds ? RoundsMusicVolume : MusicVolume);
        }

        private AudioClip MusicClip(MusicTrack t)
        {
            if (!musicClips.TryGetValue(t, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/Music/" + MusicFile(t));
                musicClips[t] = clip;
            }
            return clip;
        }

        private void SetTarget(AudioSource source, float volume)
        {
            if (source == musicA)
            {
                targetA = volume;
            }
            else
            {
                targetB = volume;
            }
        }

        private static string MusicFile(MusicTrack t)
        {
            switch (t)
            {
                case MusicTrack.Party: return "party_theme";
                case MusicTrack.Rounds: return "rounds_theme";
                case MusicTrack.GameOver: return "game_over_theme";
                default: return "";
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.M))
            {
                Muted = !muted;
            }

            if (pendingMusic != null && pendingMusic.clip != null && pendingMusic.clip.loadState == AudioDataLoadState.Loaded)
            {
                pendingMusic.volume = 0f; // fade in from silence
                pendingMusic.Play();
                pendingMusic = null;
            }

            Fade(musicA, targetA);
            Fade(musicB, targetB);
        }

        private void Fade(AudioSource source, float target)
        {
            // unscaledDeltaTime so music still fades if the game is ever paused.
            source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * MusicVolume * Time.unscaledDeltaTime);
            if (target <= 0f && source.volume <= 0f && source.isPlaying)
            {
                source.Stop();
            }
        }

        /// <summary>Small sounds made in code, for things the Kenney packs don't have.</summary>
        private static class Synth
        {
            /// <summary>Two-tone phone keypad beep.</summary>
            public static AudioClip Dtmf(char digit)
            {
                float low, high;
                Tones(digit, out low, out high);
                return Make("tone_" + digit, 0.14f, (t, i, n) =>
                {
                    float env = Envelope(i, n, 0.005f, 0.03f);
                    return env * 0.5f * (Mathf.Sin(2f * Mathf.PI * low * t) + Mathf.Sin(2f * Mathf.PI * high * t));
                });
            }

            /// <summary>Short soft spray: noise that swells then fades, with the low end rolled off.</summary>
            public static AudioClip Hiss()
            {
                var random = new System.Random(7);
                float last = 0f;
                return Make("spray_hiss", 0.55f, (t, i, n) =>
                {
                    float white = (float)(random.NextDouble() * 2.0 - 1.0);
                    float high = white - last; // simple high-pass so it sounds like air, not rumble
                    last = white;
                    float env = Envelope(i, n, 0.06f, 0.3f);
                    return high * 0.45f * env;
                });
            }

            /// <summary>Phone ringback: 440 + 480 Hz for about a second.</summary>
            public static AudioClip Ring()
            {
                return Make("phone_ring", 1.1f, (t, i, n) =>
                {
                    float env = Envelope(i, n, 0.02f, 0.08f);
                    return env * 0.35f * (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t));
                });
            }

            private delegate float Wave(float t, int i, int n);

            private static AudioClip Make(string name, float seconds, Wave wave)
            {
                int n = Mathf.CeilToInt(seconds * SampleRate);
                var data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    data[i] = Mathf.Clamp(wave((float)i / SampleRate, i, n), -1f, 1f);
                }
                var clip = AudioClip.Create(name, n, 1, SampleRate, false);
                clip.SetData(data, 0);
                return clip;
            }

            /// <summary>Linear fade in over attack seconds and out over release seconds.</summary>
            private static float Envelope(int i, int n, float attack, float release)
            {
                float t = (float)i / SampleRate;
                float left = (float)(n - i) / SampleRate;
                return Mathf.Clamp01(t / attack) * Mathf.Clamp01(left / release);
            }

            private static void Tones(char digit, out float low, out float high)
            {
                const string keys = "123456789*0#";
                float[] lows = { 697f, 770f, 852f, 941f };
                float[] highs = { 1209f, 1336f, 1477f };
                int index = keys.IndexOf(digit);
                if (index < 0)
                {
                    index = 0;
                }
                low = lows[index / 3];
                high = highs[index % 3];
            }
        }
    }
}
