using System;
using Taltalk.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private Action backAction;
        private PracticeReturn? practiceReturn;
        private RectTransform pauseOverlay, pauseDim;
        private ToyStage restStage;
        private CanvasGroup suspendedPage;
        private Button activityReplay;
        private string completedQuestionCue, completedPraiseCue;

        private readonly struct PracticeReturn
        {
            internal readonly LessonMode Mode;
            internal readonly int Index;
            internal readonly PracticeSession Writing;
            internal readonly bool ShowGuide;

            internal PracticeReturn(LessonMode mode, int index, PracticeSession writing, bool showGuide)
            {
                Mode = mode;
                Index = index;
                Writing = writing;
                ShowGuide = showGuide;
            }
        }
        private void SetActivityInstruction(string cue, string detail = null, bool autoplay = true)
        {
            StartChildGuide(cue, detail, autoplay);
        }

        private void ReplayActivityInstruction() => SpeakChildGuide(replay: true, point: true);

        private void LessonNavigation()
        {
            backAction = PauseLesson;
            WritingButton(page, "홈", .023f, .848f, .130f, .975f, WritingTone.Ivory, ShowHome, 24, WritingIcon.Kind.Home);
            WritingButton(page, "잠깐 쉬기", .138f, .848f, .295f, .975f, WritingTone.Ivory, PauseLesson, 22, WritingIcon.Kind.Pause);
        }

        private void PauseLesson()
        {
            if (lesson == null || pauseOverlay != null) return;
            studyClock.Pause();
            StopDemo();
            foreach (var drag in page.GetComponentsInChildren<WordTileDrag>()) drag.CancelDrag();
            PersistLesson();
            BeginOverlay("Paused lesson", hidePage: true);
            var activity = page;
            page = pauseOverlay;
            PresentRestCard();
            page = activity;
            backAction = ResumeLesson;
        }

        private void BeginOverlay(string name, bool hidePage)
        {
            sound.Stop();
            RemoveGuidePointer();
            suspendedGuide = childGuide;
            childGuide = null;
            EventSystem.current?.SetSelectedGameObject(null);

            suspendedPage = page.GetComponent<CanvasGroup>();
            if (suspendedPage == null) suspendedPage = page.gameObject.AddComponent<CanvasGroup>();
            suspendedPage.interactable = false;
            suspendedPage.blocksRaycasts = false;
            if (hidePage)
            {
                suspendedPage.alpha = 0;
                stage?.PauseRendering(true);
            }
            pauseDim = Rect(safe.parent, "Full screen pause shade", 0, 0, 1, 1);
            pauseDim.gameObject.AddComponent<Image>().color = new Color(.12f, .14f, .23f, .59f);
            pauseOverlay = Rect(safe.parent, name, 0, 0, 1, 1);
            AlignPauseToSafeArea();
        }

        private void ConfirmClawVisit()
        {
            if (!overviewTablet.HasValue || pauseOverlay != null) return;
            var previousBack = backAction;
            BeginOverlay("Claw confirmation", hidePage: false);
            var modal = pauseOverlay;
            void Cancel()
            {
                if (modal == null || pauseOverlay != modal) return;
                ClosePauseOverlay();
                backAction = previousBack;
                childGuide?.Clock.ObserveInput();
            }
            backAction = Cancel;
            var dismiss = pauseDim.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = pauseDim.GetComponent<Image>();
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(Cancel);
            var box = CurrentHub.Dialog;
            var card = Rect(modal, "Star invitation", box.Left, box.Bottom, box.Right, box.Top);
            var frame = card.gameObject.AddComponent<Image>();
            ApplyWritingFrame(frame, WritingTone.Ivory);
            frame.raycastTarget = true;
            // Show a familiar doll so children can recognise the destination before reading.
            var portrait = Rect(card, "Doll preview", .045f, .425f, .275f, .93f);
            var doll = Rect(portrait, "Plush", 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            doll.texture = DollArt.Load(17);
            doll.raycastTarget = false;
            doll.enabled = doll.texture != null;
            FitDollIcon(doll);
            float textLeft = doll.enabled ? .28f : .05f;
            Label(card, "인형 뽑기 하러 갈까?", 32, textLeft, .65f, .96f, .90f, Color.clear).fontStyle = FontStyle.Bold;
            int stars = AvailableStars();
            Label(card, stars == 0 ? "별이 없어도 구경할 수 있어!" : $"내 별 {stars}개  ·  한 번에 별 1개",
                22, textLeft, .435f, .96f, .637f, Color.clear);
            WritingButton(card, "취소", .07f, .105f, .43f, .385f, WritingTone.Ivory, Cancel, 25, WritingIcon.Kind.Back);
            var go = WritingButton(card, "이동하기", .46f, .105f, .93f, .385f, WritingTone.Leaf, () =>
            {
                if (modal != null && pauseOverlay == modal) ShowClawMachine();
            }, 26, WritingIcon.Kind.Next, true);
            AccessibilityName(go, "인형 뽑기 화면으로 이동");
        }

        private void ResumeLesson()
        {
            ClosePauseOverlay();
            if (questionActive)
            {
                studyClock.ObserveInput();
                ReplayActivityInstruction();
            }
            else if (adventureTrail != null)
                ReplayActivityInstruction();
            else if (completedPraiseCue != null)
                sound.Prompt(completedQuestionCue, completedPraiseCue);
            backAction = PauseLesson;
        }

        private void ClosePauseOverlay()
        {
            if (pauseOverlay == null) return;
            EndChildGuide();
            childGuide = suspendedGuide;
            suspendedGuide = null;
            pauseOverlay.gameObject.SetActive(false);
            Destroy(pauseOverlay.gameObject);
            pauseOverlay = null;
            restStage = null;
            pauseDim.gameObject.SetActive(false);
            Destroy(pauseDim.gameObject);
            pauseDim = null;
            sound.Stop();
            stage?.PauseRendering(false);
            stage?.ResumeSurface();
            suspendedPage.alpha = 1;
            suspendedPage.interactable = true;
            suspendedPage.blocksRaycasts = true;
            suspendedPage = null;
        }

        private void AlignPauseToSafeArea()
        {
            if (pauseOverlay == null) return;
            pauseOverlay.anchorMin = safe.anchorMin;
            pauseOverlay.anchorMax = safe.anchorMax;
        }

        private void PresentRestCard()
        {
            var outer = Rect(page, "Rest story frame", .08f, .075f, .92f, .925f).gameObject.AddComponent<Image>();
            ApplyWoodSurface(outer, Gold);
            var art = Rect(page, "Rest glade", .107f, .12f, .893f, .903f).gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("Taltalk/Rest");
            art.enabled = art.texture != null;
            art.raycastTarget = false;
            if (art.texture == null)
            {
                var panel = Rect(page, "Rest story page", .24f, .28f, .76f, .78f).gameObject.AddComponent<Image>();
                ApplyWoodSurface(panel, Cream);
            }
            if (!ReduceMotion)
                Rect(page, "Rest fireflies", .107f, .12f, .893f, .903f).gameObject.AddComponent<StoryEffects>().Night = true;
            restStage = ToyStage.Attach(page, sound, renderQuality, false, sceneryOnly: true);
            restStage?.Decorate("Rest", !ReduceMotion);
            AnimatePortrait(CompanionFullPortrait(page, WithPanda, .675f, .165f, .885f, .605f, "Rest companion"));

            var title = Label(page, "잠깐 쉬어 갈까?", 46, .277f, .617f, .688f, .746f, Color.clear);
            title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<WritingTitleColor>();
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = Wood;
            titleOutline.effectDistance = new Vector2(2.5f, -2.5f);
            string progress = lessonMode == LessonMode.Today ? $"완료 {checkpoint.Attempts}개 · 건너뛰기 {checkpoint.Skipped}개" :
                $"완료 {lesson.Index}개 · 전체 {lesson.Items.Count}개";
            Label(page, progress, 24, .285f, .53f, .68f, .62f, Color.clear);
            var keepGoing = WritingButton(page, "이어 하기", .30f, .42f, .665f, .535f, WritingTone.Leaf, ResumeLesson, 29, WritingIcon.Kind.Play);
            HighlightContinue(keepGoing);
            WritingButton(page, "자유 따라쓰기", .30f, .310f, .531f, .416f, WritingTone.Honey, PracticeFromLesson, 24, WritingIcon.Kind.Pencil);
            WritingButton(page, "홈", .545f, .310f, .665f, .416f, WritingTone.Ivory, ShowHome, 22, WritingIcon.Kind.Home);
            ReplayButton(.682f, .779f, .863f, .875f, ReplayActivityInstruction, 20);
            StartChildGuide("Rest", menu: true);
            ChangeChildGuide("GuideRest");
            GuideToward((RectTransform)keepGoing.transform);
        }

        private void PracticeFromLesson()
        {
            practiceReturn = new PracticeReturn(lessonMode, lesson.Index,
                guideInLesson && !session.IsComplete ? session : null, showGuide);
            ShowCatalog();
        }

        private void ExitPracticeCatalog()
        {
            if (!practiceReturn.HasValue)
            {
                ShowHome();
                return;
            }
            PracticeReturn previous = practiceReturn.Value;
            practiceReturn = null;
            OpenLesson(previous.Mode, returning: previous);
        }
    }
}
