using System.Globalization;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        // 1. 낱말 보고 그림 찾기 (Word -> 3 illustrated picture cards)
        private void ShowWordToPicture(LessonItem exercise)
        {
            string word = exercise.WordText ?? exercise.Options[exercise.Answer];
            BeginActivity("Meadow", $"‘{word}’ 그림을 찾아 봐!", "WordToPictureGuide", exercise.Cue, woodenSign: true);
            CreateStage("Meadow");
            Text hint = StoryPrompt("낱말을 보고 알맞은 그림 카드를 톡 눌러 봐!");

            // Tappable wooden word banner so the child can hear the word again anytime.
            var banner = Rect(page, "Target word banner", .445f, .592f, .785f, .716f);
            var bannerImage = banner.gameObject.AddComponent<Image>();
            ApplyWritingFrame(bannerImage, WritingTone.Honey);
            bannerImage.raycastTarget = true;
            var wordLabel = Label(banner, word, 54, .06f, .08f, .82f, .92f, Color.clear);
            wordLabel.fontStyle = FontStyle.Bold;
            wordLabel.color = new Color32(115, 62, 26, 255);
            var speaker = Rect(banner, "Speaker", .82f, .22f, .95f, .78f).gameObject.AddComponent<WritingIcon>();
            speaker.Symbol = WritingIcon.Kind.Sound;
            speaker.color = new Color32(137, 83, 44, 255);
            speaker.raycastTarget = false;
            var replayBanner = banner.gameObject.AddComponent<Button>();
            replayBanner.targetGraphic = bannerImage;
            replayBanner.onClick.AddListener(() => { if (AcceptingAnswer) sound.Prompt(exercise.Cue); });
            if (!ReduceMotion) banner.gameObject.AddComponent<WoodButtonFeedback>();

            string[] artworks = exercise.OptionArtworks ?? new[] { exercise.Cue, exercise.Cue, exercise.Cue };
            RectTransform answerCard = null;
            int retries = 0;

            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                float left = .305f + i * .224f;
                var card = PictureCard(artworks[i], left, .178f, left + .198f, .534f, exercise.Options[i]);
                var cardImage = card.GetComponent<Image>();
                cardImage.raycastTarget = true;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = cardImage;
                if (!ReduceMotion) card.gameObject.AddComponent<WoodButtonFeedback>();
                AccessibilityName(btn, exercise.Options[i] + " 그림 카드");
                if (option == exercise.Answer) answerCard = card;

                btn.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        string tappedWord = exercise.Options[option];
                        string particle = LessonSound.HasKoreanBatchim(word) ? "을" : "를";
                        CountRetry();
                        VibrateWrong();
                        if (!ReduceMotion) WrongShakeEffect.Trigger(card);
                        hint.text = $"방금 누른 건 ‘{tappedWord}’! ‘{word}’{particle} 다시 찾아 봐!";
                        sound.SpeakWrong(tappedWord, word, exercise.Cue, isWord: true);
                        ChangeChildGuide("WordToPictureGuide", exercise.Cue);
                        if (++retries >= 2)
                        {
                            UseHelp(false);
                            GuideToward(answerCard);
                            PointChildGuide();
                        }
                        return;
                    }
                    stage?.SparkleAt(new Vector2(left + .099f, .356f), !ReduceMotion);
                    var caption = Label(card, word, 30, .06f, .02f, .94f, .24f, new Color32(255, 246, 214, 235));
                    caption.fontStyle = FontStyle.Bold;
                    CompleteQuestion($"{word}! 잘 찾았어!", hint, exercise.Cue, feedbackTime: 1.25f);
                });
            }
            GuideToward(Rect(page, "Picture cards cue", .615f, .356f, .615f, .356f));
        }

        // 2. 첫소리(초성) 맞히기 (Picture -> pick initial consonant ㄱ..ㅎ)
        private void ShowInitialSound(LessonItem exercise)
        {
            string word = exercise.WordText ?? "";
            string target = exercise.Options[exercise.Answer];
            BeginActivity("Meadow", "첫소리 자음을 찾아 봐!", "InitialSoundGuide", exercise.Cue, woodenSign: true);
            CreateStage("Meadow");
            stage?.LetterTray();
            Text hint = StoryPrompt("그림을 보고 첫 글자의 자음을 골라 봐!");

            string art = exercise.Artwork ?? exercise.Cue;
            var picture = PictureCard(art, .338f, .405f, .512f, .692f, word);
            var picImage = picture.GetComponent<Image>();
            picImage.raycastTarget = true;
            var replayPic = picture.gameObject.AddComponent<Button>();
            replayPic.targetGraphic = picImage;
            replayPic.onClick.AddListener(() => { if (AcceptingAnswer) sound.Prompt(exercise.Cue); });

            var wordCard = Rect(page, "Initial sound plaque", .545f, .460f, .865f, .650f);
            ApplyWritingFrame(wordCard.gameObject.AddComponent<Image>(), WritingTone.Honey);
            var wordText = Label(wordCard, word, 58, .06f, .24f, .56f, .92f, Color.clear);
            wordText.fontStyle = FontStyle.Bold;
            wordText.color = new Color32(115, 62, 26, 255);
            var arrow = Label(wordCard, "→", 44, .54f, .24f, .68f, .92f, Color.clear);
            arrow.fontStyle = FontStyle.Bold;
            arrow.color = new Color32(158, 97, 46, 255);

            var socket = Rect(wordCard, "Initial socket", .68f, .16f, .93f, .86f);
            var socketGraphic = socket.gameObject.AddComponent<WordSocket>();
            socketGraphic.raycastTarget = false;
            socketGraphic.Motion = !ReduceMotion;
            var questionMark = Label(socket, "?", 48, 0, 0, 1, 1, Color.clear);
            questionMark.color = new Color32(255, 248, 218, 255);
            questionMark.fontStyle = FontStyle.Bold;

            var subtitle = Label(wordCard, "첫소리 자음은 무엇일까?", 21, .05f, .02f, .65f, .26f, Color.clear);
            subtitle.color = new Color32(112, 72, 42, 255);

            RectTransform answerTile = null;
            int retries = 0;
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                var letter = WordLetter(exercise.Options[i], new Vector2(.420f + i * .148f, .134f), i, out var block);
                var frame = (RectTransform)letter.transform.parent;
                if (option == exercise.Answer) answerTile = frame;
                var hit = frame.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var btn = frame.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                if (block != null) btn.transition = Selectable.Transition.None;
                AccessibilityName(btn, exercise.Options[i] + " 자음 블록");

                btn.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        string tappedConsonant = exercise.Options[option];
                        CountRetry();
                        VibrateWrong();
                        if (!ReduceMotion)
                        {
                            stage?.Tap(block);
                            WrongShakeEffect.Trigger(frame, () => stage?.FollowTile(block, frame));
                        }
                        hint.text = $"방금 누른 건 ‘{tappedConsonant}’! ‘{word}’의 첫소리 ‘{target}’을 다시 찾아 봐!";
                        sound.SpeakWrong(tappedConsonant, target, LessonSound.OptionSpeechCue(target), isWord: false);
                        ChangeChildGuide("InitialSoundGuide", exercise.Cue);
                        if (++retries >= 2)
                        {
                            UseHelp(false);
                            GuideToward(answerTile);
                            PointChildGuide();
                        }
                        return;
                    }
                    questionMark.text = target;
                    stage?.SparkleAt(new Vector2(.79f, .555f), !ReduceMotion);
                    CompleteQuestion($"{word}의 첫소리는 {target}!", hint, exercise.Cue, feedbackTime: 1.25f);
                });
            }
            GuideToward(Rect(page, "Consonant cue", .568f, .238f, .568f, .238f));
        }

        // 3. 낱말 순서대로 조립하기 (Tap scrambled syllables in reading order to build 2- or 3-syllable word)
        private void ShowWordBuild(LessonItem exercise)
        {
            string word = exercise.WordText ?? "";
            bool three = word.Length >= 3;
            BeginActivity("RailwayMeadow", "순서대로 눌러 낱말을 만들어 봐!", "WordBuildGuide", exercise.Cue, woodenSign: true);
            CreateStage("RailwayMeadow");
            stage?.LetterTray();
            Text hint = StoryPrompt("첫 글자부터 차례대로 톡톡 눌러 봐!");

            string art = exercise.Artwork ?? exercise.Cue;
            var picture = PictureCard(art, .312f, .425f, .472f, .692f, word);
            var picImg = picture.GetComponent<Image>();
            picImg.raycastTarget = true;
            var picBtn = picture.gameObject.AddComponent<Button>();
            picBtn.targetGraphic = picImg;
            picBtn.onClick.AddListener(() => { if (AcceptingAnswer) sound.Prompt(exercise.Cue); });

            var slotLabels = new Text[word.Length];
            var slotSockets = new WordSocket[word.Length];
            float startX = three ? .512f : .545f;
            float spacing = three ? .122f : .148f;
            float slotW = three ? .106f : .126f;

            for (int s = 0; s < word.Length; s++)
            {
                float lx = startX + s * spacing;
                var slot = Rect(page, $"Build slot {s + 1}", lx, .458f, lx + slotW, .654f);
                var sock = slot.gameObject.AddComponent<WordSocket>();
                sock.raycastTarget = false;
                sock.Motion = !ReduceMotion && s == 0;
                slotSockets[s] = sock;
                var lbl = Label(slot, (s + 1).ToString(CultureInfo.InvariantCulture), 46, 0, 0, 1, 1, Color.clear);
                lbl.color = new Color32(255, 248, 218, 220);
                lbl.fontStyle = FontStyle.Bold;
                slotLabels[s] = lbl;
            }

            int nextStep = 0;
            int retries = 0;
            int count = exercise.Options.Length;
            float tileStart = count == 2 ? .494f : .420f;
            var tileFrames = new RectTransform[count];

            for (int i = 0; i < count; i++)
            {
                int option = i;
                string glyph = exercise.Options[i];
                var letter = WordLetter(glyph, new Vector2(tileStart + i * .148f, .134f), i, out var block);
                var frame = tileFrames[i] = (RectTransform)letter.transform.parent;
                var hit = frame.GetComponent<Image>();
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                var btn = frame.gameObject.AddComponent<Button>();
                btn.targetGraphic = hit;
                if (block != null) btn.transition = Selectable.Transition.None;
                AccessibilityName(btn, glyph + " 글자 블록");

                btn.onClick.AddListener(() =>
                {
                    if (!AcceptingAnswer || !btn.interactable || nextStep >= word.Length) return;
                    string expected = word[nextStep].ToString();
                    if (glyph != expected)
                    {
                        string particle = LessonSound.HasKoreanBatchim(expected) ? "을" : "를";
                        CountRetry();
                        VibrateWrong();
                        if (!ReduceMotion)
                        {
                            stage?.Tap(block);
                            WrongShakeEffect.Trigger(frame, () => stage?.FollowTile(block, frame));
                        }
                        hint.text = $"방금 누른 건 ‘{glyph}’! ‘{expected}’{particle} 먼저 눌러 봐!";
                        sound.SpeakWrong(glyph, expected, LessonSound.OptionSpeechCue(expected), isWord: false);
                        ChangeChildGuide("WordBuildGuide", exercise.Cue);
                        if (++retries >= 2)
                        {
                            UseHelp(false);
                            for (int k = 0; k < count; k++)
                                if (exercise.Options[k] == expected && tileFrames[k].GetComponent<Button>().interactable)
                                    GuideToward(tileFrames[k]);
                            PointChildGuide();
                        }
                        return;
                    }

                    retries = 0;
                    btn.interactable = false;
                    letter.color = new Color(letter.color.r, letter.color.g, letter.color.b, .35f);
                    slotLabels[nextStep].text = glyph;
                    slotLabels[nextStep].color = new Color32(255, 252, 232, 255);
                    slotLabels[nextStep].fontSize = 58;
                    slotSockets[nextStep].Motion = false;
                    stage?.SparkleAt(new Vector2(startX + nextStep * spacing + slotW * .5f, .556f), !ReduceMotion);
                    if (!ReduceMotion)
                    {
                        stage?.ReactToProgress();
                        stageCompanion?.Nod();
                    }
                    nextStep++;
                    if (nextStep < word.Length)
                    {
                        slotSockets[nextStep].Motion = !ReduceMotion;
                        hint.text = "잘했어! 다음 글자도 이어서 눌러 봐!";
                        GuideToward(slotSockets[nextStep].rectTransform);
                        ChangeChildGuide("WordBuildGuide", exercise.Cue);
                        sound.Prompt("BuildNext");
                        return;
                    }
                    CompleteQuestion($"낱말 조립 완료! {word}", hint, exercise.Cue, feedbackTime: 1.3f);
                });
            }
            GuideToward(Rect(page, "Build cue", .568f, .238f, .568f, .238f));
        }

        private static string MathCue(int value) => "MathAnswer" + value.ToString("00", CultureInfo.InvariantCulture);

        private void RevealMathChoice(RectTransform correct, int answer)
        {
            UseHelp(false);
            GuideToward(correct);
            PointChildGuide();
            ChildCueNow(MathCue(answer));
        }

        // 4. 빈 숫자 순서 채우기 (e.g., [1] → [2] → [?] → [4] or skip counting [2] → [4] → [?] → [8])
        private void ShowSequence(LessonItem exercise)
        {
            int[] seq = exercise.SequenceNumbers ?? new[] { 1, 2, 3, 4 };
            int blankIdx = Mathf.Clamp(exercise.BlankIndex, 0, seq.Length - 1);
            int answerVal = seq[blankIdx];
            bool pairs = seq[1] - seq[0] == 2;
            BeginActivity("Orchard", "빈자리에 들어갈 숫자는?", pairs ? "SequencePairs" : "SequenceGuide", woodenSign: true);
            CreateStage("CreekClean");
            Text hint = StoryPrompt(pairs ? "둘씩 뛰어 세어 봐!" : "하나씩 세어 빈칸을 채워 봐!");

            Text blankLabel = null;
            float leftStart = .315f;
            float stride = .162f;
            for (int i = 0; i < seq.Length; i++)
            {
                float lx = leftStart + i * stride;
                if (i == blankIdx)
                {
                    var slot = Rect(page, "Sequence blank", lx, .435f, lx + .128f, .645f);
                    var sock = slot.gameObject.AddComponent<WordSocket>();
                    sock.raycastTarget = false;
                    sock.Motion = !ReduceMotion;
                    blankLabel = Label(slot, "?", 58, 0, 0, 1, 1, Color.clear);
                    blankLabel.color = new Color32(255, 248, 218, 255);
                    blankLabel.fontStyle = FontStyle.Bold;
                }
                else
                {
                    var tile = Rect(page, $"Sequence {seq[i]}", lx, .435f, lx + .128f, .645f);
                    ApplyWritingFrame(tile.gameObject.AddComponent<Image>(), i % 2 == 0 ? WritingTone.Honey : WritingTone.Ivory);
                    var num = Label(tile, seq[i].ToString(CultureInfo.InvariantCulture), 58, .05f, .08f, .95f, .92f, Color.clear);
                    num.fontStyle = FontStyle.Bold;
                    num.color = new Color32(115, 62, 26, 255);
                }
                if (i < seq.Length - 1)
                {
                    var sep = Label(page, "→", 34, lx + .128f, .465f, lx + stride, .615f, Color.clear);
                    sep.fontStyle = FontStyle.Bold;
                    sep.color = new Color32(146, 92, 42, 255);
                }
            }

            RectTransform correct = null;
            int retries = checkpoint.Retries;
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                int value = int.Parse(exercise.Options[i], CultureInfo.InvariantCulture);
                var tile = NumberBlock(value, .412f + i * .152f, () =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        CountRetry();
                        if (++retries >= 2)
                        {
                            hint.text = $"빈칸에 {answerVal} 넣어 볼까?";
                            RevealMathChoice(correct, answerVal);
                        }
                        else
                        {
                            hint.text = pairs ? "앞 숫자에서 2를 더해 봐!" : "앞 숫자에서 1을 더해 봐!";
                            ChildCueNow(pairs ? "SequencePairs" : "GuideSequenceRetry");
                        }
                        return;
                    }
                    if (blankLabel != null)
                    {
                        blankLabel.text = answerVal.ToString(CultureInfo.InvariantCulture);
                        blankLabel.color = new Color32(255, 252, 232, 255);
                    }
                    stage?.SparkleAt(new Vector2(leftStart + blankIdx * stride + .064f, .540f), !ReduceMotion);
                    CompleteQuestion($"정답! 빈칸에 {answerVal}!", hint, MathCue(answerVal));
                }, .106f, .256f, i);
                if (i == exercise.Answer) correct = tile;
            }
            GuideToward(Rect(page, "Sequence cue", .594f, .275f, .594f, .275f));
        }

        // Start with counters on tier 1; reveal them after a mistake on higher tiers.
        private void ShowEquation(LessonItem exercise)
        {
            bool subtract = exercise.Activity == Activity.EquationSub;
            int leftVal = exercise.Left;
            int rightVal = exercise.Right;
            int answerVal = subtract ? leftVal - rightVal : leftVal + rightVal;
            string op = subtract ? "-" : "+";
            string title = subtract ? "빼기 식을 풀어 봐!" : "더하기 식을 풀어 봐!";

            BeginActivity("Orchard", title, subtract ? "EquationSubGuide" : "EquationAddGuide", woodenSign: true);
            CreateStage(subtract ? "CreekClean" : "SpaceClean");
            Text hint = StoryPrompt($"{leftVal} {op} {rightVal} = ?  얼마일까?");

            // Equation row: [ Left ]  [ + / − ]  [ Right ]  [ = ]  [ ? ]
            var leftCard = Rect(page, "Equation left", .315f, .462f, .432f, .668f);
            ApplyWritingFrame(leftCard.gameObject.AddComponent<Image>(), WritingTone.Honey);
            var leftLabel = Label(leftCard, leftVal.ToString(CultureInfo.InvariantCulture), 64, .05f, .08f, .95f, .92f, Color.clear);
            leftLabel.fontStyle = FontStyle.Bold;
            leftLabel.color = new Color32(115, 62, 26, 255);

            var opBadge = Rect(page, "Equation operator", .442f, .502f, .520f, .628f);
            ApplyWritingFrame(opBadge.gameObject.AddComponent<Image>(), subtract ? WritingTone.Aqua : WritingTone.Leaf);
            var opLabel = Label(opBadge, op, 60, .05f, .08f, .95f, .94f, Color.clear);
            opLabel.fontStyle = FontStyle.Bold;
            opLabel.color = subtract ? new Color32(31, 78, 99, 255) : new Color32(43, 84, 46, 255);

            var rightCard = Rect(page, "Equation right", .530f, .462f, .647f, .668f);
            ApplyWritingFrame(rightCard.gameObject.AddComponent<Image>(), WritingTone.Aqua);
            var rightLabel = Label(rightCard, rightVal.ToString(CultureInfo.InvariantCulture), 64, .05f, .08f, .95f, .92f, Color.clear);
            rightLabel.fontStyle = FontStyle.Bold;
            rightLabel.color = new Color32(31, 78, 99, 255);

            var eqBadge = Rect(page, "Equation equals", .657f, .502f, .735f, .628f);
            ApplyWritingFrame(eqBadge.gameObject.AddComponent<Image>(), WritingTone.Ivory);
            var eqLabel = Label(eqBadge, "=", 58, .05f, .08f, .95f, .94f, Color.clear);
            eqLabel.fontStyle = FontStyle.Bold;
            eqLabel.color = new Color32(115, 62, 26, 255);

            var answerSlot = Rect(page, "Equation answer slot", .747f, .462f, .872f, .668f);
            var sock = answerSlot.gameObject.AddComponent<WordSocket>();
            sock.raycastTarget = false;
            sock.Motion = !ReduceMotion;
            var answerLabel = Label(answerSlot, "?", 62, 0, 0, 1, 1, Color.clear);
            answerLabel.color = new Color32(255, 248, 218, 255);
            answerLabel.fontStyle = FontStyle.Bold;

            bool countersVisible = false;
            void ShowCounters()
            {
                if (countersVisible) return;
                countersVisible = true;
                if (!subtract)
                {
                    DrawCounterBeads(.296f, .352f, .505f, .432f, leftVal, new Color32(246, 185, 68, 255), 0);
                    DrawCounterBeads(.520f, .352f, .729f, .432f, rightVal, new Color32(95, 178, 214, 255), 0);
                }
                else
                {
                    DrawCounterBeads(.315f, .352f, .735f, .432f, leftVal, new Color32(246, 185, 68, 255), rightVal);
                }
            }

            RectTransform correct = null;
            int retries = checkpoint.Retries;
            if (exercise.Difficulty <= 1 || retries > 0) ShowCounters();
            for (int i = 0; i < exercise.Options.Length; i++)
            {
                int option = i;
                int value = int.Parse(exercise.Options[i], CultureInfo.InvariantCulture);
                var tile = NumberBlock(value, .412f + i * .152f, () =>
                {
                    if (!AcceptingAnswer) return;
                    if (option != exercise.Answer)
                    {
                        CountRetry();
                        if (++retries >= 2)
                        {
                            hint.text = $"{leftVal} {op} {rightVal} = {answerVal}";
                            RevealMathChoice(correct, answerVal);
                        }
                        else
                        {
                            ShowCounters();
                            hint.text = subtract ? "남은 노란 구슬만 세어 봐!" : "두 색 구슬을 모두 세어 봐!";
                            ChildCueNow(subtract ? "HintDifference" : "HintSum");
                        }
                        return;
                    }
                    answerLabel.text = answerVal.ToString(CultureInfo.InvariantCulture);
                    answerLabel.color = new Color32(255, 252, 232, 255);
                    stage?.SparkleAt(new Vector2(.810f, .565f), !ReduceMotion);
                    CompleteQuestion($"{leftVal} {op} {rightVal} = {answerVal}!", hint, MathCue(answerVal));
                }, .106f, .256f, i);
                if (i == exercise.Answer) correct = tile;
            }
            GuideToward(Rect(page, "Equation cue", .594f, .275f, .594f, .275f));
        }

        private void DrawCounterBeads(float left, float bottom, float right, float top, int total, Color32 active, int fadedTail)
        {
            if (total <= 0) return;
            var strip = Rect(page, "Equation counters", left, bottom, right, top);
            float span = 1f / total;
            for (int i = 0; i < total; i++)
            {
                bool crossed = fadedTail > 0 && i >= total - fadedTail;
                float lx = i * span + span * .12f;
                float rx = (i + 1) * span - span * .12f;
                var dot = Rect(strip, $"Counter {i + 1}", lx, .14f, rx, .86f).gameObject.AddComponent<LessonProgressBead>();
                dot.raycastTarget = false;
                dot.color = crossed ? new Color32(180, 170, 158, 120) : active;
            }
        }
    }
}
