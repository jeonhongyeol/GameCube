# 인형 선반

`PlushCollection.blend`에는 인형 100개가 번호와 이름으로 나뉘어 있다. 각 컬렉션에서 같은 이름의 상위 오브젝트를 선택하면 인형 전체를 옮기거나 회전할 수 있다. 부품은 메시를 공유하며 색은 오브젝트마다 지정한다. 한 인형의 모양만 바꿀 때는 해당 메시를 단일 사용자 데이터로 복사한다.

## 게임에 반영하기

- 게임은 `Taltalk/Assets/Taltalk/Resources/Taltalk/PlushCollection.txt`의 한 줄을 인형 한 개로 읽는다. 첫 숫자는 1부터 시작하는 선반 번호다. 이어지는 여섯 색은 몸체, 옷, 머리, 장식, 눈, 얼굴 순의 sRGB 값이다. 나머지는 Base부터 시작하는 부품 이름이다.
- 42번 민트꽃콩은 저장 ID 41, 그림 파일 Doll41.bytes에 대응한다. `DollCards.txt`의 ID와 등급은 수집 기록 및 추첨에 사용한다. 이름과 소개를 편집할 때 ID는 유지한다.
- Blender 파일은 조립 결과를 확인하거나 따로 작업할 때 쓴다. Unity는 `Models/Plush*.bytes`와 구성표를 사용한다. Blender 파일에서 직접 한 편집은 자동으로 역반영되지 않는다. 재생성할 변경은 `build_plush.py`와 구성표에 기록한다.

저장소 루트에서 Blender 4.3으로 아래 명령을 실행한다. 첫 명령은 부품 형상을 수정했을 때만 필요하다. 마지막 명령은 작업 폴더에 41~90번 선반 미리보기를 만든다.

```sh
blender -b --python-exit-code 1 -P artwork/build_plush.py
blender -b --python-exit-code 1 -P artwork/render_collection.py -- icons
blender -b --python-exit-code 1 -P artwork/render_collection.py -- source
blender -b --python-exit-code 1 -P artwork/render_collection.py -- 41
```

## 기기 확인

1. 인형 도감 5쪽에서 42번을 눌러 꽃 장식과 민트 옷이 보이는지 확인한다. 도감으로 돌아오면 같은 쪽이 열린다.
2. 아직 뽑지 않은 인형을 여러 번 열어도 별과 보유 수는 변하지 않아야 한다.
3. 뽑은 인형은 3D 확대 화면에서 돌려 보고 카드의 색과 소품을 대조한다. 움직임 줄이기가 켜져 있어도 손으로 돌릴 수 있다.
4. 저사양 기기에서 선반을 여러 번 넘긴 후 배경, 번호표, 드래그 영역 및 메모리 사용량을 확인한다.
