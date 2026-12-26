@echo off
setlocal
set "app=%~dp0bin\Kettler.exe"
if not "%~1"=="" (
    start "" "%app%" "%~f1"
) else (
    start "" "%app%"
)
