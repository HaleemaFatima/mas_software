@echo off
REM Builds and runs the new app (needs .NET 10 SDK and Node.js)
cd /d "%~dp0web"
if not exist node_modules call npm ci || goto fail
call npm run build || goto fail
xcopy /e /i /y /q out "..\src\Mas.Web\wwwroot" >nul || goto fail
cd /d "%~dp0src\Mas.Web"
start "" /min cmd /c "timeout /t 8 >nul & start http://localhost:5199"
dotnet run --no-launch-profile --urls http://localhost:5199
exit /b
:fail
echo Build failed. See the message above.
pause