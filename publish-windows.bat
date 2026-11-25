@echo off
REM بناء نسخة تنفيذية واحدة تعمل بدون تثبيت .NET
REM Output: publish\QueueSystem.exe

cd /d "%~dp0"
dotnet publish -c Release -r win-x64 --self-contained true -o publish
echo.
echo Done. Run publish\QueueSystem.exe and open http://localhost:5000
pause
