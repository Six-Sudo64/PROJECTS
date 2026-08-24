@echo off
title Scenery Events API
cd /d "%~dp0LegacySummit.API"
echo Starting API on http://localhost:5146
echo Leave this window open.
dotnet run --launch-profile http
pause
