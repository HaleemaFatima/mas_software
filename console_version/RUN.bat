@echo off
REM ============================================================
REM  Single-Server Queuing Models - M/M/1, M/G/1, G/G/1
REM  Universal launcher - works on any Windows PC
REM
REM  Just double-click this file.
REM  If QueuingModel.exe does not run, this script rebuilds it
REM  from Program.cs using the C# compiler that ships with Windows.
REM ============================================================
title Queuing Models - M/M/1, M/G/1, G/G/1
cd /d "%~dp0"
cls

echo ==========================================================
echo   SINGLE-SERVER QUEUING MODELS - M/M/1, M/G/1, G/G/1
echo ==========================================================
echo.

REM ---- Step 1: try the pre-built EXE ----
if exist "%~dp0QueuingModel.exe" (
    echo Starting QueuingModel.exe ...
    echo.
    "%~dp0QueuingModel.exe"
    if not errorlevel 1 goto done
    echo.
    echo The pre-built EXE did not run on this PC.
    echo Trying to rebuild it from the source code ...
    echo.
)

REM ---- Step 2: find a C# compiler on this machine ----
set CSC=
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v2.0.50727\csc.exe" set CSC=%WINDIR%\Microsoft.NET\Framework\v2.0.50727\csc.exe

if not defined CSC goto nodotnet

echo Compiler found:
echo   %CSC%
echo.
echo Building QueuingModel.exe from Program.cs ...
"%CSC%" /nologo /out:"%~dp0QueuingModel.exe" "%~dp0Program.cs"
if errorlevel 1 goto buildfail

echo Build successful.
echo.
"%~dp0QueuingModel.exe"
goto done

REM ---- Error: no .NET at all ----
:nodotnet
echo ==========================================================
echo   PROBLEM: .NET Framework was not found on this PC
echo ==========================================================
echo.
echo This program needs the Microsoft .NET Framework, which is
echo normally already installed on Windows 8, 10 and 11.
echo.
echo HOW TO FIX IT:
echo.
echo   Option 1 - Turn the Windows feature on
echo     1. Press the Windows key and type:  Windows Features
echo     2. Open "Turn Windows features on or off"
echo     3. Tick ".NET Framework 3.5" and ".NET Framework 4.x"
echo     4. Click OK and restart the PC
echo.
echo   Option 2 - Download it from Microsoft
echo     Search for ".NET Framework 4.8 runtime download"
echo     Install it, then run this file again.
echo.
echo   Option 3 - Use Visual Studio instead
echo     Create a new Console App project, paste the code from
echo     Program.cs into it, and press Ctrl + F5.
echo.
goto end

:buildfail
echo.
echo ==========================================================
echo   The build failed. Please use Visual Studio instead:
echo   Create a Console App, paste Program.cs, press Ctrl + F5.
echo ==========================================================
echo.
goto end

:done
echo.
echo ==========================================================
echo   Finished.
echo ==========================================================

:end
echo.
pause
