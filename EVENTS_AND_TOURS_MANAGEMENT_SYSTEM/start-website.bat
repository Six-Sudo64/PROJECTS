@echo off
title Scenery Events website
cd /d "%~dp0LegacySummitFrontend"
echo Starting website on http://127.0.0.1:5500
echo Leave this window open.
echo.
echo Then open: http://127.0.0.1:5500
python -m http.server 5500
pause
