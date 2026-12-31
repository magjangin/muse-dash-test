@echo off
setlocal

echo ========================================
echo muse dash test Logic Tests
echo ========================================

set "ROOT=%~dp0"
set "TEST_PROJECT=%ROOT%muse dash test.LogicTests\muse dash test.LogicTests.csproj"

if not exist "%TEST_PROJECT%" (
  echo [ERROR] Test project not found: %TEST_PROJECT%
  exit /b 1
)

echo [INFO] Running logic tests...
dotnet run --project "%TEST_PROJECT%" --configuration Debug -- %*
set "EXITCODE=%ERRORLEVEL%"

if not "%EXITCODE%"=="0" (
  echo [ERROR] Logic tests failed. ExitCode=%EXITCODE%
  exit /b %EXITCODE%
)
echo [SUCCESS] Logic tests passed.

rem CI runs this check too. Without it here, a source file missing from CODE_REFERENCE.md only fails after the push.
echo [INFO] Checking documentation...
powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%tools\check-code-reference.ps1"
set "EXITCODE=%ERRORLEVEL%"
if not "%EXITCODE%"=="0" echo [ERROR] Documentation check failed. ExitCode=%EXITCODE%

exit /b %EXITCODE%
