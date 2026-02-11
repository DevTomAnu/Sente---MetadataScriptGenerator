# MetadataScriptGenerator version 1.0.0

Aplikacja konsolowa w .NET 8.0 z obsługą Firebird 5.0 

## Projekt realizuje 3 główne funkcjonalności:

#### 1) budowanie bazy danych ze skryptów .sql: 
- uruchamiane za pomocą komendy w terminalu: ```dotnet run -- build-db --db-dir "C:\test_project\database" --scripts-dir "C:\test_project\scripts"```
- przykładowe skrypty .sql do budowania bazy danych znajdują się w lokalizacji projektu ```"sql_scripts/scripts"```
- logi wyświetlane przy poprawnym zbudowaniu bazy danych:
```bash 
Ścieżka do pliku bazy danych Firebird: C:\firebird_project\database\MyDatabase.fdb 
Baza danych została utworzona. 
Połączono z bazą danych. 
Rozpoczęto transakcję budowy bazy danych. 
Wykonywanie skryptu: 001_Domains.sql 
Wykonywanie skryptu: 002_Tables.sql 
Wykonywanie skryptu: 003_Procedures.sql Zatwierdzono transakcję. 
Wszystkie skrypty wykonane pomyślnie. 
Baza danych została zbudowana pomyślnie.
```

#### 2) generowanie skryptów metadanych z bazy danych do plików .sql: 
- uruchamiane za pomocą komendy w terminalu: ```dotnet run -- export-scripts --connection-string "User=SYSDBA;Password=masterkey;Database=C:test_project\database\MyDatabase.fdb;ServerType=Default;Charset=UTF8;DataSource=localhost" --output-dir "C:\test_project\out"```
- logi wyświetlane przy poprawnym wygenerowaniu skryptów metadanych z bazy danych: 
```bash
Połączono z bazą danych. 
Wygenerowano Domains.sql 
Wygenerowano Tables.sql 
Wygenerowano Procedures.sql 
Skrypty zostały wyeksportowane pomyślnie.
```

#### 3) aktualizowanie bazy danych na podstawie skryptów .sql: 
- uruchamiane za pomocą komendy w terminalu: ```dotnet run -- update-db --connection-string "initial catalog=C:\firebird_project\database\MyDatabase.fdb;user id=SYSDBA;password=masterkey;server type=Default;character set=UTF8;data source=localhost" --scripts-dir "C:\firebird_project\scripts_update"```
- przykładowe skrypty .sql do aktualizowania bazy danych znajdują się w lokalizacji projektu ```"sql_scripts/scripts_update"```
- logi wyświetlane przy poprawnym zaktualizowaniu bazy danych:
```bash
Połączono z bazą danych. 
Przetwarzanie: 001_Domains.sql 
Pomijam domeny w update: 001_Domains.sql 
Przetwarzanie: 002_Tables.sql 
Wykonano ALTER TABLE: dodano kolumnę Age (INTEGER) do tabeli Users 
Wykonano ALTER TABLE: dodano kolumnę Email (VARCHAR(50)) do tabeli Users 
Przetwarzanie: 003_Procedures.sql 
Wykonano procedurę: GetUser 
Wykonano procedurę: GetUserDetails 
Transakcja zatwierdzona. 
Baza danych została zaktualizowana pomyślnie.
```
