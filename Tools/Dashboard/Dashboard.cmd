@echo off
rem Double-click to make and open the dashboard. Explorer may not have "python" on PATH, so several are tried.
set "P="
for %%c in (py python "%LOCALAPPDATA%\Programs\Python\Python314\python.exe" "%LOCALAPPDATA%\Programs\Python\Python313\python.exe" "%LOCALAPPDATA%\Programs\Python\Launcher\py.exe") do if not defined P %%c -c "" >nul 2>&1 && set P=%%c
if not defined P echo Python was not found. Install it from python.org and tick "Add python.exe to PATH". & pause & exit /b 1
echo Making the dashboard with %P% ...
%P% "%~dp0dashboard.py" --open
if errorlevel 1 pause
