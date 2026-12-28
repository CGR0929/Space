@echo off
chcp 65001 >nul
title Space - Play on phone
set "PYTHON=python"
where py >nul 2>nul && set "PYTHON=py -3"
%PYTHON% "%~dp0serve.py" %*
pause
