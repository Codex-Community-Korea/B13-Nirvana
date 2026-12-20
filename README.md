# Nirvana

**Campus War: AI Game Build** · 2026년 12월 20일 · 서울대학교 39동

| 조 | 팀 번호 | 팀명 |
|---|---|---|
| B조 | B13 | Nirvana |

## echoes · Unity 최종본

[최종 프로젝트 ZIP 다운로드](https://github.com/Codex-Community-Korea/B13-Nirvana/raw/refs/heads/main/builds/echoes.zip) · [소스와 조작법](src/echoes/README.md)

ZIP을 풀고 Unity Hub에서 `echoes` 폴더를 추가하세요. Unity 6.3 LTS `6000.3.12f1`에서 `Assets/Scenes/EchoRoom.unity`를 열고 Play를 누르세요. 타이틀에서 **플레이**를 선택하면 오프닝이 시작됩니다.

보스 2·3페이즈 전환 컷신과 일반·히든 엔딩이 포함되어 있습니다. 아래 Windows 실행 파일은 이전 데모 버전입니다.

## Echo Room · 일곱 번째의 나 (기존 데모)

60초 동안 보스를 쓰러뜨리세요. 죽을 때마다 이전 전투의 내가 잔재로 돌아옵니다. 최대 7번의 루프를 함께 싸울 수 있습니다.

### [Windows 64비트 게임 다운로드 · ZIP 48.7 MB](https://github.com/Codex-Community-Korea/B13-Nirvana/raw/refs/heads/main/builds/EchoRoom-Windows-x64.zip)

1. 위 링크에서 게임 ZIP을 내려받은 뒤 **모두 압축 풀기**를 선택하세요.
2. 압축을 푼 폴더 안에서 **EchoRoom → EchoRoom.exe**를 실행하세요. Unity 설치는 필요 없습니다.
3. 실행 파일과 같은 폴더에 `EchoRoom_Data`, `MonoBleedingEdge`, `UnityPlayer.dll` 등 나머지 파일을 함께 두세요.

### Unity에서 편집

저장소를 내려받고 Unity Hub에서 [src/EchoRoomUnity](src/EchoRoomUnity) 폴더를 추가하세요. Unity 6.3 LTS `6000.3.12f1`에서 `Assets/Scenes/EchoRoom.unity`를 열고 Play를 누릅니다.

- [Unity 실행과 조작법](src/EchoRoomUnity/README.md) · [전투 기믹과 설정](docs/EchoRoom-Mechanics.md)
- [전투 영상](docs/footage/EchoRoom-Cinder.mp4) · [보스 기술 모음](docs/footage/EchoRoom-AllSkills.mp4) · [개발 단계별 영상](docs/footage)
- [기술 도감](docs/Skills) 폴더 전체를 내려받고 `index.html`을 브라우저에서 열면 21개 영상을 개별 재생할 수 있습니다.
- [잔재 디자인 시안](docs/concepts) · [플레이 화면](docs/screens) · [초기 웹 데모](src/web/EchoRoom.html)

마우스로 시점을 돌리고 왼쪽 버튼으로 발사합니다. R로 장전하고 E로 타락한 잔재를 정화하세요. P에서 전투 설정과 보스 패턴을 선택할 수 있습니다.

![잔재 전투 화면](docs/screens/EchoRoom-Echoes.png)

### 조작법

| 조작 | 기능 |
| --- | --- |
| WASD · 마우스 · 휠 | 이동 · 360° 자유 회전 · 거리 |
| 좌클릭 · R · E | 사격 · 장전 · 정화탄 |
| Space · Shift | 점프 · 구르기 |
| P · V · Esc | 데모 설정 · 화면과 소리 · 일시정지 |

크로노 이터는 시계문을 건너고, 잔재의 녹화 경로를 거슬러 올라가며, 자신이 움직인 길도 되감습니다. **잔재 4명과 시작 → P → 패턴 → 잔재 사냥 → 설정 적용**으로 직접 확인할 수 있습니다. P → 전투에서 보스 자동 조준을 켜도 마우스로 360° 자유롭게 둘러볼 수 있습니다.

### 개발 및 원화

- [Unity 프로젝트와 빌드 방법](src/EchoRoomUnity/README.md) · Unity 6.3 LTS 6000.3.12f1
- [기존 웹 프로토타입](https://github.com/Codex-Community-Korea/B13-Nirvana/tree/prototype) · [원화 3종](https://github.com/Codex-Community-Korea/B13-Nirvana/tree/0d96e0049b9a96a03f8237497a03445000ba07ff/assets)
- [실행용 ZIP](builds/EchoRoom-Windows-x64.zip) SHA-256 `12488587504187b7bcd010d41d86ad2bfcfda89a350e687c712a85eb1533fc2e`
