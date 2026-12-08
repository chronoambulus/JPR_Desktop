using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Data.Sqlite;

namespace JPR_Desktop
{
    public class Turma
    {
        public int Id { get; set; }
        public string Nome { get; set; } = "";
        public int TotalAlunos { get; set; }
    }

    public class Aluno
    {
        public int Id { get; set; }
        public int TurmaId { get; set; }
        public int NumeroChamada { get; set; }
        public string Nome { get; set; } = "";
        public bool EhCoringa => Id <= 0;
    }

    public class FormacaoMembroInfo
    {
        public int AlunoId { get; set; }
        public int NumeroChamada { get; set; }
        public string NomeAluno { get; set; } = "";
        public int IndiceEquipe { get; set; } // 0 a 3
        public int OrdemSorteada { get; set; } // 1, 2, 3...
        public bool EhCoringa => AlunoId <= 0;
    }

    public class FormacaoEquipes
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = "";
        public int TurmaId { get; set; }
        public string NomeTurma { get; set; } = "";
        public string[] NomesEquipes { get; set; } = { "Equipe 1", "Equipe 2", "Equipe 3", "Equipe 4" };
        public string[] CoresEquipes { get; set; } = { "#FFe3262e", "#FF0094D9", "#FF27ae60", "#FFFFD42A" };
        public string DataCriacao { get; set; } = "";
        public List<FormacaoMembroInfo> Membros { get; set; } = new List<FormacaoMembroInfo>();

        public string DescricaoCombo => Id <= 0 ? "(Jogo Avulso — Sem Formação)" : $"{Codigo} — Turma {NomeTurma}";
    }

    public class SessaoResultadoInfo
    {
        public int SessaoId { get; set; }
        public int PartidaSalvaId { get; set; }
        public string DataSessao { get; set; } = "";
        public int[] PontosEquipes { get; set; } = new int[4];
        public Dictionary<int, bool> Faltas { get; set; } = new Dictionary<int, bool>(); // AlunoId -> Justificada
    }

    public static class RepositorioTurmasEquipes
    {
        private static readonly string connectionString =
            $"Data Source={Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "banco_jpr.db")}";

        private static SqliteConnection AbrirConexao()
        {
            var connection = new SqliteConnection(connectionString);
            connection.Open();
            using (var pragma = new SqliteCommand("PRAGMA foreign_keys = ON;", connection))
            {
                pragma.ExecuteNonQuery();
            }
            return connection;
        }

        public static void InicializarTabelas()
        {
            using var connection = AbrirConexao();

            // Migração automática: troca Codigo UNIQUE global por UNIQUE(Codigo, TurmaId)
            string? sqlTabelaFormacoes = null;
            using (var cmdCheck = new SqliteCommand(
                "SELECT sql FROM sqlite_master WHERE type='table' AND name='FormacoesEquipes'", connection))
            {
                sqlTabelaFormacoes = cmdCheck.ExecuteScalar()?.ToString();
            }

            if (!string.IsNullOrEmpty(sqlTabelaFormacoes) &&
                !sqlTabelaFormacoes.Contains("UNIQUE(Codigo, TurmaId)", StringComparison.OrdinalIgnoreCase))
            {
                using var cmdCount = new SqliteCommand("SELECT COUNT(1) FROM FormacoesEquipes", connection);
                if (Convert.ToInt32(cmdCount.ExecuteScalar()) == 0)
                {
                    using (var fkOff = new SqliteCommand("PRAGMA foreign_keys = OFF;", connection))
                        fkOff.ExecuteNonQuery();

                    using (var drop = new SqliteCommand("DROP TABLE FormacoesEquipes;", connection))
                        drop.ExecuteNonQuery();

                    using (var fkOn = new SqliteCommand("PRAGMA foreign_keys = ON;", connection))
                        fkOn.ExecuteNonQuery();
                }
            }

            string[] comandos =
            {
                @"CREATE TABLE IF NOT EXISTS Turmas (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nome TEXT NOT NULL UNIQUE COLLATE NOCASE
                )",

                @"CREATE TABLE IF NOT EXISTS Alunos (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TurmaId INTEGER NOT NULL,
                    NumeroChamada INTEGER DEFAULT 0,
                    Nome TEXT NOT NULL,
                    FOREIGN KEY (TurmaId) REFERENCES Turmas(Id) ON DELETE CASCADE
                )",

                @"CREATE TABLE IF NOT EXISTS FormacoesEquipes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Codigo TEXT NOT NULL COLLATE NOCASE,
                    TurmaId INTEGER NOT NULL,
                    NomesEquipes TEXT NOT NULL,
                    CoresEquipes TEXT NOT NULL,
                    DataCriacao TEXT NOT NULL,
                    UNIQUE(Codigo, TurmaId),
                    FOREIGN KEY (TurmaId) REFERENCES Turmas(Id) ON DELETE CASCADE
                )",

                @"CREATE TABLE IF NOT EXISTS FormacaoMembros (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FormacaoId INTEGER NOT NULL,
                    IndiceEquipe INTEGER NOT NULL,
                    AlunoId INTEGER NULL,
                    OrdemSorteada INTEGER NOT NULL,
                    FOREIGN KEY (FormacaoId) REFERENCES FormacoesEquipes(Id) ON DELETE CASCADE,
                    FOREIGN KEY (AlunoId) REFERENCES Alunos(Id) ON DELETE CASCADE
                )",

                @"CREATE TABLE IF NOT EXISTS SessoesPartida (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FormacaoId INTEGER NOT NULL,
                    PartidaSalvaId INTEGER DEFAULT 0,
                    DataSessao TEXT NOT NULL,
                    PontosEq1 INTEGER DEFAULT 0,
                    PontosEq2 INTEGER DEFAULT 0,
                    PontosEq3 INTEGER DEFAULT 0,
                    PontosEq4 INTEGER DEFAULT 0,
                    FOREIGN KEY (FormacaoId) REFERENCES FormacoesEquipes(Id) ON DELETE CASCADE
                )",

                @"CREATE TABLE IF NOT EXISTS FaltasSessao (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SessaoId INTEGER NOT NULL,
                    AlunoId INTEGER NOT NULL,
                    Justificada INTEGER DEFAULT 0,
                    UNIQUE(SessaoId, AlunoId),
                    FOREIGN KEY (SessaoId) REFERENCES SessoesPartida(Id) ON DELETE CASCADE,
                    FOREIGN KEY (AlunoId) REFERENCES Alunos(Id) ON DELETE CASCADE
                )"
            };

            foreach (string sql in comandos)
            {
                using var cmd = new SqliteCommand(sql, connection);
                cmd.ExecuteNonQuery();
            }

            // Migração automática: permite AlunoId NULL em FormacaoMembros (suporte a CORINGA) preservando dados existentes
            string? sqlTabelaMembros = null;
            using (var cmdCheckMembros = new SqliteCommand(
                "SELECT sql FROM sqlite_master WHERE type='table' AND name='FormacaoMembros'", connection))
            {
                sqlTabelaMembros = cmdCheckMembros.ExecuteScalar()?.ToString();
            }

            if (!string.IsNullOrEmpty(sqlTabelaMembros) &&
                sqlTabelaMembros.Contains("AlunoId INTEGER NOT NULL", StringComparison.OrdinalIgnoreCase))
            {
                using (var fkOff = new SqliteCommand("PRAGMA foreign_keys = OFF;", connection))
                    fkOff.ExecuteNonQuery();

                using (var transacao = connection.BeginTransaction())
                {
                    string[] migracaoMembros =
                    {
                        @"CREATE TABLE FormacaoMembros_Nova (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            FormacaoId INTEGER NOT NULL,
                            IndiceEquipe INTEGER NOT NULL,
                            AlunoId INTEGER NULL,
                            OrdemSorteada INTEGER NOT NULL,
                            FOREIGN KEY (FormacaoId) REFERENCES FormacoesEquipes(Id) ON DELETE CASCADE,
                            FOREIGN KEY (AlunoId) REFERENCES Alunos(Id) ON DELETE CASCADE
                        )",
                        @"INSERT INTO FormacaoMembros_Nova (Id, FormacaoId, IndiceEquipe, AlunoId, OrdemSorteada)
                          SELECT Id, FormacaoId, IndiceEquipe, AlunoId, OrdemSorteada FROM FormacaoMembros",
                        "DROP TABLE FormacaoMembros",
                        "ALTER TABLE FormacaoMembros_Nova RENAME TO FormacaoMembros"
                    };

                    foreach (string sqlMig in migracaoMembros)
                    {
                        using var cmdMig = new SqliteCommand(sqlMig, connection, transacao);
                        cmdMig.ExecuteNonQuery();
                    }

                    transacao.Commit();
                }

                using (var fkOn = new SqliteCommand("PRAGMA foreign_keys = ON;", connection))
                    fkOn.ExecuteNonQuery();
            }

            try
            {
                using var alterCmd = new SqliteCommand("ALTER TABLE Alunos ADD COLUMN NumeroChamada INTEGER DEFAULT 0", connection);
                alterCmd.ExecuteNonQuery();
            }
            catch { }

            try
            {
                using var alterFaltas = new SqliteCommand("ALTER TABLE FaltasSessao ADD COLUMN Justificada INTEGER DEFAULT 0", connection);
                alterFaltas.ExecuteNonQuery();
            }
            catch { }
        }

        // ==================== TURMAS ====================

        public static List<Turma> ListarTurmas()
        {
            var lista = new List<Turma>();
            using var connection = AbrirConexao();

            string sql = @"
                SELECT t.Id, t.Nome, COUNT(a.Id) AS TotalAlunos
                FROM Turmas t
                LEFT JOIN Alunos a ON a.TurmaId = t.Id
                GROUP BY t.Id, t.Nome
                ORDER BY t.Nome COLLATE NOCASE";

            using var cmd = new SqliteCommand(sql, connection);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Turma
                {
                    Id = reader.GetInt32(0),
                    Nome = reader.GetString(1),
                    TotalAlunos = reader.GetInt32(2)
                });
            }

            return lista;
        }

        public static (bool Sucesso, int Id, string Erro) CriarTurma(string nome)
        {
            string nomeLimpo = nome.Trim();
            if (string.IsNullOrWhiteSpace(nomeLimpo))
                return (false, 0, "Digite um nome válido para a turma.");

            using var connection = AbrirConexao();

            using (var check = new SqliteCommand("SELECT COUNT(1) FROM Turmas WHERE Nome = @nome COLLATE NOCASE", connection))
            {
                check.Parameters.AddWithValue("@nome", nomeLimpo);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return (false, 0, $"Já existe uma turma chamada \"{nomeLimpo}\".");
            }

            using var insert = new SqliteCommand("INSERT INTO Turmas (Nome) VALUES (@nome); SELECT last_insert_rowid();", connection);
            insert.Parameters.AddWithValue("@nome", nomeLimpo);
            int novoId = Convert.ToInt32(insert.ExecuteScalar());
            return (true, novoId, "");
        }

        public static (bool Sucesso, string Erro) RenomearTurma(int turmaId, string novoNome)
        {
            string nomeLimpo = novoNome.Trim();
            if (string.IsNullOrWhiteSpace(nomeLimpo))
                return (false, "Digite um nome válido para a turma.");

            using var connection = AbrirConexao();

            using (var check = new SqliteCommand("SELECT COUNT(1) FROM Turmas WHERE Nome = @nome COLLATE NOCASE AND Id != @id", connection))
            {
                check.Parameters.AddWithValue("@nome", nomeLimpo);
                check.Parameters.AddWithValue("@id", turmaId);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return (false, $"Já existe outra turma chamada \"{nomeLimpo}\".");
            }

            using var update = new SqliteCommand("UPDATE Turmas SET Nome = @nome WHERE Id = @id", connection);
            update.Parameters.AddWithValue("@nome", nomeLimpo);
            update.Parameters.AddWithValue("@id", turmaId);
            update.ExecuteNonQuery();
            return (true, "");
        }

        public static void ExcluirTurma(int turmaId)
        {
            using var connection = AbrirConexao();
            using var cmd = new SqliteCommand("DELETE FROM Turmas WHERE Id = @id", connection);
            cmd.Parameters.AddWithValue("@id", turmaId);
            cmd.ExecuteNonQuery();
        }

        // ==================== ALUNOS ====================

        public static List<Aluno> ListarAlunosPorTurma(int turmaId)
        {
            var lista = new List<Aluno>();
            using var connection = AbrirConexao();

            string sql = @"
                SELECT Id, TurmaId, IFNULL(NumeroChamada, 0), Nome
                FROM Alunos
                WHERE TurmaId = @turmaId
                ORDER BY CASE WHEN IFNULL(NumeroChamada, 0) > 0 THEN 0 ELSE 1 END,
                         IFNULL(NumeroChamada, 0),
                         Nome COLLATE NOCASE";

            using var cmd = new SqliteCommand(sql, connection);
            cmd.Parameters.AddWithValue("@turmaId", turmaId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                lista.Add(new Aluno
                {
                    Id = reader.GetInt32(0),
                    TurmaId = reader.GetInt32(1),
                    NumeroChamada = reader.GetInt32(2),
                    Nome = reader.GetString(3)
                });
            }

            return lista;
        }

        public static (int Adicionados, int Ignorados) AdicionarAlunosEmLote(int turmaId, IEnumerable<string> nomesBrutos)
        {
            int adicionados = 0;
            int ignorados = 0;

            using var connection = AbrirConexao();
            var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var cmdLer = new SqliteCommand("SELECT Nome FROM Alunos WHERE TurmaId = @turmaId", connection))
            {
                cmdLer.Parameters.AddWithValue("@turmaId", turmaId);
                using var reader = cmdLer.ExecuteReader();
                while (reader.Read())
                {
                    existentes.Add(reader.GetString(0).Trim());
                }
            }

            using var transacao = connection.BeginTransaction();
            using var cmdInsert = new SqliteCommand("INSERT INTO Alunos (TurmaId, NumeroChamada, Nome) VALUES (@turmaId, 0, @nome)", connection, transacao);
            var paramTurma = cmdInsert.Parameters.Add("@turmaId", SqliteType.Integer);
            var paramNome = cmdInsert.Parameters.Add("@nome", SqliteType.Text);
            paramTurma.Value = turmaId;

            foreach (string linha in nomesBrutos)
            {
                string nomeLimpo = linha.Trim();
                if (string.IsNullOrWhiteSpace(nomeLimpo)) continue;

                if (existentes.Contains(nomeLimpo))
                {
                    ignorados++;
                    continue;
                }

                paramNome.Value = nomeLimpo;
                cmdInsert.ExecuteNonQuery();
                existentes.Add(nomeLimpo);
                adicionados++;
            }

            transacao.Commit();
            return (adicionados, ignorados);
        }

        public static (bool Sucesso, string Erro) RenomearAluno(int alunoId, int turmaId, string novoNome)
        {
            string nomeLimpo = novoNome.Trim();
            if (string.IsNullOrWhiteSpace(nomeLimpo))
                return (false, "Digite um nome válido para o aluno.");

            using var connection = AbrirConexao();

            using (var check = new SqliteCommand("SELECT COUNT(1) FROM Alunos WHERE TurmaId = @turmaId AND Nome = @nome COLLATE NOCASE AND Id != @id", connection))
            {
                check.Parameters.AddWithValue("@turmaId", turmaId);
                check.Parameters.AddWithValue("@nome", nomeLimpo);
                check.Parameters.AddWithValue("@id", alunoId);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return (false, $"Já existe um aluno chamado \"{nomeLimpo}\" nesta turma.");
            }

            using var update = new SqliteCommand("UPDATE Alunos SET Nome = @nome WHERE Id = @id", connection);
            update.Parameters.AddWithValue("@nome", nomeLimpo);
            update.Parameters.AddWithValue("@id", alunoId);
            update.ExecuteNonQuery();
            return (true, "");
        }

        public static void AtualizarNumeroAluno(int alunoId, int novoNumero)
        {
            using var connection = AbrirConexao();
            using var update = new SqliteCommand("UPDATE Alunos SET NumeroChamada = @num WHERE Id = @id", connection);
            update.Parameters.AddWithValue("@num", Math.Max(0, novoNumero));
            update.Parameters.AddWithValue("@id", alunoId);
            update.ExecuteNonQuery();
        }

        public static void ExcluirAluno(int alunoId)
        {
            using var connection = AbrirConexao();
            using var cmd = new SqliteCommand("DELETE FROM Alunos WHERE Id = @id", connection);
            cmd.Parameters.AddWithValue("@id", alunoId);
            cmd.ExecuteNonQuery();
        }

        // ==================== IMPORTAÇÃO CSV (EVALBEE E PADRÃO SIMPLES) ====================

        public static bool LerEValidarCsvTurmas(
            string caminhoArquivo,
            out List<(int NumeroChamada, string Turma, string Aluno)> registros,
            out string motivoErro)
        {
            registros = new List<(int NumeroChamada, string Turma, string Aluno)>();
            motivoErro = "";

            string conteudo;
            try
            {
                byte[] bytes = File.ReadAllBytes(caminhoArquivo);

                // Remove BOM UTF-8 diretamente nos bytes brutos
                int inicio = 0;
                if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                {
                    inicio = 3;
                }

                try
                {
                    var utf8Estrito = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                    conteudo = utf8Estrito.GetString(bytes, inicio, bytes.Length - inicio);
                }
                catch (DecoderFallbackException)
                {
                    conteudo = Encoding.Latin1.GetString(bytes, inicio, bytes.Length - inicio);
                }
            }
            catch (Exception ex)
            {
                motivoErro = $"Não foi possível ler o arquivo CSV.\n\nDetalhe: {ex.Message}";
                return false;
            }

            conteudo = conteudo.TrimStart('\uFEFF', '\u200B');

            string[] linhasBrutas = conteudo.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

            int indiceCabecalho = -1;
            for (int i = 0; i < linhasBrutas.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(linhasBrutas[i]))
                {
                    indiceCabecalho = i;
                    break;
                }
            }

            if (indiceCabecalho == -1)
            {
                motivoErro = "O arquivo CSV está vazio.";
                return false;
            }

            string linhaCabecalho = linhasBrutas[indiceCabecalho];
            char separador = linhaCabecalho.Contains(';') ? ';' : (linhaCabecalho.Contains(',') ? ',' : '\0');

            if (separador == '\0')
            {
                motivoErro = "Separador de colunas não reconhecido. Use vírgula (,) ou ponto e vírgula (;).";
                return false;
            }

            List<string> cabecalhos = DividirLinhaCsv(linhaCabecalho, separador);
            int colRollNo = -1;
            int colTurma = -1;
            int colAluno = -1;

            for (int c = 0; c < cabecalhos.Count; c++)
            {
                // Corrige eventual BOM/mojibake também no cabeçalho antes de limpar
                string col = CorrigirMojibakeUtf8(cabecalhos[c])
                    .Trim('\uFEFF', '\u200B', ' ', '\t', '"')
                    .Replace(" ", "")
                    .Replace("_", "")
                    .Replace(".", "")
                    .Replace("-", "")
                    .Replace("º", "")
                    .Replace("°", "")
                    .ToUpperInvariant();

                if (col is "ROLLNO" or "ROLL" or "NUMERO" or "NÚMERO" or "NUM" or "NO" or "N" or "#" or "CHAMADA")
                    colRollNo = c;
                else if (col is "CLASS" or "TURMA")
                    colTurma = c;
                else if (col is "NAME" or "NOME" or "ALUNO")
                    colAluno = c;
            }

            if (colTurma == -1 || colAluno == -1)
            {
                motivoErro = "Cabeçalho inválido!\n\nO arquivo CSV precisa conter as colunas **CLASS** (ou **Turma**) e **NAME** (ou **Nome** / **Aluno**) na primeira linha.";
                return false;
            }

            int colMinima = Math.Max(colTurma, colAluno);

            for (int i = indiceCabecalho + 1; i < linhasBrutas.Length; i++)
            {
                string linha = linhasBrutas[i];
                if (string.IsNullOrWhiteSpace(linha)) continue;

                List<string> campos = DividirLinhaCsv(linha, separador);

                if (campos.All(c => string.IsNullOrWhiteSpace(c))) continue;

                if (campos.Count <= colMinima)
                {
                    motivoErro = $"Linha {i + 1}: quantidade de colunas insuficiente.";
                    return false;
                }

                string turma = CorrigirMojibakeUtf8(campos[colTurma].Trim());
                string aluno = CorrigirMojibakeUtf8(campos[colAluno].Trim());

                int rollNo = 0;
                if (colRollNo >= 0 && colRollNo < campos.Count)
                {
                    string textoRoll = CorrigirMojibakeUtf8(campos[colRollNo])
                        .Trim('\uFEFF', '\u200B', ' ', '\t', '"', '.');
                    int.TryParse(textoRoll, out rollNo);
                }

                if (string.IsNullOrWhiteSpace(turma))
                {
                    motivoErro = $"Linha {i + 1}: o campo Turma/CLASS está vazio.";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(aluno))
                {
                    motivoErro = $"Linha {i + 1}: o campo Nome/NAME está vazio.";
                    return false;
                }

                registros.Add((rollNo, turma, aluno));
            }

            if (registros.Count == 0)
            {
                motivoErro = "O arquivo CSV contém apenas o cabeçalho e nenhum aluno para importar.";
                return false;
            }

            return true;
        }

        private static string CorrigirMojibakeUtf8(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return texto;

            bool temNaoAscii = false;
            foreach (char c in texto)
            {
                if (c > 0xFF) return texto;
                if (c >= 0x80) temNaoAscii = true;
            }

            if (!temNaoAscii) return texto;

            try
            {
                byte[] bytesLatin1 = Encoding.Latin1.GetBytes(texto);
                var utf8Estrito = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
                return utf8Estrito.GetString(bytesLatin1);
            }
            catch (DecoderFallbackException)
            {
                return texto;
            }
        }

        private static List<string> DividirLinhaCsv(string linha, char separador)
        {
            var campos = new List<string>();
            var atual = new StringBuilder();
            bool entreAspas = false;

            for (int i = 0; i < linha.Length; i++)
            {
                char ch = linha[i];

                if (entreAspas)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < linha.Length && linha[i + 1] == '"')
                        {
                            atual.Append('"');
                            i++;
                        }
                        else
                        {
                            entreAspas = false;
                        }
                    }
                    else
                    {
                        atual.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        entreAspas = true;
                    }
                    else if (ch == separador)
                    {
                        campos.Add(atual.ToString());
                        atual.Clear();
                    }
                    else
                    {
                        atual.Append(ch);
                    }
                }
            }

            campos.Add(atual.ToString());
            return campos;
        }

        public static (int TurmasCriadas, int AlunosAdicionados, int DuplicadosIgnorados, int? PrimeiraTurmaId)
            ImportarTurmasEAlunosCsv(List<(int NumeroChamada, string Turma, string Aluno)> registros)
        {
            int turmasCriadas = 0;
            int alunosAdicionados = 0;
            int duplicadosIgnorados = 0;
            int? primeiraTurmaId = null;

            using var connection = AbrirConexao();

            var mapaTurmas = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            using (var cmdTurmas = new SqliteCommand("SELECT Id, Nome FROM Turmas", connection))
            using (var reader = cmdTurmas.ExecuteReader())
            {
                while (reader.Read())
                {
                    mapaTurmas[reader.GetString(1).Trim()] = reader.GetInt32(0);
                }
            }

            // Mapa: TurmaId -> (NomeAluno -> AlunoId)
            var alunosPorTurma = new Dictionary<int, Dictionary<string, int>>();
            using (var cmdAlunos = new SqliteCommand("SELECT Id, TurmaId, Nome FROM Alunos", connection))
            using (var reader = cmdAlunos.ExecuteReader())
            {
                while (reader.Read())
                {
                    int alunoId = reader.GetInt32(0);
                    int tId = reader.GetInt32(1);
                    string nomeAluno = reader.GetString(2).Trim();

                    if (!alunosPorTurma.TryGetValue(tId, out var mapaAlunos))
                    {
                        mapaAlunos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                        alunosPorTurma[tId] = mapaAlunos;
                    }
                    mapaAlunos[nomeAluno] = alunoId;
                }
            }

            using var transacao = connection.BeginTransaction();

            using var cmdInsertTurma = new SqliteCommand(
                "INSERT INTO Turmas (Nome) VALUES (@nome); SELECT last_insert_rowid();",
                connection, transacao);
            var pNomeTurma = cmdInsertTurma.Parameters.Add("@nome", SqliteType.Text);

            using var cmdInsertAluno = new SqliteCommand(
                "INSERT INTO Alunos (TurmaId, NumeroChamada, Nome) VALUES (@turmaId, @rollNo, @nome); SELECT last_insert_rowid();",
                connection, transacao);
            var pTurmaId = cmdInsertAluno.Parameters.Add("@turmaId", SqliteType.Integer);
            var pRollNo = cmdInsertAluno.Parameters.Add("@rollNo", SqliteType.Integer);
            var pNomeAluno = cmdInsertAluno.Parameters.Add("@nome", SqliteType.Text);

            using var cmdAtualizarRoll = new SqliteCommand(
                "UPDATE Alunos SET NumeroChamada = @rollNo WHERE Id = @id",
                connection, transacao);
            var pRollUpdate = cmdAtualizarRoll.Parameters.Add("@rollNo", SqliteType.Integer);
            var pIdUpdate = cmdAtualizarRoll.Parameters.Add("@id", SqliteType.Integer);

            foreach (var (rollNo, turmaNome, alunoNome) in registros)
            {
                if (!mapaTurmas.TryGetValue(turmaNome, out int turmaId))
                {
                    pNomeTurma.Value = turmaNome;
                    turmaId = Convert.ToInt32(cmdInsertTurma.ExecuteScalar());
                    mapaTurmas[turmaNome] = turmaId;
                    alunosPorTurma[turmaId] = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    turmasCriadas++;
                }

                primeiraTurmaId ??= turmaId;

                if (!alunosPorTurma.TryGetValue(turmaId, out var mapaAlunos))
                {
                    mapaAlunos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    alunosPorTurma[turmaId] = mapaAlunos;
                }

                if (mapaAlunos.TryGetValue(alunoNome, out int alunoExistenteId))
                {
                    if (rollNo > 0)
                    {
                        pRollUpdate.Value = rollNo;
                        pIdUpdate.Value = alunoExistenteId;
                        cmdAtualizarRoll.ExecuteNonQuery();
                    }
                    duplicadosIgnorados++;
                    continue;
                }

                pTurmaId.Value = turmaId;
                pRollNo.Value = rollNo;
                pNomeAluno.Value = alunoNome;
                int novoAlunoId = Convert.ToInt32(cmdInsertAluno.ExecuteScalar());

                mapaAlunos[alunoNome] = novoAlunoId;
                alunosAdicionados++;
            }

            transacao.Commit();
            return (turmasCriadas, alunosAdicionados, duplicadosIgnorados, primeiraTurmaId);


        }

        // ==================== FORMAÇÕES DE EQUIPES (ETAPA 2) ====================

        public static List<FormacaoEquipes> ListarFormacoes()
        {
            var lista = new List<FormacaoEquipes>();
            using var connection = AbrirConexao();

            string sql = @"
                SELECT f.Id, f.Codigo, f.TurmaId, t.Nome, f.NomesEquipes, f.CoresEquipes, f.DataCriacao
                FROM FormacoesEquipes f
                INNER JOIN Turmas t ON t.Id = f.TurmaId
                ORDER BY f.Id DESC";

            using var cmd = new SqliteCommand(sql, connection);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string[] nomes = reader.GetString(4).Split('|');
                string[] cores = reader.GetString(5).Split('|');

                lista.Add(new FormacaoEquipes
                {
                    Id = reader.GetInt32(0),
                    Codigo = reader.GetString(1),
                    TurmaId = reader.GetInt32(2),
                    NomeTurma = reader.GetString(3),
                    NomesEquipes = nomes.Length == 4 ? nomes : new[] { "Equipe 1", "Equipe 2", "Equipe 3", "Equipe 4" },
                    CoresEquipes = cores.Length == 4 ? cores : new[] { "#FFe3262e", "#FF0094D9", "#FF27ae60", "#FFFFD42A" },
                    DataCriacao = reader.GetString(6)
                });
            }

            return lista;
        }

        public static FormacaoEquipes? ObterFormacaoCompleta(int formacaoId)
        {
            using var connection = AbrirConexao();

            FormacaoEquipes? formacao = null;
            string sqlHeader = @"
                SELECT f.Id, f.Codigo, f.TurmaId, t.Nome, f.NomesEquipes, f.CoresEquipes, f.DataCriacao
                FROM FormacoesEquipes f
                INNER JOIN Turmas t ON t.Id = f.TurmaId
                WHERE f.Id = @id";

            using (var cmd = new SqliteCommand(sqlHeader, connection))
            {
                cmd.Parameters.AddWithValue("@id", formacaoId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    string[] nomes = reader.GetString(4).Split('|');
                    string[] cores = reader.GetString(5).Split('|');

                    formacao = new FormacaoEquipes
                    {
                        Id = reader.GetInt32(0),
                        Codigo = reader.GetString(1),
                        TurmaId = reader.GetInt32(2),
                        NomeTurma = reader.GetString(3),
                        NomesEquipes = nomes.Length == 4 ? nomes : new[] { "Equipe 1", "Equipe 2", "Equipe 3", "Equipe 4" },
                        CoresEquipes = cores.Length == 4 ? cores : new[] { "#FFe3262e", "#FF0094D9", "#FF27ae60", "#FFFFD42A" },
                        DataCriacao = reader.GetString(6)
                    };
                }
            }

            if (formacao == null) return null;

            string sqlMembros = @"
                SELECT m.AlunoId, IFNULL(a.NumeroChamada, 0), IFNULL(a.Nome, 'CORINGA'), m.IndiceEquipe, m.OrdemSorteada
                FROM FormacaoMembros m
                LEFT JOIN Alunos a ON a.Id = m.AlunoId
                WHERE m.FormacaoId = @formacaoId
                ORDER BY m.IndiceEquipe ASC, m.OrdemSorteada ASC";

            using (var cmd = new SqliteCommand(sqlMembros, connection))
            {
                cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    bool ehCoringa = reader.IsDBNull(0);
                    formacao.Membros.Add(new FormacaoMembroInfo
                    {
                        AlunoId = ehCoringa ? 0 : reader.GetInt32(0),
                        NumeroChamada = reader.GetInt32(1),
                        NomeAluno = ehCoringa ? "CORINGA" : reader.GetString(2),
                        IndiceEquipe = reader.GetInt32(3),
                        OrdemSorteada = reader.GetInt32(4)
                    });
                }
            }

            return formacao;
        }

        public static string SugerirProximoCodigo(int turmaId, string nomeTurma)
        {
            int mes = DateTime.Now.Month;
            string trimestre = mes <= 5 ? "T1" : (mes <= 8 ? "T2" : "T3");

            // No padrão do Ivo (601, 702, 902), usa apenas o dígito do ano (6, 7, 9)
            string nomeLimpo = nomeTurma.Trim();
            string prefixoAno = (nomeLimpo.Length >= 3 && nomeLimpo.All(char.IsDigit))
                ? nomeLimpo[0].ToString()
                : nomeLimpo;

            string prefixo = $"{prefixoAno}-{trimestre}-JPR";

            using var connection = AbrirConexao();
            var codigosExistentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var cmd = new SqliteCommand("SELECT Codigo FROM FormacoesEquipes WHERE TurmaId = @turmaId", connection))
            {
                cmd.Parameters.AddWithValue("@turmaId", turmaId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    codigosExistentes.Add(reader.GetString(0).Trim());
                }
            }

            for (int n = 1; n <= 99; n++)
            {
                string candidato = $"{prefixo}{n:D2}";
                if (!codigosExistentes.Contains(candidato))
                    return candidato;
            }

            return $"{prefixo}01";
        }

        public static (bool Sucesso, int Id, string Erro) SalvarFormacao(
                    int formacaoId,
                    string codigo,
                    int turmaId,
                    string[] nomesEquipes,
                    string[] coresEquipes,
                    List<(int IndiceEquipe, int? AlunoId, int OrdemSorteada)> membros)
        {
            string codigoLimpo = codigo.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(codigoLimpo))
                return (false, 0, "Digite um código válido para a formação (ex: 9-T3-JPR01).");

            using var connection = AbrirConexao();

            using (var check = new SqliteCommand(
                "SELECT COUNT(1) FROM FormacoesEquipes WHERE Codigo = @codigo COLLATE NOCASE AND TurmaId = @turmaId AND Id != @id",
                connection))
            {
                check.Parameters.AddWithValue("@codigo", codigoLimpo);
                check.Parameters.AddWithValue("@turmaId", turmaId);
                check.Parameters.AddWithValue("@id", formacaoId);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return (false, 0, $"Já existe uma formação com o código \"{codigoLimpo}\" nesta turma.");
            }

            string nomesStr = string.Join("|", nomesEquipes);
            string coresStr = string.Join("|", coresEquipes);

            using var transacao = connection.BeginTransaction();
            int idFinal = formacaoId;

            if (formacaoId <= 0)
            {
                string sqlInsert = @"
                    INSERT INTO FormacoesEquipes (Codigo, TurmaId, NomesEquipes, CoresEquipes, DataCriacao)
                    VALUES (@codigo, @turmaId, @nomes, @cores, @data);
                    SELECT last_insert_rowid();";

                using var cmd = new SqliteCommand(sqlInsert, connection, transacao);
                cmd.Parameters.AddWithValue("@codigo", codigoLimpo);
                cmd.Parameters.AddWithValue("@turmaId", turmaId);
                cmd.Parameters.AddWithValue("@nomes", nomesStr);
                cmd.Parameters.AddWithValue("@cores", coresStr);
                cmd.Parameters.AddWithValue("@data", DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                idFinal = Convert.ToInt32(cmd.ExecuteScalar());
            }
            else
            {
                string sqlUpdate = @"
                    UPDATE FormacoesEquipes
                    SET Codigo = @codigo, NomesEquipes = @nomes, CoresEquipes = @cores
                    WHERE Id = @id";

                using var cmd = new SqliteCommand(sqlUpdate, connection, transacao);
                cmd.Parameters.AddWithValue("@codigo", codigoLimpo);
                cmd.Parameters.AddWithValue("@nomes", nomesStr);
                cmd.Parameters.AddWithValue("@cores", coresStr);
                cmd.Parameters.AddWithValue("@id", formacaoId);
                cmd.ExecuteNonQuery();

                using var cmdLimpar = new SqliteCommand("DELETE FROM FormacaoMembros WHERE FormacaoId = @id", connection, transacao);
                cmdLimpar.Parameters.AddWithValue("@id", formacaoId);
                cmdLimpar.ExecuteNonQuery();
            }

            using var cmdMembro = new SqliteCommand(
                "INSERT INTO FormacaoMembros (FormacaoId, IndiceEquipe, AlunoId, OrdemSorteada) VALUES (@formId, @eq, @alunoId, @ordem)",
                connection, transacao);

            var pFormId = cmdMembro.Parameters.Add("@formId", SqliteType.Integer);
            var pEq = cmdMembro.Parameters.Add("@eq", SqliteType.Integer);
            var pAlunoId = cmdMembro.Parameters.Add("@alunoId", SqliteType.Integer);
            var pOrdem = cmdMembro.Parameters.Add("@ordem", SqliteType.Integer);
            pFormId.Value = idFinal;

            foreach (var (indiceEquipe, alunoId, ordem) in membros)
            {
                pEq.Value = indiceEquipe;
                pAlunoId.Value = (alunoId.HasValue && alunoId.Value > 0) ? alunoId.Value : DBNull.Value;
                pOrdem.Value = ordem;
                cmdMembro.ExecuteNonQuery();
            }

            transacao.Commit();
            return (true, idFinal, "");
        }

        public static void ExcluirFormacao(int formacaoId)
        {
            using var connection = AbrirConexao();
            using var cmd = new SqliteCommand("DELETE FROM FormacoesEquipes WHERE Id = @id", connection);
            cmd.Parameters.AddWithValue("@id", formacaoId);
            cmd.ExecuteNonQuery();
        }

        // ==================== SESSÕES POR DATA E FALTAS (ETAPA 3) ====================

        public static int ObterOuCriarSessaoDoDia(int formacaoId, int partidaSalvaId, string dataSessao)
        {
            using var connection = AbrirConexao();

            string sqlBuscar = @"
                SELECT Id FROM SessoesPartida
                WHERE FormacaoId = @formacaoId
                  AND PartidaSalvaId = @partidaId
                  AND DataSessao = @data
                LIMIT 1";

            using (var cmd = new SqliteCommand(sqlBuscar, connection))
            {
                cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                cmd.Parameters.AddWithValue("@partidaId", partidaSalvaId);
                cmd.Parameters.AddWithValue("@data", dataSessao);
                var existente = cmd.ExecuteScalar();
                if (existente != null && existente != DBNull.Value)
                    return Convert.ToInt32(existente);
            }

            string sqlInserir = @"
                INSERT INTO SessoesPartida (FormacaoId, PartidaSalvaId, DataSessao, PontosEq1, PontosEq2, PontosEq3, PontosEq4)
                VALUES (@formacaoId, @partidaId, @data, 0, 0, 0, 0);
                SELECT last_insert_rowid();";

            using (var cmd = new SqliteCommand(sqlInserir, connection))
            {
                cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                cmd.Parameters.AddWithValue("@partidaId", partidaSalvaId);
                cmd.Parameters.AddWithValue("@data", dataSessao);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public static void IncrementarPontoSessao(int sessaoId, int indiceEquipe)
        {
            if (sessaoId <= 0 || indiceEquipe < 0 || indiceEquipe > 3) return;

            string coluna = indiceEquipe switch
            {
                0 => "PontosEq1",
                1 => "PontosEq2",
                2 => "PontosEq3",
                _ => "PontosEq4"
            };

            using var connection = AbrirConexao();
            using var cmd = new SqliteCommand($"UPDATE SessoesPartida SET {coluna} = {coluna} + 1 WHERE Id = @id", connection);
            cmd.Parameters.AddWithValue("@id", sessaoId);
            cmd.ExecuteNonQuery();
        }

        public static Dictionary<int, bool> ListarFaltasSessao(int sessaoId)
        {
            var faltas = new Dictionary<int, bool>();
            if (sessaoId <= 0) return faltas;

            using var connection = AbrirConexao();
            using var cmd = new SqliteCommand(
                "SELECT AlunoId, IFNULL(Justificada, 0) FROM FaltasSessao WHERE SessaoId = @sessaoId",
                connection);
            cmd.Parameters.AddWithValue("@sessaoId", sessaoId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                faltas[reader.GetInt32(0)] = reader.GetInt32(1) != 0;
            }

            return faltas;
        }

        public static void SalvarFaltasSessao(int sessaoId, Dictionary<int, bool> faltas)
        {
            if (sessaoId <= 0) return;

            using var connection = AbrirConexao();
            using var transacao = connection.BeginTransaction();

            using (var cmdLimpar = new SqliteCommand("DELETE FROM FaltasSessao WHERE SessaoId = @sessaoId", connection, transacao))
            {
                cmdLimpar.Parameters.AddWithValue("@sessaoId", sessaoId);
                cmdLimpar.ExecuteNonQuery();
            }

            using var cmdInsert = new SqliteCommand(
                "INSERT OR IGNORE INTO FaltasSessao (SessaoId, AlunoId, Justificada) VALUES (@sessaoId, @alunoId, @justificada)",
                connection, transacao);
            var pSessao = cmdInsert.Parameters.Add("@sessaoId", SqliteType.Integer);
            var pAluno = cmdInsert.Parameters.Add("@alunoId", SqliteType.Integer);
            var pJustificada = cmdInsert.Parameters.Add("@justificada", SqliteType.Integer);
            pSessao.Value = sessaoId;

            foreach (var par in faltas)
            {
                if (par.Key <= 0) continue;
                pAluno.Value = par.Key;
                pJustificada.Value = par.Value ? 1 : 0;
                cmdInsert.ExecuteNonQuery();
            }

            transacao.Commit();
        }

        // ==================== RESULTADOS / LOG POR DATAS (ETAPA 4) ====================

        public static List<SessaoResultadoInfo> ListarSessoesComFaltasPorFormacao(int formacaoId)
        {
            var sessoes = new List<SessaoResultadoInfo>();
            if (formacaoId <= 0) return sessoes;

            using var connection = AbrirConexao();

            string sqlSessoes = @"
                SELECT Id, IFNULL(PartidaSalvaId, 0), DataSessao,
                       IFNULL(PontosEq1, 0), IFNULL(PontosEq2, 0), IFNULL(PontosEq3, 0), IFNULL(PontosEq4, 0)
                FROM SessoesPartida
                WHERE FormacaoId = @formacaoId
                ORDER BY Id ASC";

            using (var cmd = new SqliteCommand(sqlSessoes, connection))
            {
                cmd.Parameters.AddWithValue("@formacaoId", formacaoId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    sessoes.Add(new SessaoResultadoInfo
                    {
                        SessaoId = reader.GetInt32(0),
                        PartidaSalvaId = reader.GetInt32(1),
                        DataSessao = reader.GetString(2),
                        PontosEquipes = new[]
                        {
                            reader.GetInt32(3),
                            reader.GetInt32(4),
                            reader.GetInt32(5),
                            reader.GetInt32(6)
                        }
                    });
                }
            }

            foreach (var sessao in sessoes)
            {
                using var cmdFaltas = new SqliteCommand(
                    "SELECT AlunoId, IFNULL(Justificada, 0) FROM FaltasSessao WHERE SessaoId = @sessaoId",
                    connection);
                cmdFaltas.Parameters.AddWithValue("@sessaoId", sessao.SessaoId);

                using var readerFaltas = cmdFaltas.ExecuteReader();
                while (readerFaltas.Read())
                {
                    sessao.Faltas[readerFaltas.GetInt32(0)] = readerFaltas.GetInt32(1) != 0;
                }
            }

            return sessoes;
        }

    }
}