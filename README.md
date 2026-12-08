# 톡톡! 숫자한글 탐험대

만 5~7세 대상 Android 가로형 한글·수학 학습 게임. 오늘의 학습은 10~20분을 권장하며 자유 따라쓰기는 루틴과 별도로 이용하는 설계다.

## 이번 구현 범위

- 자유 따라쓰기 목록과 한 문항 재시작, 시범을 보여 주는 Unity 프로토타입
- 기본 자음 14자, 모음 10자, 기초 글자 6개, 숫자 0~20
- 시작점·획순·진행 방향·경로·끝점 판정과 두 자리 수의 칸 순서
- 반려된 획만 지우고, 앱 재실행 후 승인된 획부터 이어 쓰는 로컬 체크포인트

오늘의 학습, 전체 미니게임, 음성 및 최종 3D 연출은 문서의 게임 설계에 따라 후속 구현한다. 손글씨 자형과 허용치는 검수 전 초깃값이다.

## Unity에서 열기

1. Unity Hub에서 Unity 2022.3 LTS와 Android Build Support를 준비한다.
2. `Taltalk/`을 프로젝트로 열고 패키지 가져오기를 기다린다.
3. 메뉴 `Taltalk → Open Practice Scene`을 선택해 샘플 씬을 열거나 만든 뒤 Play를 누른다. 생성한 씬은 Build Settings에 추가된다.
4. Android 실기기에서 화면 비율, 터치, 획순 판정 허용치와 저장 복귀를 확인한다.

## 문서와 판정 검증

- [220쪽 통합 기획서](docs/taltalk-220p.pdf)
- [게임 설계 및 UX/UI 인계 명세 211~220쪽](docs/taltalk-game-plan-211-220.pdf)

Unity와 별도로 .NET 8에서 템플릿·획 판정 회귀 검증을 실행할 수 있다.

```sh
dotnet run --project verification/StrokeChecks.csproj
```
