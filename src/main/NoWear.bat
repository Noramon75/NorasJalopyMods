@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0NoWear.ps1"
if errorlevel 1 pause
