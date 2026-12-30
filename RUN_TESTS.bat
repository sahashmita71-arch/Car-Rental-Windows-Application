@echo off
rem Runs the automated business-logic checks.
cd /d "%~dp0"
dotnet run -- --verify
pause
