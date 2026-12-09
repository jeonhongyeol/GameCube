using System.Collections;
using UnityEngine;

namespace Taltalk
{
    internal sealed class LessonSound : MonoBehaviour
    {
        private const string MuteKey = "Taltalk.settings.mute";
        private AudioSource voice, effects;
        private AudioClip chime;
        private Coroutine queuedPraise;
        public bool Muted => PlayerPrefs.GetInt(MuteKey, 0) != 0;

        private void Awake()
        {
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            voice = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = effects.playOnAwake = false;
            voice.spatialBlend = effects.spatialBlend = 0;
            voice.volume = .65f;
            effects.volume = .24f;
            chime = Resources.Load<AudioClip>("Taltalk/Audio/Chime");
        }

        public void ToggleMute()
        {
            PlayerPrefs.SetInt(MuteKey, Muted ? 0 : 1);
            PlayerPrefs.Save();
            if (Muted) Stop();
        }

        public void Prompt(string cue)
        {
            CancelPraise();
            if (Muted) return;
            PlayVoice(Load(cue));
        }

        public void Answer(bool last, int index, string solvedCue = null)
        {
            CancelPraise();
            if (Muted) return;
            if (chime != null)
            {
                effects.Stop();
                effects.PlayOneShot(chime);
            }
            string praise = last ? "Excellent" : index % 2 == 0 ? "Good" : "Nice";
            var word = solvedCue == null ? null : Load(solvedCue);
            if (word == null) PlayVoice(Load(praise));
            else
            {
                PlayVoice(word);
                queuedPraise = StartCoroutine(PraiseAfter(word.length, praise));
            }
        }

        public void Stop()
        {
            CancelPraise();
            voice.Stop();
            effects.Stop();
        }

        private static AudioClip Load(string cue) => Resources.Load<AudioClip>("Taltalk/Audio/" + cue);

        private void PlayVoice(AudioClip clip)
        {
            voice.Stop();
            voice.clip = clip;
            if (clip != null) voice.Play();
        }

        private IEnumerator PraiseAfter(float seconds, string cue)
        {
            yield return new WaitForSecondsRealtime(seconds + .05f);
            queuedPraise = null;
            PlayVoice(Load(cue));
        }

        private void CancelPraise()
        {
            if (queuedPraise != null) StopCoroutine(queuedPraise);
            queuedPraise = null;
        }
    }
}
