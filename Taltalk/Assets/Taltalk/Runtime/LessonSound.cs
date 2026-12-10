using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Taltalk
{
    internal sealed class LessonSound : MonoBehaviour
    {
        private const string MuteKey = "Taltalk.settings.mute";
        private readonly Queue<AudioClip> narration = new Queue<AudioClip>();
        private readonly float[] speechSamples = new float[256];
        private AudioSource voice, effects;
        private AudioClip chime;
        private bool readingCount, suspended, suspendedVoice;

        public bool Muted => PlayerPrefs.GetInt(MuteKey, 0) != 0;
        public bool HasNarration => !Muted && (narration.Count > 0 || suspendedVoice || voice.isPlaying);
        internal float SpeechLevel { get; private set; }

        private void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            voice = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = effects.playOnAwake = false;
            voice.spatialBlend = effects.spatialBlend = 0;
            voice.volume = 1f;
            effects.volume = .13f;
            chime = Load("Chime");
        }

        public void ToggleMute()
        {
            PlayerPrefs.SetInt(MuteKey, Muted ? 0 : 1);
            PlayerPrefs.Save();
            if (Muted) Stop();
        }

        public void Prompt(string cue, string detail = null)
        {
            if (Muted) return;
            ClearNarration();
            Enqueue(cue);
            Enqueue(detail);
            PlayNext();
        }

        public void Then(string cue)
        {
            if (Muted) return;
            Enqueue(cue);
            PlayNext();
        }

        public void SpeakCount(int ordinal)
        {
            if (Muted || ordinal < 1 || ordinal > 20) return;
            if (!readingCount)
            {
                ClearNarration();
                readingCount = true;
            }
            Enqueue("Count" + ordinal.ToString("00", CultureInfo.InvariantCulture));
            PlayNext();
        }

        internal static string TotalCue(int count) => "CountTotal" + count.ToString("00", CultureInfo.InvariantCulture);

        public void Answer(bool last, int index, string solvedCue = null, string praiseCue = null)
        {
            if (Muted) return;
            // Finish the numbers already tapped before the praise, even after a quick answer.
            if (!readingCount) ClearNarration();
            readingCount = false;
            if (chime != null)
            {
                effects.Stop();
                effects.PlayOneShot(chime);
            }
            Enqueue(solvedCue);
            Enqueue(praiseCue ?? (last ? "Excellent" : index % 2 == 0 ? "Good" : "Nice"));
            PlayNext();
        }

        public void Stop()
        {
            ClearNarration();
            effects.Stop();
        }

        internal void Suspend(bool paused)
        {
            if (suspended == paused) return;
            suspended = paused;
            if (paused)
            {
                suspendedVoice = voice.isPlaying;
                if (suspendedVoice) voice.Pause();
                effects.Stop();
                return;
            }
            if (suspendedVoice && !Muted) voice.UnPause();
            suspendedVoice = false;
            PlayNext();
        }

        private void Update()
        {
            PlayNext();
            float level = 0;
            if (!Muted && voice.isPlaying)
            {
                voice.GetOutputData(speechSamples, 0);
                float energy = 0;
                for (int i = 0; i < speechSamples.Length; i++) energy += speechSamples[i] * speechSamples[i];
                float rms = Mathf.Sqrt(energy / speechSamples.Length);
                level = Mathf.InverseLerp(.025f, .22f, rms);
            }
            float speed = level >= SpeechLevel ? 19f : 11f;
            SpeechLevel = Mathf.MoveTowards(SpeechLevel, level, speed * Time.unscaledDeltaTime);
        }

        private void Enqueue(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            AudioClip clip = Load(cue);
            if (clip != null) narration.Enqueue(clip);
        }

        private void PlayNext()
        {
            if (suspended || Muted || narration.Count == 0 || voice.isPlaying) return;
            voice.clip = narration.Dequeue();
            voice.Play();
        }

        private void ClearNarration()
        {
            readingCount = false;
            suspendedVoice = false;
            narration.Clear();
            voice.Stop();
            SpeechLevel = 0;
        }

        private static AudioClip Load(string cue) => Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
    }
}
