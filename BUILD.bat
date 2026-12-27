@echo off
setlocal
title NEXUS SLITHER.IO v1.0 - BUILD
echo ==========================================
echo       NEXUS SLITHER.IO v1.0 - BUILD
echo ==========================================
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo ERRO: compilador C# do .NET Framework nao encontrado.
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /out:NEXUS_SLITHER.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\NexusSlither.cs
if errorlevel 1 (
  echo ERRO: falha na compilacao.
  pause
  exit /b 1
)
echo EXE criado: NEXUS_SLITHER.exe
start "" NEXUS_SLITHER.exe
