@echo off
rem otokarsi programini derler ve acar
cd /d "%~dp0"
dotnet build OtoKarsi.slnx -v q -nologo
if errorlevel 1 (pause & exit /b 1)
start "" "OtoKarsi\bin\Debug\net11.0-windows\OtoKarsi.exe"
