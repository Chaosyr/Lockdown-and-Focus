@echo off
setlocal
set "PROJECT=%~dp0Lockdown and Focus.csproj"
set "CONFIG=%~1"
if "%CONFIG%"=="" set "CONFIG=Release"
if /I not "%CONFIG%"=="Release" if /I not "%CONFIG%"=="Debug" (
    echo Usage: Build.bat [Release^|Debug]
    exit /b 1
)
for %%R in (win-x64 win-arm64 win-x86) do (
    dotnet publish "%PROJECT%" -c "%CONFIG%" -r %%R --self-contained true -o "%~dp0artifacts\%CONFIG%\%%R"
    if errorlevel 1 exit /b 1
    copy /Y "%~dp0LICENSE.md" "%~dp0artifacts\%CONFIG%\%%R\LICENSE.md" >nul
    if errorlevel 1 exit /b 1
    copy /Y "%~dp0README.md" "%~dp0artifacts\%CONFIG%\%%R\README.md" >nul
    if errorlevel 1 exit /b 1
)
echo Published application folders under artifacts\%CONFIG%.
endlocal
