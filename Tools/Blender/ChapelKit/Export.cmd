@echo off
"%ProgramFiles%\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup --disable-autoexec --python-exit-code 1 --python "%~dp0export_kit.py"
exit /b %errorlevel%
