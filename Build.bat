@echo off
setlocal
set "PROJECT=%~dp0Lockdown and Focus.csproj"
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Release"
if /I not "%CONFIG%"=="Release" if /I not "%CONFIG%"=="Debug" (
    echo Usage: Build.bat [Release^|Debug]
    exit /b 1
)
set "OUTPUT=%~dp0GITHUB RELEASE\NET"
if /I "%CONFIG%"=="Debug" set "OUTPUT=%~dp0GITHUB PRERELEASE\NET"
if not exist "%OUTPUT%" mkdir "%OUTPUT%"
if errorlevel 1 exit /b 1
set "STAGING=%~dp0artifacts\%CONFIG%\%RANDOM%-%RANDOM%"
for %%R in (win-x64 win-arm64 win-x86) do (
    dotnet publish "%PROJECT%" -c "%CONFIG%" -r %%R --self-contained true -o "%STAGING%\%%R"
    if errorlevel 1 exit /b 1
    copy /Y "%~dp0LICENSE.md" "%STAGING%\%%R\LICENSE.md" >nul
    if errorlevel 1 exit /b 1
    copy /Y "%~dp0README.md" "%STAGING%\%%R\README.md" >nul
    if errorlevel 1 exit /b 1
    copy /Y "%~dp0TESTING.md" "%STAGING%\%%R\TESTING.md" >nul
    if errorlevel 1 exit /b 1
    tar.exe -a -cf "%STAGING%\net10.0-windows-%%R.zip" -C "%STAGING%\%%R" .
    if errorlevel 1 exit /b 1
)
for %%R in (win-x64 win-arm64 win-x86) do (
    move /Y "%STAGING%\net10.0-windows-%%R.zip" "%OUTPUT%\net10.0-windows-%%R.zip" >nul
    if errorlevel 1 exit /b 1
)
echo Published architecture ZIPs under "%OUTPUT%".
endlocal
