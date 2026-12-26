@echo off
start "LinkUnifier" powershell -NoExit -Command "chcp 65001 > $null; Set-Location 'D:\GitHub\Dev-Library\01-Theory-Notes'; Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; dotnet run --project LinkUnifier"
