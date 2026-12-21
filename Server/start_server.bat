@echo off
rem Starts the ImmortalClerk generation server (and Forge and Ollama) with Forge's bundled Python.
cd /d "%~dp0"
set "PY=%~dp0..\forge\system\python\python.exe"
if not exist "%PY%" set "PY=python"
title ImmortalClerk generation server
"%PY%" -u generation_server.py %*
pause
