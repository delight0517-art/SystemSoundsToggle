@echo off
setlocal
set "APP_DIR=%~dp0"
if "%APP_DIR:~-1%"=="\" set "APP_DIR=%APP_DIR:~0,-1%"

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ws = New-Object -ComObject WScript.Shell; " ^
  "$desktop = [Environment]::GetFolderPath('Desktop'); " ^
  "$lnk = Join-Path $desktop '시스템 사운드 음소거.lnk'; " ^
  "$sc = $ws.CreateShortcut($lnk); " ^
  "$sc.TargetPath = '%APP_DIR%\SystemSoundsToggle.exe'; " ^
  "$sc.WorkingDirectory = '%APP_DIR%'; " ^
  "$sc.IconLocation = '%APP_DIR%\icon_muted.ico,0'; " ^
  "$sc.Description = 'Windows 시스템 사운드 원클릭 음소거'; " ^
  "$sc.Save(); " ^
  "Write-Host '바탕화면에 [시스템 사운드 음소거] 바로가기가 생성되었습니다.'"

pause
