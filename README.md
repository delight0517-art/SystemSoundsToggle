# SystemSoundsToggle (시스템 사운드 원클릭 음소거)

Windows **시스템 사운드(알림음)**만 원클릭으로 음소거/해제하고, 바탕화면 바로가기 아이콘 모양까지 즉시 전환해 주는 초경량 오픈소스 유틸리티입니다.

> 다른 앱(브라우저, 미디어 플레이어, 메신저, 게임 등)의 볼륨은 절대 건드리지 않습니다.

---

## 주요 기능

- **원클릭 토글 (창 없음):** 바탕화면 아이콘을 클릭하면 별도 창이 뜨지 않고 즉시 시스템 사운드를 음소거하거나 해제합니다.
- **실시간 아이콘 변경:**
  - 🔴 **음소거됨:** 빨간 테두리 + `X` 스피커 아이콘 (`icon_muted.ico`)
  - 🟢 **켜짐:** 초록 테두리 + 소리 파동 아이콘 (`icon_unmuted.ico`)
- **안전한 COM 이중 검증:** Core Audio API(`IAudioSessionControl2`) 호출 시 `[PreserveSig]`를 정확히 적용하고, `IsSystemSoundsSession() == 0` 및 `PID == 0` / 세션 식별자(`#%b`)를 이중 검증해 일반 앱의 오디오 세션을 건드리지 않습니다.
- **선택적 상태 창 (`--gui`):** `SystemSoundsToggle.exe --gui`로 실행하면 현재 상태 확인, 자동 잠금 유지, 모든 앱 소리 복구 버튼이 포함된 UI 창을 열 수 있습니다.
- **외부 런타임 불필요:** Windows 기본 내장 .NET Framework 4.x 환경에서 바로 실행됩니다.

---

## 다운로드 및 설치 (일반 사용자)

1. [Releases](../../releases) 페이지에서 **`SystemSoundsToggle-Setup.exe`**를 다운로드해 실행합니다.
2. **설치하기**를 누르면 자동으로 설치되고 바탕화면에 **`시스템 사운드 음소거`** 아이콘이 생성됩니다.
3. 이제 바탕화면 아이콘을 클릭할 때마다 시스템 사운드가 켜지고 꺼지며 아이콘이 바뀝니다.
4. **제거(Uninstall):** Windows **설정 → 앱 → 설치된 앱**에서 제거하거나, 시작 메뉴의 `SystemSoundsToggle 제거` 또는 `SystemSoundsToggle-Setup.exe`를 다시 실행해 바로 삭제할 수 있습니다.

---

## 직접 빌드하기 (개발자용)

Windows PowerShell에서 저장소 루트로 이동한 뒤 아래 명령을 실행하면 아이콘 생성, 컴파일(`.exe`), 배포용 ZIP 패키징까지 한 번에 수행됩니다.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Package
```

### 파일 구조
- `Program.cs` — 원클릭 토글 진입점, 바탕화면 바로가기 아이콘 갱신(`SHChangeNotify`), `--gui` 모드 분기
- `AudioCore.cs` — Windows Core Audio COM 래퍼 및 시스템 사운드 이중 검증 로직
- `MainForm.cs` — `--gui` 옵션 실행 시 표시되는 상태 관리 UI 및 트레이 아이콘
- `build.ps1` — 아이콘 생성, `csc.exe` 빌드 및 릴리즈 ZIP 생성 스크립트
- `install_shortcut.bat` — 바탕화면 바로가기 생성 도우미

---

## 라이선스

[MIT License](LICENSE)
