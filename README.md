# 톡톡! 숫자한글 탐험대

만 5~7세가 Android 휴대폰과 태블릿에서 한글과 수학을 배우는 가로형 게임. 오늘의 학습은 10분·15분·20분 중 하나를 고른다. 도움말, 발음, 칭찬 소리는 설치 후 오프라인으로 재생된다.

## 학습 흐름

- **오늘의 학습**은 소리 듣기, 수학 놀이, 획순 따라쓰기를 차례로 이어 준다. 추천 시간에 맞춰 문항 수가 달라지고, 중간에 나갔다 돌아오면 당일 마지막 진행 위치에서 이어진다.
- **한글 모험**은 반딧불 초원에서 들은 글자의 방울을 고른다. 장난감 기차 마을에서는 그림을 보고 ‘나비’, ‘사과’, ‘기차’를 글자 블록으로 완성한다. 글자 블록은 끌어서 놓거나 블록과 빈칸을 차례로 눌러 놓는다.
- **수학 탐험**의 첫 문제에는 사과 세 개가 놓인다. 사과를 하나씩 누르면서 세거나 눈으로 센 뒤 숫자 카드로 답한다. 같은 사과를 여러 번 눌러도 한 번만 센다. 과일 숲에서는 1~5개, 빈 접시에서 0개, 큰 수 세기에서 6~20개를 연습한다.
- 작은 수 세기가 끝나면 **더하고 빼기**가 열린다. 블록을 모아 모두 몇 개인지 세고, 블록을 덜어 내고 남은 수를 센다. 다음 **비교 놀이**에서는 물건이 더 많거나 적은 쪽을 고른 뒤 숫자의 크기를 비교한다. 아동 화면의 문제와 선택지는 물건, 숫자, 말로 된 질문으로 구성한다.
- **자유 따라쓰기**는 홈에서 언제든 시작한다. 기본 자음 14자, 모음 10자, 기초 글자 6개, 숫자 0~20을 지원한다. 시작점·획순·방향·경로·끝점과 두 자리 수의 칸 순서를 판정한다. 잘못 그은 획을 다시 시도하고, 승인된 획은 이어 쓸 수 있다.
- 과일과 블록은 누르면 반응하고, 방울은 정답을 맞히면 터지고, 시소는 양쪽 양에 맞춰 기울어진다. 짧은 차임과 “Good!”, “좋아요!”, “참 잘했어요!”로 피드백을 준다. 설정에서 소리를 끄거나 움직임을 줄일 수 있다.

## Unity에서 실행

1. Unity Hub에서 Unity **2022.3.62f1**과 Android Build Support, Android SDK·NDK Tools, OpenJDK를 설치한다.
2. Taltalk 폴더를 프로젝트로 연다. **Taltalk → Open Game Scene**에서 게임 씬을 열고 Play를 누른다.
3. Android 플랫폼으로 전환한 뒤 **Taltalk → Build Android**에서 기기에 맞는 APK를 빌드한다.

배경은 압축 이미지로 넣고, 교구와 모리는 현재 화면에서만 그리는 실시간 3D 오브젝트로 구성했다. Android 텍스처는 ETC2로 가져오며, 음성 및 차임은 모노 Vorbis를 사용한다. APK 크기는 내장 Unity 런타임을 포함한 실제 파일에서 측정한다.

## Android 빌드와 검증

UNITY를 라이선스가 활성화된 Unity 실행 파일의 절대 경로로 설정하고 저장소 루트에서 실행한다.

    "$UNITY" -batchmode -quit -projectPath "$PWD/Taltalk" -buildTarget Android \
      -executeMethod Taltalk.Editor.AndroidBuild.EmulatorX64 -logFile -
    "$UNITY" -batchmode -quit -projectPath "$PWD/Taltalk" -buildTarget Android \
      -executeMethod Taltalk.Editor.AndroidBuild.Arm64 -logFile -

Taltalk/Builds/Android에 테스트 서명 APK와 바이트 수를 기록한 .size.txt가 생성된다. ARM64 빌드는 APK 파일이 **70,000,000바이트**를 넘으면 실패로 처리된다. Android 8.0 이상과 OpenGL ES 3을 대상으로 한다.

    adb -e install -r Taltalk/Builds/Android/taltalk-emulator-x64.apk
    adb -e shell monkey -p com.gamecube.taltalk 1

Android 에뮬레이터에서 휴대폰·태블릿 프로필로 다음을 확인한다.

1. 홈에서 오늘의 학습을 시작한다. 소리 방울, 사과 세기, 획순 따라쓰기, 완료 화면까지 진행한다.
2. 사과를 두 번 눌러도 하나만 세고 오답 후 다시 고를 수 있는지 확인한다. 수학 탐험에서 세기 완료 뒤 더하기·빼기, 그다음 비교가 열리는지 확인한다.
3. 자유 따라쓰기에서 모음의 둘째 획부터 쓰거나 숫자 0을 반대로 그어 본다. 승인된 획 다음에 앱을 닫았다 열고 올바른 위치에서 재개되는지 확인한다.
4. 기기 소리를 켜고 발음 다시 듣기, 정답 차임, 칭찬 음성을 확인한다. 설정에서 음소거와 움직임 줄이기를 각각 켜고 다시 검사한다.

## 자동 검증과 기획서

.NET 8에서 Unity 없이 학습 루틴, 과일 세기, 연산과 비교, 이어 하기, 획순 판정을 검증할 수 있다.

    dotnet run --project verification/StrokeChecks.csproj --configuration Release

Unity의 Test Runner에서 PlayMode 테스트를 실행하면 게임 씬의 과일 세기, 오늘의 학습 재개, 자유 따라쓰기 진입, 주요 소리와 배경 가져오기를 검사한다.

- [220쪽 통합 기획서](docs/taltalk-220p.pdf)
- [게임 설계 및 UX/UI 인계 명세 211~220쪽](docs/taltalk-game-plan-211-220.pdf)
- [사과 세 개 화면 시안](docs/images/fruit-counting.jpg)
