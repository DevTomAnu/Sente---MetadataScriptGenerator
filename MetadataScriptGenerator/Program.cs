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
            try
            {
                if (!Directory.Exists(outputDirectory))
                    Directory.CreateDirectory(outputDirectory);

                using var conn = new FbConnection(connectionString);
                conn.Open();
                Console.WriteLine("Połączono z bazą danych.");

                ExportDomains(conn, outputDirectory);
                ExportTables(conn, outputDirectory);
                ExportProcedures(conn, outputDirectory);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Błąd przy eksporcie skryptów: " + ex.Message);
                throw;
            }
        }
        
        private static void ExportDomains(FbConnection conn, string dir)
        {
            var file = Path.Combine(dir, "Domains.sql");
            using var writer = new StreamWriter(file);

            string sql = @"
        SELECT RDB$FIELD_NAME, RDB$FIELD_TYPE, RDB$FIELD_SUB_TYPE,
               RDB$FIELD_SCALE, RDB$CHARACTER_LENGTH
        FROM RDB$FIELDS
        WHERE RDB$SYSTEM_FLAG = 0
          AND RDB$FIELD_NAME NOT STARTING WITH 'RDB$'
        ORDER BY RDB$FIELD_NAME";

            using var cmd = new FbCommand(sql, conn);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                string name = reader.GetString(0).Trim();
                string type = MapFirebirdType(
                    reader.GetInt16(1),
                    reader.IsDBNull(3) ? (short)0 : reader.GetInt16(3),
                    reader.IsDBNull(4) ? (short)0 : reader.GetInt16(4));

                writer.WriteLine($"CREATE DOMAIN \"{name}\" AS {type};");
                writer.WriteLine();
            }

            Console.WriteLine("Wygenerowano Domains.sql");
        }
        
        private static void ExportTables(FbConnection conn, string dir)
        {
            var file = Path.Combine(dir, "Tables.sql");
            using var writer = new StreamWriter(file);
        
            var tables = new List<string>();
        
            using (var cmd = new FbCommand(
                @"SELECT RDB$RELATION_NAME
                  FROM RDB$RELATIONS
                  WHERE RDB$VIEW_BLR IS NULL
                    AND RDB$SYSTEM_FLAG = 0", conn))
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    tables.Add(reader.GetString(0).Trim());
        
            foreach (var table in tables)
            {
                writer.WriteLine($"CREATE TABLE \"{table}\" (");
        
                var cols = new List<string>();
        
                using var colCmd = new FbCommand(@"
                    SELECT rf.RDB$FIELD_NAME, rf.RDB$FIELD_SOURCE,
                           f.RDB$FIELD_TYPE, f.RDB$FIELD_SCALE,
                           f.RDB$CHARACTER_LENGTH, rf.RDB$NULL_FLAG,
                           rf.RDB$DEFAULT_SOURCE
                    FROM RDB$RELATION_FIELDS rf
                    JOIN RDB$FIELDS f ON rf.RDB$FIELD_SOURCE = f.RDB$FIELD_NAME
                    WHERE rf.RDB$RELATION_NAME = @t
                    ORDER BY rf.RDB$FIELD_POSITION", conn);
        
                colCmd.Parameters.AddWithValue("t", table);
        
                using var r = colCmd.ExecuteReader();
                while (r.Read())
                {
                    string colName = r.GetString(0).Trim();
                    string fieldSource = r.GetString(1).Trim();
                    short typeCode = r.GetInt16(2);
                    short scale = r.IsDBNull(3) ? (short)0 : r.GetInt16(3);
                    short len = r.IsDBNull(4) ? (short)0 : r.GetInt16(4);
                    bool notNull = !r.IsDBNull(5) && r.GetInt16(5) == 1;
                    string def = r.IsDBNull(6) ? "" : r.GetString(6).Trim();
        
                    string type = fieldSource.StartsWith("RDB$")
                        ? MapFirebirdType(typeCode, scale, len)
                        : $"\"{fieldSource}\"";
        
                    string col = $"\"{colName}\" {type}";
                    if (notNull) col += " NOT NULL";
                    if (!string.IsNullOrWhiteSpace(def)) col += $" {def}";
        
                    cols.Add(col);
                }
        
                writer.WriteLine(string.Join(",\n", cols));
                writer.WriteLine(");\n");
            }
        
            Console.WriteLine("Wygenerowano Tables.sql");
        }
        
        private static void ExportProcedures(FbConnection conn, string dir)
        {
            var file = Path.Combine(dir, "Procedures.sql");
            using var writer = new StreamWriter(file);
        
            using var cmd = new FbCommand(
                @"SELECT RDB$PROCEDURE_NAME, RDB$PROCEDURE_SOURCE
                  FROM RDB$PROCEDURES
                  WHERE RDB$SYSTEM_FLAG = 0", conn);
        
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string name = reader.GetString(0).Trim();
                string source = reader.IsDBNull(1) ? "" : reader.GetString(1).TrimEnd();
        
                var inParams = new List<string>();
                var outParams = new List<string>();
        
                using var pCmd = new FbCommand(@"
                    SELECT p.RDB$PARAMETER_NAME, p.RDB$PARAMETER_TYPE,
                           f.RDB$FIELD_TYPE, f.RDB$FIELD_SCALE, f.RDB$CHARACTER_LENGTH
                    FROM RDB$PROCEDURE_PARAMETERS p
                    JOIN RDB$FIELDS f ON p.RDB$FIELD_SOURCE = f.RDB$FIELD_NAME
                    WHERE p.RDB$PROCEDURE_NAME = @n
                    ORDER BY p.RDB$PARAMETER_NUMBER", conn);
        
                pCmd.Parameters.AddWithValue("n", name);
        
                using var pr = pCmd.ExecuteReader();
                while (pr.Read())
                {
                    string pName = pr.GetString(0).Trim();
                    short pType = pr.GetInt16(1);
                    string type = MapFirebirdType(
                        pr.GetInt16(2),
                        pr.IsDBNull(3) ? (short)0 : pr.GetInt16(3),
                        pr.IsDBNull(4) ? (short)0 : pr.GetInt16(4));
        
                    if (pType == 0)
                        inParams.Add($"{pName} {type}");
                    else
                        outParams.Add($"{pName} {type}");
                }
        
                writer.Write($"CREATE PROCEDURE \"{name}\"");
                if (inParams.Count > 0) writer.Write($"({string.Join(", ", inParams)})");
                if (outParams.Count > 0) writer.Write($"\nRETURNS ({string.Join(", ", outParams)})");
        
                writer.WriteLine("\nAS");
                writer.WriteLine(source);
                writer.WriteLine(";\n");
            }
        
            Console.WriteLine("Wygenerowano Procedures.sql");
        }
        
        private static string MapFirebirdType(short type, short scale, short length)
        {
            return type switch
            {
                7 => "SMALLINT",
                8 => "INTEGER",
                16 => scale < 0 ? $"NUMERIC({length},{-scale})" : "BIGINT",
                14 => $"CHAR({length})",
                37 => $"VARCHAR({length})",
                12 => "DATE",
                13 => "TIME",
                35 => "TIMESTAMP",
                27 => "DOUBLE PRECISION",
                _ => throw new NotSupportedException($"Nieobsługiwany typ Firebird: {type}")
            };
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
