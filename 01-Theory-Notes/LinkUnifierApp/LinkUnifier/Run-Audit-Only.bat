@echo off
chcp 65001 > nul
title LinkUnifier ? ??????????? Read-Only ????
cd /d "D:\GitHub\Dev-Library\01-Theory-Notes"
powershell -NoExit -Command "Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; '8
0' | dotnet run --project LinkUnifier"
