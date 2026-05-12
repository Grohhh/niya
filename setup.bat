@echo off
chcp 65001 >nul
echo ========================================
echo  Установка зависимостей WarehouseApp
echo ========================================
echo.

echo [1/4] Проверка Python...
python --version >nul 2>&1
if %errorlevel% neq 0 (
    echo ОШИБКА: Python не найден. Установи Python 3.x с https://python.org
    pause
    exit /b 1
)
python --version
echo.

echo [2/4] Установка Python-пакетов...
pip install -r requirements.txt
if %errorlevel% neq 0 (
    echo ОШИБКА: не удалось установить Python-пакеты.
    pause
    exit /b 1
)
echo.

echo [3/4] Проверка .NET SDK...
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo ОШИБКА: .NET SDK не найден.
    echo Скачай .NET 6 SDK: https://dotnet.microsoft.com/download/dotnet/6.0
    pause
    exit /b 1
)
dotnet --version
echo.

echo [3/4] Восстановление NuGet-пакетов (Npgsql)...
dotnet restore WarehouseApp.csproj
if %errorlevel% neq 0 (
    echo ОШИБКА: не удалось восстановить NuGet-пакеты.
    pause
    exit /b 1
)
echo.

echo [4/4] Создание базы данных warehouse_db...
echo (убедись, что PostgreSQL запущен и пароль в create_db.py совпадает с твоим)
python create_db.py
if %errorlevel% neq 0 (
    echo ПРЕДУПРЕЖДЕНИЕ: скрипт БД завершился с ошибкой.
    echo Проверь подключение к PostgreSQL и пароль в create_db.py
    pause
    exit /b 1
)
echo.

echo ========================================
echo  Всё готово! Запуск приложения...
echo ========================================
dotnet run
pause
