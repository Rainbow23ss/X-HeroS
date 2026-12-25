using System.Collections.Generic;
using UnityEngine;

namespace XHeroS.App
{
    // Sfx: Resources/Audio/Sfx/<name>. Music: Resources/Audio/Music/<name>. Missing clips are reported once.
    public class Sound : MonoBehaviour
    {
        static Sound I;
        const int Voices = 16;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly AudioSource[] decks = new AudioSource[2];
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        int nextVoice, deck;
        string track = "";

        public static float MusicVolume { get; private set; } = 0.6f;
        public static float SfxVolume { get; private set; } = 0.8f;

        public static void Init(GameObject host)
        {
            I = host.AddComponent<Sound>();
            for (int i = 0; i < Voices; i++) I.voices[i] = I.NewSource(false);
            for (int i = 0; i < 2; i++) { I.decks[i] = I.NewSource(true); I.decks[i].volume = 0; }
            MusicVolume = PlayerPrefs.GetFloat("music", 0.6f);
            SfxVolume = PlayerPrefs.GetFloat("sfx", 0.8f);
        }

        public static void SetVolumes(float music, float sfx)
        {
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            PlayerPrefs.SetFloat("music", MusicVolume);
            PlayerPrefs.SetFloat("sfx", SfxVolume);
        }

        public static void Play(string name, float volume = 1, float pitchJitter = 0.05f)
        {
            var clip = I == null ? null : I.Load("Audio/Sfx/" + name);
            if (clip == null || Tour.Active) return; // the clip is still looked up, so a missing one is reported
            var v = I.voices[I.nextVoice];
            I.nextVoice = (I.nextVoice + 1) % Voices;
            v.clip = clip;
            v.pitch = 1 + Random.Range(-pitchJitter, pitchJitter);
            v.volume = volume * SfxVolume;
            v.Play();
        }

        public static void Music(string name)
        {
            if (I == null || I.track == name) return;
            I.track = name;
            I.deck = 1 - I.deck;
            var d = I.decks[I.deck];
            d.clip = I.Load("Audio/Music/" + name);
            if (d.clip != null && !Tour.Active) d.Play();
        }

        void Update()
        {
            for (int i = 0; i < 2; i++)
            {
                float target = i == deck ? MusicVolume * 0.7f : 0;
                decks[i].volume = Mathf.MoveTowards(decks[i].volume, target, Time.unscaledDeltaTime * 0.8f);
                if (i != deck && decks[i].isPlaying && decks[i].volume <= 0) decks[i].Stop();
            }
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.ignoreListenerPause = true;
            return s;
        }

        AudioClip Load(string path)
        {
            if (clips.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>(path);
            if (c == null) Debug.LogWarning("XH_MISSING " + path);
            return clips[path] = c;
        }
    }
}
