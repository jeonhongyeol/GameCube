using System.Collections;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private const string SongFolder = "Taltalk/Songs/";
        private SingAlong[] songs;

        private void OpenSongs() => SongShelf(0);

        private void SongShelf(int first)
        {
            LeaveLesson();
            NewPage();
            SetBackdrop("Theater/Stage0");
            backAction = ShowEnglishMap;
            songs ??= SingAlong.Parse(Resources.Load<TextAsset>(SongFolder + "Score").text);
            WritingButton(page, "English", .02f, .865f, .195f, .978f, WritingTone.Ivory,
                ShowEnglishMap, 23, WritingIcon.Kind.Back);
            PlatedHeading("Sing Along", .215f, .839f, .785f, .989f, 42);
            Plaque("1 min x 2", 24, .806f, .865f, .975f, .978f);
            var light = Rect(page, "Spotlight", -.04f, .045f, .34f, .80f).gameObject.AddComponent<FittedArtwork>();
            light.texture = Resources.Load<Texture2D>("Taltalk/Theater/Spotlight");
            light.raycastTarget = false;
            Actor(page, false, .102f, .23f, .196f, .465f);
            Actor(page, true, .185f, .16f, .165f, .39f);
            const int count = 6;
            WritingButton(page, first == 0 ? "More songs" : "First songs", .02f, .035f, .238f, .16f,
                WritingTone.Leaf, () => SongShelf((first + count) % songs.Length), 24, WritingIcon.Kind.Next, true);
            for (int slot = 0; slot < count; slot++)
            {
                int index = first + slot;
                var song = songs[index];
                float x = .255f + slot % 3 * .244f;
                float y = .435f - slot / 3 * .405f;
                var card = WritingButton(page, "", x, y, x + .234f, y + .392f,
                    WritingTone.Ivory, () => PlaySong(index), 22);
                var cardContact = card.gameObject.AddComponent<Shadow>();
                cardContact.effectColor = new Color32(24, 12, 6, 200);
                cardContact.effectDistance = new Vector2(1.4f, -16f);
                var art = Rect(card.transform, "Song cover", .039f, .274f, .961f, .949f)
                    .gameObject.AddComponent<FittedArtwork>();
                art.texture = Resources.Load<Texture2D>(BookFolder + song.Key + song.Cover);
                art.Fill = art.Rounded = true;
                art.raycastTarget = false;
                var title = Label(card.transform, song.Title, 25, .05f, .044f, .95f, .269f, Color.clear);
                title.fontStyle = FontStyle.Bold;
                var badge = Rect(card.transform, "Play song", .04f, .68f, .288f, .969f);
                ApplyWritingFrame(badge.gameObject.AddComponent<Image>(), WritingTone.Honey);
                var badgeSeat = badge.gameObject.AddComponent<Shadow>();
                badgeSeat.effectColor = new Color32(42, 24, 12, 188);
                badgeSeat.effectDistance = new Vector2(2.0f, -12f);
                var icon = Rect(badge, "Play", .27f, .25f, .76f, .78f).gameObject.AddComponent<WritingIcon>();
                icon.Symbol = WritingIcon.Kind.Play;
                icon.color = Wood;
                AccessibilityName(card, song.Title);
            }
        }

        private void PlaySong(int index)
        {
            NewPage();
            SetBackdrop("Theater/Stage0");
            var screen = page;
            var song = songs[index];
            void Exit() => SongShelf(index / 6 * 6);
            backAction = Exit;
            WritingButton(page, "Songs", .018f, .877f, .185f, .99f, WritingTone.Ivory, Exit, 23, WritingIcon.Kind.Back);
            PlatedHeading(song.Title, .20f, .865f, .8f, .995f, 40);
            var track = page.gameObject.AddComponent<AudioSource>();
            track.playOnAwake = false;
            track.mute = sound.Muted;
            track.clip = Resources.Load<AudioClip>(SongFolder + song.Key);
            if (track.clip == null)
            {
                Plaque("Song unavailable", 32, .22f, .4f, .78f, .6f);
                return;
            }
            string Volume() => track.mute ? "Sound on" : "Mute";
            Button volume = null;
            volume = WritingButton(page, Volume(), .816f, .877f, .982f, .99f, WritingTone.Ivory, () =>
            {
                sound.ToggleMute();
                track.mute = sound.Muted;
                SetStoryLabel(volume, Volume());
            }, 22, WritingIcon.Kind.Sound);
            var turns = Plaque("1 / 2", 27, .019f, .596f, .167f, .712f);
            var bounds = Rect(page, "Song stage", .17f, .325f, .83f, .865f);
            var frame = Rect(bounds, "Song frame", 0, 0, 1, 1);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9;
            ApplyWritingFrame(frame.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var frameSeat = frame.gameObject.AddComponent<Shadow>();
            frameSeat.effectColor = new Color32(42, 24, 12, 210);
            frameSeat.effectDistance = new Vector2(9.0f, -52f);
            var frameContact = frame.gameObject.AddComponent<Shadow>();
            frameContact.effectColor = new Color32(36, 20, 10, 150);
            frameContact.effectDistance = new Vector2(0.8f, -9f);
            var inset = Rect(frame, "Song scene", .018f, .04f, .982f, .966f);
            inset.gameObject.AddComponent<RectMask2D>();
            var picture = Rect(inset, "Singing picture", 0, 0, 1, 1).gameObject.AddComponent<StoryPainting>();
            var marks = ListeningStory.ParseScenes(Resources.Load<TextAsset>(BookFolder + "marks/" + song.Key).text);
            var images = new Texture2D[SingAlong.Scenes];
            for (int i = 0; i < images.Length; i++) images[i] = Resources.Load<Texture2D>(BookFolder + song.Key + i);
            var shadow = Rect(page, "Singer shadow", .016f, .312f, .169f, .342f);
            shadow.gameObject.AddComponent<CompanionShadow>();
            var singer = Rect(page, "Bori sings", .006f, .323f, .179f, .569f).gameObject.AddComponent<TheaterPuppet>();
            singer.Bind(true, shadow, false);
            Actor(page, false, .911f, .32f, .174f, .416f);
            var panel = Rect(page, "Lyrics", .064f, .132f, .936f, .327f);
            ApplyWritingFrame(panel.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var lyricSeat = panel.gameObject.AddComponent<Shadow>();
            lyricSeat.effectColor = new Color32(42, 24, 12, 210);
            lyricSeat.effectDistance = new Vector2(5.0f, -28f);
            var lyricContact = panel.gameObject.AddComponent<Shadow>();
            lyricContact.effectColor = new Color32(36, 20, 10, 150);
            lyricContact.effectDistance = new Vector2(0.8f, -9f);
            var lyric = Label(panel, "", 45, .03f, .21f, .97f, .943f, Color.clear);
            lyric.supportRichText = true;
            lyric.color = new Color32(84, 47, 28, 255);
            var marker = StoryMarker.Attach(lyric, false);
            var note = Label(panel, "", 22, .03f, .159f, .97f, .441f, Color.clear);
            var tipRow = (RectTransform)note.transform.parent;
            tipRow.name = "Song translation";
            tipRow.gameObject.SetActive(false);
            Button tips = null;
            tips = WritingButton(page, "Parent tip", .014f, .735f, .176f, .848f, WritingTone.Leaf, () =>
            {
                bool show = !tipRow.gameObject.activeSelf;
                tipRow.gameObject.SetActive(show);
                ((RectTransform)lyric.transform.parent).anchorMin = new Vector2(.03f, show ? .4f : .21f);
                SetStoryLabel(tips, show ? "Hide tip" : "Parent tip");
            }, 22, WritingIcon.Kind.Book);
            var rail = Rect(panel, "Song progress", .23f, .092f, .77f, .143f).gameObject.AddComponent<ProgressRail>();
            bool paused = false, done = false;
            Button toggle = null;
            void ToggleLabel(string label, WritingIcon.Kind symbol)
            {
                SetStoryLabel(toggle, label);
                var icon = toggle.GetComponentInChildren<WritingIcon>();
                icon.Symbol = symbol;
                icon.SetVerticesDirty();
            }
            toggle = WritingButton(page, "Pause", .02f, .012f, .25f, .127f, WritingTone.Honey, () =>
            {
                if (done) { PlaySong(index); return; }
                paused = !paused;
                ToggleLabel(paused ? "Play" : "Pause", paused ? WritingIcon.Kind.Play : WritingIcon.Kind.Pause);
            }, 25, WritingIcon.Kind.Pause);
            WritingButton(page, "Restart", .26f, .012f, .492f, .127f, WritingTone.Ivory,
                () => PlaySong(index), 24, WritingIcon.Kind.Reset);
            WritingButton(page, "Previous", .502f, .012f, .735f, .127f, WritingTone.Ivory,
                () => PlaySong((index + songs.Length - 1) % songs.Length), 24, WritingIcon.Kind.Back);
            WritingButton(page, "Next song", .745f, .012f, .98f, .127f, WritingTone.Leaf,
                () => PlaySong((index + 1) % songs.Length), 24, WritingIcon.Kind.Next, true);

            IEnumerator PerformSong()
            {
                for (int pass = 0; pass < SingAlong.Passes; pass++)
                {
                    turns.text = $"{pass + 1} / {SingAlong.Passes}";
                    int lastBeat = -1;
                    bool held = false;
                    track.Play();
                    do
                    {
                        if (screen != page) yield break;
                        bool hold = paused || guideAppPaused || !appHasFocus;
                        if (hold != held)
                        {
                            held = hold;
                            if (held) track.Pause();
                            else track.UnPause();
                        }
                        if (!held)
                        {
                            // Read the decoder's sample cursor so pause and dropped frames cannot drift.
                            float seconds = track.timeSamples / (float)track.clip.frequency;
                            float position = seconds / SingAlong.Beat;
                            int beat = Mathf.Min((int)position, SingAlong.Bars * 4 - 1);
                            int scene = SingAlong.Scene(beat);
                            if (beat != lastBeat)
                            {
                                if (lastBeat < 0 || beat / 4 != lastBeat / 4)
                                {
                                    picture.Open(images[scene], marks[scene]);
                                    note.text = song.Tips[scene];
                                }
                                marker.SetLine(song.Caption(beat));
                                lastBeat = beat;
                            }
                            rail.FillFraction = seconds / SingAlong.Duration;
                            rail.SetVerticesDirty();

                        }
                        yield return null;
                        if (screen != page) yield break;
                    } while (held || track.isPlaying);
                }
                done = true;
                turns.text = "Great job!";
                rail.FillFraction = 1;
                rail.SetVerticesDirty();
                ToggleLabel("Again", WritingIcon.Kind.Play);
            }
            StartCoroutine(PerformSong());
        }
    }
}
