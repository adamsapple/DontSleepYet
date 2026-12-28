
@echo バージョンアップ中...@echo off

timeout /t 10 /nobreak > nul

del D:\Dev\DontSleepYet\UpdateTest\old - コピー\DontSleepYet.exe > nul
REM move /y C:\Users\hardr\AppData\Local\Temp\DontSleepYet.v0.0.2.7\* D:\Dev\DontSleepYet\UpdateTest\old - コピー\
robocopy "C:\Users\hardr\AppData\Local\Temp\DontSleepYet.v0.0.2.7\" "D:\Dev\DontSleepYet\UpdateTest\old - コピー\" * /MOVE


start D:\Dev\DontSleepYet\UpdateTest\old - コピー\DontSleepYet.exe
REM del update.bat > nul

pause
exit
