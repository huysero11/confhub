@echo off
rem Chay toan bo ConfHub tren may dev: Docker, API, giao dien, roi mo trinh duyet.
rem Cach dung: bam dup file nay, hoac go start-dev trong cmd o thu muc goc repo.
rem Tat: dong 2 cua so "ConfHub API" va "ConfHub FE".
cd /d "%~dp0"

echo [1/4] Docker: seq, rabbitmq, redis, smtp4dev
docker compose up -d
if errorlevel 1 (
    echo Loi Docker. Mo Docker Desktop, doi no chay xong roi bam lai file nay.
    pause
    exit /b 1
)

echo [2/4] API: http://localhost:5065
rem Tat API cu neu con chay, de build khong bi khoa file va khong trung cong.
taskkill /F /IM ConfHub.Api.exe >nul 2>&1
start "ConfHub API" /d "%~dp0be" cmd /k dotnet run --project src\ConfHub.Api

echo [3/4] Giao dien: http://localhost:5173
netstat -ano | findstr /c:":5173 " | findstr /c:"LISTENING" >nul
if errorlevel 1 (
    start "ConfHub FE" /d "%~dp0fe" cmd /k npm run dev
) else (
    echo Giao dien dang chay san, giu nguyen.
)

echo [4/4] Doi API san sang (toi da khoang 2 phut)...
for /l %%i in (1,1,60) do (
    curl -s -o nul http://localhost:5065/health && goto ready
    timeout /t 2 /nobreak >nul
)
echo API chua chay duoc. Xem loi trong cua so "ConfHub API".
pause
exit /b 1

:ready
start "" http://localhost:5173
echo Xong. Da mo http://localhost:5173
timeout /t 5 >nul
