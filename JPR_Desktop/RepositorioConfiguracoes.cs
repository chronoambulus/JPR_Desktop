using System;
using Microsoft.Data.Sqlite;

namespace JPR_Desktop
{
    public static class RepositorioConfiguracoes
    {
        // Banco de dados exclusivo e independente para as configurações do sistema
        private static string connectionString = $"Data Source={System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config_jpr.db")}";

        public static void InicializarBanco()
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string tableConfig = @"
                    CREATE TABLE IF NOT EXISTS Preferencias (
                        Chave TEXT PRIMARY KEY,
                        Valor TEXT
                    )";
                using (var command = new SqliteCommand(tableConfig, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public static void Salvar(string chave, string valor)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    // O comando ON CONFLICT DO UPDATE existe no SQLite para fazer o "Upsert" (Inserir se não existir, atualizar se já existir)
                    string sql = @"
                        INSERT INTO Preferencias (Chave, Valor) 
                        VALUES (@chave, @valor)
                        ON CONFLICT(Chave) DO UPDATE SET Valor=excluded.Valor";

                    using (var cmd = new SqliteCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@chave", chave);
                        cmd.Parameters.AddWithValue("@valor", valor);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { /* Silencioso caso haja falha temporária de I/O */ }
        }

        public static string Ler(string chave, string valorPadrao = "")
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    string sql = "SELECT Valor FROM Preferencias WHERE Chave = @chave";

                    using (var cmd = new SqliteCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@chave", chave);
                        var resultado = cmd.ExecuteScalar();
                        return resultado != null ? resultado.ToString() : valorPadrao;
                    }
                }
            }
            catch { return valorPadrao; }
        }
    }
}