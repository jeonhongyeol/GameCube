using Taltalk.Core;
using UnityEngine;

namespace Taltalk
{
    public sealed partial class PracticeApp
    {
        private readonly CaregiverGate caregiverGate = new CaregiverGate();
        private bool caregiverPanel, caregiverRelocked;
        private int lastChallenge = -1;

        private static readonly (string Written, int Answer, int Before, int After)[] CaregiverChallenges =
        {
            ("여든둘", 82, 72, 92),
            ("일흔다섯", 75, 65, 95),
            ("아흔여섯", 96, 86, 76)
        };

        private static void SetMotionEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(MotionKey, enabled ? 0 : 1);
            PlayerPrefs.Save();
        }

        private void ShowSettings()
        {
            caregiverGate.Lock();
            caregiverRelocked = false;
            NewPage();
            SetBackdrop("Garden");
            stage = ToyStage.Attach(page, sound, renderQuality);
            if (stage == null) ShowStoryPortrait(.015f, .19f, .267f, .683f);
            else
            {
                stage.Companion(WithPanda, !ReduceMotion, .148f, .395f, 1.47f, welcome: true, cheerHeight: .58f);
                stage.Decorate("Garden", !ReduceMotion);
            }
            WritingButton(page, "홈", .025f, .86f, .13f, .97f, WritingTone.Ivory, ShowHome, 23);
            Heading("설정", .25f, .75f, .93f, .92f);
            Plaque(ReduceMotion ? "움직임 꺼짐" : "움직임 켜짐", 23, .025f, .096f, .259f, .205f);
            WoodButton(sound.Muted ? "소리 켜기" : "소리 끄기", .28f, .50f, .59f, .65f, Cream, () =>
            {
                sound.ToggleMute();
                ShowSettings();
            });
            WoodButton(ReduceMotion ? "움직임 켜기" : "움직임 줄이기", .63f, .50f, .94f, .65f, Cream, () =>
            {
                SetMotionEnabled(ReduceMotion);
                ShowSettings();
                if (!ReduceMotion) CelebrateStage();
            }, 26);
            WoodButton(ToyStage.HighQuality ? "그래픽 · 높음" : "그래픽 · 보통", .28f, .23f, .59f, .39f, Cream, () =>
            {
                PlayerPrefs.SetInt(ToyStage.QualityKey, ToyStage.HighQuality ? 0 : 1);
                PlayerPrefs.Save();
                ShowSettings();
            }, 25);
            WoodButton("보호자 설정", .63f, .23f, .94f, .39f, Gold, () => ShowCaregiverGate(), 25);
        }

        private void ShowCaregiverGate(bool retry = false)
        {
            NewPage();
            caregiverPanel = true;
            backAction = ShowSettings;
            SetBackdrop("Garden");
            Heading("보호자 확인", .25f, .75f, .93f, .92f);
            int pick = Random.Range(0, CaregiverChallenges.Length - (lastChallenge >= 0 ? 1 : 0));
            if (lastChallenge >= 0 && pick >= lastChallenge) pick++;
            lastChallenge = pick;
            var challenge = CaregiverChallenges[pick];
            caregiverGate.Open(challenge.Answer, Time.realtimeSinceStartup);
            Plaque(retry ? "다시 확인해 주세요." : "보호자에게 화면을 보여 주세요.", 28, .27f, .64f, .94f, .73f);
            Plaque($"‘{challenge.Written}’에 해당하는 숫자를 선택해 주세요.", 32, .25f, .49f, .95f, .61f);

            int[] choices = { challenge.Answer, challenge.Before, challenge.After };
            int offset = Random.Range(0, choices.Length);
            for (int i = 0; i < choices.Length; i++)
            {
                int answer = choices[(i + offset) % choices.Length];
                float left = .27f + i * .22f;
                WoodButton(answer.ToString(), left, .27f, left + .19f, .43f, Cream, () =>
                {
                    if (!caregiverPanel) return;
                    if (caregiverGate.Verify(answer, Time.realtimeSinceStartup)) ShowCaregiverSettings();
                    else ShowCaregiverGate(true);
                }, 39);
            }
            WoodButton("취소", .025f, .86f, .145f, .97f, Cream, ShowSettings, 23);
        }

        private void ShowCaregiverSettings()
        {
            if (!caregiverGate.IsAuthorized) { ShowSettings(); return; }
            NewPage();
            caregiverPanel = true;
            backAction = ShowSettings;
            SetBackdrop("Garden");
            Heading("보호자 학습 설정", .25f, .75f, .93f, .92f);
            WoodButton("나가기", .025f, .86f, .145f, .97f, Cream, ShowSettings, 23);

            int[] durations = { 10, 15, 20 };
            for (int i = 0; i < durations.Length; i++)
            {
                int minutes = durations[i];
                float x = .30f + i * .218f;
                WoodButton($"추천 {minutes}분", x, .52f, x + .193f, .66f, minutes == DailyMinutes ? Green : Gold, () =>
                {
                    if (!caregiverPanel || !caregiverGate.IsAuthorized) return;
                    PlayerPrefs.SetInt(MinutesKey, minutes);
                    PlayerPrefs.Save();
                    ShowCaregiverSettings();
                }, 26);
            }
            Plaque($"선택한 권장 시간은 {DailyMinutes}분입니다. 새 학습부터 적용합니다.", 24, .27f, .38f, .945f, .48f);

            Checkpoint latest = ReadCheckpoint(LessonMode.Today, true);
            if (latest != null && (latest.Attempts > 0 || latest.Skipped > 0))
            {
                string duration = latest.Seconds >= 60f ? $" · 활동 {(int)(latest.Seconds / 60f)}분" : "";
                Plaque($"완료 {latest.Attempts}개 · 건너뛰기 {latest.Skipped}개 · 도움 {latest.Helped}개{duration}",
                    23, .26f, .23f, .94f, .34f);
            }
            ReviewSkill? review = ReviewProfile().Recommend(MathSkill);
            if (review.HasValue)
                Plaque($"추천 복습 · {ReviewName(review.Value)}", 24, .30f, .09f, .90f, .20f);
        }

        private void TickCaregiver()
        {
            if (!caregiverPanel || !Application.isFocused) return;
            if (caregiverRelocked || (!caregiverGate.IsAuthorized && !caregiverGate.IsWaiting(Time.realtimeSinceStartup)))
                ShowSettings();
        }

        private void RelockCaregiver()
        {
            if (!caregiverPanel) return;
            caregiverGate.Lock();
            caregiverRelocked = true;
        }
    }
}
