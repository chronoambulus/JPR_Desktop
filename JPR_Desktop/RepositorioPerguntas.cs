using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace JPR_Desktop
{
    public class Pergunta
    {
        public int Id { get; set; }
        public string TemaVisual { get; set; } = "";
        public string TemaChave { get; set; } = "";
        public string PackVisual { get; set; } = "";
        public string PackChave { get; set; } = "";
        public string Enunciado { get; set; } = "";
        public string Alt1 { get; set; } = "";
        public string Alt2 { get; set; } = "";
        public string Alt3 { get; set; } = "";
        public string Alt4 { get; set; } = "";
        public string RespostaCorreta { get; set; } = "";
    }

    public static class RepositorioPerguntas
    {
        private static string connectionString = $"Data Source={System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banco_jpr.db")}";

        public static void InicializarBanco()
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string tablePerguntas = @"
                    CREATE TABLE IF NOT EXISTS Perguntas (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        TemaVisual TEXT, TemaChave TEXT,
                        PackVisual TEXT, PackChave TEXT,
                        Enunciado TEXT,
                        Alt1 TEXT, Alt2 TEXT, Alt3 TEXT, Alt4 TEXT,
                        RespostaCorreta TEXT
                    )";
                using (var command = new SqliteCommand(tablePerguntas, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public static Pergunta? BuscarPerguntaPorId(int id)
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (var command = new SqliteCommand("SELECT Id, TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta FROM Perguntas WHERE Id = @id", connection))
                {
                    command.Parameters.AddWithValue("@id", id);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Pergunta
                            {
                                Id = reader.GetInt32(0),
                                TemaVisual = reader.GetString(1),
                                TemaChave = reader.GetString(2),
                                PackVisual = reader.GetString(3),
                                PackChave = reader.GetString(4),
                                Enunciado = reader.GetString(5),
                                Alt1 = reader.GetString(6),
                                Alt2 = reader.GetString(7),
                                Alt3 = reader.GetString(8),
                                Alt4 = reader.GetString(9),
                                RespostaCorreta = reader.GetString(10)
                            };
                        }
                    }
                }
            }
            return null;
        }

        public static List<string> ObterTemas()
        {
            List<string> temas = new List<string>();
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (var command = new SqliteCommand("SELECT DISTINCT TemaVisual FROM Perguntas ORDER BY TemaVisual", connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read()) temas.Add(reader.GetString(0));
                }
            }
            return temas;
        }

        public static List<string> ObterPacks()
        {
            List<string> packs = new List<string>();
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (var command = new SqliteCommand("SELECT DISTINCT PackVisual FROM Perguntas ORDER BY PackVisual", connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read()) packs.Add(reader.GetString(0));
                }
            }
            return packs;
        }

        public static List<Pergunta> FiltrarPerguntas(string tipoFiltro, string valorFiltro)
        {
            List<Pergunta> lista = new List<Pergunta>();
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string sql = tipoFiltro == "Tema"
                    ? "SELECT Id, TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta FROM Perguntas WHERE TemaVisual LIKE @valor"
                    : "SELECT Id, TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta FROM Perguntas WHERE PackVisual = @valor";

                using (var command = new SqliteCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@valor", tipoFiltro == "Tema" ? $"%{valorFiltro}%" : valorFiltro);
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Pergunta
                            {
                                Id = reader.GetInt32(0),
                                TemaVisual = reader.GetString(1),
                                TemaChave = reader.GetString(2),
                                PackVisual = reader.GetString(3),
                                PackChave = reader.GetString(4),
                                Enunciado = reader.GetString(5),
                                Alt1 = reader.GetString(6),
                                Alt2 = reader.GetString(7),
                                Alt3 = reader.GetString(8),
                                Alt4 = reader.GetString(9),
                                RespostaCorreta = reader.GetString(10)
                            });
                        }
                    }
                }
            }
            return lista;
        }
        public static string NormalizarTexto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            string comAcentos = "ÄÅÁÂÀÃäáâàãÉÊËÈéêëèÍÎÏÌíîïìÖÓÔÒÕöóôòõÜÚÛüúûùÇç";
            string semAcentos = "AAAAAAaaaaaEEEEeeeeIIIIiiiiOOOOOoooooUUUuuuuCc";
            for (int i = 0; i < comAcentos.Length; i++) texto = texto.Replace(comAcentos[i].ToString(), semAcentos[i].ToString());
            return texto.ToUpper().Trim();
        }

        // Modificado para impedir duplicatas exatas de Enunciado
        public static bool InserirPergunta(Pergunta p)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    // 1. CHECAGEM DE DUPLICATA: Verifica se o enunciado já existe no banco
                    string queryCheck = "SELECT COUNT(1) FROM Perguntas WHERE Enunciado = @enunciado";
                    using (var cmdCheck = new SqliteCommand(queryCheck, connection))
                    {
                        cmdCheck.Parameters.AddWithValue("@enunciado", p.Enunciado);
                        long qtd = Convert.ToInt64(cmdCheck.ExecuteScalar() ?? 0);

                        if (qtd > 0)
                        {
                            // A pergunta já existe no banco. Retorna false para indicar que não foi inserida.
                            // Futuramente, é aqui que poderemos abrir a lógica de "Revisão de Temas".
                            return false;
                        }
                    }

                    // 2. INSERÇÃO NOVA: Se chegou aqui, a pergunta é inédita.
                    string sql = "INSERT INTO Perguntas (TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta) VALUES (@tv, @tc, @pv, @pc, @en, @a1, @a2, @a3, @a4, @rc)";
                    using (var cmd = new SqliteCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@tv", p.TemaVisual);
                        cmd.Parameters.AddWithValue("@tc", p.TemaChave);
                        cmd.Parameters.AddWithValue("@pv", p.PackVisual ?? "");
                        cmd.Parameters.AddWithValue("@pc", p.PackChave ?? "");
                        cmd.Parameters.AddWithValue("@en", p.Enunciado);
                        cmd.Parameters.AddWithValue("@a1", p.Alt1);
                        cmd.Parameters.AddWithValue("@a2", p.Alt2);
                        cmd.Parameters.AddWithValue("@a3", p.Alt3);
                        cmd.Parameters.AddWithValue("@a4", p.Alt4);
                        cmd.Parameters.AddWithValue("@rc", p.RespostaCorreta);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true; // Sucesso na inserção
            }
            catch { return false; } // Falha no banco de dados
        }

        // Recebe apenas 2 argumentos (ID e TemaVisual), exatamente como o seu MainWindow pede
        public static bool AtualizarTemaPergunta(int id, string novoTemaVisual)
        {
            try
            {
                string novoTemaChave = NormalizarTexto(novoTemaVisual);

                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    // Atualiza apenas o Tema, preservando o Pack intocado
                    string sql = "UPDATE Perguntas SET TemaVisual = @tv, TemaChave = @tc WHERE Id = @id";
                    using (var cmd = new SqliteCommand(sql, connection))
                    {
                        cmd.Parameters.AddWithValue("@tv", novoTemaVisual);
                        cmd.Parameters.AddWithValue("@tc", novoTemaChave);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch { return false; }
        }
        // Busca a pergunta apenas pelo texto para ver se ela já existe
        public static Pergunta? BuscarPerguntaPorEnunciado(string enunciado)
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                using (var command = new SqliteCommand("SELECT Id, TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta FROM Perguntas WHERE Enunciado = @enunciado", connection))
                {
                    command.Parameters.AddWithValue("@enunciado", enunciado);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Pergunta
                            {
                                Id = reader.GetInt32(0),
                                TemaVisual = reader.GetString(1),
                                TemaChave = reader.GetString(2),
                                PackVisual = reader.GetString(3),
                                PackChave = reader.GetString(4),
                                Enunciado = reader.GetString(5),
                                Alt1 = reader.GetString(6),
                                Alt2 = reader.GetString(7),
                                Alt3 = reader.GetString(8),
                                Alt4 = reader.GetString(9),
                                RespostaCorreta = reader.GetString(10)
                            };
                        }
                    }
                }
            }
            return null;
        }

        // Atualiza uma pergunta existente mesclando os temas e pacotes novos
        public static void AtualizarTemasEPack(int id, string novoTemaVisual, string novoTemaChave, string novoPackVisual, string novoPackChave)
        {
            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string sql = "UPDATE Perguntas SET TemaVisual = @tv, TemaChave = @tc, PackVisual = @pv, PackChave = @pc WHERE Id = @id";
                using (var cmd = new SqliteCommand(sql, connection))
                {
                    cmd.Parameters.AddWithValue("@tv", novoTemaVisual);
                    cmd.Parameters.AddWithValue("@tc", novoTemaChave);
                    cmd.Parameters.AddWithValue("@pv", novoPackVisual);
                    cmd.Parameters.AddWithValue("@pc", novoPackChave);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Exclui uma única pergunta pelo ID
        public static bool ExcluirPergunta(int id)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    using (var cmd = new SqliteCommand("DELETE FROM Perguntas WHERE Id = @id", connection))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch { return false; }
        }

        // Exclui todas as perguntas pertencentes a um Pack e retorna quantas foram apagadas
        public static int ExcluirPack(string packVisual)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    using (var cmd = new SqliteCommand("DELETE FROM Perguntas WHERE PackVisual = @pv", connection))
                    {
                        cmd.Parameters.AddWithValue("@pv", packVisual);
                        return cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { return 0; }
        }

        // Pesquisa uma palavra-chave em todo o banco (ignorando acentos e maiúsculas/minúsculas)
        public static List<Pergunta> PesquisarPerguntas(string termo)
        {
            List<Pergunta> resultado = new List<Pergunta>();
            string termoNorm = NormalizarTexto(termo);
            if (string.IsNullOrWhiteSpace(termoNorm)) return resultado;

            using (var connection = new SqliteConnection(connectionString))
            {
                connection.Open();
                string sql = "SELECT Id, TemaVisual, TemaChave, PackVisual, PackChave, Enunciado, Alt1, Alt2, Alt3, Alt4, RespostaCorreta FROM Perguntas ORDER BY Id DESC";

                using (var command = new SqliteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var p = new Pergunta
                        {
                            Id = reader.GetInt32(0),
                            TemaVisual = reader.GetString(1),
                            TemaChave = reader.GetString(2),
                            PackVisual = reader.GetString(3),
                            PackChave = reader.GetString(4),
                            Enunciado = reader.GetString(5),
                            Alt1 = reader.GetString(6),
                            Alt2 = reader.GetString(7),
                            Alt3 = reader.GetString(8),
                            Alt4 = reader.GetString(9),
                            RespostaCorreta = reader.GetString(10)
                        };

                        string textoCompleto = NormalizarTexto($"{p.Enunciado} {p.Alt1} {p.Alt2} {p.Alt3} {p.Alt4} {p.TemaVisual} {p.PackVisual}");
                        if (textoCompleto.Contains(termoNorm))
                        {
                            resultado.Add(p);
                        }
                    }
                }
            }

            return resultado;
        }
    }
}