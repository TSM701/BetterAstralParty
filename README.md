<div align="center">

<img src="https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/banner.png" alt="BetterAstralParty" width="100%">

# BetterAstralParty

Astral Party INT(Global) PvE 올인원 편의성 모드<br>
An all-in-one quality-of-life mod for Astral Party INT(Global) PvE

[![License](https://img.shields.io/badge/license-MIT-8bd3a8)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-b9a7f5)

[한국어](#한국어) · [English](#english)

</div>

---

## 한국어

<div align="center">

[![다운로드](https://img.shields.io/badge/%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C-ff4fa3?style=for-the-badge&logo=github&logoColor=white)](https://github.com/TSM701/BetterAstralParty/releases)
[![설치 방법](https://img.shields.io/badge/%EC%84%A4%EC%B9%98_%EB%B0%A9%EB%B2%95-f7a440?style=for-the-badge)](#설치와-실행)
[![버그 제보 및 기능 요청](https://img.shields.io/badge/%EB%B2%84%EA%B7%B8_%EC%A0%9C%EB%B3%B4_%EB%B0%8F_%EA%B8%B0%EB%8A%A5_%EC%9A%94%EC%B2%AD-6c8cff?style=for-the-badge)](https://github.com/TSM701/BetterAstralParty/issues/new/choose)

[기능](#주요-기능) · [설치](#설치와-실행) · [설정](#설정) · [업데이트](#업데이트) · [제거](#제거) · [문제 해결](#문제-해결과-제보)

</div>

### 주요 기능

대부분의 기능은 게임 안 모드 설정에서 따로 켜고 끌 수 있습니다.

#### 전투 PIP

전투를 작은 창으로 줄이고 필드를 함께 봅니다. 창은 끌어서 옮기고 모서리를 끌어 크기를 바꿉니다.

![전체 화면 전투를 작은 창으로 줄여 필드와 함께 보는 전투 PIP](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/fight-pip.webp)

#### 카드 추천과 KO 주사위 조건

낼 카드를 추천하고, KO 확률과 KO에 필요한 주사위 눈을 보여 줍니다.

![추천하는 공격 카드에 노란 테두리를 두르고, 카드를 내면 바뀌는 KO 확률과 KO에 필요한 주사위 눈을 보여 주는 전투 화면](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/card-advice.webp)

| 방어·회피 추천 | 에어백 표시와 연출 |
| --- | --- |
| ![방어와 회피 버튼 위에 예상 피해를 보여 주고 추천하는 쪽에 노란 테두리를 두른 전투 화면](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/defend-evade.webp) | ![방어자 앞에 에어백이 서 있다가 KO를 막으면 공격을 받아내는 연출](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/air-bag.webp) |
| KO당할 확률과 피해를 비교해 살 확률이 더 높은 쪽을 추천합니다. | 에어백 칩이 준비된 상태와 KO를 막는 순간을 보여 줍니다. |

#### 성능 최적화

게임이 매 프레임 반복하던 인디케이터 갱신과 UI 렌더링 순서 계산을 줄입니다. 다른 창을 쓰는 동안 게임 프레임을 30fps로 제한할 수도 있습니다.

![인디케이터 갱신, UI 렌더링 순서, 백그라운드 프레임 제한의 적용 전과 적용 후 횟수를 비교하는 그림](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/performance.webp)

#### 휠 줌과 자유 시점

휠로 필드 전체가 보일 때까지 줌 아웃하고, 화면을 끌거나 WASD로 둘러봅니다.

![휠로 필드 전체까지 줌 아웃한 뒤 시점을 옮기는 화면](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/wheel-zoom.webp)

| 골라서 일괄 구매 | 좋아요 일괄 전송 |
| --- | --- |
| ![스타 코인 상점에서 상품을 골라 한 번에 사는 화면](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/pick-buy.webp) | ![결과 화면에서 버튼 하나로 모두에게 좋아요를 보내고 받은 좋아요가 카드에 찍히는 화면](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/send-all-likes.webp) |
| 스타 코인 상점에서 고른 상품만 한 번에 삽니다. | 모두에게 한 번에 좋아요를 보내고, 받은 좋아요를 카드에 도장으로 보여 줍니다. |

<details>
<summary>전체 기능 보기</summary>

| 상황 | 기능 |
| --- | --- |
| 전투 | 인카운트 추천, 방어·회피 추천, 카드 추천, KO 주사위 조건, 최종 피해, 전투 상태, 에어백 표시와 연출, 슈슈 쉴드 방어 잠금, 전투 PIP |
| 필드 | 휠 줌·자유 시점, 자유 시점 회전, 플레이어 인디케이터, 몬스터 스킬 쿨타임, 이동 방향 강조, 이동 전 스킬 확인, 손패 묶기, 플레이어 목록 탭, BOT 표시 |
| 캐릭터 | 본명·이명 선택, 역할 표시, 준비 화면 스킬 설명 |
| 핑·채팅 | 핑 상세 보기, 감사합니다 자동 전송 |
| 매칭·방 | 매칭 시 게임 창 띄우기, 방 ID·비밀번호 복사, 방 설정 기억, 초대 후 시작 버튼 잠금, 차단 목록 한도 해제 |
| 경기 후·전적 | 좋아요 일괄 전송, 받은 좋아요 표시, 리플레이 저장 한도 해제, 구버전 리플레이 재생 |
| 상점 | 무료 일괄 수령, 골라서 일괄 구매 |
| 화면·소리 | 사용자 정의 프레임, 백그라운드 프레임 제한, 창 비율 16:9 고정, 창 크기 기억, 백그라운드 음소거, 입력 대기 알림 |
| 모드 관리 | 설정 검색, 설정 자동 보관, 자동 업데이트, 안전 모드 |

</details>

> [!NOTE]
> PvP 방이나 경기에서는 모드 편의 기능이 멈추고, PvP에서 나오면 다시 작동합니다. 사용자 정의 프레임, 백그라운드 프레임 제한, 창 비율 16:9 고정, 창 크기 기억, 차단 목록 한도 해제는 PvP에서도 작동합니다.

### 설치와 실행

1. [다운로드](https://github.com/TSM701/BetterAstralParty/releases)에서 `BetterAstralParty-<버전>-install.zip`을 받으세요. 초록색 Code 버튼의 Download ZIP으로 받는 `BetterAstralParty-main.zip`과 소스 ZIP은 설치용이 아닙니다.
2. Steam에서 Astral Party INT(Global)를 한 번 실행해 업데이트와 데이터 다운로드를 마친 뒤 정상 종료하세요.
3. 쓰기 가능한 별도 폴더에 ZIP 전체를 압축 해제하세요. 게임 폴더에 직접 덮어쓰거나 ZIP 안에서 실행하지 마세요.
4. 압축을 푼 폴더의 `Install.cmd`를 실행하면 설치 창이 열립니다. 게임 폴더를 확인한 뒤 설치를 누르세요. 게임 폴더를 찾지 못하면 Steam의 설치된 파일 → 찾아보기로 연 `Astral Party` 폴더를 고르세요.
5. Steam에서 Astral Party를 실행하세요. 첫 실행은 몇 분 걸리고 인터넷 연결이 필요할 수 있습니다. 창이 멈추거나 ‘응답 없음’이 떠도 닫지 말고 기다려 주세요.

<details>
<summary>지원 환경</summary>

- Windows x64, .NET Framework 4.8, Steam, 설치된 INT(Global) 클라이언트가 필요합니다. 게임과 설치 ZIP을 푼 폴더는 모두 NTFS 로컬 드라이브에 있어야 합니다. CN 클라이언트는 지원하지 않습니다.
- 한국어 패치는 별도로 설치하세요. 기존에 설치한 패치는 유지합니다.
- 다른 BepInEx 모드가 있어도 설치할 수 있고, 그 파일과 설정은 그대로 둡니다.

</details>

<details>
<summary>1.3.x 이하 버전을 쓰고 있었다면</summary>

- 1.3.x 사용자는 게임을 종료하고 1.3.x 패키지의 `Uninstall.cmd`로 먼저 제거한 다음 설치하세요. 1.3.x가 남아 있으면 설치되지 않습니다. 1.3.x 패키지는 Releases 페이지에 있습니다.
- 1.2.x 이하 사용자는 사용하던 패키지의 `Uninstall.cmd`로 먼저 제거한 뒤 새로 설치하세요. 제거에 실패하면 1.3.x 패키지의 `Force-Uninstall.cmd`를 시도하고, 그래도 해결되지 않으면 보관할 데이터를 백업한 뒤 게임을 클린 설치하고 다시 시도해 주세요.

</details>

<details>
<summary>설치되는 파일과 추가 안내</summary>

- 게임 폴더에는 `BetterAstralParty-Mod.cmd`, `AstralParty-Vanilla.cmd`, `BetterAstralParty.compatibility.json`, `BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll`과 설치 기록이 생기고, 게임을 켜면 `BepInEx/patchers/BetterAstralParty.Rescue.dll`이 더해집니다.
- 이전 버전이 추가한 Steam 외부 게임 Astral Party - BetterAstralParty 또는 Astral Party - Mod는 계속 쓸 수 있습니다. 필요 없으면 Steam에서 직접 지워도 되고, `Uninstall.cmd`로 제거할 때도 함께 정리됩니다.
- 게임을 켤 때 뜨는 BepInEx 로그 창은 설치 창의 확인란으로 끌 수 있습니다.
- BepInEx 파일이 일부 지워져 게임이 모드 없이 시작되면 다시 설치하세요. 설치 창이 빠진 파일을 채우거나, 지워야 할 파일을 안내합니다.

</details>

> [!TIP]
> 모드 없이 실행하려면 게임 폴더의 `AstralParty-Vanilla.cmd`를 실행하고 번호를 고르세요. `1`은 그 실행에서만 BetterAstralParty를 끄고 다른 BepInEx 모드는 그대로 켭니다. `2`는 모든 모드를 끄고 순정으로 실행하며, Steam이 실행 옵션 확인 창을 띄웁니다. `3`은 게임이 켜지지 않을 때 BetterAstralParty가 바꾼 BepInEx를 되돌립니다. 전환 전 게임을 종료하고 Steam의 실행 옵션은 바꾸지 마세요.

### 설정

홈 화면의 모드 설정 버튼이나 F8, 또는 경기 중 Esc 메뉴의 모드 설정 버튼으로 엽니다. 설정에 마우스를 올리면 설명이 나오고, 검색창에서 이름이나 설명으로 찾을 수 있습니다. 바꾼 설정은 자동으로 저장되고 업데이트해도 유지됩니다.

<details>
<summary>전투</summary>

| 설정 | 기본값 | 설명 |
| --- | --- | --- |
| 행동 추천 | ON | 공개 정보로 공격·놓아주기, 방어·회피, 카드 조합을 추천합니다. 각각 끌 수 있습니다. |
| 방어·회피 추천 | ON | 직접 방어할 때는 추천하는 버튼을 강조합니다. 공격하거나 관전할 때는 하단 패널의 엄지 아이콘이 추천을, 띠가 방어자의 실제 선택을 나타냅니다. 선택이 공개된 뒤 최대 3초간 패널이 남습니다. |
| 카드 추천 | 카드 아끼기 | 추천 방식을 공격할 때와 방어할 때 따로 고릅니다. 확률 우선은 KO 확률이 가장 유리한 조합을 추천합니다. 카드 아끼기는 확률이 15%p 넘게 나빠지지 않는 만큼 카드를 덜어 냅니다. 둘 다 표시는 두 조합을 함께 보여 줍니다. |
| KO 주사위 조건 | ON | KO나 생존이 가능한지와 필요한 양쪽 주사위 눈을 보여 줍니다. 계산에 넣지 못한 효과가 있으면 물음표가 붙습니다. |
| 최종 피해 | ON | 양쪽이 선택을 마치면 서버가 정한 피해량을 보여 줍니다. |
| 전투 상태 | ON | 전투 HP 아래에 공개 손패 장수, 효과, 반격 상태를 표시합니다. 아이콘에 마우스를 올리면 설명과 피해 변화가 나옵니다. |
| 반격 아이콘 애니메이션·소리 | ON | 반격 아이콘을 움직여 보여 주고, 나타날 때 알림음을 냅니다. |
| 슈슈 쉴드 효과 | ON | 쉴드가 활성화된 캐릭터에게 효과를 표시합니다. |
| 슈슈 쉴드 방어 잠금 | ON | 쉴드가 있는 내가 방어할 때 방어 버튼과 방어 카드를 잠급니다. 한 번 누르면 그 전투만 풀립니다. |
| 에어백 준비 표시 | ON | PvE에서 에어백 칩이 있고 에너지가 6 이상인 방어자 앞에 에어백을 세워 둡니다. |
| 에어백 발동 연출 | ON | PvE에서 에어백 칩이 KO를 막으면 KO와 다른 연출로 보여 주고 피해를 0으로 표시합니다. |
| 전투 PIP | ON | 전투 화면 왼쪽 위의 "PIP 모드"나 Esc를 누르면 작은 창이 되고, 작은 창을 누르면 전체 화면으로 돌아갑니다. 경기를 시작할 때 전투를 보여 줄 화면과 작은 창의 불투명도도 고를 수 있습니다. |

</details>

<details>
<summary>필드와 카메라</summary>

| 설정 | 기본값 | 설명 |
| --- | --- | --- |
| 플레이어 인디케이터 | ON | 플레이어 이름·HP·공개 효과와 반격 아이콘을 보여줍니다. 효과 아이콘을 클릭하면 설명이 열립니다. |
| 인디케이터 높이 | 100% | 인디케이터의 점을 캐릭터 발밑(0%)과 원래 위치(100%) 사이에서 옮깁니다. |
| 인디케이터 표시 방식 | 멀면 숨기기 | 숨김 거리(기본 30%)보다 멀리 줌 아웃하면 인디케이터를 숨깁니다. |
| 줌 아웃 시 불투명도 | 30% | 줌 아웃할수록 게임 인디케이터의 불투명도를 이 값까지 낮춥니다. |
| 인디케이터 상세 정보 항상 표시 | ON | 필드를 길게 눌러야 나오던 몬스터와 플레이어의 공격력·방어력·추가 이동 거리를 항상 표시합니다. |
| 몬스터 스킬 쿨타임 | ON | 몬스터 이름 옆 시계에 스킬별 쿨타임을 표시합니다. 마우스를 올리면 해당 스킬의 설명이 나옵니다. |
| 이동 방향 강조 | 화살표만 | 캐릭터나 나무에 가려지던 이동 방향을 맨 위에 다시 그립니다. |
| 미니 슬라임 불투명도 | 100% | 루루의 잠재 능력으로 생기는 미니 슬라임에 적용합니다. |
| 휠 줌·자유 시점 | ON | PvE 필드를 휠로 확대·축소하고 자유 시점으로 둘러봅니다. 플레이어 목록에서 얼굴을 누르면 그 플레이어로 시점이 옮겨집니다. |
| 줌 감도 | 100% | 휠 한 칸에 확대·축소되는 양입니다. |
| 최대 줌 아웃 | 100% | 100%에서는 필드 전체가 보이고, 0%에서는 기본 시점보다 멀어지지 않습니다. |
| WASD 속도 | 100% | WASD로 자유 시점을 움직이는 속도입니다. |
| 주사위 화면 고정 | ON | 줌이나 자유 시점에서도 굴린 주사위를 기본 시점과 같은 위치와 크기로 보여 줍니다. |

</details>

<details>
<summary>손패와 캐릭터</summary>

| 설정 | 기본값 | 설명 |
| --- | --- | --- |
| 손패 묶기 | 기본 | 클릭 펼치기를 고르면 PvE 필드의 내 손패를 기능별로 묶고, 묶음을 누르면 펼칩니다. 카드는 위쪽 제출 영역으로 끌어서 냅니다. |
| 접힌 카드 불투명도 | 75% | 손패 묶기로 접혀 있는 카드에 적용합니다. |
| 핑 상세 보기 | ON | 카드·칩 핑 말풍선을 누르면 그림과 설명을 보여 줍니다. |
| 이름 표기 | 본명 | 캐릭터 이름을 본명이나 이명으로 표시합니다. |
| 역할 표시 | ON | 게임 데이터의 분류로 캐릭터 역할을 보여 줍니다. |
| 준비 화면 스킬 설명 | ON | 초상화에 마우스를 올리면 공개 스킬, 쿨타임, 잠재 능력이 나옵니다. |
| 플레이어 목록 탭 | ON | 필드 왼쪽 플레이어 목록에 공개 손패 장수, 역할, 스킬 쿨타임을 표시하며 각각 끌 수 있습니다. |
| BOT 표시 | ON | 연결이 끊겨 봇이 대신하는 플레이어에게 BOT과 연결 끊김 아이콘을 표시합니다. |

</details>

<details>
<summary>편의 기능과 실험 기능</summary>

| 설정 | 기본값 | 설명 |
| --- | --- | --- |
| 감사합니다 자동 전송 | ON | 게임이 감사합니다를 추천하면 한 번 자동으로 보냅니다. 무작위 지연을 켜 두면 지연 범위(기본 0.8~3초) 안에서 늦춰 보냅니다. |
| 이동 전 스킬 확인 | OFF | PvE에서 액티브 스킬을 쓸 수 있는데 이동을 누르면 스킬 버튼을 강조합니다. 한 번 더 누르면 이동합니다. |
| 좋아요 일괄 전송 | ON | PvE 결과 화면에 모두에게 좋아요를 보내는 버튼을 추가합니다. |
| 받은 좋아요 표시 | ON | PvE 결과 화면의 각 카드에 좋아요를 보낸 사람의 캐릭터를 도장으로 찍습니다. |
| 골라서 일괄 구매 | ON | 스타 코인 상점에 무료 일괄 수령과 골라서 구매 버튼을 추가합니다. |
| 방 ID·비밀번호 복사 | ON | PvE 방 대기 화면에 복사 버튼을 추가합니다. |
| 방 설정 기억 | ON | 방을 만들 때 고른 비밀번호, 맵, 난이도 등을 모드 설정 파일에 저장해 다음 실행에서도 채워 둡니다. |
| 초대 후 시작 버튼 잠금 | ON | PvE에서 초대를 보내고 창이 닫힐 때 마우스가 ‘게임 시작’이나 ‘매칭 시작’ 버튼 위에 있으면 최대 3초간 클릭을 막습니다. 마우스를 버튼 밖으로 옮기면 바로 풀립니다. |
| 리플레이 저장 한도 해제 | ON | 리플레이를 개수 제한 없이 저장하고 사본을 `%LOCALAPPDATA%\BetterAstralParty\Replays`에 둡니다. 게임에서 지워도 사본은 남습니다. 끄거나 모드를 제거해도 저장한 리플레이는 남지만, 게임 기본 개수보다 적어질 때까지 새로 저장할 수 없습니다. |
| 리플레이 복원 | — | 사본 폴더에서 게임에 없는 리플레이를 모두 복원합니다. 숫자는 복원한 개수입니다. ‘일부 복원’이나 ‘복원 실패’에 마우스를 올리면 오류 코드가 표시됩니다. 모드 설정을 닫으면 복원 결과 표시가 사라집니다. 사본을 영구 삭제하려면 사본 폴더에서 직접 지우세요. |
| 차단 목록 한도 해제 | ON | 차단 목록이 30명으로 가득 차도 계속 차단할 수 있습니다. 추가로 차단한 사람은 이 PC의 `%LOCALAPPDATA%\BetterAstralParty\Blacklist`에 저장합니다. 끄거나 모드를 제거한 동안에는 게임 서버에 저장된 30명만 차단됩니다. |
| Alt+Tab 핑 모드 해제 | ON | Alt+Tab 뒤에 남아 있는 핑 선택 모드를 핑을 보내지 않고 해제합니다. |
| 자유 시점 회전 (BETA) | OFF | 자유 시점에서 휠 버튼을 누른 채 끌면 시점을 돌리거나 기울입니다. |
| 구버전 리플레이 재생 (BETA) | OFF | 게임 버전이 달라 재생할 수 없던 리플레이를 재생합니다. 지금 게임의 규칙으로 재생하므로 도중에 멈추거나 화면이 틀릴 수 있습니다. |

</details>

<details>
<summary>일반 설정</summary>

| 설정 | 기본값 | 설명 |
| --- | --- | --- |
| 언어 | 자동 | 자동은 게임 메뉴 언어를 따릅니다. |
| 표시 크기 | 100% | 모드의 추천과 전투 상태 패널에 적용합니다. |
| 배경 불투명도 | 100% | 모드 전투 패널의 바탕에 적용합니다. |
| 창 비율 16:9 고정 | ON | 창모드에서 창 테두리를 끌어도 16:9 비율을 유지합니다. |
| 창 크기 기억 | ON | 끌어서 바꾼 창 크기를 다음 실행 때 되살립니다. |
| 백그라운드 프레임 제한 | OFF | 다른 창을 쓰는 동안 게임 프레임을 30fps로 제한하고, 돌아오면 원래대로 되돌립니다. |
| 백그라운드 음소거 | ON | 다른 창으로 전환하면 게임 소리를 끄고, 돌아오면 다시 켭니다. |
| 입력 대기 알림 | 작업 표시줄 | PvE에서 다른 창을 보는 동안 게임이 내 입력을 기다리거나 경기가 끝나면 알리고 알림음을 냅니다. Windows 알림으로 바꾸거나 끌 수 있습니다. |
| 매칭 시 게임 창 띄우기 | ON | PvE 매칭이 성사되거나 방장이 게임을 시작하면 게임 창을 앞으로 올립니다. |
| 시작 공지 끄기 | ON | 로그인 공지가 자동으로 열리지 않게 합니다. |
| 진단 로그 | OFF | 오류, 성능, 전투 계산을 자세히 기록하고 최근 다섯 개의 로그를 보관합니다. |
| 자동 보관 | ON | 설정을 바꿀 때마다 사본을 `%LOCALAPPDATA%\BetterAstralParty\Settings`에 저장하고, 설정 파일이 없거나 비어 있으면 되살립니다. 다른 PC로 설정을 옮길 때도 이 폴더의 파일을 씁니다. |
| 지금 보관·보관본 불러오기 |  | 지금 설정을 따로 보관합니다. 보관본 불러오기를 두 번 누르면 보관한 설정을 적용합니다. 실패하면 해당 항목에 ‘보관 실패’ 또는 ‘불러오기 실패’가 표시됩니다. 모든 설정 초기화를 누르기 전에 보관해 두면 복구할 수 있습니다. |
| 자동 업데이트 | 자동 적용 | 끄기, 확인만, 자동 받기로 바꿀 수 있습니다. 자동 받기는 업데이트 버튼을 눌러야 적용합니다. |
| 업데이트 알림 팝업 | ON | 새 버전이 나오면 홈 화면에 잠깐 알림을 띄우고, 누르면 변경 내역이 열립니다. |
| 업데이트 채널 | 릴리즈 | 프리 릴리즈는 더 새로운 릴리즈 버전도 함께 받습니다. 비공개 베타는 토큰 인증이 필요합니다. |

</details>

사용자 정의 프레임은 게임 설정의 화면 설정 > 주사율 목록 맨 아래에 있습니다. 30~999 사이 숫자를 입력하면 V-Sync가 꺼져 있는 동안 그 숫자로 제한합니다.

모드 설정 버튼은 홈 화면 오른쪽 아래의 이동 버튼을 누른 뒤 끌어서 옮길 수 있습니다.

### 업데이트

- 자동 업데이트는 1.4.0부터 지원합니다. 새 버전을 게임 실행 중에 받아 적용하고, 다음 실행부터 사용합니다.
- 수동 업데이트는 게임을 종료한 뒤 상위 버전 전체 패키지의 `Install.cmd`를 실행하세요. 설정은 유지합니다.
- 자동으로 설치할 수 없는 새 버전은 설치할 때까지 실행할 때마다 알려 줍니다. `예`나 `다운로드 페이지`를 누르면 그 버전의 릴리즈 페이지가 열립니다. 게임을 닫고 설치 ZIP의 `Install.cmd`로 설치하세요.
- BepInEx 고장: 게임 업데이트로 BepInEx가 시작되지 않아 모드가 모두 꺼져도 BetterAstralParty는 업데이트를 받습니다. 새 BepInEx가 필요하면 바꿀지 묻습니다.
- 안전 모드: 지난번 실행이 홈 화면까지 가지 못했으면 게임 화면이 나오기 전에 안전 모드로 실행할지 묻습니다. `예`를 누르면 모드 기능을 끄고 업데이트만 동작하고, `아니요`를 누르면 평소처럼 다시 시도합니다. 안전 모드에서 새 버전을 적용하면 다음 실행부터 원래대로 동작합니다.

<details>
<summary>채널 전환과 세부 동작</summary>

- 업데이트 채널을 바꾸면 그 채널의 최신 버전으로 전환할 수 있습니다. 설치된 버전보다 낮아도 됩니다. 업데이트 버튼을 누르고 `전환 시작`을 누르세요. 끝날 때까지 게임을 끄지 말고, `종료 및 전환`이 켜지면 누르세요. 다음 실행부터 새 버전을 사용합니다.
- 업데이트 중 오류가 나면 이유와 오류 코드(예: `BAP-UPD-DOWNLOAD-TIMEOUT`)가 표시됩니다. 모드 설정 버튼 옆의 진행 표시를 눌러 `다시 시도`를 누르세요. 문의할 때는 오류 코드와 진단 ZIP을 함께 보내 주세요.
- 새 버전의 파일을 적용하는 도중에 게임이 꺼지면 자동 업데이트가 꺼집니다. 업데이트 설정에서 `다시 사용`을 누르세요.
- 공용 로더가 OFF면 Steam에서 실행해도 모드가 켜지지 않습니다. 게임 폴더의 `BetterAstralParty-Mod.cmd`로 실행하면 그 실행에서만 로더를 켜고, Steam이 실행 옵션 확인 창을 띄웁니다.
- 이전에 받은 패키지의 설치·제거 도구는 자동 업데이트로 바뀌지 않으므로 최신 전체 패키지를 사용하세요.
- 자동 업데이트 파일과 임시 작업 파일은 게임 폴더의 `BetterAstralParty.Update/`에 모입니다.
- 모드를 켠 상태로 게임 자체가 시작되지 않으면 `AstralParty-Vanilla.cmd`에서 `1`을 골라 BetterAstralParty만 끄고 실행해 보세요. 그래도 시작되지 않으면 `3`을 골라 BepInEx를 되돌리고, `2`를 골라 모든 모드를 끄고 실행하세요. `Create-Diagnostics.cmd`로 진단 ZIP을 만들고 최신 전체 패키지를 설치하는 방법도 있습니다.

</details>

### 제거

최신 전체 패키지의 `Uninstall.cmd`를 실행하면 제거 창이 열립니다. 지울 파일 수를 확인한 뒤 제거를 누르세요. 모드 파일과 설정은 `%LOCALAPPDATA%/BetterAstralParty/Backups/v5`에 백업한 뒤 제거하며, 백업은 가장 최근 것 하나만 남습니다. 공용 BepInEx 파일과 로더 설정, 다른 모드, 한국어 패치는 유지합니다. `%LOCALAPPDATA%\BetterAstralParty`의 설정·리플레이 사본과 추가로 차단한 사람 목록도 남습니다. 1.2.x 이하 버전은 사용하던 패키지의 제거기를 사용하세요.

> [!CAUTION]
> 정상 제거가 실패하면 `Force-Uninstall.cmd`를 실행하세요. 강제 제거 창에서 지울 파일 수를 확인하고, 전체 목록은 자세히 보기에서 볼 수 있습니다. 되돌릴 수 없다는 확인란을 선택한 뒤 영구 삭제를 누르면 BetterAstralParty 파일·설정·해당 설치의 복구 백업을 백업 없이 삭제합니다. 공용 로더와 다른 모드는 보존합니다.

<details>
<summary>제거 추가 안내</summary>

- 이전 버전이 추가한 Steam 외부 게임이 있으면 지우기 위해 Steam을 종료해야 합니다. 제거가 끝나도 Steam은 다시 켜지지 않으니 필요하면 직접 실행하세요.
- Steam 경로나 계정을 찾지 못하면 Steam 외부 게임 정리는 건너뜁니다. 남은 Astral Party - BetterAstralParty 또는 Astral Party - Mod는 Steam에서 직접 제거할 수 있습니다.
- 복구 안내가 나오면 로그와 백업을 보관하고 표시된 절차를 따르세요.

</details>

### 문제 해결과 제보

- 설치 뒤 첫 실행이나 게임 클라이언트 업데이트 뒤 첫 실행에서 창이 몇 분 멈추거나 ‘응답 없음’이 뜨면 BepInEx가 게임에 맞는 파일을 만드는 중입니다. 닫지 말고 기다려 주세요. 도중에 끄면 다음 실행에서 처음부터 다시 만듭니다.
- `Install.cmd`가 버전 때문에 설치를 거부하면, 화면에 막은 버전과 할 일이 함께 나옵니다. 그 버전 이상을 받거나 `Uninstall.cmd`로 제거한 뒤 새로 설치하세요. 설정은 보관된 사본으로 다시 불러올 수 있습니다.
- 설치·실행 오류는 `Open-Logs.cmd`로 로그를 확인하세요. 계산 문제는 모드 설정에서 진단 로그를 켠 뒤 재현하세요.
- 진단 ZIP은 패키지의 `Create-Diagnostics.cmd` 또는 F8 → 일반 설정 → 진단 ZIP 만들기로 만들며, 바탕 화면의 `BetterAstralParty-Diagnostics` 폴더에 저장됩니다.

[버그 제보](https://github.com/TSM701/BetterAstralParty/issues) 때는 모드 버전, 재현 순서, 스크린샷과 로그 또는 진단 ZIP을 함께 전달하세요. 공유 전 개인정보와 사용자 지정 경로를 확인하세요.

<details>
<summary>진단 ZIP에 포함되는 내용</summary>

- 최근 설치·초기 실행·호환성 오류의 상세 본문
- BepInEx `LogOutput.log`와 Unity `Player.log`의 전체 본문(앞부분과 최근 부분, 개인정보와 카드·채팅 줄은 가림)
- 모드 실행 로그와 마지막 실행에서 모드가 켜지거나 꺼진 이유, 로더 켜짐 여부, 게임 빌드 정보
- 게임의 Windows 오류 보고·응용 프로그램 오류 기록, Unity 충돌 폴더의 `error.log`
- 시작 단계 기록과 안전 모드 상태, 설치된 다른 BepInEx 플러그인의 이름·버전 목록
- Steam 관련 설치·제거 오류 당시의 프로세스 확인 결과와 단계
- 게임·모드 파일이 일부 없을 때 고정 모드 파일과 복구·백업 표식의 존재·크기·해시를 담은 `recovery-inventory.json`

충돌 덤프는 크기만 기록합니다. 토큰·개인 경로·Steam ID·Windows 사용자 이름·Steam 계정 이름, 게임 로그에 적힌 경기 참가자의 계정 ID와 닉네임을 가리고 아무것도 업로드하지 않습니다.

</details>

### 소스와 라이선스

BetterAstralParty 자체 코드는 [MIT 라이선스](LICENSE)로 제공합니다. 외부 구성 요소의 고지와 대응 소스 안내는 `THIRD-PARTY-NOTICES/`, 소스 빌드 방법은 공개 소스의 `docs/BUILD.md`에 있습니다.

포크와 수정 배포는 [MIT 라이선스](LICENSE)에 따라 자유롭게 할 수 있습니다. 공식 버전과 헷갈리지 않도록 비공식 버전임을 밝히고 다른 이름을 써 주세요. 공식 배포처는 이 저장소의 [다운로드](https://github.com/TSM701/BetterAstralParty/releases)뿐이고, 게임 안 자동 업데이트는 이 저장소에서 서명한 버전만 받습니다.

---

## English

<div align="center">

[![Download](https://img.shields.io/badge/Download-ff4fa3?style=for-the-badge&logo=github&logoColor=white)](https://github.com/TSM701/BetterAstralParty/releases)
[![Install guide](https://img.shields.io/badge/Install_guide-f7a440?style=for-the-badge)](#install-and-play)
[![Bug report & feature request](https://img.shields.io/badge/Bug_report_%26_feature_request-6c8cff?style=for-the-badge)](https://github.com/TSM701/BetterAstralParty/issues/new/choose)

[Features](#features) · [Install](#install-and-play) · [Settings](#settings) · [Updates](#updates) · [Uninstall](#uninstall) · [Troubleshooting](#troubleshooting-and-reports)

</div>

### Features

Most features can be turned on or off separately in Mod Settings.

#### Fight PiP

Shrink a fight into a small window and keep watching the field. Drag the window to move it, or drag a corner to resize it.

![Fight PiP shrinking a full-screen fight into a small window over the field](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/fight-pip.webp)

#### Card Advice and KO Dice Target

Recommends which cards to play and shows your KO chance and the dice faces needed for a KO.

![A battle with a yellow outline around the recommended attack card, the KO chance it leads to and the dice faces needed for a KO](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/card-advice.webp)

| Defend/Evade Advice | Air Bag |
| --- | --- |
| ![A battle showing the expected damage above the Defend and Evade buttons, with a yellow outline around the recommended one](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/defend-evade.webp) | ![An airbag standing in front of the defender and taking the hit when it prevents a KO](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/air-bag.webp) |
| Compares the KO chance and damage of both and recommends the one more likely to keep you standing. | Shows when the Air Bag chip is ready and the moment it prevents a KO. |

#### Performance

Cuts down on the indicator updates and UI draw-order calculations the game repeats every frame. It can also limit the game to 30 FPS while you use another window.

![Before and after counts for indicator updates, UI draw order and Limit FPS in Background](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/performance-en.webp)

#### Wheel Zoom and Free Camera

Zoom out with the wheel until the whole field is in view, then drag or use WASD to look around.

![Zooming out with the wheel until the whole field is in view, then moving the camera](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/wheel-zoom.webp)

| Pick & Buy All | Send All Likes |
| --- | --- |
| ![Choosing items in the Star Coin Store and buying them all at once](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/pick-buy.webp) | ![One button on the results screen liking everyone, with received likes stamped on the cards](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/send-all-likes.webp) |
| Buys only the items you pick in the Star Coin Store, all at once. | Likes everyone with one press and stamps the likes each player received on their card. |

The game is shown in Korean here, but the mod itself also supports English.

<details>
<summary>All features</summary>

| When | What |
| --- | --- |
| Battles | Encounter Advice, Defend/Evade Advice, Card Advice, KO Dice Target, Final Damage, Battle Status, Air Bag Indicator and Effect, Shiyu-Shiyu Shield Defend Lock, Fight PiP |
| Field | Wheel Zoom and Free Camera, Free Camera Rotation, Player Indicators, Monster Skill Cooldowns, Move Direction Highlight, Skill Check Before Moving, Group Hand, Player List Tab, BOT Marker |
| Characters | Name or Title, Role Labels, Prep Screen Skill Info |
| Pings and chat | Ping Details, Auto Thanks |
| Matchmaking and rooms | Bring Game to Front on Match, Copy Room ID & Password, Remember Room Settings, Lock Start After Inviting, Remove Blacklist Limit |
| After a match | Send All Likes, Received Likes, Remove Replay Save Limit, Old Version Replays |
| Store | Claim All Free, Pick & Buy All |
| Display and sound | Custom frame rate, Limit FPS in Background, Lock Window to 16:9, Remember Window Size, Mute in Background, Input Alert |
| Mod upkeep | Settings search, Automatic Backup of settings, Automatic Updates, safe mode |

</details>

> [!NOTE]
> In PvP rooms and matches, mod features pause until you leave PvP. The custom frame rate, Limit FPS in Background, Lock Window to 16:9, Remember Window Size and Remove Blacklist Limit also work in PvP.

### Install and play

1. Download `BetterAstralParty-<version>-install.zip` from [Download](https://github.com/TSM701/BetterAstralParty/releases). `BetterAstralParty-main.zip` from the green Code button's Download ZIP and the source ZIPs are not installation packages.
2. Start Astral Party INT(Global) once from Steam, let game and data updates finish, then exit normally.
3. Extract the entire ZIP to a separate writable folder. Do not overwrite the game folder directly or run inside the ZIP.
4. Run `Install.cmd` from the extracted folder. An install window opens; check the game folder, then press Install. If it cannot find the game, choose the `Astral Party` folder Steam opens from Installed Files → Browse.
5. Start Astral Party from Steam. The first start may take a few minutes and require internet access. If the window freezes or shows Not Responding, keep it open and wait.

<details>
<summary>Requirements</summary>

- Windows x64, .NET Framework 4.8, Steam and an installed INT(Global) client. The game and the folder you extract the install ZIP to must both be on a local NTFS drive. The CN client is not supported.
- Install a Korean patch separately if needed. An existing patch is preserved.
- You can install it alongside other BepInEx mods; their files and settings are left as they are.

</details>

<details>
<summary>If you used 1.3.x or earlier</summary>

- If you use 1.3.x, close the game, remove it with the 1.3.x package's own `Uninstall.cmd` first, then install. The new version cannot be installed while 1.3.x is still present. The 1.3.x package is on the Releases page.
- If you use 1.2.x or earlier, uninstall with your previous package's `Uninstall.cmd` first, then install fresh. If removal fails, try `Force-Uninstall.cmd` from the 1.3.x package. If that still does not help, back up any data you want to keep, perform a clean installation of the game and try again.

</details>

<details>
<summary>Installed files and more</summary>

- The game folder receives `BetterAstralParty-Mod.cmd`, `AstralParty-Vanilla.cmd`, `BetterAstralParty.compatibility.json`, `BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll` and installation records. When the game runs, the mod adds `BepInEx/patchers/BetterAstralParty.Rescue.dll`.
- The Astral Party - BetterAstralParty or Astral Party - Mod entry added by earlier versions keeps working. Remove it in Steam if you no longer need it; `Uninstall.cmd` also removes it.
- A check box in the install window hides the BepInEx log window that appears when the game starts.
- If BepInEx files are missing and the game starts without mods, install again. The installer adds the missing files or names the ones to delete.

</details>

> [!TIP]
> To play without the mod, run `AstralParty-Vanilla.cmd` in the game folder and choose a number. `1` runs only that launch without BetterAstralParty; other BepInEx mods stay on. `2` starts the game without any mod, and Steam asks you to confirm its launch options. `3` is for a game that does not start: it undoes a BepInEx change made by BetterAstralParty. Close the game before switching and leave Astral Party's Steam launch options unchanged.

### Settings

Open Mod Settings with its button or F8 on the home screen, or from the in-match Esc menu. Hover a setting to read what it does, or search by name or description. Changes are saved automatically and kept through updates.

<details>
<summary>Battles</summary>

| Setting | Default | What it does |
| --- | --- | --- |
| Action Advice | ON | Recommends Attack/Let Go, Defend/Evade and card combinations from public information. Each can be turned off. |
| Defend/Evade Advice | ON | When you defend, the recommended button is highlighted. When you attack or spectate, a thumbs-up on the bottom panel marks the recommendation and a ribbon marks the defender's choice. The panel stays visible for up to 3 seconds after the choice is revealed. |
| Card Advice | Save Cards | Choose how cards are recommended separately for attacking and defending. Best Chance recommends the set with the best KO chance for you. Save Cards leaves cards out as long as the chance gets no more than 15 percentage points worse. Show Both shows the two together. |
| KO Dice Target | ON | Shows whether a KO or survival is possible and the dice faces needed on each side. A question mark appears when an effect is not counted. |
| Final Damage | ON | Shows the final damage from the server once both sides have chosen. |
| Battle Status | ON | Shows public hand counts, effects and counterattack state below HP in battle. Hover over an icon to see its description and how it changes the damage. |
| Counterattack Icon Animation / Sound | ON | Animates the counterattack icon and plays a sound when it appears. |
| Shiyu-Shiyu Shield Effect | ON | Shows the effect on a character whose shield is active. |
| Shiyu-Shiyu Shield Defend Lock | ON | Locks the Defend button and defense cards when you are the defender and have the shield. Click once to unlock them for that battle. |
| Air Bag Indicator | ON | In PvE, an airbag stands in front of a defender who has the Air Bag chip and at least 6 energy. |
| Air Bag Effect | ON | In PvE, plays a separate effect instead of the KO animation when the Air Bag chip prevents a KO, and shows 0 damage. |
| Fight PiP | ON | "PiP Mode" at the top left of the fight, or Esc, turns the fight into a small window, and clicking the window returns to full screen. You can also choose which view fights use at the start of each match, and the opacity of the window. |

</details>

<details>
<summary>Field and camera</summary>

| Setting | Default | What it does |
| --- | --- | --- |
| Player Indicators | ON | Shows player names, HP, public effects and counterattack icons. Click an effect icon for details. |
| Indicator Height | 100% | Moves the indicator's marker between the character's feet (0%) and its original position (100%). |
| Indicator Display | Hide When Far | Hides indicators when you zoom out past the Hide Distance (30% by default). |
| Opacity When Zoomed Out | 30% | Lowers the opacity of the game's indicators down to this value as you zoom out. |
| Always Show Indicator Details | ON | Always shows the ATK, DEF and bonus movement of monsters and players, which otherwise show only while you press and hold the field. |
| Monster Skill Cooldowns | ON | Clocks beside monster names show each skill's cooldown. Hover over a clock for that skill's description. |
| Move Direction Highlight | Arrows Only | Draws the move directions on top of the characters and trees that would hide them. |
| Mini Slime Opacity | 100% | Applies to the Mini Slimes made by Lulu's Potential. |
| Wheel Zoom and Free Camera | ON | Zoom the PvE field with the wheel and look around in Free Camera. Clicking a portrait in the player list moves the view to that player. |
| Zoom Sensitivity | 100% | How much each wheel step zooms in or out. |
| Max Zoom-Out | 100% | 100% shows the whole field and 0% stays at the default view. |
| WASD Speed | 100% | How fast WASD moves the Free Camera. |
| Pin Dice to Screen | ON | Rolled dice keep the default view's screen position and size while zoomed or in Free Camera. |

</details>

<details>
<summary>Hand and characters</summary>

| Setting | Default | What it does |
| --- | --- | --- |
| Group Hand | Default | Click to Expand groups your PvE hand on the field by function and expands the group you click. Drag cards to the play area above to play them. |
| Folded Card Opacity | 75% | Applies to the cards Group Hand folds. |
| Ping Details | ON | Click a card or chip ping bubble to see its image and description. |
| Name Style | Name | Shows characters by name or by title. |
| Role Labels | ON | Shows each character's role as classified in the game data. |
| Prep Screen Skill Info | ON | Hover a portrait to see public skills, cooldowns and Potential. |
| Player List Tab | ON | Shows the public hand count, role and skill cooldown in the field player list; each can be turned off. |
| BOT Marker | ON | Marks a disconnected player replaced by a bot with BOT and a disconnect icon. |

</details>

<details>
<summary>Quality of life and experimental</summary>

| Setting | Default | What it does |
| --- | --- | --- |
| Auto Thanks | ON | Automatically sends Thanks once when the game suggests it. Random Delay waits a random time within the Delay Range (0.8-3 s by default). |
| Skill Check Before Moving | OFF | In PvE, pressing Move while your active skill can still be used highlights the skill button. Press again to move. |
| Send All Likes | ON | Adds a button to the PvE results screen that likes every other player. |
| Received Likes | ON | On each card of the PvE results screen, stamps the characters of everyone who liked that player. |
| Pick & Buy All | ON | Adds Claim All Free and Pick & Buy to the Star Coin Store. |
| Copy Room ID & Password | ON | Adds copy buttons to the PvE room screen. |
| Remember Room Settings | ON | Saves the password, map, difficulty and other room settings in the mod's settings file, and fills them in on the next launch. |
| Lock Start After Inviting | ON | In PvE, if the pointer is over ‘Start’ or ‘Start Matchmaking’ when the window closes after an invite, clicks are blocked for up to 3 seconds. Moving the pointer off the button unlocks it immediately. |
| Remove Replay Save Limit | ON | Saves any number of replays and keeps copies in `%LOCALAPPDATA%\BetterAstralParty\Replays`. Deleting a replay in the game keeps its copy. Saved replays stay when this is off or the mod is removed, but new ones cannot be saved until there are fewer than the game allows. |
| Restore Replays | — | Restores all missing replays from the copies folder. The number shows how many replays were restored. Hover over “Some restored” or “Restore failed” to see the error code. Closing Mod Settings clears the result display. To permanently remove a copy, delete it from the copies folder. |
| Remove Blacklist Limit | ON | Lets you keep blacklisting players after the blacklist is full at 30. The extra players are kept on this PC in `%LOCALAPPDATA%\BetterAstralParty\Blacklist`. While this is off or the mod is removed, only the 30 players on the game server stay blacklisted. |
| Cancel Ping Mode on Alt+Tab | ON | Cancels ping mode if it is still on after Alt+Tab, without sending a ping. |
| Free Camera Rotation (BETA) | OFF | In Free Camera, hold the wheel button and drag to turn or tilt the view. |
| Old Version Replays (BETA) | OFF | Plays replays from another game version. They play by the current game's rules, so a replay may stop midway or show the wrong outcome. |

</details>

<details>
<summary>General</summary>

| Setting | Default | What it does |
| --- | --- | --- |
| Language | Auto | Auto follows the game menu language. |
| UI Scale | 100% | Applies to the mod's advice and battle-status panels. |
| Panel Opacity | 100% | Applies to the background of the mod's battle panels. |
| Lock Window to 16:9 | ON | Keeps a windowed game at 16:9 while you drag its edges. |
| Remember Window Size | ON | Restores your resized window on the next launch. |
| Limit FPS in Background | OFF | Limits the game's frame rate to 30 FPS while another window is active and restores it when you return. |
| Mute in Background | ON | Mutes the game when you switch to another window and restores the sound when you return. |
| Input Alert | Taskbar | In PvE, alerts you with a sound when the game needs your input or the match ends while you use another window. Can be changed to Windows notifications or turned off. |
| Bring Game to Front on Match | ON | Brings the game window to the front when a PvE match is found or the host starts the game. |
| Skip Startup Notice | ON | Keeps login notices from opening automatically. |
| Diagnostic Log | OFF | Records errors, performance and battle calculations in detail and keeps the five most recent logs. |
| Automatic Backup | ON | Saves a copy to `%LOCALAPPDATA%\BetterAstralParty\Settings` whenever settings change and restores it when the settings file is missing or empty. Use the files in this folder to move your settings to another PC as well. |
| Back Up Now / Load Backup |  | Saves a copy of your current settings. Press Load Backup twice to restore them. If either action fails, its row shows “Backup failed” or “Load failed”. Back up your settings before using Reset All Settings so you can restore them later. |
| Automatic Updates | Apply Automatically | Can be changed to Off, Check Only or Download Automatically, which waits for you to press Update. |
| Update Notification Popups | ON | A new version shows a short notice on the home screen; click it to see the release notes. |
| Update Channel | Release | Pre-release also receives newer Release versions. Private Beta needs a token. |

</details>

The custom frame rate is at the bottom of the game's own Display > Refresh Rate list. Type a number from 30 to 999, and the game is limited to it while V-Sync is off.

To move the Mod Settings button, press the move button at the lower right of the home screen, then drag the Mod Settings button.

### Updates

- Automatic updates are supported from 1.4.0 onward. A new version is downloaded and applied while the game runs and takes effect on the next launch.
- For manual updates, close the game and run `Install.cmd` from a newer complete package. Settings are kept.
- A new version that cannot be installed automatically is announced on every start until you install it. `Yes` or `Download Page` opens that version's release page. Close the game and install it with `Install.cmd` from the installation ZIP.
- Broken BepInEx: if a game update keeps BepInEx from starting, all mods are off, but BetterAstralParty still receives updates. When a newer BepInEx is needed, BetterAstralParty asks before replacing it.
- Safe mode: if the last start did not reach the home screen, a window asks before the game shows its first screen whether to start in safe mode. `Yes` turns mod features off and keeps only updates working; `No` tries again as usual. After safe mode applies a new version, the next start runs normally.

<details>
<summary>Channel switching and details</summary>

- After changing the update channel, you can switch to the latest version in that channel, even if it is lower than the installed one. Press the Update button, then `Start Switch`. Keep the game open until it finishes, then press `Exit and Switch`. The new version takes effect on the next launch.
- If an update hits an error, the reason and an error code (for example `BAP-UPD-DOWNLOAD-TIMEOUT`) are shown. Click the progress bar next to the Mod Settings button and press `Try Again`. When asking for help, include the error code and a diagnostics ZIP.
- If the game closes while a new version's files are being applied, automatic updates turn off. Press `Re-enable Updates` in Update Settings.
- With the shared loader OFF, starting from Steam runs no mods. `BetterAstralParty-Mod.cmd` in the game folder turns the loader on for that launch only, and Steam asks you to confirm its launch options.
- Automatic updates do not replace the installation/removal tools in previously downloaded packages; use the latest complete package.
- Automatic-update downloads and temporary working files are kept in `BetterAstralParty.Update/` inside the game folder.
- If the game itself cannot start with the mod, run `AstralParty-Vanilla.cmd` and choose `1` to start without BetterAstralParty. If it still cannot start, choose `3` to undo the BepInEx change and `2` to start without any mod. You can also create a diagnostics ZIP with `Create-Diagnostics.cmd` and install the latest complete package.

</details>

### Uninstall

Run `Uninstall.cmd` from the latest complete package; a removal window opens. Check how many files it removes, then press Uninstall. Mod files and settings are backed up under `%LOCALAPPDATA%/BetterAstralParty/Backups/v5` before removal, and only the newest backup is kept. Shared BepInEx files and loader settings, other mods and Korean patches are preserved. Settings, replay copies and the extra blacklisted players under `%LOCALAPPDATA%\BetterAstralParty` stay as well. Installations of 1.2.x or earlier must use their previous package's uninstaller.

> [!CAUTION]
> If normal removal fails, run `Force-Uninstall.cmd`. The force-uninstall window shows how many files it deletes, and Details shows the full list. Tick the box confirming that deleted files cannot be restored, then press Delete permanently; it deletes the BetterAstralParty files, settings and recovery backups for that installation without a backup. Shared loader files and other mods are preserved.

<details>
<summary>More about removal</summary>

- Removing a Steam library entry added by an earlier version needs Steam closed. Steam is not started again after removal; start it yourself when needed.
- If Steam or its account cannot be discovered, shortcut cleanup is skipped. Remove any remaining Astral Party - BetterAstralParty or Astral Party - Mod entry manually in Steam.
- If recovery is required, keep logs and backups and follow the displayed procedure.

</details>

### Troubleshooting and reports

- If the window freezes for a few minutes or shows Not Responding at the first start after installing or after a game client update, BepInEx is building files for the game. Keep it open and wait; closing it makes the next start build them again from the beginning.
- If `Install.cmd` refuses a version, it shows the version that blocks it and what to do: install that version or newer, or remove the mod with `Uninstall.cmd` and install again. Settings can be restored from the kept copy.
- Installation or launch errors: open logs with `Open-Logs.cmd`. For calculation issues, turn on Diagnostic Log in mod settings and reproduce the issue.
- Create a diagnostics ZIP with the package's `Create-Diagnostics.cmd` or F8 → General → Create Diagnostics ZIP. It is saved to the `BetterAstralParty-Diagnostics` folder on the Desktop.

When you [report a bug](https://github.com/TSM701/BetterAstralParty/issues), include the mod version, reproduction steps, screenshots and logs or the diagnostics ZIP. Review personal information and custom paths before sharing.

<details>
<summary>What the diagnostics ZIP contains</summary>

- Detailed text of recent installation, bootstrap and compatibility errors
- The full text of BepInEx `LogOutput.log` and Unity `Player.log` (beginning and newest part, with personal data and card/chat lines redacted)
- Mod runtime logs, why the mod was on or off for the last launch, the loader switch and the game build
- Windows Error Reporting and Application Error records for the game, and Unity crash-folder `error.log` text
- The startup stage record and safe-mode state, and the names and versions of other installed BepInEx plugins
- Process observations and stage for Steam-related installation and removal errors
- `recovery-inventory.json` with the presence, size and hashes of fixed mod files and recovery/backup markers when files are missing

Crash dumps are not included, only their size. Tokens, private paths, Steam IDs, the Windows username, Steam account names, and players' account IDs and nicknames from the game's log are redacted, and nothing is uploaded.

</details>

### Source and licenses

BetterAstralParty-owned code is provided under the [MIT license](LICENSE). See `THIRD-PARTY-NOTICES/` for third-party notices and corresponding-source information, and `docs/BUILD.md` in the public source for build instructions.

Forks and modified builds are welcome under the [MIT license](LICENSE). To avoid confusion with official releases, please state that yours is unofficial and use a different name. Official builds come only from [Download](https://github.com/TSM701/BetterAstralParty/releases), and in-game automatic updates accept only versions signed for this repository.
