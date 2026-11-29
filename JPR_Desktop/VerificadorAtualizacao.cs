using System;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace JPR_Desktop
{
    public class ResultadoAtualizacao
    {
        public bool TemAtualizacao { get; set; }
        public bool HouveErro { get; set; }
        public string VersaoAtual { get; set; } = "1.0.0";
        public string VersaoNova { get; set; } = "";
        public string Novidades { get; set; } = "";
        public string UrlDownload { get; set; } = "";
        public string MensagemErro { get; set; } = "";
    }

    public static class VerificadorAtualizacao
    {
        private const string USUARIO_GITHUB = "chronoambulus";
        private const string REPOSITORIO_GITHUB = "JPR_Desktop";

        private static readonly HttpClient httpClient = CriarHttpClient();

        private static HttpClient CriarHttpClient()
        {
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(8)
            };
            // A API do GitHub exige um User-Agent obrigatório (sem isso, retorna erro 403)
            client.DefaultRequestHeaders.UserAgent.ParseAdd("JPR_Desktop-Updater/1.0");
            client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
            return client;
        }

        public static string ObterVersaoAtual()
        {
            Version? v = Assembly.GetExecutingAssembly().GetName().Version;
            if (v == null) return "1.0.0";
            return $"{v.Major}.{v.Minor}.{(v.Build >= 0 ? v.Build : 0)}";
        }

        public static async Task<ResultadoAtualizacao> VerificarAsync()
        {
            string versaoAtualStr = ObterVersaoAtual();
            var resultado = new ResultadoAtualizacao { VersaoAtual = versaoAtualStr };

            try
            {
                string urlApi = $"https://api.github.com/repos/{USUARIO_GITHUB}/{REPOSITORIO_GITHUB}/releases/latest";
                using HttpResponseMessage resposta = await httpClient.GetAsync(urlApi);

                if (resposta.StatusCode == HttpStatusCode.NotFound)
                {
                    resultado.HouveErro = true;
                    resultado.MensagemErro = "Nenhuma versão publicada foi encontrada no repositório ainda.";
                    return resultado;
                }

                resposta.EnsureSuccessStatusCode();

                string json = await resposta.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                string tagName = root.TryGetProperty("tag_name", out var propTag) ? (propTag.GetString() ?? "") : "";
                string htmlUrl = root.TryGetProperty("html_url", out var propUrl) ? (propUrl.GetString() ?? "") : "";
                string body = root.TryGetProperty("body", out var propBody) ? (propBody.GetString() ?? "") : "";

                string urlDownload = htmlUrl;
                if (root.TryGetProperty("assets", out var propAssets) && propAssets.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement asset in propAssets.EnumerateArray())
                    {
                        string nomeArquivo = asset.TryGetProperty("name", out var propNome) ? (propNome.GetString() ?? "") : "";
                        string urlDireta = asset.TryGetProperty("browser_download_url", out var propDownload) ? (propDownload.GetString() ?? "") : "";

                        if (nomeArquivo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(urlDireta))
                        {
                            urlDownload = urlDireta;
                            break;
                        }
                    }
                }

                // Remove o prefixo "v" ou "V" da tag (ex: "v1.0.1" -> "1.0.1")
                string versaoRemotaLimpa = tagName.Trim().TrimStart('v', 'V');

                if (Version.TryParse(versaoAtualStr, out Version? vAtual) &&
                    Version.TryParse(versaoRemotaLimpa, out Version? vRemota))
                {
                    resultado.VersaoNova = versaoRemotaLimpa;
                    resultado.UrlDownload = urlDownload;
                    resultado.Novidades = body.Trim();
                    resultado.TemAtualizacao = vRemota > vAtual;
                }
                else
                {
                    resultado.HouveErro = true;
                    resultado.MensagemErro = $"Não foi possível interpretar o número da versão publicada ({tagName}).";
                }
            }
            catch (TaskCanceledException)
            {
                resultado.HouveErro = true;
                resultado.MensagemErro = "Tempo esgotado ao conectar com o servidor de atualizações. Verifique sua conexão com a internet.";
            }
            catch (HttpRequestException)
            {
                resultado.HouveErro = true;
                resultado.MensagemErro = "Sem conexão com a internet ou não foi possível acessar o GitHub no momento.";
            }
            catch (Exception ex)
            {
                resultado.HouveErro = true;
                resultado.MensagemErro = $"Erro ao verificar atualizações: {ex.Message}";
            }

            return resultado;
        }
    }
}