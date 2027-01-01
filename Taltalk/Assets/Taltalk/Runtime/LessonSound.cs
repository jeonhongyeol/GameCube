using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Taltalk
{
    internal sealed class LessonSound : MonoBehaviour
    {
        private const string MuteKey = "Taltalk.settings.mute";
        private readonly Queue<AudioClip> narration = new Queue<AudioClip>();
        private readonly float[] speechSamples = new float[1024];
        private AudioSource voice, effects, pausedPreview;
        private AudioClip chime, previewTranslation;
        private string playingCue;
        private bool readingCount, suspended, suspendedVoice, withPanda;
        private bool appPaused, storyPaused;

        public bool Muted => PlayerPrefs.GetInt(MuteKey, 0) != 0;
        public bool HasNarration => !Muted && (narration.Count > 0 || suspendedVoice || voice.isPlaying);
        internal float SpeechLevel { get; private set; }
        internal float StoryVoiceProgress(string cue) => playingCue == cue && voice.isPlaying && voice.clip != null && voice.clip.length > 0
            ? voice.time / voice.clip.length : -1;

        internal void StoryEffect(Core.BookEffect effect)
        {
            if (Muted || suspended || effects.isPlaying) return;
            var clip = Resources.Load<AudioClip>("Taltalk/Books/Effects/" + effect);
            if (clip != null) effects.PlayOneShot(clip);
        }

        internal void ReplayStory(string cue, string translation = null)
        {
            if (Muted || appPaused) return;
            if (!storyPaused)
            {
                Prompt(cue, translation);
                return;
            }
            // Let parents review a word without losing the paused sentence or starting the clock.
            if (pausedPreview == null)
            {
                pausedPreview = gameObject.AddComponent<AudioSource>();
                pausedPreview.playOnAwake = false;
                pausedPreview.volume = voice.volume;
            }
            pausedPreview.clip = Load(cue);
            previewTranslation = translation == null ? null : Load(translation);
            if (pausedPreview.clip != null) pausedPreview.Play();
        }

        private void StopPreview()
        {
            previewTranslation = null;
            if (pausedPreview != null) pausedPreview.Stop();
        }

        internal void SetCompanion(bool panda) => withPanda = panda;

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

        public void PromptChain(params string[] cues)
        {
            if (Muted || cues == null || cues.Length == 0) return;
            ClearNarration();
            for (int i = 0; i < cues.Length; i++) Enqueue(cues[i]);
            PlayNext();
        }

        public void SpeakWrong(string tappedText, string targetText, string targetCue,
            bool isWord = false, bool englishPictures = false)
        {
            if (Muted) return;
            string tappedCue = OptionSpeechCue(tappedText, englishPictures);
            string resolvedTarget = string.IsNullOrEmpty(targetCue)
                ? OptionSpeechCue(targetText, englishPictures)
                : targetCue;
            string middle = isWord ? "WrongWordPicked" : "WrongLetterPicked";
            PromptChain(tappedCue, middle, resolvedTarget);
        }

        internal static bool HasKoreanBatchim(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            char last = text[text.Length - 1];
            if (last >= '\uAC00' && last <= '\uD7A3')
                return ((last - '\uAC00') % 28) != 0;
            if (last >= '\u3131' && last <= '\u314E')
                return true;
            return false;
        }

        internal static string OptionSpeechCue(string text, bool englishPictures = false)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text.Length == 2 && text[0] >= 'A' && text[0] <= 'Z' && text[1] == char.ToLowerInvariant(text[0]))
                return "EnglishLetter" + text[0];
            if (text.Length == 1)
            {
                char ch = text[0];
                if (ch >= '\uAC00' && ch <= '\uD7A3') return Taltalk.Core.HangulPhonetics.SyllableCue(ch);
                if (ch >= '\u3131' && ch <= '\u314E') return "ConsonantU" + ((int)ch).ToString("X4", CultureInfo.InvariantCulture);
                if ((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z'))
                    return "EnglishLetter" + char.ToUpperInvariant(ch);
            }
            var wordEntry = Taltalk.Core.WordCatalog.ByWord(text);
            if (wordEntry != null) return wordEntry.Cue;
            if (englishPictures && text.Length > 1)
            {
                string key = char.ToUpperInvariant(text[0]) + text.Substring(1).ToLowerInvariant();
                return "EnglishWord" + key;
            }
            return null;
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

        public void Answer(string solvedCue, string praiseCue)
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
            Enqueue(praiseCue);
            PlayNext();
        }

        public void Stop()
        {
            ClearNarration();
            effects.Stop();
            SetStoryPaused(false);
        }

        internal void Suspend(bool paused)
        {
            if (paused) StopPreview();
            appPaused = paused;
            ApplyPause(appPaused || storyPaused);
        }

        internal void SetStoryPaused(bool paused)
        {
            if (!paused) StopPreview();
            storyPaused = paused;
            ApplyPause(appPaused || storyPaused);
        }

        private void ApplyPause(bool paused)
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
            if (previewTranslation != null && storyPaused && !appPaused && !Muted && !pausedPreview.isPlaying)
            {
                pausedPreview.clip = previewTranslation;
                previewTranslation = null;
                pausedPreview.Play();
            }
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
            float speed = level >= SpeechLevel ? 16f : 8f;
            SpeechLevel = Mathf.Lerp(SpeechLevel, level, 1 - Mathf.Exp(-speed * Mathf.Min(Time.unscaledDeltaTime, .05f)));
        }

        private void Enqueue(string cue)
        {
            if (string.IsNullOrEmpty(cue)) return;
            AudioClip clip = Load(cue, withPanda);
            if (clip != null) narration.Enqueue(clip);
        }

        private void PlayNext()
        {
            if (suspended || Muted || narration.Count == 0 || voice.isPlaying) return;
            voice.clip = narration.Dequeue();
            playingCue = voice.clip.name;
            voice.Play();
        }

        private void ClearNarration()
        {
            readingCount = false;
            suspendedVoice = false;
            narration.Clear();
            voice.Stop();
        }

        private static AudioClip Load(string cue, bool panda = false)
        {
            if (panda)
            {
                var companionClip = Resources.Load<AudioClip>("Taltalk/Audio/Panda/" + cue);
                if (companionClip != null) return companionClip;
            }
            return Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
        }
    }
}
