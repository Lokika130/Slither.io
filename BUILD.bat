@echo off
setlocal
title NEXUS SLITHER.IO v1.0 - ONLINE BUILD
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo ERRO: instale o .NET 8 SDK antes de compilar.
  echo https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet publish src\NexusSlither.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true -o publish
if errorlevel 1 (
  echo ERRO: falha na compilacao.
  pause
  exit /b 1
)
echo.
echo EXE criado em: %CD%\publish\NEXUS_SLITHER.exe
start "" "%CD%\publish\NEXUS_SLITHER.exe"
pause
