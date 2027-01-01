@echo off
rem Drop a summary exported on your other PC onto this file; the dashboard then adds it in.
if "%~1"=="" echo Drag the exported dashboard-....json file onto Import.cmd. & pause & exit /b 1
if not exist "%~dp0imports" mkdir "%~dp0imports"
copy /y "%~1" "%~dp0imports\" >nul && echo Imported. It shows on the dashboard within a minute or less.
pause
