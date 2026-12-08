using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace JPR_Desktop
{
    public static class GerenciadorSaves
    {
        private static string connectionString = $"Data Source={System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banco_jpr.db")}";

        public static void InicializarTabelas()
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string tableSaves = @"
                    CREATE TABLE IF NOT EXISTS PartidasSalvas (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        DataHora TEXT,
                        Nomes TEXT,
                        Cores TEXT,
                        Pontos TEXT,
                        IdsSorteados TEXT,
                        IndexAtual INTEGER,
                        Turma TEXT DEFAULT 'Sem Turma',
                        Pack TEXT DEFAULT '',
                        FormacaoId INTEGER DEFAULT 0,
                        CodigoFormacao TEXT DEFAULT ''
                    )";
                using (var command = new SqliteCommand(tableSaves, connection))
                {
                    command.ExecuteNonQuery();
                }

                // Migrações automáticas para bancos antigos
                string[] migracoes =
                {
                    "ALTER TABLE PartidasSalvas ADD COLUMN Turma TEXT DEFAULT 'Sem Turma'",
                    "ALTER TABLE PartidasSalvas ADD COLUMN Pack TEXT DEFAULT ''",
                    "ALTER TABLE PartidasSalvas ADD COLUMN FormacaoId INTEGER DEFAULT 0",
                    "ALTER TABLE PartidasSalvas ADD COLUMN CodigoFormacao TEXT DEFAULT ''"
                };

                foreach (string sql in migracoes)
                {
                    try
                    {
                        using var alterCmd = new SqliteCommand(sql, connection);
                        alterCmd.ExecuteNonQuery();
                    }
                    catch { }
                }
            }
        }

        public static int SalvarPartida(
            int idAtual,
            string turma,
            string pack,
            string nomes,
            string cores,
            string pontos,
            string idsSorteados,
            int indexAtual,
            int formacaoId = 0,
            string codigoFormacao = "")
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                if (idAtual <= 0)
                {
                    string sqlInsert = @"INSERT INTO PartidasSalvas
                                         (DataHora, Turma, Pack, Nomes, Cores, Pontos, IdsSorteados, IndexAtual, FormacaoId, CodigoFormacao)
                                         VALUES (@data, @turma, @pack, @nomes, @cores, @pontos, @ids, @idx, @formacaoId, @codigoFormacao);
                                         SELECT last_insert_rowid();";
                    using (var cmd = new SqliteCommand(sqlInsert, connection))
                    {
                        cmd.Parameters.AddWithValue("@data", DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                        cmd.Parameters.AddWithValue("@turma", turma);
                        cmd.Parameters.AddWithValue("@pack", pack);
                        cmd.Parameters.AddWithValue("@nomes", nomes);
                        cmd.Parameters.AddWithValue("@cores", cores);
                        cmd.Parameters.AddWithValue("@pontos", pontos);
                        cmd.Parameters.AddWithValue("@ids", idsSorteados);
                        cmd.Parameters.AddWithValue("@idx", indexAtual);
                        cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                        cmd.Parameters.AddWithValue("@codigoFormacao", codigoFormacao ?? "");
                        return Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
                else
                {
                    string sqlUpdate = @"UPDATE PartidasSalvas
                                         SET DataHora = @data, Turma = @turma, Pack = @pack, Nomes = @nomes, Cores = @cores,
                                             Pontos = @pontos, IdsSorteados = @ids, IndexAtual = @idx,
                                             FormacaoId = @formacaoId, CodigoFormacao = @codigoFormacao
                                         WHERE Id = @id";
                    using (var cmd = new SqliteCommand(sqlUpdate, connection))
                    {
                        cmd.Parameters.AddWithValue("@data", DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                        cmd.Parameters.AddWithValue("@turma", turma);
                        cmd.Parameters.AddWithValue("@pack", pack);
                        cmd.Parameters.AddWithValue("@nomes", nomes);
                        cmd.Parameters.AddWithValue("@cores", cores);
                        cmd.Parameters.AddWithValue("@pontos", pontos);
                        cmd.Parameters.AddWithValue("@ids", idsSorteados);
                        cmd.Parameters.AddWithValue("@idx", indexAtual);
                        cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                        cmd.Parameters.AddWithValue("@codigoFormacao", codigoFormacao ?? "");
                        cmd.Parameters.AddWithValue("@id", idAtual);
                        cmd.ExecuteNonQuery();
                        return idAtual;
                    }
                }
            }
        }

        public class SaveGame
        {
            public int Id { get; set; }
            public string DataHora { get; set; } = "";
            public string Turma { get; set; } = "Sem Turma";
            public string Pack { get; set; } = "";
            public string Nomes { get; set; } = "";
            public string Cores { get; set; } = "";
            public string Pontos { get; set; } = "";
            public string IdsSorteados { get; set; } = "";
            public int IndexAtual { get; set; }
            public int FormacaoId { get; set; }
            public string CodigoFormacao { get; set; } = "";
        }

        public static List<SaveGame> ListarJogosSalvos()
        {
            List<SaveGame> lista = new List<SaveGame>();
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string sql = @"SELECT Id, DataHora, Nomes, Cores, Pontos, IdsSorteados, IndexAtual,
                                      IFNULL(Turma, 'Sem Turma'), IFNULL(Pack, ''),
                                      IFNULL(FormacaoId, 0), IFNULL(CodigoFormacao, '')
                               FROM PartidasSalvas ORDER BY Id DESC";
                using (var cmd = new SqliteCommand(sql, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new SaveGame
                        {
                            Id = reader.GetInt32(0),
                            DataHora = reader.GetString(1),
                            Nomes = reader.GetString(2),
                            Cores = reader.GetString(3),
                            Pontos = reader.GetString(4),
                            IdsSorteados = reader.GetString(5),
                            IndexAtual = reader.GetInt32(6),
                            Turma = reader.GetString(7),
                            Pack = reader.GetString(8),
                            FormacaoId = reader.GetInt32(9),
                            CodigoFormacao = reader.GetString(10)
                        });
                    }
                }
            }
            return lista;
        }

        public static void ExcluirSave(int id)
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (var cmd = new SqliteCommand("DELETE FROM PartidasSalvas WHERE Id = @id", connection))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}