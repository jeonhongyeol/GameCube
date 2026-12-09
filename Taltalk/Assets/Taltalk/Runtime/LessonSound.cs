using UnityEngine;

namespace Taltalk
{
    internal sealed class LessonSound : MonoBehaviour
    {
        private const string MuteKey = "Taltalk.settings.mute";
        private AudioSource voice, effects;
        private AudioClip chime;
        public bool Muted => PlayerPrefs.GetInt(MuteKey, 0) != 0;

        private void Awake()
        {
            if (FindObjectOfType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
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
            if (Muted) return;
            voice.Stop();
            voice.clip = Resources.Load<AudioClip>("Taltalk/Audio/" + cue);
            if (voice.clip != null) voice.Play();
        }

        public void Answer(bool last, int index)
        {
            if (Muted) return;
            if (chime != null)
            {
                effects.Stop();
                effects.PlayOneShot(chime);
            }
            Prompt(last ? "Excellent" : index % 2 == 0 ? "Good" : "Nice");
        }

        public void Stop()
        {
            voice.Stop();
            effects.Stop();
        }
    }
}
