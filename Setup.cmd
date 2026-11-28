@echo off
rem Quick start: double-click. Checks prerequisites (and asks before installing
rem any), finds your copy of BATTLETECH, recompiles it and writes a launcher.
rem Rerun it after a failure: finished steps are skipped. Arguments go to
rem tools\setup.py (--game, --yes, --force). Under recomp-launcher
rem (RECOMP_LAUNCHER=1) nothing waits for a key, and the exit code is setup.py's.
cd /d "%~dp0"
set "PY=py -3"
where py >nul 2>nul || call :get_python || exit /b 1
%PY% tools\setup.py %*
set rc=%errorlevel%
if not defined RECOMP_LAUNCHER pause
exit /b %rc%

:get_python
echo Python 3 is needed to run the setup.
if not defined RECOMP_LAUNCHER (
    choice /m "Install Python 3.12 with winget, for your user only (about 30 MB)"
    if errorlevel 2 exit /b 1
)
winget install -e --id Python.Python.3.12 --scope user --accept-package-agreements --accept-source-agreements
rem The new install is not on this window's PATH yet.
if exist "%LOCALAPPDATA%\Programs\Python\Python312\python.exe" (
    set PY="%LOCALAPPDATA%\Programs\Python\Python312\python.exe"
    exit /b 0
)
echo Setup stopped: Python did not install. Install Python 3.12 from python.org, then run Setup.cmd again.
if not defined RECOMP_LAUNCHER pause
exit /b 1
