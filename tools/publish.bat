@echo off
rem Uploads the built mod with the game's own ModPublisher.exe. It signs in with the Paradox account last used in the game.
rem   publish.bat           first upload, only while ModId in Properties\PublishConfiguration.xml is empty
rem   publish.bat version   new version of the mod
rem   publish.bat texts     only the texts and pictures
setlocal
cd /d "%~dp0.."
set "CONFIG=Properties\PublishConfiguration.xml"
set "PACKAGE=bin\package\AllPantographsUp"
set "GAMEDATA=%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II"

for %%F in ("%CONFIG%" "%PACKAGE%\AllPantographsUp.dll" "docs\images\cover.jpg" "docs\images\before-after.jpg") do (
	if not exist %%F (
		echo STOPPED: %%F is missing. Unpack the whole folder first.
		goto failed
	)
)

set "TOOL=%CSII_MODPUBLISHERPATH%"
for %%G in ("D:\SteamLibrary" "%ProgramFiles(x86)%\Steam" "C:\SteamLibrary" "E:\SteamLibrary") do (
	if not defined TOOL if exist "%%~G\steamapps\common\Cities Skylines II\Cities2_Data\Content\Game\.ModdingToolchain\ModPublisher\ModPublisher.exe" set "TOOL=%%~G\steamapps\common\Cities Skylines II\Cities2_Data\Content\Game\.ModdingToolchain\ModPublisher\ModPublisher.exe"
)
if not defined TOOL (
	echo STOPPED: ModPublisher.exe was not found. Set CSII_MODPUBLISHERPATH to its full path.
	goto failed
)
if not exist "%TOOL%" (
	echo STOPPED: "%TOOL%" does not exist.
	goto failed
)

if not defined CSII_PDXCACHEPATH set "CSII_PDXCACHEPATH=%GAMEDATA%\.pdxsdk"
if not defined CSII_PDXMODSPATH set "CSII_PDXMODSPATH=%GAMEDATA%\.cache\Mods"
rem ModPublisher.exe is made for .NET 6; this lets it use a newer .NET as well.
set "DOTNET_ROLL_FORWARD=Major"

set "MODID="
set "READ="
for /f "tokens=3 delims==/ " %%I in ('findstr /c:"ModId Value" "%CONFIG%"') do (
	set "MODID=%%~I"
	set "READ=1"
)
if not defined READ (
	echo STOPPED: the line with ModId was not found in %CONFIG%.
	goto failed
)
set "COMMAND="
if "%~1"=="" set "COMMAND=Publish"
if /i "%~1"=="version" set "COMMAND=NewVersion"
if /i "%~1"=="texts" set "COMMAND=Update"
if not defined COMMAND (
	echo STOPPED: unknown option "%~1". Use no option, version or texts.
	goto failed
)
if "%COMMAND%"=="Publish" if defined MODID (
	echo STOPPED: the mod already has a number in %CONFIG%. Use "publish.bat version" or "publish.bat texts".
	goto failed
)
if not "%COMMAND%"=="Publish" if not defined MODID (
	echo STOPPED: write the number of the mod into ModId in %CONFIG% first.
	goto failed
)

tasklist /fi "imagename eq Cities2.exe" 2>nul | find "Cities2.exe" >nul
if not errorlevel 1 (
	echo STOPPED: close Cities: Skylines II first.
	goto failed
)

echo.
echo   %COMMAND%: All Pantographs Up
echo   Uploader: %TOOL%
echo   A new mod starts as Hidden. Only you can see it until you change its visibility.
echo.
set "ANSWER="
set /p "ANSWER=Type YES to upload to Paradox Mods now: "
if /i not "%ANSWER%"=="YES" goto cancelled

"%TOOL%" %COMMAND% "%CD%\%CONFIG%" -c "%CD%\%PACKAGE%" -v
if errorlevel 1 (
	echo.
	echo The upload FAILED. The lines above say why.
	if "%COMMAND%"=="Publish" echo If they contain "Mod published with Id=", the mod was made anyway. Write the number down and do not start this again.
	goto failed
)
echo.
if "%COMMAND%"=="Publish" echo Finished. Copy the number after "Mod published with Id=" from the lines above. Without that line the upload did not work.
if not "%COMMAND%"=="Publish" echo Finished. Read the lines above to see whether the upload worked.
pause
exit /b 0

:cancelled
echo Cancelled. Nothing was uploaded.
pause
exit /b 0

:failed
echo.
pause
exit /b 1
