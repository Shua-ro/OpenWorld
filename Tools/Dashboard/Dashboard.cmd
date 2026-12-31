@echo off
rem Double-click to make and open the dashboard.
python "%~dp0dashboard.py" --open
if errorlevel 1 pause
