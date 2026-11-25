@echo off
REM تشغيل نظام الطوابير وفتح الصفحة الرئيسية في المتصفح
REM Requires .NET 10 SDK or Runtime: https://dotnet.microsoft.com/download

cd /d "%~dp0"
start "" http://localhost:5000
dotnet run
pause
