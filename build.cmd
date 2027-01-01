@echo off
rem Builds the app, runs all tests and places the finished EXE in the "dist" folder.
rem Needs nothing but Windows 10/11: the compiler is part of the .NET Framework 4.8.
setlocal
set "MSBUILD=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
set "ROOT=%~dp0"

if not exist "%MSBUILD%" (
    echo .NET Framework 4.8 was not found.
    exit /b 1
)

echo [1/3] Building and running tests...
"%MSBUILD%" "%ROOT%tests\ModernCalculator.Tests\ModernCalculator.Tests.csproj" /nologo /v:m /p:Configuration=Release || exit /b 1
"%ROOT%tests\ModernCalculator.Tests\bin\Release\ModernCalculator.Tests.exe" || exit /b 1

echo [2/3] Building the application...
"%MSBUILD%" "%ROOT%src\ModernCalculator\ModernCalculator.csproj" /nologo /v:m /p:Configuration=Release || exit /b 1

echo [3/3] Copying the executable...
if not exist "%ROOT%dist" mkdir "%ROOT%dist"
copy /y "%ROOT%src\ModernCalculator\bin\Release\ModernCalculator.exe" "%ROOT%dist\" >nul || exit /b 1
echo Done: %ROOT%dist\ModernCalculator.exe
