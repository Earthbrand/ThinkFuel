@echo off
rem Double-click: sends Think Fuel to its private GitHub repository.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0push-to-github.ps1"
