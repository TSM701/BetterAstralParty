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

</div>

### 주요 기능

전투 계산, 필드 시점, 방 생성, 상점, 전적, 창 설정까지 다루며, 대부분의 기능은 게임 안 설정에서 따로 켜고 끌 수 있습니다.

| 상황 | 기능 |
| --- | --- |
| 전투 | 공격·방어·카드 추천, KO·생존 주사위 조건, 최종 피해, 전투 PIP, 슈슈 쉴드 방어 잠금 |
| 필드 | 휠 줌·자유 시점, 플레이어 인디케이터, 이동 방향 강조, 손패 묶기, 플레이어 목록 탭, BOT 표시 |
| 캐릭터 | 본명·이명 선택, 역할 표시, 준비 화면 스킬 설명 |
| 핑·채팅 | 핑 상세 보기, 감사합니다 자동 전송 |
| 매칭·방 | 매칭 시 게임 창 띄우기, 방 ID·비밀번호 복사, 방 설정 기억, 차단 목록 한도 해제 |
| 경기 후·전적 | 좋아요 일괄 전송, 받은 좋아요 표시, 리플레이 저장 한도 해제 |
| 상점 | 무료 일괄 수령, 골라서 일괄 구매 |
| 화면·소리 | 사용자 정의 프레임, 창 비율 16:9 고정, 창 크기 기억, 백그라운드 음소거, 입력 대기 알림 |
| 모드 관리 | 설정 검색, 설정 자동 보관, 자동 업데이트, 안전 모드 |

![전체 화면 전투를 작은 창으로 줄이고 끌어서 옮기는 전투 PIP](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/fight-pip.webp)

| 카드 추천 | 카드에 마우스를 올렸을 때의 KO 주사위 조건 |
| --- | --- |
| ![추천하는 공격 카드에 노란 테두리를 두르고 KO 확률이 0%에서 28%로 오르는 것을 보여 주는 카드 추천](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/card-advice.jpg) | ![공격 카드에 마우스를 올리자 KO에 필요한 양쪽 주사위 눈을 밝게 보여 주는 KO 주사위 조건](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/ko-dice-target.jpg) |

| 방어·회피 비교와 KO 주사위 조건 | 받은 좋아요 표시와 좋아요 일괄 전송 버튼 |
| --- | --- |
| ![몬스터가 방어할 때 방어와 회피의 KO 확률과 피해를 비교하는 패널](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/defend-dodge-panel.jpg) | ![결과 화면의 카드마다 찍힌 받은 좋아요 도장과 오른쪽의 좋아요 일괄 전송 버튼](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/received-likes.jpg) |

> [!NOTE]
> PvP 방·경기가 감지되면 모드 편의 기능이 일시 중지되고, PvP에서 나오면 저장된 설정대로 다시 작동합니다. 업데이트와 진단, 사용자 정의 프레임, 창 비율 고정과 창 크기 기억, 차단 목록 한도 해제는 PvP에서도 계속됩니다.

### 지원 환경

- Windows x64, .NET Framework 4.8, Steam, 설치된 INT(Global) 클라이언트가 필요합니다. 게임과 설치 ZIP을 푼 폴더는 모두 NTFS 로컬 드라이브에 있어야 합니다. CN 클라이언트는 지원하지 않습니다.
- 한국어 패치는 별도로 설치하세요. 기존에 설치한 패치는 유지합니다.
- 다른 모드나 기존 공용 로더와 구성·버전이 달라도 설치·실행·업데이트·제거를 막지 않으며 기존 파일과 설정은 보존합니다.

### 설치와 실행

> [!IMPORTANT]
> 1.3.x 사용자는 게임을 종료하고 1.3.x 패키지의 `Uninstall.cmd`로 먼저 제거한 다음 설치하세요. 1.3.x 설치는 더 이상 바로 이어받지 않으며, 1.3.x가 남아 있으면 설치는 아무것도 바꾸지 않고 멈춥니다. 1.3.x 패키지는 Releases 페이지에 있습니다. 1.3.x는 자동 업데이트되지 않고 게임 안에 `수동 다운로드 필요`로 표시됩니다.

> [!WARNING]
> 1.2.x 이하 사용자는 사용하던 패키지의 `Uninstall.cmd`로 먼저 제거한 뒤 새로 설치하세요. 제거에 실패하면 1.3.x 패키지의 `Force-Uninstall.cmd`를 시도하고, 그래도 해결되지 않으면 보관할 데이터를 백업한 뒤 게임을 클린 설치하고 다시 시도해주세요.

1. [다운로드](https://github.com/TSM701/BetterAstralParty/releases)에서 `BetterAstralParty-<버전>-install.zip`을 받으세요. 초록색 Code 버튼의 Download ZIP으로 받는 `BetterAstralParty-main.zip`과 소스 ZIP은 설치용이 아닙니다.
2. Steam에서 Astral Party INT(Global)를 한 번 실행해 업데이트와 데이터 다운로드를 마친 뒤 정상 종료하세요.
3. 쓰기 가능한 별도 폴더에 ZIP 전체를 압축 해제하세요. 게임 폴더에 직접 덮어쓰거나 ZIP 안에서 실행하지 마세요.
4. 압축을 푼 폴더의 `Install.cmd`를 실행하면 설치 창이 열립니다. 게임 폴더를 확인한 뒤 설치를 누르세요. 게임 폴더를 찾지 못하면 Steam의 설치된 파일 → 찾아보기로 연 `Astral Party` 폴더를 고르세요.
5. Steam에서 Astral Party를 실행하세요. 첫 실행은 로더 초기화와 파일 다운로드로 몇 분 걸리고 인터넷 연결이 필요할 수 있습니다. 그동안 창이 멈추거나 ‘응답 없음’이 떠도 닫지 말고 기다려 주세요.

> [!TIP]
> 모드 없이 실행하려면 게임 폴더의 `AstralParty-Vanilla.cmd`를 실행하고 번호를 고르세요. `1`은 그 실행에서만 BetterAstralParty를 끄고 다른 BepInEx 모드는 그대로 켭니다. `2`는 모든 모드를 끄고 순정으로 실행하며, Steam이 실행 옵션 확인 창을 띄웁니다. `3`은 게임이 켜지지 않을 때 BetterAstralParty가 바꾼 BepInEx를 되돌립니다. 전환 전 게임을 종료하고 Steam의 실행 옵션은 바꾸지 마세요.

<details>
<summary>설치되는 파일과 추가 안내</summary>

- 설치 도구는 패키지의 `artifacts/BetterAstralParty-Setup.exe`이며 게임 폴더에 복사되지 않습니다. 게임 폴더에는 `BetterAstralParty-Mod.cmd`, `AstralParty-Vanilla.cmd`, `BetterAstralParty.compatibility.json`, `BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll`과 설치 기록만 남습니다. 게임을 켜면 모드가 `BepInEx/patchers/BetterAstralParty.Rescue.dll`을 더합니다.
- 설치는 Steam 외부 게임을 추가하지 않으므로 Steam을 종료하지 않아도 됩니다.
- 이전 버전이 추가한 Steam 외부 게임 Astral Party - BetterAstralParty 또는 Astral Party - Mod는 계속 쓸 수 있습니다. 필요 없으면 Steam에서 직접 지워도 되고, `Uninstall.cmd`로 제거할 때도 함께 정리됩니다.
- 게임을 켤 때 뜨는 BepInEx 로그 창은 설치 창의 확인란으로 끌 수 있습니다. BepInEx를 새로 설치할 때는 기본으로 꺼 두고, 이미 있던 설정은 고를 때만 바꿉니다.
- 게임이나 Steam을 종료해야 하면 설치 창이 안내합니다. 직접 종료한 뒤 다시 확인을 누르거나 취소할 수 있으며, 설치 도구가 프로세스를 강제로 종료하지는 않습니다.
- `Install.cmd`나 `Uninstall.cmd`에 `-CheckOnly`, `-WhatIf` 같은 인자를 주면 창 대신 콘솔에서 진행합니다.
- 새 공용 로더는 ON으로 설치됩니다.
- 이미 있던 BepInEx가 일부 지워져 게임이 모드 없이 시작되는 상태면, 빠진 BepInEx 파일을 채우고 남은 설정은 유지합니다. 남은 파일이 다른 버전이면 BepInEx는 그대로 두고 BetterAstralParty만 설치한 뒤, 지우고 다시 설치할 파일을 안내합니다.

</details>

### 설정

홈 화면의 모드 설정 버튼이나 F8, 또는 경기 중 Esc 메뉴의 모드 설정 버튼으로 엽니다. 바꾼 설정은 자동으로 저장되고 업데이트해도 유지됩니다. 설정에 마우스를 올리면 설명이 나오고, 목록 위 검색창에 단어를 입력하면 이름·위치·설명에 그 단어가 들어간 설정을 찾아 줍니다. 홈 화면 오른쪽 아래의 이동 버튼으로 게임의 배경 조정 모드에 들어가면 모드 설정 버튼도 끌어서 옮길 수 있습니다. 아래는 처음 설치했을 때의 기본값입니다.

<details>
<summary>모드 기능 탭</summary>

전투 추천
- 행동 추천: 기본 ON. 공개 정보를 바탕으로 공격·놓아주기, 방어·회피, 카드 조합을 추천하며 각각 끌 수 있습니다. 공격·놓아주기는 손패 카드까지 계산해 추천합니다. 카드로 KO 확률이 달라지면 공격 버튼에 마우스를 올렸을 때 카드를 쓰지 않을 때와 쓸 때의 확률을 함께 보여 줍니다. 방어·회피는 두 버튼 위에 KO당할 확률을 보여 주고, 살 확률이 더 높은 쪽에 노란 테두리를 두릅니다. 버튼에 마우스를 올리면 피해도 보여 줍니다. 카드는 추천하는 조합에 노란 테두리를 두르고, 손패 위에 지금과 그 조합을 냈을 때의 KO 확률을 보여 줍니다. 추천 방식은 공격할 때와 방어할 때를 따로 고릅니다. 확률 우선은 KO 확률이 가장 유리한 조합을 추천하고, 기본값인 카드 아끼기는 그 조합에서 확률이 15%p 넘게 나빠지지 않는 만큼 카드를 덜어 냅니다. 둘 다 표시는 두 조합을 함께 보여 주며, 아낄 수 있는 카드에는 점선 테두리를 두릅니다. 카드 아끼기가 아니면, 공격으로 KO를 낼 수 없을 때 피해가 가장 큰 조합에 흰 테두리를 두르고 평균 피해를 보여 줍니다. 추천하지 않은 카드를 위로 끌어 올리면 그 카드를 냈을 때 이어지는 조합과 KO 확률이나 피해를 미리 보여 줍니다. 선택을 대신 누르지는 않습니다. 다른 플레이어나 몬스터가 방어할 때는 방어와 회피 각각의 KO 확률과 피해를 화면 아래에 보여 줍니다. 슈팅 스타 칩이 있으면 놓아줄 때 몬스터에게 주는 피해와 얻는 스타라이트도 놓아주기 버튼에 표시합니다.
- KO 주사위 조건: 기본 ON. 화면 위쪽 가운데에 KO나 생존이 가능한지 표시하고, 필요한 양쪽 주사위 눈을 밝게 보여 줍니다. 기본 설정에서는 카드 보너스가 가장 불리하게 나와도 결과가 확정되는 조건을 먼저 보여 주고, 그런 조건이 없으면 카드 보너스도 잘 나와야 하는 조건을 "KO 가능?"이나 "생존 가능?"으로 보여 줍니다. 표시할 조건을 최선으로 바꾸면 항상 그 조건을 보여 줍니다. 계산에 넣지 못한 효과가 있으면 따로 물음표가 붙고, 마우스를 올리면 어떤 효과인지 알려 줍니다.
- 최종 피해: 기본 ON. 양쪽이 선택을 마치고 주사위 연출이 시작되면 서버가 정한 피해량을 보여 줍니다.

전투 표시
- 전투 상태: 기본 ON. 전투 HP 아래에 공개 손패 장수, 효과, 반격 상태를 표시합니다. 이번 공격의 피해를 바꾸는 효과를 맨 앞에 보여 주고, 모드 계산에 넣지 않은 효과에는 물음표를 붙입니다. 효과 아이콘에 마우스를 올리면 설명과 함께 이번 공격의 피해가 얼마나 바뀌는지 나옵니다.
- 슈슈 쉴드 효과: 기본 ON. 전투 중인 캐릭터에게 쉴드가 활성화되어 있으면 효과를 표시합니다.
- 슈슈 쉴드 방어 잠금: 기본 ON. 쉴드가 있는 내가 방어할 때 방어 버튼과 방어 카드를 잠급니다. 잠긴 버튼이나 카드를 한 번 누르면 그 전투만 풀립니다.
- 에어백 준비 표시: 기본 ON. PvE 전투에서 에어백 칩이 있고 에너지가 6 이상인 방어자 앞에 에어백을 세워 둡니다.
- 에어백 발동 연출: 기본 ON. PvE 전투에서 에어백 칩이 KO를 막으면, 쓰러지는 KO 연출 대신 에어백이 공격을 받아내고 캐릭터가 하얗게 빛나며 버티는 연출을 보여 주고 피해를 0으로 표시합니다.
- 반격 아이콘 애니메이션·소리: 각각 기본 ON. 애니메이션을 끄면 움직이지 않는 아이콘으로 표시합니다.
- 전투 PIP: 기본 ON. 전투를 작은 창으로 띄워 필드를 함께 볼 수 있습니다. 전투 화면 왼쪽 위의 "PIP 모드"나 Esc를 누르면 작은 창이 되고, 작은 창을 누르면 전체 화면으로 돌아갑니다. 창은 끌어서 옮기고 모서리를 끌어 크기를 바꿉니다. 경기를 시작할 때의 화면은 관전 전투 시작 화면과 내 전투 시작 화면에서 따로 고르며 기본은 둘 다 전체 화면입니다. 작은 창의 불투명도는 PIP 불투명도에서 20~100%로 정합니다.

필드 표시
- 플레이어 인디케이터: 기본 ON. 필드의 플레이어 옆에 이름, HP, 공개 효과, 반격 아이콘을 표시합니다. 효과 아이콘을 짧게 누르면 게임의 설명이 열립니다.
- 인디케이터 높이: 기본 100%. 플레이어 인디케이터의 점을 캐릭터 발밑(0%)과 원래 위치(100%) 사이에서 옮깁니다.
- 인디케이터 표시 방식: 처음에는 멀면 숨기기이며, 숨김 거리(기본 30%)보다 멀리 줌 아웃하면 인디케이터를 숨깁니다. 기본을 고르면 숨기지 않습니다.
- 줌 아웃 시 불투명도: 기본 ON, 30%. 줌 아웃할수록 게임 인디케이터의 불투명도를 이 값까지 낮춥니다. 낮아지기 시작하는 거리는 적용 거리(기본 0%)로 정합니다.
- 인디케이터 상세 정보 항상 표시: 기본 ON. 몬스터와 플레이어의 공격력·방어력을 항상 표시합니다. 끄면 필드를 길게 누를 때만 표시합니다.
- 이동 방향 강조: 기본 화살표만. 캐릭터, 몬스터, 나무에 가려지던 이동 방향을 맨 위에 다시 그립니다. 원까지 함께 그리거나 끌 수 있습니다.
- 미니 슬라임 불투명도: 기본 100%, 20~100%. 루루의 잠재 능력으로 칸 위에 생기는 미니 슬라임에 적용합니다.

카메라
- 휠 줌·자유 시점: 기본 ON. PvE 필드를 휠로 확대·축소하고 자유 시점으로 둘러봅니다. 턴이 바뀌어도 시점이 유지되며, 턴 바의 자유 시점 카메라 종료 버튼으로 기본 시점에 돌아갑니다. 플레이어 목록에서 얼굴을 누르면 그 플레이어로 시점이 옮겨지고, 이름이나 칩 부분을 누르면 상세 정보만 열립니다.
- 줌 감도: 기본 100%, 10~300%. 휠 한 칸에 확대·축소되는 양입니다.
- 최대 줌 아웃: 기본 100%, 0~100%. 100%에서는 필드 전체가 보이고, 0%에서는 기본 시점보다 멀어지지 않습니다.
- WASD 속도: 기본 100%, 10~300%. WASD로 자유 시점을 움직이는 속도입니다.
- 주사위 화면 고정: 기본 ON. 줌이나 자유 시점에서도 굴린 주사위를 기본 시점과 같은 화면 위치와 크기로 보여 줍니다.

손패·카드
- 손패 묶기: 처음에는 기본이며, 게임 기본 배치로 보여 줍니다. 클릭 펼치기를 고르면 PvE 필드의 내 손패를 기능별로 묶고, 묶음을 누르면 가로로 펼칩니다. 카드는 위쪽 제출 영역으로 끌어서 냅니다.
- 접힌 카드 불투명도: 기본 75%, 0~100%. 손패 묶기로 접혀 있는 카드에 적용합니다.
- 핑 상세 보기: 기본 ON. 카드·칩 핑 말풍선을 누르면 그림과 설명을 보여 줍니다.
- 카드 대상 선택의 확인·취소 버튼은 항상 카드보다 앞에 표시됩니다.

캐릭터
- 이름 표기: 기본은 본명이며 이명으로 바꿀 수 있습니다. 본명을 고르면 업적이나 아이템처럼 이명이 들어간 게임 문장도 본명으로 바뀝니다.
- 역할 표시·준비 화면 스킬 설명: 각각 기본 ON. 역할은 모드가 정한 것이 아니라 게임 데이터의 캐릭터 분류를 그대로 보여줍니다. 준비 화면의 초상화에 마우스를 올리면 공개 스킬, 쿨타임, 잠재 능력이 나옵니다.
- 플레이어 목록 탭: 기본 ON. 필드 왼쪽 플레이어 목록에 공개 손패 장수, 역할, 스킬 쿨타임을 표시하며 각각 끌 수 있습니다. 쿨타임은 남은 턴/전체 턴이고, 0이면 액티브 스킬을 바로 쓸 수 있습니다. 다른 플레이어의 쿨타임은 게임의 정보 창처럼 게임 서버에서 받아 옵니다.
- BOT 표시: 기본 ON. 연결이 끊겨 봇이 대신하는 플레이어의 닉네임 옆에 BOT을, 바 오른쪽에 연결 끊김 아이콘을 표시합니다. 처음부터 봇인 플레이어는 표시하지 않습니다.

편의 기능
- 감사합니다 자동 전송: 기본 ON. 게임이 감사합니다를 추천하면 추천 한 건당 한 번 자동으로 보냅니다. 무작위 지연(기본 ON)을 켜 두면 추천이 뜬 뒤 지연 범위(기본 0.8~3초) 안에서 무작위로 늦춰 보냅니다. PvP·관전·재생에서는 보내지 않습니다.
- 이동 전 스킬 확인: 기본 OFF. PvE에서 내 턴에 액티브 스킬을 쓸 수 있는데 이동을 누르면, 이동하지 않고 스킬 버튼을 강조합니다. 한 번 더 누르면 이동합니다. 한 턴에 한 번만 알려 줍니다.
- 좋아요 일괄 전송: 기본 ON. PvE 결과 화면의 확인 버튼 위에 좋아요 버튼을 추가합니다. 누르면 아직 좋아요를 보내지 않은 다른 플레이어 모두에게 보냅니다. 자동으로 보내지는 않습니다.
- 받은 좋아요 표시: 기본 ON. PvE 결과 화면의 각 카드에 좋아요를 보낸 사람의 캐릭터를 도장으로 찍습니다. 내가 이모티콘을 차단한 플레이어의 좋아요는 게임이 받지 않아 세지 못하며, 그 플레이어의 카드에 "보낸 좋아요 미표시"를 붙입니다.
- 골라서 일괄 구매: 기본 ON. 스타 코인 상점에 무료 일괄 수령과 골라서 구매 버튼을 추가합니다. 골라서 구매에서는 상품을 하나씩 고르거나 무료·배지·50% 이상 할인·전부 버튼으로 한꺼번에 고르고, 합계를 확인한 뒤 고른 상품만 삽니다. 켜 둔 버튼은 다음에 열 때도 적용되고, 구매는 중간에 중지할 수 있습니다.
- 방 ID·비밀번호 복사: 기본 ON. PvE 방 대기 화면에 방 ID와 비밀번호를 복사하는 버튼을 추가합니다.
- 방 설정 기억: 기본 ON. 방을 만들 때 고른 비밀번호, 맵, 생각 시간, 게임 속도, 난이도, 방 태그를 모드 설정 파일에 저장해, 게임을 다시 켜도 방 생성 화면에 그대로 채웁니다.
- 리플레이 저장 한도 해제: 기본 ON. 전적의 리플레이를 개수 제한 없이 저장하고, 사본을 `%LOCALAPPDATA%\BetterAstralParty\Replays`에 따로 둡니다. 로그인 화면의 캐시 정리로 지워진 리플레이는 다음 실행 때 사본에서 되살립니다. 게임에서 리플레이를 하나 지우면 그 사본도 지웁니다. 끄거나 모드를 제거해도 저장한 리플레이와 사본은 남지만, 게임 기본 개수보다 많으면 그보다 적어질 때까지 새로 저장할 수 없습니다.
- 차단 목록 한도 해제: 기본 ON. 차단 목록이 게임 한도인 30명으로 가득 차도 계속 차단할 수 있습니다. 추가로 차단한 사람은 게임 서버가 아니라 이 PC의 `%LOCALAPPDATA%\BetterAstralParty\Blacklist`에 계정별로 저장하므로, 모드를 제거했다가 다시 설치해도 이어집니다. 끄거나 모드를 제거한 동안에는 게임 서버에 저장된 30명만 차단됩니다.
- Alt+Tab 핑 모드 해제: 기본 ON. Alt+Tab 뒤에 남아 있는 핑 선택 모드를 핑을 보내지 않고 해제합니다.
- 홈 화면에서 Esc를 누르면 게임의 종료 확인 창이 열립니다.

실험 기능 (BETA)
- 자유 시점 회전: 기본 OFF. 자유 시점에서 휠 버튼을 누른 채 끌면 시점을 좌우로 돌리거나 위아래로 기울입니다. 턴 바의 '회전 시점 초기화'를 누르거나 자유 시점을 나가면 원래 각도로 돌아갑니다.
- 구버전 리플레이 재생: 기본 OFF. 게임 버전이 달라 재생할 수 없던 리플레이를 재생합니다. 지금 게임의 규칙으로 재생하므로 도중에 멈추거나 화면이 틀릴 수 있습니다.

</details>

<details>
<summary>일반 설정 탭</summary>

언어
- 언어: 자동·한국어·English 중 선택하며 기본은 자동입니다. 자동은 게임 메뉴 언어를 따릅니다.

화면
- 표시 크기: 기본 100%, 75~150%. 모드의 추천과 전투 상태 패널에만 적용합니다.
- 배경 불투명도: 기본 100%, 0~100%. 모드 전투 패널의 바탕에만 적용합니다.
- 창 비율 16:9 고정: 기본 ON. 창모드에서 창 테두리를 끌어도 16:9 비율을 유지합니다. 다른 비율의 창에서는 게임이 화면 가장자리를 잘라 냅니다.
- 창 크기 기억: 기본 ON. 끌어서 바꾼 창 크기를 다음 실행 때 되살립니다. 게임 설정에서 해상도나 화면 모드를 바꾸면 그 크기를 따릅니다.

알림·소리
- 백그라운드 음소거: 기본 ON. 다른 창으로 전환하면 게임 소리를 끄고, 돌아오면 다시 켭니다.
- 입력 대기 알림: 작업 표시줄·Windows 알림·OFF 중 선택하며 기본은 작업 표시줄입니다. 다른 창을 보는 동안 게임이 내 입력을 기다리면 알리고, 알림음(기본 ON)을 한 번 냅니다. 전체 화면 앱을 쓰는 동안에는 Windows가 알림을 숨겨 알림음만 들립니다.
- 매칭 시 게임 창 띄우기: 기본 ON. PvE 매칭이 성사되거나 방장이 게임을 시작하면 게임 창을 한 번 앞으로 올립니다. 다른 앱이 전체 화면이면 알림음만 냅니다.
- 시작 공지 끄기: 기본 ON. 로그인 공지가 자동으로 열리지 않게 합니다.

진단
- 진단 로그: 기본 OFF. 오류, 성능, 전투 계산을 자세히 기록하고 최근 다섯 개의 로그를 보관합니다.
- 진단 ZIP 만들기: 버그를 제보할 때 첨부할 ZIP을 만듭니다.
- 버그 제보 및 기능 요청: GitHub 이슈 페이지를 브라우저로 엽니다.

설정 보관
- 자동 보관: 기본 ON. 설정을 바꿀 때마다 사본을 `%LOCALAPPDATA%\BetterAstralParty\Settings`에 저장합니다. 모드를 다시 설치하는 등으로 설정 파일이 없거나 비어 있을 때만 다음 실행에서 되살리고, 이미 있는 설정은 덮어쓰지 않습니다. 다른 PC로 설정을 옮길 때도 이 폴더의 파일을 씁니다.
- 지금 보관·보관본 불러오기: 원하는 때의 설정을 따로 남기고, 두 번 눌러 그 설정으로 되돌립니다. 자동 보관은 이 보관본을 덮어쓰지 않습니다.
- 모든 설정 초기화: 두 번 누르면 모든 설정을 처음 설치한 상태로 되돌립니다. 지금 보관을 먼저 눌러 두면 보관본 불러오기로 복구할 수 있습니다.

업데이트
- 업데이트: 업데이트 확인, 받기, 적용, 취소, 채널 전환 승인 가운데 지금 할 수 있는 작업을 보여 주는 버튼입니다.
- 자동 업데이트: 끄기·확인만·자동 받기·자동 적용 중 선택하며 기본은 자동 적용입니다. 자동 받기는 받아 두기만 하고, 업데이트 버튼을 눌러야 적용합니다.
- 업데이트 알림 팝업: 기본 ON. 새 버전이 나오면 홈 화면에 잠깐 알림을 띄우고, 누르면 변경 내역이 열립니다. 끄면 모드 설정 버튼에만 표시하고, 자동으로 설치할 수 없는 버전만 Windows 경고창으로 한 번 알립니다.
- 다운로드 페이지: 선택한 채널의 GitHub 릴리즈 목록을 엽니다.
- 업데이트 채널: 릴리즈·프리 릴리즈·비공개 베타 중 선택하며 기본은 릴리즈입니다. 프리 릴리즈는 더 새로운 릴리즈 버전도 함께 받습니다. 비공개 베타는 토큰 인증이 필요합니다.

</details>

사용자 정의 프레임은 모드 설정이 아니라 게임 설정의 화면 설정 > 주사율 목록 맨 아래에 있습니다. 누른 뒤 30~999 사이 숫자를 입력하면 V-Sync가 꺼져 있는 동안 게임 프레임을 그 숫자로 제한합니다. 게임이 저장한 선택은 바꾸지 않으므로, 모드를 제거하면 게임은 목록에서 고른 프레임으로 시작합니다.

### 업데이트

- 자동 업데이트는 1.4.0 설치부터 지원합니다. 자동 업데이트를 자동 적용으로 두면 검증된 업데이트를 게임 실행 중에 적용하고 다음 실행부터 새 버전을 사용합니다. 게임을 종료할 필요가 없고 별도 창도 열리지 않습니다.
- 수동 업데이트는 게임을 종료한 뒤 상위 버전 전체 패키지의 `Install.cmd`를 실행하세요. 설정은 유지합니다.
- 자동으로 설치할 수 없는 새 버전이 나오면 설치할 때까지 실행마다 알려 줍니다. 처음 알리는 실행과 안전 모드에서는 Windows 경고창으로, 그 밖에는 홈 화면의 창으로 알립니다. `예`나 `다운로드 페이지`를 누르면 그 버전의 릴리즈 페이지가 열리니, 게임을 닫고 설치 ZIP의 `Install.cmd`로 설치하세요.
- BepInEx 고장: 게임 업데이트로 BepInEx가 시작되지 않아 모드가 모두 꺼져도 BetterAstralParty는 업데이트를 받습니다. 새 BepInEx가 필요하면 바꿀지 먼저 묻고, `아니요`를 누르면 아무것도 바꾸지 않습니다.
- 안전 모드: 지난번 실행이 홈 화면까지 가지 못했으면 게임 화면이 나오기 전에 안전 모드로 실행할지 묻습니다. `예`를 누르면 모드 기능을 끄고 업데이트만 동작하고, `아니요`를 누르면 평소처럼 다시 시도합니다. 안전 모드에서 새 버전을 적용하면 확인 창으로 알려 주고, 다음 실행부터 원래대로 동작합니다.

<details>
<summary>채널 전환과 세부 동작</summary>

- 릴리즈와 프리 릴리즈는 공개 저장소에서 로그인 없이 확인하며, 공개 채널에서는 1.4.0 이상만 자동 업데이트 대상으로 선택합니다. 지원 버전이 없으면 현재 설치를 유지합니다.
- 채널 전환은 선택한 채널의 지원되는 최신 릴리즈를 확인합니다. 설치된 버전보다 낮아도 전환할 수 있습니다. 업데이트 버튼을 누르면 대상 버전을 보여주고, `전환 시작`을 눌러야 받기 시작합니다. 받기와 적용은 게임 안에서 진행되니 끝날 때까지 게임을 끄지 마세요. 끝나면 `종료 및 전환` 버튼이 켜지고, 누르면 게임이 종료되며 다음 실행부터 새 버전을 사용합니다. 같은 버전만 있으면 `채널 전환 대기`로 표시합니다. 업데이트 채널을 다시 바꾸면 승인이 취소됩니다. 같은 채널의 일반 업데이트는 버전 역행을 허용하지 않습니다.
- 업데이트나 채널 전환을 받고 적용하는 동안 홈 화면의 모드 설정 버튼 아래에 진행 캡슐이 나타납니다(버튼을 화면 아래쪽으로 옮겼으면 버튼 위에 나타납니다). 받은 용량에 따라 채워지는 막대와 오른쪽 둥근 버튼의 상태 아이콘(받는 중, 완료, 오류)을 보여주고, 누르면 진행 창이 다시 열립니다. 진행 창에는 같은 막대와 퍼센트, 받은 용량이 표시됩니다.
- 업데이트 중 오류가 나면 캡슐에 "오류"와 함께 이유와 오류 코드(예: `BAP-UPD-DOWNLOAD-TIMEOUT`)가 표시되고, 진행 창에서 할 일 안내와 `다시 시도` 버튼을 볼 수 있습니다. 문의할 때는 오류 코드와 진단 ZIP을 함께 보내 주세요.
- 받는 도중 게임을 끄거나 인터넷 연결 문제로 받지 못해도 자동 업데이트는 꺼지지 않고 다음 실행 때 다시 받습니다. 파일을 바꾸는 적용 도중에 끊긴 경우에만 자동 업데이트가 꺼지고, 업데이트 설정에서 `다시 사용`을 눌러야 합니다.
- 같은 공개 버전이 프리 릴리즈↔릴리즈로 바뀌어도 설치된 파일과 저장한 채널은 그대로 둡니다.
- 수동 업데이트는 버전 역행과 같은 버전의 다른 파일 덮어쓰기를 차단합니다.
- 공용 로더가 OFF면 Steam에서 실행해도 모드가 켜지지 않습니다. 게임 폴더의 `BetterAstralParty-Mod.cmd`로 실행하면 그 실행에서만 로더를 켜고, Steam이 실행 옵션 확인 창을 띄웁니다. 로더 설정 파일은 바꾸지 않습니다.
- 이전에 받은 패키지의 설치·제거 도구는 자동 업데이트로 바뀌지 않으므로 최신 전체 패키지를 사용하세요.
- 자동 업데이트 파일과 임시 작업 파일은 게임 폴더의 `BetterAstralParty.Update/`에 모입니다. 제거 후 다시 설치할 때 남기는 이전 업데이트 기록은 그 안의 `history/`에 보관합니다.
- 게임 핫픽스로 파일 해시나 카탈로그가 달라진 것만으로 설치·실행을 막지 않습니다. 실제로 맞지 않는 선택 기능만 중단합니다.
- 안전 모드로 실행한 다음 실행에서도 다시 묻습니다. 새 BetterAstralParty 버전이나 바뀐 게임 빌드에서는 묻지 않고 평소처럼 시작합니다. 안전 모드에서 새 버전을 자동으로 적용할 수 없으면(자동 적용이 꺼져 있거나 자동 업데이트가 꺼진 상태) 확인 창이 설치 ZIP으로 설치하라고 안내합니다.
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
- 완전 제거 후에는 전체 패키지의 `Install.cmd`로 재설치할 수 있습니다. 복구 안내가 나오면 로그와 백업을 보관하고 표시된 절차를 따르세요.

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

충돌 덤프는 크기만 기록합니다. 토큰·개인 경로·Steam ID·Windows 사용자 이름·Steam 계정 이름, 게임 로그에 적힌 경기 참가자의 계정 ID와 닉네임을 가리고 아무것도 업로드하지 않으며, 용량 제한이나 누락 사유는 ZIP의 `summary.json`에 기록합니다.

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

</div>

### Features

It covers battle calculations, the field view, rooms, the store, match records and the game window, and most features can be turned on or off separately in the game.

| When | What |
| --- | --- |
| Battles | Attack, defense and card advice, KO/survival dice targets, Final Damage, Fight PiP, Shiyu-Shiyu Shield Defend Lock |
| Field | Wheel Zoom and Free Camera, Player Indicators, Move Direction Highlight, Group Hand, Player List Tab, BOT Marker |
| Characters | Name or Title, Role Labels, Prep Screen Skill Info |
| Pings and chat | Ping Details, Auto Thanks |
| Matchmaking and rooms | Bring Game to Front on Match, Copy Room ID & Password, Remember Room Settings, Remove Blacklist Limit |
| After a match | Send All Likes, Received Likes, Remove Replay Save Limit |
| Store | Claim All Free, Pick & Buy All |
| Display and sound | Custom frame rate, Lock Window to 16:9, Remember Window Size, Mute in Background, Input Alert |
| Mod upkeep | Settings search, Automatic Backup of settings, Automatic Updates, safe mode |

![Fight PiP turning a full-screen fight into a small window and moving it by dragging](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/fight-pip.webp)

| Card Advice | KO Dice Target while hovering a card |
| --- | --- |
| ![Card Advice with a yellow outline around the recommended attack card and the KO chance rising from 0% to 28%](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/card-advice.jpg) | ![KO Dice Target lighting up the dice faces both sides need for a KO while an attack card is hovered](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/ko-dice-target.jpg) |

| Defend and Evade compared, with the KO dice target | Received Likes and the Send All Likes button |
| --- | --- |
| ![A panel comparing the KO chance and damage of Defend and Evade while a monster defends](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/defend-dodge-panel.jpg) | ![Received like stamps on each card of the results screen, with the Send All Likes button on the right](https://raw.githubusercontent.com/TSM701/BetterAstralParty/main/.github/assets/received-likes.jpg) |

The screenshots show the game in Korean. The mod's own text is also available in English.

> [!NOTE]
> When a PvP room or match is detected, mod features pause and resume with your saved settings after leaving PvP. Updates, diagnostics, the custom frame rate, Lock Window to 16:9, Remember Window Size and Remove Blacklist Limit continue during PvP.

### Requirements

- Windows x64, .NET Framework 4.8, Steam and an installed INT(Global) client. The game and the folder you extract the install ZIP to must both be on a local NTFS drive. The CN client is not supported.
- Install a Korean patch separately if needed. An existing patch is preserved.
- Differences from other mods or an existing shared loader do not block installation, launch, updates or removal; existing files and settings are preserved.

### Install and play

> [!IMPORTANT]
> If you use 1.3.x, close the game, remove it with the 1.3.x package's own `Uninstall.cmd` first, then install. A 1.3.x installation can no longer be upgraded; while one is present, installation stops without changing anything. The 1.3.x package is on the Releases page. 1.3.x does not update automatically; the game reports that a manual download is required.

> [!WARNING]
> If you use 1.2.x or earlier, uninstall with your previous package's `Uninstall.cmd` first, then install fresh. If removal fails, try `Force-Uninstall.cmd` from the 1.3.x package. If that still does not help, back up any data you want to keep, perform a clean installation of the game and try again.

1. Download `BetterAstralParty-<version>-install.zip` from [Download](https://github.com/TSM701/BetterAstralParty/releases). `BetterAstralParty-main.zip` from the green Code button's Download ZIP and the source ZIPs are not installation packages.
2. Start Astral Party INT(Global) once from Steam, let game and data updates finish, then exit normally.
3. Extract the entire ZIP to a separate writable folder. Do not overwrite the game folder directly or run inside the ZIP.
4. Run `Install.cmd` from the extracted folder. An install window opens; check the game folder, then press Install. If it cannot find the game, choose the `Astral Party` folder Steam opens from Installed Files → Browse.
5. Start Astral Party from Steam. First-time loader initialization and file downloads may take a few minutes and require internet access. If the window freezes or shows Not Responding meanwhile, keep it open and wait.

> [!TIP]
> To play without the mod, run `AstralParty-Vanilla.cmd` in the game folder and choose a number. `1` runs only that launch without BetterAstralParty; other BepInEx mods stay on. `2` starts the game without any mod, and Steam asks you to confirm its launch options. `3` is for a game that does not start: it undoes a BepInEx change made by BetterAstralParty. Close the game before switching and leave Astral Party's Steam launch options unchanged.

<details>
<summary>Installed files and more</summary>

- The installer is `artifacts/BetterAstralParty-Setup.exe` inside the package and is not copied into the game folder. The game folder only receives `BetterAstralParty-Mod.cmd`, `AstralParty-Vanilla.cmd`, `BetterAstralParty.compatibility.json`, `BepInEx/plugins/BetterAstralParty/BetterAstralParty.dll` and installation records. When the game runs, the mod adds `BepInEx/patchers/BetterAstralParty.Rescue.dll`.
- Installation adds no Steam library entry, so Steam does not need to be closed.
- The Astral Party - BetterAstralParty or Astral Party - Mod entry added by earlier versions keeps working. Remove it in Steam if you no longer need it; `Uninstall.cmd` also removes it.
- A check box in the install window hides the BepInEx log window that appears when the game starts. A newly installed BepInEx starts with it hidden; an existing setting changes only when you tick the box.
- When the game or Steam must be closed, the install window tells you. Close it yourself, then press Check again or cancel; the installer never force-closes processes.
- Running `Install.cmd` or `Uninstall.cmd` with an argument such as `-CheckOnly` or `-WhatIf` uses the console instead of the window.
- A newly installed shared loader defaults to ON.
- If an existing BepInEx is missing files and the game starts without mods, installation adds the missing BepInEx files and keeps its remaining settings. If the remaining files are from another version, it leaves BepInEx as it is, installs only BetterAstralParty and names the files to delete before installing again.

</details>

### Settings

Open Mod Settings with its button or F8 on the home screen, or from the Mod Settings button in the in-match Esc menu. Changes are saved automatically and kept through updates. Hover a setting to read what it does, or type in the search box above the list to find the settings whose name, location or description contains your words. The Mod Settings button can be dragged too while the game's background adjustment mode is open (the move button at the lower right of the home screen). Defaults below apply to a first installation.

<details>
<summary>Mod Features tab</summary>

Battle Advice
- Action Advice: ON by default. Recommends Attack/Let Go, Defend/Evade and card combinations from public information; each can be turned off. Attack/Let Go takes the cards in your hand into account. When they change a KO chance, hovering the Attack button shows the chances without and with them. Defend/Evade shows your chance of being KO'd above both buttons and puts a yellow outline around the one that gives you the better chance to survive. Hover a button to see the damage too. For cards, it puts a yellow outline around the recommended set and shows, above your hand, the current KO chance and what it becomes with that set. You choose how cards are recommended separately for attacking and defending. Best Chance recommends the set with the best KO chance for you. Save Cards, the default, leaves out cards from that set as long as the chance gets no more than 15 points worse. Show Both shows the two together, with a dashed outline around the cards you could save. Except with Save Cards, when you cannot KO the enemy, the set with the most damage gets a white outline and its average damage is shown. Dragging a card that is not recommended over the play area previews the set and KO chance or damage that would follow from it. It never selects an action for you. When another player or a monster defends, the KO chance and damage of Defend and Evade show at the bottom of the screen. With a Shooting Star chip, the Let Go button also shows the damage dealt to the monster and the Starlight gained if you let it go.
- KO Dice Target: ON by default. At the top center of the screen, it shows whether a KO or survival is possible and lights up the dice faces needed on each side. By default, it prefers the rolls that decide the outcome even with the worst card bonuses; when none do, it shows the rolls that also need good card bonuses, marked "Can KO?" or "Can Survive?". Under Target to Show, choose Best Case to always see those. A separate question mark appears when an effect is not counted; hover it to see which.
- Final Damage: ON by default. Shows the final damage from the server once both sides have chosen and the dice start rolling.

Battle Display
- Battle Status: ON by default. Shows public hand counts, effects and counterattack state below HP in battle. Effects that change the damage of the current attack appear first, and effects not counted in the mod's calculation are marked with a question mark. Hover over an effect icon to see its description and how much it changes the damage of the current attack.
- Shiyu-Shiyu Shield Effect: ON by default. Shows the effect on a character in battle whose shield is active.
- Shiyu-Shiyu Shield Defend Lock: ON by default. Locks the Defend button and defense cards when you are the defender and have the shield. Click the locked button or a locked card once to unlock them for that battle.
- Air Bag Indicator: ON by default. In PvE battles, an airbag stands in front of the defending character while they have the Air Bag chip and at least 6 energy.
- Air Bag Effect: ON by default. When the Air Bag chip prevents a KO in a PvE battle, an airbag takes the hit, the character glows white and stays standing instead of falling, and the damage shows as 0.
- Counterattack Icon Animation / Sound: both ON by default. With the animation off, the icon stays still.
- Fight PiP: ON by default. Shows a fight in a small window so you can keep watching the field. "PiP Mode" at the top left of the fight, or Esc, turns the fight into the small window, and clicking the window returns to full screen. Drag the window to move it and drag a corner to resize it. Spectated Fight Start View and My Fight Start View set the view each match starts with, both full screen by default. PiP Opacity sets the small window's opacity from 20% to 100%.

Field Display
- Player Indicators: ON by default. Shows the name, HP, public effects and counterattack icon beside each player on the field. A short click on an effect opens the game's description.
- Indicator Height: 100% by default. Moves the player indicator's marker between the character's feet (0%) and its original position (100%).
- Indicator Display: Hide When Far by default, which hides indicators when you zoom out past the Hide Distance (30% by default). Default never hides them.
- Opacity When Zoomed Out: ON at 30% by default. Lowers the opacity of the game's indicators down to this value as you zoom out. Start Distance (0% by default) sets where it begins.
- Always Show Indicator Details: ON by default. Always shows the ATK and DEF of monsters and players. When off, they show only while you press and hold the field.
- Move Direction Highlight: Arrows Only by default. Draws the move directions on top of the characters, monsters and trees that would hide them. It can draw the circles as well, or be turned off.
- Mini Slime Opacity: 100% by default, 20–100%. Applies to the Mini Slimes that Lulu's Potential puts on panels.

Camera
- Wheel Zoom and Free Camera: ON by default. Zoom the PvE field with the wheel and look around in Free Camera. The view stays through turn changes, and Exit Free Camera on the turn bar returns to the default view. Clicking a portrait in the player list moves the view to that player; clicking the name or chip area only opens the details.
- Zoom Sensitivity: 100% by default, 10–300%. How much each wheel step zooms in or out.
- Max Zoom-Out: 100% by default, 0–100%. 100% shows the whole field and 0% stays at the default view.
- WASD Speed: 100% by default, 10–300%. How fast WASD moves the Free Camera.
- Pin Dice to Screen: ON by default. Rolled dice keep the default view's screen position and size while zoomed or in Free Camera.

Hand and Cards
- Group Hand: starts on Default, which shows the game's own layout. Click to Expand groups your PvE hand on the field by function and expands the group you click sideways. Drag cards to the play area above to play them.
- Folded Card Opacity: 75% by default, 0–100%. Applies to the cards Group Hand folds.
- Ping Details: ON by default. Click a card or chip ping bubble to see its image and description.
- Target Confirm/Cancel buttons always appear above cards.

Characters
- Name Style: Name by default, or Title. With Name, game text that uses a title, such as achievements and items, shows the name too.
- Role Labels / Prep Screen Skill Info: both ON by default. Roles are the game data's own classification of each character, not one made by the mod. Hover a portrait on the preparation screen to see its public skills, cooldowns and Potential.
- Player List Tab: ON by default. Shows the public hand count, role and skill cooldown in the field player list; each can be turned off. The cooldown is turns left/total, and 0 means the active skill is ready. Other players' cooldowns come from the game server, as in the game's info window.
- BOT Marker: ON by default. When a bot takes over for a disconnected player, shows BOT next to their nickname and a disconnect icon to the right of their bar. Players who were bots from the start are not marked.

Quality of Life
- Auto Thanks: ON by default. When the game suggests Thanks, sends it once for that suggestion. Random Delay (ON by default) sends it at a random time within the Delay Range (0.8-3 s by default) after the suggestion appears. Never sends in PvP, spectating or replays.
- Skill Check Before Moving: OFF by default. On your turn in PvE, pressing Move while your active skill can still be used highlights the skill button instead of moving. Press again to move. It reminds you once per turn.
- Send All Likes: ON by default. Adds a like button above Confirm on the PvE results screen. Pressing it likes every other player you have not liked yet. It never sends on its own.
- Received Likes: ON by default. Stamps the character of everyone who sent a like on each card of the PvE results screen. Likes from players whose emojis you blocked cannot be counted, since the game drops them, and that player's card shows "Likes From This Player Hidden".
- Pick & Buy All: ON by default. Adds Claim All Free and Pick & Buy to the Star Coin Store. In Pick & Buy, choose items one by one or a group at once with the Free, Badges, 50%+ Off and All buttons, check the total, and buy only those. The buttons you leave on apply the next time too, and a purchase can be stopped midway.
- Copy Room ID & Password: ON by default. Adds buttons to the PvE room screen that copy the room ID and password.
- Remember Room Settings: ON by default. Saves the password, map, time limit, game speed, difficulty and room tag you chose when creating a room in the mod's settings file, and fills them in on the Create Room screen after the game restarts.
- Remove Replay Save Limit: ON by default. Saves any number of match record replays and keeps copies in `%LOCALAPPDATA%\BetterAstralParty\Replays`. Replays deleted by the login screen's cache cleanup are restored from the copies on the next launch. Deleting a replay in the game deletes its copy too. Turned off or with the mod removed, saved replays and copies stay, but with more than the game allows, new replays cannot be saved until there are fewer.
- Remove Blacklist Limit: ON by default. Lets you keep blacklisting players after the game's blacklist is full at 30. The extra players are kept per account on this PC, in `%LOCALAPPDATA%\BetterAstralParty\Blacklist`, not on the game server, so they are still there after removing and reinstalling the mod. While this is OFF or the mod is removed, only the 30 players on the game server stay blacklisted.
- Cancel Ping Mode on Alt+Tab: ON by default. Cancels ping mode if it is still on after Alt+Tab, without sending a ping.
- Press Esc on the home screen to open the game's exit confirmation.

Experimental (BETA)
- Free Camera Rotation: OFF by default. In Free Camera, hold the wheel button and drag to turn the view or tilt it up and down. Reset Angle on the turn bar or leaving Free Camera returns to the default angle.
- Old Version Replays: OFF by default. Plays replays the game refuses because they come from another game version. They play by the current game's rules, so a replay may stop midway or show the wrong outcome.

</details>

<details>
<summary>General tab</summary>

Language
- Language: Auto, 한국어 or English; the default is Auto, which follows the game menu language.

Display
- UI Scale: 100% by default, 75–150%. Applies only to the mod's advice and battle-status panels.
- Panel Opacity: 100% by default, 0–100%. Applies only to the background of the mod's battle panels.
- Lock Window to 16:9: ON by default. Keeps a windowed game at 16:9 while you drag its edges. The game crops the edges of a window of any other shape.
- Remember Window Size: ON by default. Restores your resized window on the next launch. Choosing a resolution or display mode in the game's settings replaces it.

Alerts and Sound
- Mute in Background: ON by default. Mutes the game when you switch to another window and restores the sound when you return.
- Input Alert: Taskbar, Windows or OFF; the default is Taskbar. Alerts you when the game needs your input while you use another window, and plays the Alert Sound once (ON by default). While a full-screen app is in use, Windows hides notifications and only the sound is heard.
- Bring Game to Front on Match: ON by default. Brings the game window to the front once when a PvE match is found or the host starts the game. If a full-screen app is in front, it only plays the notification sound.
- Skip Startup Notice: ON by default. Keeps login notices from opening automatically.

Diagnostics
- Diagnostic Log: OFF by default. Records errors, performance and battle calculations in detail and keeps the five most recent logs.
- Create Diagnostics ZIP: makes the ZIP to attach to a bug report.
- Bug Report & Feature Request: opens the GitHub Issues page in your browser.

Settings Backup
- Automatic Backup: ON by default. Saves a copy to `%LOCALAPPDATA%\BetterAstralParty\Settings` whenever settings change. It is restored at the next launch only when the settings file is missing or empty, such as after a reinstallation; existing settings are never overwritten. Use the files in this folder to move your settings to another PC as well.
- Back Up Now / Load Backup: keep the settings of a chosen moment and return to them with two presses. Automatic backups never overwrite this copy.
- Reset All Settings: two presses reset every setting to its default. Use Back Up Now first to be able to restore them with Load Backup.

Updates
- Update: one button showing the action available now: check, download, apply, cancel, or confirm a channel switch.
- Automatic Updates: Off, Check Only, Download Automatically or Apply Automatically; the default is Apply Automatically. Download Automatically only downloads; press Update to apply.
- Update Notification Popups: ON by default. A new version shows a short notice on the home screen; click it to see the release notes. When off, only the Mod Settings button is marked, but a version that cannot be installed automatically still shows a Windows warning once.
- Download Page: opens the GitHub release list for the selected channel.
- Update Channel: Release, Pre-release or Private Beta; the default is Release. Pre-release also receives newer Release versions. Private Beta needs a token.

</details>

The custom frame rate is not in Mod Settings but at the bottom of the game's Display > Refresh Rate list. Choose Custom and type a number from 30 to 999; while V-Sync is off, the game's frame rate is limited to that number. The game's own saved choice is never changed, so after uninstalling the mod the game starts at the frame rate chosen in its list.

### Updates

- Automatic updates are supported from 1.4.0 onward. With Automatic Updates set to Apply Automatically, a verified update is applied while the game runs and takes effect on the next launch. You do not need to close the game, and no separate window opens.
- For manual updates, close the game and run `Install.cmd` from a newer complete package. Settings are kept.
- A new version that cannot be installed automatically is announced on every start until you install it: in a Windows warning on the first start that announces it and in safe mode, otherwise in a window on the home screen. `Yes` or `Download Page` opens that version's release page; close the game and install it with `Install.cmd` from the installation ZIP.
- Broken BepInEx: if a game update keeps BepInEx from starting, all mods are off, but BetterAstralParty still receives updates. When a newer BepInEx is needed, it asks before replacing it; `No` changes nothing.
- Safe mode: if the last start did not reach the home screen, a window asks before the game shows its first screen whether to start in safe mode. `Yes` turns mod features off and keeps only updates working; `No` tries again as usual. When safe mode applies a new version, a message box says so, and the next start runs normally.

<details>
<summary>Channel switching and details</summary>

- Release and Pre-release are checked in the public repository without login, and public channels select only 1.4.0 or newer. If no supported release exists, the current installation stays unchanged.
- Channel switching checks the latest supported release in the selected channel. It can be lower than the installed version. The Update button shows the target, and the download starts only after `Start Switch`. Downloading and applying happen inside the game, so keep it open until they finish. You can then press `Exit and Switch`; it closes the game, and the new version takes effect on the next launch. If only the same version exists, the status shows `Waiting for Channel Switch`. Changing the update channel again cancels the approval. Ordinary updates within the same channel reject downgrades.
- While an update or channel switch downloads and applies, a progress capsule appears under the Mod Settings button on the home screen (above it when the button was moved to the lower part of the screen). Its bar follows the downloaded size and the round button on its right shows the state (downloading, ready or error); clicking it reopens the progress window, which shows the same bar with the percentage and downloaded size.
- If an update hits an error, the capsule shows "Error" with the reason and an error code (for example `BAP-UPD-DOWNLOAD-TIMEOUT`); the progress window also explains what to do and offers `Try Again`. When asking for help, include the error code and a diagnostics ZIP.
- Closing the game during a download, or a download that fails on the network, does not turn automatic updates off; the next start downloads again. Only an apply cut off while it replaces files turns them off, and then `Re-enable Updates` in Update Settings is needed.
- Reclassifying the same public version between Pre-release and Release leaves installed files and your saved channel unchanged.
- Manual updates block downgrades and replacing a version with different files at the same version.
- With the shared loader OFF, starting from Steam runs no mods. `BetterAstralParty-Mod.cmd` in the game folder turns the loader on for that launch only, and Steam asks you to confirm its launch options. The loader configuration file is not changed.
- Automatic updates do not replace the installation/removal tools in previously downloaded packages; use the latest complete package.
- Automatic-update downloads and temporary working files are kept in `BetterAstralParty.Update/` inside the game folder. The earlier update record kept when you reinstall after a removal goes to its `history/` folder.
- Changed game hashes or catalogs after a hotfix alone do not block installation or launch. Only an incompatible optional feature stops.
- The start after a safe-mode run asks again. A new BetterAstralParty version or a changed game build starts normally without asking. If safe mode cannot apply a new version by itself (Apply Automatically is off, or automatic updates are turned off), a message box asks you to install the complete ZIP.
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
- After complete removal, run `Install.cmd` from a complete package to reinstall. If recovery is required, keep logs and backups and follow the displayed procedure.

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

Crash dumps are not included, only their size. Tokens, private paths, Steam IDs, the Windows user name, Steam account names, and match players' account IDs and nicknames from the game's log are redacted, and nothing is uploaded. Size limits and missing evidence are listed in the ZIP's `summary.json`.

</details>

### Source and licenses

BetterAstralParty-owned code is provided under the [MIT license](LICENSE). See `THIRD-PARTY-NOTICES/` for third-party notices and corresponding-source information, and `docs/BUILD.md` in the public source for build instructions.

Forks and modified builds are welcome under the [MIT license](LICENSE). To avoid confusion with official releases, please state that yours is unofficial and use a different name. Official builds come only from [Download](https://github.com/TSM701/BetterAstralParty/releases), and in-game automatic updates accept only versions signed for this repository.
