@echo off

python --version >nul 2>&1
if %errorlevel% equ 0 (
	echo Python is installed!
	goto :python
) else (
	echo Python is not installed!
)

py --version >nul 2>&1
if %errorlevel% equ 0 (
	echo Py is installed!
	goto :py
) else (
	echo Py is not installed!
)

echo Python is not installed!
pause
exit /b 1

:py
echo.
echo Creating virtual environment...
py -m venv Backend\venv

goto :install


:python
echo.
echo Creating virtual environment...
python -m venv Backend\venv

goto :install


:install
echo.
echo Installing dependencies...

Backend\venv\Scripts\python.exe -m pip install --upgrade pip

Backend\venv\Scripts\python.exe -m pip install -r requirements.txt

if %errorlevel% neq 0 (
    echo.
    echo ERROR: Dependency installation failed!
    pause
    exit /b 1
)

echo.
echo All dependencies installed successfully!

echo.
echo Installed packages:
Backend\venv\Scripts\python.exe -m pip list