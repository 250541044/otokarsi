@echo off
rem .NET kurulu olmayan bilgisayarda da calisan surumu "cikti\otokarsi" klasorune yapar
cd /d "%~dp0"
dotnet publish OtoKarsi -c Release -r win-x64 --self-contained -p:DebugType=none -o cikti\otokarsi -v q -nologo
if errorlevel 1 (pause & exit /b 1)
echo Hazir: cikti\otokarsi\OtoKarsi.exe
