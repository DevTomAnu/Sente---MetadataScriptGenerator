using System.Text;
using FirebirdSql.Data.FirebirdClient;

namespace MetadataScriptGenerator
{
    public static class Program
    {
        // Przykładowe wywołania:
        // DbMetaTool build-db --db-dir "C:\db\fb5" --scripts-dir "C:\scripts"
        // DbMetaTool export-scripts --connection-string "..." --output-dir "C:\out"
        // DbMetaTool update-db --connection-string "..." --scripts-dir "C:\scripts"
        public static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.WriteLine("Użycie:");
                Console.WriteLine("  build-db --db-dir <ścieżka> --scripts-dir <ścieżka>");
                Console.WriteLine("  export-scripts --connection-string <connStr> --output-dir <ścieżka>");
                Console.WriteLine("  update-db --connection-string <connStr> --scripts-dir <ścieżka>");
                return 1;
            }

            try
            {
                var command = args[0].ToLowerInvariant();

                switch (command)
                {
                    case "build-db":
                        {
                            string dbDir = GetArgValue(args, "--db-dir");
                            string scriptsDir = GetArgValue(args, "--scripts-dir");

                            BuildDatabase(dbDir, scriptsDir);
                            Console.WriteLine("Baza danych została zbudowana pomyślnie.");
                            return 0;
                        }

                    case "export-scripts":
                        {
                            string connStr = GetArgValue(args, "--connection-string");
                            string outputDir = GetArgValue(args, "--output-dir");

                            ExportScripts(connStr, outputDir);
                            Console.WriteLine("Skrypty zostały wyeksportowane pomyślnie.");
                            return 0;
                        }

                    case "update-db":
                        {
                            string connStr = GetArgValue(args, "--connection-string");
                            string scriptsDir = GetArgValue(args, "--scripts-dir");

                            UpdateDatabase(connStr, scriptsDir);
                            Console.WriteLine("Baza danych została zaktualizowana pomyślnie.");
                            return 0;
                        }

                    default:
                        Console.WriteLine($"Nieznane polecenie: {command}");
                        return 1;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Błąd: " + ex.Message);
                return -1;
            }
        }

        private static string GetArgValue(string[] args, string name)
        {
            int idx = Array.IndexOf(args, name);
            if (idx == -1 || idx + 1 >= args.Length)
                throw new ArgumentException($"Brak wymaganego parametru {name}");
            return args[idx + 1];
        }

        /// <summary>
        /// Buduje nową bazę danych Firebird 5.0 na podstawie skryptów.
        /// </summary>
        public static void BuildDatabase(string databaseDirectory, string scriptsDirectory)
        {
            try
            {
                if (!Directory.Exists(databaseDirectory))
                    Directory.CreateDirectory(databaseDirectory);
        
                string dbFile = Path.Combine(databaseDirectory, "MyDatabase.fdb");
                Console.WriteLine($"Ścieżka do pliku bazy danych Firebird: {dbFile}");
        
                var csBuilder = new FbConnectionStringBuilder
                {
                    Database = dbFile,
                    UserID = "SYSDBA",
                    Password = "masterkey",
                    ServerType = FbServerType.Default,
                    Charset = "UTF8",
                    DataSource = "localhost"
                };
                string connectionString = csBuilder.ToString();
        
                if (!File.Exists(dbFile))
                {
                    FbConnection.CreateDatabase(connectionString);
                    Console.WriteLine("Baza danych została utworzona.");
                }
                else
                {
                    Console.WriteLine("Plik bazy danych już istnieje.");
                }
        
                if (!Directory.Exists(scriptsDirectory))
                {
                    Console.WriteLine($"Katalog ze skryptami nie istnieje: {scriptsDirectory}");
                    return;
                }
        
                var sqlFiles = Directory.GetFiles(scriptsDirectory, "*.sql")
                                        .OrderBy(f => f)
                                        .ToList();
        
                if (sqlFiles.Count == 0)
                {
                    Console.WriteLine("Nie znaleziono żadnych plików SQL w katalogu ze skryptami.");
                    return;
                }
        
                using var conn = new FbConnection(connectionString);
                conn.Open();
                Console.WriteLine("Połączono z bazą danych.");
        
                using var tx = conn.BeginTransaction();
                Console.WriteLine("Rozpoczęto transakcję budowy bazy danych.");
        
                try
                {
                    foreach (var file in sqlFiles)
                    {
                        string sql = File.ReadAllText(file);
                        if (string.IsNullOrWhiteSpace(sql)) continue;
        
                        string fileName = Path.GetFileName(file);
                        Console.WriteLine($"Wykonywanie skryptu: {fileName}");
        
                        using var cmd = new FbCommand(sql, conn, tx);
                        cmd.ExecuteNonQuery();
                    }
        
                    tx.Commit();
                    Console.WriteLine("Zatwierdzono transakcję.");
                    Console.WriteLine("Wszystkie skrypty wykonane pomyślnie.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Wystąpił błąd podczas wykonywania skryptów.");
                    Console.WriteLine($"Szczegóły błędu: {ex.Message}");
                    Console.WriteLine("Wycofywanie zmian w bazie danych.");
                    tx.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Błąd podczas budowania bazy danych: " + ex.Message);
                throw;
            }
        }

        /// <summary>
        /// Generuje skrypty metadanych z istniejącej bazy danych Firebird 5.0.
        /// </summary>
        public static void ExportScripts(string connectionString, string outputDirectory)
        {
            // TODO:
            // 1) Połącz się z bazą danych przy użyciu connectionString.
            // 2) Pobierz metadane domen, tabel (z kolumnami) i procedur.
            // 3) Wygeneruj pliki .sql / .json / .txt w outputDirectory.
            throw new NotImplementedException();
        }

        /// <summary>
        /// Aktualizuje istniejącą bazę danych Firebird 5.0 na podstawie skryptów.
        /// </summary>
        public static void UpdateDatabase(string connectionString, string scriptsDirectory)
        {
            // TODO:
            // 1) Połącz się z bazą danych przy użyciu connectionString.
            // 2) Wykonaj skrypty z katalogu scriptsDirectory (tylko obsługiwane elementy).
            // 3) Zadbaj o poprawną kolejność i bezpieczeństwo zmian.
            throw new NotImplementedException();
        }
    }
}
