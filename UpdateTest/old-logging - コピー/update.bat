
@echo バージョンアップ中...@echo off

timeout /t 10 /nobreak > nul

del D:\Dev\DontSleepYet\UpdateTest\old-logging - コピー\DontSleepYet.exe > nul
REM move /y C:\Users\hardr\AppData\Local\Temp\DontSleepYet.v0.0.3.0\* D:\Dev\DontSleepYet\UpdateTest\old-logging - コピー\
robocopy "C:\Users\hardr\AppData\Local\Temp\DontSleepYet.v0.0.3.0\" "D:\Dev\DontSleepYet\UpdateTest\old-logging - コピー\" * /MOVE


start D:\Dev\DontSleepYet\UpdateTest\old-logging - コピー\DontSleepYet.exe
REM del update.bat > nul

pause
exit
