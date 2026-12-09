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
        private LessonMode? practiceReturn;
        private RectTransform pauseOverlay;
        private CanvasGroup suspendedPage;

        private void LessonNavigation()
        {
            backAction = PauseLesson;
            WoodButton("홈", .023f, .842f, .119f, .977f, Cream, ShowHome, 23);
            WoodButton("잠깐 쉬기", .127f, .842f, .273f, .977f, Cream, PauseLesson, 22);
        }

        private void PauseLesson()
        {
            if (lesson == null || pauseOverlay != null) return;
            studyClock.Pause();
            StopDemo();
            foreach (var drag in page.GetComponentsInChildren<WordTileDrag>()) drag.CancelDrag();
            sound.Stop();
            PersistLesson();
            EventSystem.current?.SetSelectedGameObject(null);

            suspendedPage = page.GetComponent<CanvasGroup>();
            if (suspendedPage == null) suspendedPage = page.gameObject.AddComponent<CanvasGroup>();
            suspendedPage.interactable = false;
            suspendedPage.blocksRaycasts = false;

            var activity = page;
            pauseOverlay = Rect(safe, "Paused lesson", 0, 0, 1, 1);
            pauseOverlay.gameObject.AddComponent<Image>().color = new Color(.12f, .19f, .17f, .84f);
            page = pauseOverlay;
            Heading("잠깐 쉬어 가자!", .17f, .70f, .83f, .89f);
            Plaque($"완료 {lesson.Index}개 · 전체 {lesson.Items.Count}개", 26, .29f, .56f, .71f, .67f);
            WoodButton("이어 하기", .14f, .31f, .40f, .48f, Green, ResumeLesson);
            WoodButton("자유 따라쓰기", .44f, .31f, .75f, .48f, Gold, PracticeFromLesson, 28);
            WoodButton("홈", .33f, .12f, .67f, .25f, Cream, ShowHome, 26);
            page = activity;
            backAction = ResumeLesson;
        }

        private void ResumeLesson()
        {
            ClosePauseOverlay();
            if (questionActive) studyClock.ObserveInput();
            backAction = PauseLesson;
        }

        private void ClosePauseOverlay()
        {
            if (pauseOverlay == null) return;
            pauseOverlay.gameObject.SetActive(false);
            Destroy(pauseOverlay.gameObject);
            pauseOverlay = null;
            // Reuse the inactive group until the activity page is removed.
            suspendedPage.interactable = true;
            suspendedPage.blocksRaycasts = true;
        }

        private void PracticeFromLesson()
        {
            practiceReturn = lessonMode;
            ShowCatalog();
        }

        private void ExitPracticeCatalog()
        {
            if (!practiceReturn.HasValue)
            {
                ShowHome();
                return;
            }
            LessonMode previous = practiceReturn.Value;
            practiceReturn = null;
            OpenLesson(previous);
        }
    }
}
