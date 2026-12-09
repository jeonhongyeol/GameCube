# 톡톡! 숫자한글 탐험대

만 5~7세가 Android 휴대폰과 태블릿에서 한글과 수학을 배우는 가로형 게임. 오늘의 학습은 10분·15분·20분 중 하나를 고른다. 도움말, 발음, 칭찬 소리는 설치 후 오프라인으로 재생된다. 첫 실행에서 모리 또는 판다를 고르고 홈에서 친구를 바꿀 수 있다.

## 학습 흐름

- **오늘의 학습**은 소리 듣기, 수학 놀이, 획순 따라쓰기를 차례로 이어 준다. 추천 시간에 맞춰 문항 수가 달라지고, 자정을 넘겨도 미완료 학습은 마지막 승인 문항과 획부터 이어진다. 잠깐 쉬기에서 자유 따라쓰기로 이동할 수 있다. 오답과 요청한 힌트에 따라 같은 기술을 연습하는 복습 세 문제를 선택할 수 있다.
- **한글 모험**은 반딧불 초원에서 들은 글자의 방울을 고른다. 장난감 기차 마을에서는 그림을 보고 ‘나비’, ‘사과’, ‘기차’를 글자 블록으로 완성한다. 글자 블록은 끌어서 놓거나 블록과 빈칸을 차례로 눌러 놓는다. 구름 정원에서는 글자를 한 획씩 쓰고, 완료한 단계는 도감에 기록된다. 초원의 등불, 기차 배달, 무지개 다리, 블록 로켓에는 짧은 완료 장면이 있다.
- **수학 탐험**의 첫 문제에는 사과 세 개가 놓인다. 사과를 하나씩 누르면서 세거나 눈으로 센 뒤 숫자 카드로 답한다. 같은 사과를 여러 번 눌러도 한 번만 센다. 과일 숲에서는 1~5개, 빈 접시에서 0개, 큰 수 세기에서 6~20개를 연습한다.
- 작은 수 세기가 끝나면 **더하고 빼기**가 열린다. 블록을 모아 모두 몇 개인지 세고, 블록을 덜어 내고 남은 수를 센다. 다음 **비교 놀이**에서는 물건이 더 많거나 적은 쪽을 고른 뒤 숫자의 크기를 비교한다. 아동 화면의 문제와 선택지는 물건, 숫자, 말로 된 질문으로 구성한다.
- **자유 따라쓰기**는 홈에서 언제든 시작한다. 기본 자음 14자, 모음 10자, 기초 글자 6개, 숫자 0~20을 지원한다. 시작점·획순·방향·경로·끝점과 두 자리 수의 칸 순서를 판정한다. 잘못 그은 획을 다시 시도하고, 승인된 획은 이어 쓸 수 있다. 숫자 10~20을 다 쓰면 사과로 열 묶음과 낱개를 보여 준다.
- 과일과 블록은 누르면 반응하고, 방울은 정답을 맞히면 터지고, 시소는 양쪽 양에 맞춰 기울어진다. 짧은 차임과 “Good!”, “좋아요!”, “참 잘했어요!”로 피드백을 준다. 설정에서 소리를 끄거나 움직임을 줄일 수 있다. 권장 학습 시간과 최근 학습 기록은 보호자 확인 후 열린다.

## Unity에서 실행

1. Unity Hub에서 Unity **2022.3.62f1**과 Android Build Support, Android SDK·NDK Tools, OpenJDK를 설치한다.
2. Taltalk 폴더를 프로젝트로 연다. **Taltalk → Open Game Scene**에서 게임 씬을 열고 Play를 누른다.
3. Android 플랫폼으로 전환한 뒤 **Taltalk → Build Android**에서 기기에 맞는 APK를 빌드한다.

가로 화면은 16:9 장면 안에서 배경과 조작 영역을 맞추고, 휴대폰과 태블릿의 바깥 여백에는 배경을 이어서 표시한다. 과일·나무 블록·방울은 실시간 3D로 그리며, 모리와 판다는 선명한 초상화로 반응한다. Android에서는 배경과 일반 텍스처를 ETC2로 가져오고 초상화와 버튼에는 RGBA를 사용한다. APK 크기는 내장 Unity 런타임을 포함한 실제 파일에서 측정한다.

## Android 빌드와 검증

UNITY를 라이선스가 활성화된 Unity 실행 파일의 절대 경로로 설정하고 저장소 루트에서 실행한다.

    "$UNITY" -batchmode -quit -projectPath "$PWD/Taltalk" -buildTarget Android \
      -executeMethod Taltalk.Editor.AndroidBuild.EmulatorX64 -logFile -
    "$UNITY" -batchmode -quit -projectPath "$PWD/Taltalk" -buildTarget Android \
      -executeMethod Taltalk.Editor.AndroidBuild.Arm64 -logFile -

Taltalk/Builds/Android에 테스트 서명 APK와 바이트 수를 기록한 .size.txt가 생성된다. ARM64 빌드는 APK 파일이 **70,000,000바이트**를 넘으면 실패로 처리된다. Android 8.0 이상과 OpenGL ES 3을 대상으로 한다.

### Unity Build Automation

- 소스 브랜치는 `codex/taltalk-app`, 프로젝트 하위 경로는 `Taltalk`로 설정한다.
- Android 타겟의 Bundle ID에 `com.gamecube.taltalk`를 입력하고 테스트용 Credentials는 **Auto-generated debug keystore**를 선택한다.
- APK 출력을 선택한다. APK를 직접 생성하는 빌드에서는 빌드 후 파일 크기를 검사하고 로그에 바이트 수를 기록한다.
- **Advanced Settings → Pre-export method name**에 `Taltalk.Editor.TaltalkCloudBuild.PrepareAndroid`를 입력하면 Android 빌드 설정이 내보내기 전에 적용된다. 기본은 ARM64이며 x86-64 에뮬레이터 타겟을 만들 때 해당 타겟의 환경 변수에 `TALTALK_ANDROID_ARCH=x86_64`를 설정한다.

로컬과 Cloud Android 빌드에서 앱 이름은 **톡톡! 숫자한글 탐험대**로 표시된다. Unity 2022.3은 모리 런처 아이콘을 기본·원형·적응형으로 등록하고, Unity 6에서는 적응형으로 등록한다. Unity 스플래시와 앱의 시작 화면은 같은 배경을 사용한다. 앱의 시작 화면은 자동으로 사라지거나 화면을 탭해서 넘길 수 있다.

Unity Build Automation의 Unity 버전은 **Auto detect** 또는 **2022.3.62f1**을 권장한다. Unity 6.5 이상 타겟에서는 ARM64를 사용한다. PC x86-64 에뮬레이터용 APK는 Unity 2022.3.62f1에서 빌드한다.

Unity 6 Android 빌드는 TalkBack 화면을 연결하는 데 사용하는 **Activity** 진입점을 선택한다. Cloud에서 APK 출력을 선택하면 파일 생성 여부와 ARM64 70MB 기준을 빌드 후에 검사한다.

### 설치 후 확인

    adb -e install -r Taltalk/Builds/Android/taltalk-emulator-x64.apk
    adb -e shell monkey -p com.gamecube.taltalk 1

Android 에뮬레이터에서 휴대폰·태블릿 프로필로 다음을 확인한다.

1. 앱 목록에서 이름과 여우 아이콘을 확인한다. 앱을 완전히 종료한 뒤 실행해 시작 화면이 자동으로 넘어가는지, 화면을 탭해도 홈에 도달하는지 확인한다.
2. 홈에서 오늘의 학습을 시작한다. 소리 방울에서 잠깐 쉬기와 자유 따라쓰기를 거쳐 학습에 복귀한다. 사과 세기, 획순 따라쓰기, 완료 화면까지 진행한다.
3. 사과를 두 번 눌러도 하나만 세고 오답 후 다시 고를 수 있는지 확인한다. 수학 탐험에서 세기 완료 뒤 더하기·빼기, 그다음 비교가 열리는지 확인한다.
4. 자유 따라쓰기에서 모음의 둘째 획부터 쓰거나 숫자 0을 반대로 그어 본다. 승인된 획 다음에 앱을 닫았다 열고 올바른 위치에서 재개되는지 확인한다.
5. 모리와 판다를 차례로 골라 동행 동작을 비교한다. 보호자 확인에서 틀린 값을 고른 뒤에는 권장 시간 설정이 열리지 않는지 검증한다.
6. 기기 소리를 켜고 발음 다시 듣기, 정답 차임, 칭찬 음성을 확인한다. 설정에서 음소거와 움직임 줄이기를 각각 켜고 다시 검사한다.
7. TalkBack을 켜고 오늘의 학습, 한글 모험, 수학 탐험, 자유 따라쓰기 순으로 초점을 이동해 본다. 방울·숫자 카드·뒤로 가기를 터치 탐색과 두 번 탭으로 조작한다. TalkBack 설정을 바꾼 뒤 일반 터치도 확인한다.

## 자동 검증과 기획서

.NET 8에서 Unity 없이 학습 루틴, 과일 세기, 연산과 비교, 이어 하기, 획순 판정을 검증할 수 있다.

    dotnet run --project verification/StrokeChecks.csproj --configuration Release

Unity의 Test Runner에서 PlayMode 테스트를 실행하면 과일 세기, 일시정지와 학습 복귀, 새 단계 해금, 자유 따라쓰기, 친구 선택, 보호자 확인, 복습, 소리와 배경 가져오기를 검사한다.

- [개발 검토와 출시 전 검증](docs/development-review.md)
- [220쪽 통합 기획서](docs/taltalk-220p.pdf)
- [게임 설계 및 UX/UI 인계 명세 211~220쪽](docs/taltalk-game-plan-211-220.pdf)
- [사과 세 개 화면 시안](docs/images/fruit-counting.jpg)
- [새 리소스로 만든 화면 배치 검토 이미지](docs/images/visual-review.jpg)
