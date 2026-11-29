@echo off
rem Gera a migration inicial e cria o banco ErpArmin no LocalDB.
rem A saida fica em migrations-log.txt
cd /d "%~dp0"
echo ==== dotnet --version ==== > migrations-log.txt
dotnet --version >> migrations-log.txt 2>&1
echo ==== dotnet tool restore ==== >> migrations-log.txt
dotnet tool restore >> migrations-log.txt 2>&1
echo ==== dotnet ef migrations add Inicial ==== >> migrations-log.txt
if not exist "Migrations" dotnet ef migrations add Inicial >> migrations-log.txt 2>&1
echo ==== dotnet ef database update ==== >> migrations-log.txt
dotnet ef database update >> migrations-log.txt 2>&1
echo ==== FIM (codigo %ERRORLEVEL%) ==== >> migrations-log.txt
