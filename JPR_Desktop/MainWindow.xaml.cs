using Linearstar.Windows.RawInput;
using Linearstar.Windows.RawInput.Native;
using Microsoft.Win32;
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;


namespace JPR_Desktop
{
    public partial class MainWindow : Window
    {
        private string idEquipe1 = "";
        private string idEquipe2 = "";
        private string idEquipe3 = "";
        private string idEquipe4 = "";
        private int etapaMapeamento = 1;
        private FiltroBotoesGigantes? filtroBotoesGigantes;


        private string[] nomesEquipes = new string[4];
        private Color[] coresEquipes = { (Color)ColorConverter.ConvertFromString("#e3262e"),
                                         (Color)ColorConverter.ConvertFromString("#0094D9"),
                                         (Color)ColorConverter.ConvertFromString("#27ae60"),
                                         (Color)ColorConverter.ConvertFromString("#FFD42A") };

        private Random random = new Random();
        private MediaPlayer somRoundStart = new MediaPlayer();
        private MediaPlayer somBip = new MediaPlayer();
        private MediaPlayer somFa = new MediaPlayer();
        private MediaPlayer somCorrect = new MediaPlayer();
        private MediaPlayer somMilho = new MediaPlayer();
        private MediaPlayer somBuzzer = new MediaPlayer();
        private MediaPlayer somBGM = new MediaPlayer();
        private MediaPlayer somIntro = new MediaPlayer();

        // Começa em 1.5 (que é o equivalente a 100 no slider)
        private double volumeGlobal = 1.5;
        private double volumeGlobalBGM = 0.4;
        /* private bool bgmEmDucking = false;

        private void AplicarDuckingBGM(bool ativar)
        {
            bgmEmDucking = ativar;
            if (somBGM != null)
            {
                somBGM.Volume = ativar ? volumeGlobalBGM * 0.5 : volumeGlobalBGM;
            }
        } */

        private int contadorDuckingBGM = 0;

        private void AtualizarVolumeDuckingBGM()
        {
            double volumeAlvo = contadorDuckingBGM > 0
                ? volumeGlobalBGM * 0.5
                : volumeGlobalBGM;

            if (somIntro != null) somIntro.Volume = volumeAlvo;
            if (somBGM != null) somBGM.Volume = volumeAlvo;
        }

        private void AplicarDuckingBGM(bool ativar)
        {
            if (ativar)
                contadorDuckingBGM++;
            else
                contadorDuckingBGM = Math.Max(0, contadorDuckingBGM - 1);

            AtualizarVolumeDuckingBGM();
        }

        private class ItemRevisao
        {
            public Pergunta Pergunta { get; set; } = new Pergunta();
            public List<System.Windows.Controls.CheckBox> CheckBoxes { get; set; } = new List<System.Windows.Controls.CheckBox>();
        }
        private List<ItemRevisao> itensRevisao = new List<ItemRevisao>();
        private class ItemEdicao
        {
            public int IdPergunta { get; set; }
            public List<System.Windows.Controls.CheckBox> CheckBoxes { get; set; } = new List<System.Windows.Controls.CheckBox>();
            public System.Windows.Controls.TextBox TxtNovosTemas { get; set; } = new System.Windows.Controls.TextBox();
        }
        private List<ItemEdicao> itensEdicao = new List<ItemEdicao>();
        public MainWindow()
        {
            InitializeComponent();
            filtroBotoesGigantes = new FiltroBotoesGigantes(() =>
            IsActive &&
            OverlayAlerta.Visibility != Visibility.Visible &&
            (estadoAtual == EstadoJogo.Calibracao || estadoAtual == EstadoJogo.Valendo));
            RepositorioPerguntas.InicializarBanco();
            RepositorioConfiguracoes.InicializarBanco();
            GerenciadorSaves.InicializarTabelas();
            RepositorioTurmasEquipes.InicializarTabelas();
            OrganizarPastasDeAudio();
            SizeChanged += (s, e) => GarantirBotaoPainelDentroDaTela();

            PosicionarNaTelaPrincipal();

            // CARREGA A CONFIGURAÇÃO DE TELA CHEIA
            bool iniciarEmTelaCheia = RepositorioConfiguracoes.Ler("TelaCheia", "Sim") == "Sim";
            CheckTelaCheia.IsChecked = iniciarEmTelaCheia;
            AplicarModoTela(iniciarEmTelaCheia);
            // 2. Busca o volume salvo. O "100" é o padrão caso o professor nunca tenha ajustado
            string volumeSalvo = RepositorioConfiguracoes.Ler("VolumeEfeitos", "100");

            if (double.TryParse(volumeSalvo, out double valorVolume))
            {
                // Isso automaticamente acionará o SliderVolume_ValueChanged
                SliderVolume.Value = valorVolume;
            }

            string volumeBgmSalvo = RepositorioConfiguracoes.Ler("VolumeBGM", "100");
            if (int.TryParse(volumeBgmSalvo, out int valorVolumeBgm))
            {
                SliderVolumeBGM.Value = valorVolumeBgm;
            }
            CarregarAudios();
            TocarBGM(somIntro);
            TxtVersaoSobre.Text = $"Versão {VerificadorAtualizacao.ObterVersaoAtual()}";
            Loaded += async (s, e) => await VerificarAtualizacoesAsync(silencioso: true);
        }

        private void AbrirEfeitoSilencioso(MediaPlayer player, string caminho)
        {
            if (!System.IO.File.Exists(caminho)) return;
            player.Stop();
            player.IsMuted = true;
            player.Volume = 0;
            player.Open(new Uri(caminho));
            player.Stop();
        }

        private void CarregarAudios()
        {
            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");

            // Efeitos sonoros abertos mutados para evitar qualquer vazamento de pre-roll na inicialização
            string nomeRoundStart = RepositorioConfiguracoes.Ler("Audio_roundstart", "Padrão");
            nomeRoundStart = nomeRoundStart == "Padrão" ? "roundstart.mp3" : nomeRoundStart;
            AbrirEfeitoSilencioso(somRoundStart, System.IO.Path.Combine(pastaMidias, "roundstart", nomeRoundStart));

            string nomeBip = RepositorioConfiguracoes.Ler("Audio_bip", "Padrão");
            nomeBip = nomeBip == "Padrão" ? "bip.mp3" : nomeBip;
            AbrirEfeitoSilencioso(somBip, System.IO.Path.Combine(pastaMidias, "bip", nomeBip));

            string nomeFa = RepositorioConfiguracoes.Ler("Audio_fa", "Padrão");
            nomeFa = nomeFa == "Padrão" ? "fa.mp3" : nomeFa;
            AbrirEfeitoSilencioso(somFa, System.IO.Path.Combine(pastaMidias, "fa", nomeFa));

            string nomeMilho = RepositorioConfiguracoes.Ler("Audio_milho", "Padrão");
            nomeMilho = nomeMilho == "Padrão" ? "milho.mp3" : nomeMilho;
            AbrirEfeitoSilencioso(somMilho, System.IO.Path.Combine(pastaMidias, "milho", nomeMilho));

            string nomeCorrect = RepositorioConfiguracoes.Ler("Audio_correct", "Padrão");
            nomeCorrect = nomeCorrect == "Padrão" ? "correct.mp3" : nomeCorrect;
            AbrirEfeitoSilencioso(somCorrect, System.IO.Path.Combine(pastaMidias, "correct", nomeCorrect));

            string nomeBuzzer = RepositorioConfiguracoes.Ler("Audio_buzzer", "Padrão");
            nomeBuzzer = nomeBuzzer == "Padrão" ? "buzzer.mp3" : nomeBuzzer;
            AbrirEfeitoSilencioso(somBuzzer, System.IO.Path.Combine(pastaMidias, "buzzer", nomeBuzzer));

            string nomeIntro = RepositorioConfiguracoes.Ler(@"Audio_BGM\intro", "Padrão");
            nomeIntro = nomeIntro == "Padrão" ? "intro.mp3" : nomeIntro;
            string caminhoIntro = System.IO.Path.Combine(pastaMidias, "BGM", "intro", nomeIntro);
            if (System.IO.File.Exists(caminhoIntro))
            {
                somIntro.Open(new Uri(caminhoIntro));
                somIntro.MediaEnded += (s, e) => { somIntro.Position = TimeSpan.Zero; somIntro.Play(); };
            }

            string nomeBGM = RepositorioConfiguracoes.Ler(@"Audio_BGM\bgm-perguntas", "Padrão");
            nomeBGM = nomeBGM == "Padrão" ? "bgm-perguntas.mp3" : nomeBGM;
            string caminhoBGM = System.IO.Path.Combine(pastaMidias, "BGM", "bgm-perguntas", nomeBGM);
            if (System.IO.File.Exists(caminhoBGM))
            {
                somBGM.Open(new Uri(caminhoBGM));
                somBGM.MediaEnded += (s, e) => { somBGM.Position = TimeSpan.Zero; somBGM.Play(); };
            }
        }

        private void TocarAudio(MediaPlayer player) //esta função serve apenas para os efeitos sonoros
        {
            try
            {
                player.IsMuted = false;
                player.Volume = volumeGlobal;
                player.Position = TimeSpan.Zero;
                player.Play();
            }
            catch { }
        }
        private void TocarBGM(System.Windows.Media.MediaPlayer player) // esta função serve para as músicas
        {
            try
            {
                player.Volume = volumeGlobalBGM;
              //  player.Position = TimeSpan.Zero;
                player.Play();
            }
            catch { }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            RawInputDevice.RegisterDevice(HidUsageAndPage.Keyboard, RawInputDeviceFlags.None, hwnd);
            HwndSource.FromHwnd(hwnd)?.AddHook(Hook);
        }

        private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wparam, IntPtr lparam, ref bool handled)
        {
            if (msg == 0x00FF)
            {
                var data = RawInputData.FromHandle(lparam);
                if (data is RawInputKeyboardData keyboardData)
                {
                    int flag = (int)keyboardData.Keyboard.Flags;
                    if ((flag == 0 || flag == 2) && keyboardData.Keyboard.VirutalKey == 13)
                    {
                      /*  string info = $"Flag: {flag} ({keyboardData.Keyboard.Flags})"; // teste de tecla enter
                        System.Diagnostics.Debug.WriteLine(info);
                        if (estadoAtual == EstadoJogo.Calibracao) { TextoInstrucao.Text = info; return IntPtr.Zero; }*/

                        string idApertado = data.Device?.DevicePath ?? "";
                        if (string.IsNullOrEmpty(idApertado)) return IntPtr.Zero;

                        if (estadoAtual == EstadoJogo.Calibracao)
                        {
                            TratarMapeamento(idApertado);
                        }
                        else if (estadoAtual == EstadoJogo.Valendo)
                        {
                            IdentificarEquipe(idApertado);
                        }
                    }
                }
            }
            return IntPtr.Zero;
        }

        private void TratarMapeamento(string idApertado)
        {
            if (etapaMapeamento == 1)
            {
                idEquipe1 = idApertado;
                etapaMapeamento++;
                TextoInstrucao.Text = "Aperte o botão gigante da EQUIPE 2";
            }
            else if (etapaMapeamento == 2 && idApertado != idEquipe1)
            {
                idEquipe2 = idApertado;
                etapaMapeamento++;
                TextoInstrucao.Text = "Aperte o botão gigante da EQUIPE 3";
            }
            else if (etapaMapeamento == 3 && idApertado != idEquipe1 && idApertado != idEquipe2)
            {
                idEquipe3 = idApertado;
                etapaMapeamento++;
                TextoInstrucao.Text = "Aperte o botão gigante da EQUIPE 4";
            }
            else if (etapaMapeamento == 4 && idApertado != idEquipe1 && idApertado != idEquipe2 && idApertado != idEquipe3)
            {
                idEquipe4 = idApertado;
                TextoInstrucao.Text = "Calibração concluída!\n\nPressione ESPAÇO no teclado para iniciar a partida.";
                estadoAtual = EstadoJogo.Travado;
            }
        }

        private enum EstadoJogo { Calibracao, Vinheta, LendoPergunta, Preparado, Contagem, Valendo, MostrandoEquipe, Travado, Respondendo }
        private EstadoJogo estadoAtual = EstadoJogo.Calibracao;

        // Variáveis de Controle da Partida
        private List<Pergunta> perguntasPartida = new List<Pergunta>();
        private int indexPerguntaAtual = 0;
        private int passoLeitura = 0;
        private int[] pontosEquipes = { 0, 0, 0, 0 };
        private int partidaAtualId = -1; // -1 significa Novo Jogo
        private string turmaAtual = "";
        private string packAtual = "";
        private int formacaoAtualId = 0;
        private string codigoFormacaoAtual = "";
        private FormacaoEquipes? formacaoAtual = null;
        private int sessaoAtualId = 0;

        private string dataSessaoAtual = "";
        private Dictionary<int, bool> faltasSessaoAtual = new Dictionary<int, bool>();
        private bool voltarParaPreJogoAoSairEquipes = false;
        private JanelaChamada? janelaChamada;
        private bool chamadaEstavaVisivelAntesAlerta = false;
        private JanelaRoleta? janelaRoleta;
        private bool roletaEstavaVisivelAntesAlerta = false;
        private Border? placarDropdownAtual = null;
        private bool isSubstituindoPerguntasSave = false;
        private bool[] equipePodeResponder = { true, true, true, true };
        private int equipeRespondendoIndex = -1;
        private int tentativasRodada = 0;

        private async void Nav_ParaPreJogo(object sender, RoutedEventArgs e)
        {
            partidaAtualId = -1;
            isSubstituindoPerguntasSave = false;
            turmaAtual = "";
            packAtual = "";
            formacaoAtualId = 0;
            codigoFormacaoAtual = "";
            formacaoAtual = null;
            sessaoAtualId = 0;
            faltasSessaoAtual.Clear();
            TxtTurma.Text = "";
            TxtTurma.IsReadOnly = false;

            await CarregarTelaPreJogoAsync(selecionarFormacaoId: null);
        }

        private async Task CarregarTelaPreJogoAsync(int? selecionarFormacaoId)
        {
            OcultarTodasTelas();
            TelaPreJogo.Visibility = Visibility.Visible;

            MostrarLoading("Carregando temas, packs e formações...");
            try
            {
                var dados = await Task.Run(() =>
                {
                    var temas = RepositorioPerguntas.ObterTemas();
                    var packs = RepositorioPerguntas.ObterPacks();
                    var formacoes = RepositorioTurmasEquipes.ListarFormacoes();
                    return (temas, packs, formacoes);
                });
                OcultarLoading();

                ComboTema.ItemsSource = dados.temas;
                ComboPack.ItemsSource = dados.packs;
                if (ComboTema.Items.Count > 0) ComboTema.SelectedIndex = 0;
                if (ComboPack.Items.Count > 0) ComboPack.SelectedIndex = 0;

                var opcoesFormacao = new List<FormacaoEquipes>
                {
                    new FormacaoEquipes { Id = 0 }
                };
                opcoesFormacao.AddRange(dados.formacoes);

                ComboFormacaoPreJogo.SelectionChanged -= ComboFormacaoPreJogo_SelectionChanged;
                ComboFormacaoPreJogo.ItemsSource = opcoesFormacao;

                FormacaoEquipes? alvo = selecionarFormacaoId.HasValue && selecionarFormacaoId.Value > 0
                    ? opcoesFormacao.FirstOrDefault(f => f.Id == selecionarFormacaoId.Value)
                    : opcoesFormacao[0];

                ComboFormacaoPreJogo.SelectedItem = alvo ?? opcoesFormacao[0];
                ComboFormacaoPreJogo.IsEnabled = !isSubstituindoPerguntasSave;
                ComboFormacaoPreJogo.SelectionChanged += ComboFormacaoPreJogo_SelectionChanged;

                AplicarFormacaoSelecionadaNoPreJogo(ComboFormacaoPreJogo.SelectedItem as FormacaoEquipes);
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar opções da partida.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ComboFormacaoPreJogo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            AplicarFormacaoSelecionadaNoPreJogo(ComboFormacaoPreJogo.SelectedItem as FormacaoEquipes);
        }

        private void AplicarFormacaoSelecionadaNoPreJogo(FormacaoEquipes? formacao)
        {
            if (formacao != null && formacao.Id > 0)
            {
                formacaoAtualId = formacao.Id;
                codigoFormacaoAtual = formacao.Codigo;

                TxtTurma.Text = formacao.NomeTurma;
                TxtTurma.IsReadOnly = true;

                NomeEq1.Text = formacao.NomesEquipes[0];
                NomeEq2.Text = formacao.NomesEquipes[1];
                NomeEq3.Text = formacao.NomesEquipes[2];
                NomeEq4.Text = formacao.NomesEquipes[3];

                CorEq1.SelectedColor = (Color)ColorConverter.ConvertFromString(formacao.CoresEquipes[0]);
                CorEq2.SelectedColor = (Color)ColorConverter.ConvertFromString(formacao.CoresEquipes[1]);
                CorEq3.SelectedColor = (Color)ColorConverter.ConvertFromString(formacao.CoresEquipes[2]);
                CorEq4.SelectedColor = (Color)ColorConverter.ConvertFromString(formacao.CoresEquipes[3]);
            }
            else
            {
                formacaoAtualId = 0;
                codigoFormacaoAtual = "";
                TxtTurma.IsReadOnly = false;
            }
        }

        private void BtnCriarEditarFormacaoPreJogo_Click(object sender, RoutedEventArgs e)
        {
            voltarParaPreJogoAoSairEquipes = true;
            Nav_ParaEquipes(sender, e);
        }

        private async void BtnVoltarEquipes_Click(object sender, RoutedEventArgs e)
        {
            if (voltarParaPreJogoAoSairEquipes)
            {
                voltarParaPreJogoAoSairEquipes = false;
                int? idParaSelecionar = formacaoEditandoId > 0
                    ? formacaoEditandoId
                    : (formacaoAtualId > 0 ? formacaoAtualId : null);

                await CarregarTelaPreJogoAsync(selecionarFormacaoId: idParaSelecionar);
            }
            else
            {
                Nav_ParaMenuTurmas(sender, e);
            }
        }

        // Completa a lista até a quantidade desejada, repetindo perguntas do pool se necessário
        private int PreencherComRepeticoesSeNecessario(List<Pergunta> listaAtual, List<Pergunta> poolDisponivel, int quantidadeAlvo)
        {
            int repetidas = 0;
            if (poolDisponivel.Count == 0) return 0;

            // 1. Primeiro completa com perguntas ainda não usadas
            var idsExistentes = new HashSet<int>(listaAtual.Select(p => p.Id));
            var ineditas = poolDisponivel
                .Where(p => !idsExistentes.Contains(p.Id))
                .OrderBy(x => Guid.NewGuid())
                .ToList();

            int faltando = quantidadeAlvo - listaAtual.Count;
            if (faltando > 0 && ineditas.Count > 0)
            {
                listaAtual.AddRange(ineditas.Take(faltando));
            }

            // 2. Se ainda faltar (pack/tema tem menos questões que o pedido), completa repetindo
            while (listaAtual.Count < quantidadeAlvo)
            {
                var embaralhadas = poolDisponivel.OrderBy(x => Guid.NewGuid()).ToList();
                foreach (var p in embaralhadas)
                {
                    if (listaAtual.Count >= quantidadeAlvo) break;
                    listaAtual.Add(p);
                    repetidas++;
                }
            }

            return repetidas;
        }

        private async void Nav_ParaCalibracao(object? sender, RoutedEventArgs? e)
        {
            if (partidaAtualId == -1 || isSubstituindoPerguntasSave)
            {
                string temaFiltro = ComboTema.SelectedItem?.ToString() ?? "";
                string packFiltro = ComboPack.SelectedItem?.ToString() ?? "";
                int.TryParse(TxtQuantidade.Text, out int qtd);
                if (qtd <= 0) qtd = 10;

                var todas = RepositorioPerguntas.FiltrarPerguntas("Tema", temaFiltro);
                if (todas.Count == 0 && !string.IsNullOrWhiteSpace(packFiltro))
                {
                    todas = RepositorioPerguntas.FiltrarPerguntas("Pack", packFiltro);
                }

                if (todas.Count == 0)
                {
                    await MostrarAlerta("Não há perguntas disponíveis com este Tema ou Pack.", "Aviso");
                    return;
                }

                perguntasPartida = new List<Pergunta>();
                int repetidas = PreencherComRepeticoesSeNecessario(perguntasPartida, todas, qtd);

                if (repetidas > 0)
                {
                    MessageBoxResult continuar = await MostrarAlerta(
                        $"Este tema/pack possui apenas {todas.Count} pergunta(s) disponível(is) para as {qtd} selecionadas.\n\n{repetidas} pergunta(s) serão repetida(s) para completar a partida.\n\nDeseja continuar mesmo assim?",
                        "Aviso",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (continuar != MessageBoxResult.Yes) return;
                }

                packAtual = !string.IsNullOrWhiteSpace(perguntasPartida[0].PackVisual)
                    ? perguntasPartida[0].PackVisual
                    : packFiltro;

                if (!isSubstituindoPerguntasSave)
                {
                    pontosEquipes = new int[] { 0, 0, 0, 0 };
                }

                indexPerguntaAtual = 0;
                isSubstituindoPerguntasSave = false;
            }

            nomesEquipes[0] = string.IsNullOrWhiteSpace(NomeEq1.Text) ? "Equipe 1" : NomeEq1.Text;
            nomesEquipes[1] = string.IsNullOrWhiteSpace(NomeEq2.Text) ? "Equipe 2" : NomeEq2.Text;
            nomesEquipes[2] = string.IsNullOrWhiteSpace(NomeEq3.Text) ? "Equipe 3" : NomeEq3.Text;
            nomesEquipes[3] = string.IsNullOrWhiteSpace(NomeEq4.Text) ? "Equipe 4" : NomeEq4.Text;
            if (CorEq1.SelectedColor.HasValue) coresEquipes[0] = CorEq1.SelectedColor.Value;
            if (CorEq2.SelectedColor.HasValue) coresEquipes[1] = CorEq2.SelectedColor.Value;
            if (CorEq3.SelectedColor.HasValue) coresEquipes[2] = CorEq3.SelectedColor.Value;
            if (CorEq4.SelectedColor.HasValue) coresEquipes[3] = CorEq4.SelectedColor.Value;

            turmaAtual = string.IsNullOrWhiteSpace(TxtTurma.Text) ? "Sem Turma" : TxtTurma.Text.Trim();

            MostrarLoading("Preparando partida e sessão do dia...");
            try
            {
                await Task.Run(() =>
                {
                    SalvarPartidaAtual();

                    if (formacaoAtualId > 0)
                    {
                        formacaoAtual = RepositorioTurmasEquipes.ObterFormacaoCompleta(formacaoAtualId);
                        if (formacaoAtual != null)
                        {
                            codigoFormacaoAtual = formacaoAtual.Codigo;
                            dataSessaoAtual = DateTime.Now.ToString("dd/MM/yyyy");
                            sessaoAtualId = RepositorioTurmasEquipes.ObterOuCriarSessaoDoDia(
                                formacaoAtualId,
                                partidaAtualId,
                                dataSessaoAtual);
                            faltasSessaoAtual = RepositorioTurmasEquipes.ListarFaltasSessao(sessaoAtualId);
                        }
                        else
                        {
                            formacaoAtualId = 0;
                            codigoFormacaoAtual = "";
                            sessaoAtualId = 0;
                            faltasSessaoAtual = new Dictionary<int, bool>();
                        }
                    }
                    else
                    {
                        formacaoAtual = null;
                        sessaoAtualId = 0;
                        dataSessaoAtual = "";
                        faltasSessaoAtual = new Dictionary<int, bool>();
                    }
                });
                OcultarLoading();
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao preparar a partida.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            somIntro.Stop();
            somIntro.Position = TimeSpan.Zero;
            TocarBGM(somBGM);

            OcultarTodasTelas();
            TelaCalibracao.Visibility = Visibility.Visible;
            etapaMapeamento = 1;
            estadoAtual = EstadoJogo.Calibracao;
            TextoInstrucao.Text = "Aperte o botão gigante da EQUIPE 1";
        }

        private void Nav_ParaSaves(object? sender, RoutedEventArgs? e)
        {
            OcultarTodasTelas();
            TelaSaves.Visibility = Visibility.Visible;
            PainelListaSaves.Children.Clear();

            var saves = GerenciadorSaves.ListarJogosSalvos();
            if (saves.Count == 0)
            {
                PainelListaSaves.Children.Add(new TextBlock { Text = "Nenhum jogo salvo encontrado.", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(20, 20, 20, 20) });
            }

            foreach (var save in saves)
            {
                Border caixa = new Border { Background = new SolidColorBrush(Colors.White), BorderBrush = new SolidColorBrush(Color.FromRgb(0, 110, 161)), BorderThickness = new Thickness(4, 0, 0, 0), Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(15) };
                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                string[] nomes = save.Nomes.Split('|');
                string[] pts = save.Pontos.Split('|');
                string infoFormacao = !string.IsNullOrWhiteSpace(save.CodigoFormacao)
                                    ? $"   |   Formação: {save.CodigoFormacao}"
                                    : "";
                string textoResumo = $"Turma: {save.Turma}{infoFormacao}\nSalvo em: {save.DataHora}\nProgresso: Pergunta {save.IndexAtual + 1}\nEquipes: {nomes[0]} ({pts[0]}) | {nomes[1]} ({pts[1]}) | {nomes[2]} ({pts[2]}) | {nomes[3]} ({pts[3]})"; grid.Children.Add(new TextBlock { Text = textoResumo, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)), VerticalAlignment = VerticalAlignment.Center });

                Button btnCarregar = new Button { Content = "CARREGAR", Background = new SolidColorBrush(Color.FromRgb(39, 174, 96)), Foreground = new SolidColorBrush(Colors.White), Padding = new Thickness(15, 5, 15, 5), FontWeight = FontWeights.Bold, Margin = new Thickness(10, 0, 10, 0), Cursor = Cursors.Hand }; btnCarregar.Click += (s, ev) => CarregarJogo(save);
                Grid.SetColumn(btnCarregar, 1);
                grid.Children.Add(btnCarregar);

                Button btnExcluir = new Button { Content = "X", Background = new SolidColorBrush(Color.FromRgb(227, 38, 46)), Foreground = new SolidColorBrush(Colors.White), Padding = new Thickness(15, 5, 15, 5), FontWeight = FontWeights.Bold, Cursor = Cursors.Hand };

                // MÁGICA: Adiciona a confirmação assíncrona antes de deletar!
                btnExcluir.Click += async (s, ev) =>
                {
                    MessageBoxResult confirmar = await MostrarAlerta($"Tem certeza que deseja excluir a partida salva de {save.DataHora}?", "Atenção", MessageBoxButton.YesNo);

                    if (confirmar == MessageBoxResult.Yes)
                    {
                        MostrarLoading("Excluindo jogo salvo...");

                        try
                        {
                            await System.Threading.Tasks.Task.Run(() =>
                                GerenciadorSaves.ExcluirSave(save.Id));

                            OcultarLoading();
                            Nav_ParaSaves(null, null); // Recarrega a lista
                        }
                        catch (Exception ex)
                        {
                            OcultarLoading();
                            await MostrarAlerta($"Erro ao excluir o jogo salvo.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                };

                Grid.SetColumn(btnExcluir, 2);
                grid.Children.Add(btnExcluir);

                caixa.Child = grid;
                PainelListaSaves.Children.Add(caixa);
            }
        }

        private async void CarregarJogo(GerenciadorSaves.SaveGame save)
        {
            string[] idsSorteados = save.IdsSorteados.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            int totalOriginal = idsSorteados.Length;

            // 1. Monta os slots mantendo cada pergunta sobrevivente exatamente na sua posição original
            Pergunta?[] slots = new Pergunta?[totalOriginal];
            for (int i = 0; i < totalOriginal; i++)
            {
                if (int.TryParse(idsSorteados[i], out int idPergunta))
                {
                    slots[i] = RepositorioPerguntas.BuscarPerguntaPorId(idPergunta);
                }
            }

            // Descobre o pack do save (pelo campo salvo ou pela primeira pergunta sobrevivente)
            Pergunta? primeiraSobrevivente = slots.FirstOrDefault(s => s != null);
            string packAlvo = !string.IsNullOrWhiteSpace(save.Pack)
                ? save.Pack
                : (primeiraSobrevivente?.PackVisual ?? "");

            // Carrega os dados das equipes, placar e turma do save
            partidaAtualId = save.Id;
            turmaAtual = save.Turma;
            packAtual = packAlvo;
            TxtTurma.Text = save.Turma;
            formacaoAtualId = save.FormacaoId;
            codigoFormacaoAtual = save.CodigoFormacao;

            string[] pts = save.Pontos.Split('|');
            for (int i = 0; i < 4; i++) pontosEquipes[i] = int.Parse(pts[i]);

            string[] cs = save.Cores.Split('|');
            for (int i = 0; i < 4; i++) coresEquipes[i] = (Color)ColorConverter.ConvertFromString(cs[i]);

            string[] ns = save.Nomes.Split('|');
            for (int i = 0; i < 4; i++) nomesEquipes[i] = ns[i];

            NomeEq1.Text = nomesEquipes[0]; CorEq1.SelectedColor = coresEquipes[0];
            NomeEq2.Text = nomesEquipes[1]; CorEq2.SelectedColor = coresEquipes[1];
            NomeEq3.Text = nomesEquipes[2]; CorEq3.SelectedColor = coresEquipes[2];
            NomeEq4.Text = nomesEquipes[3]; CorEq4.SelectedColor = coresEquipes[3];

            // Busca o pool disponível no pack
            List<Pergunta> todasDoPack = !string.IsNullOrWhiteSpace(packAlvo)
                ? RepositorioPerguntas.FiltrarPerguntas("Pack", packAlvo)
                : new List<Pergunta>();

            // Se não há nenhuma pergunta no pack e nenhuma sobrevivente, oferece escolher outro tema/pack
            if (todasDoPack.Count == 0 && primeiraSobrevivente == null)
            {
                MessageBoxResult escolherOutro = await MostrarAlerta(
                    "Não há mais perguntas disponíveis no pack deste jogo salvo.\n\nDeseja escolher outro tema ou pack?",
                    "Aviso",
                    MessageBoxButton.YesNo);

                if (escolherOutro == MessageBoxResult.Yes)
                {
                    isSubstituindoPerguntasSave = true;
                    await CarregarTelaPreJogoAsync(selecionarFormacaoId: formacaoAtualId > 0 ? formacaoAtualId : null);
                    return;
                }
                else
                {
                    MessageBoxResult confirmarExclusao = await MostrarAlerta(
                        "Tem certeza?\n\nSe decidir não escolher outro pack, este savegame será deletado.",
                        "Atenção",
                        MessageBoxButton.YesNo);

                    if (confirmarExclusao == MessageBoxResult.Yes)
                    {
                        MostrarLoading("Excluindo jogo salvo...");

                        try
                        {
                            await System.Threading.Tasks.Task.Run(() =>
                                GerenciadorSaves.ExcluirSave(save.Id));

                            OcultarLoading();
                            Nav_ParaSaves(null, null);
                        }
                        catch (Exception ex)
                        {
                            OcultarLoading();
                            await MostrarAlerta($"Erro ao excluir o jogo salvo.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    return;
                }
            }

            // Pool de reposição: usa o pack (ou as próprias sobreviventes como fallback se o pack não existir mais)
            List<Pergunta> poolReposicao = todasDoPack.Count > 0
                ? todasDoPack
                : slots.Where(s => s != null).Select(s => s!).ToList();

            // Preserva exatamente o índice onde o jogo parou
            int indexAlvo = totalOriginal > 0 ? Math.Clamp(save.IndexAtual, 0, totalOriginal - 1) : 0;

            // Controla quais IDs já estão ocupando os slots para priorizar inéditas
            HashSet<int> idsEmUso = new HashSet<int>(slots.Where(s => s != null).Select(s => s!.Id));
            Queue<Pergunta> filaIneditas = new Queue<Pergunta>(
                poolReposicao.Where(p => !idsEmUso.Contains(p.Id)).OrderBy(x => Guid.NewGuid()));

            int repetidasNoSave = 0;

            // 2. Repõe primeiro os buracos da pergunta atual em diante (indexAlvo .. fim)
            for (int i = indexAlvo; i < totalOriginal; i++)
            {
                if (slots[i] == null)
                {
                    if (filaIneditas.Count > 0)
                    {
                        slots[i] = filaIneditas.Dequeue();
                        idsEmUso.Add(slots[i]!.Id);
                    }
                    else
                    {
                        // Não há mais inéditas no pack: sorteia uma repetida do pool
                        slots[i] = poolReposicao[random.Next(poolReposicao.Count)];
                        repetidasNoSave++;
                    }
                }
            }

            // 3. Preenche eventuais buracos ANTERIORES ao indexAlvo só para manter a posição da pergunta atual intacta
            for (int i = 0; i < indexAlvo; i++)
            {
                if (slots[i] == null)
                {
                    slots[i] = filaIneditas.Count > 0
                        ? filaIneditas.Dequeue()
                        : poolReposicao[0];
                }
            }

            // Aviso com opção de continuar ou cancelar se houve repetição nas perguntas restantes
            if (repetidasNoSave > 0)
            {
                MessageBoxResult continuar = await MostrarAlerta(
                    $"Algumas perguntas salvas foram removidas e o pack possui apenas {poolReposicao.Count} pergunta(s) disponível(is) para completar a partida.\n\n{repetidasNoSave} pergunta(s) restante(s) serão repetida(s).\n\nDeseja continuar mesmo assim?",
                    "Aviso",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (continuar != MessageBoxResult.Yes) return;
            }

            perguntasPartida = slots.Select(s => s!).ToList();
            indexPerguntaAtual = indexAlvo;
            isSubstituindoPerguntasSave = false;

            Nav_ParaCalibracao(null, null);
        }

        private async void BtnRepetirEquipes_Click(object sender, RoutedEventArgs e)
        {
            var saves = GerenciadorSaves.ListarJogosSalvos();
            if (saves.Count > 0)
            {
                var ultimo = saves[0];

                if (ultimo.FormacaoId > 0 && ComboFormacaoPreJogo.ItemsSource is List<FormacaoEquipes> listaForms)
                {
                    var form = listaForms.FirstOrDefault(f => f.Id == ultimo.FormacaoId);
                    if (form != null)
                    {
                        ComboFormacaoPreJogo.SelectedItem = form;
                        await MostrarAlerta($"Formação \"{form.Codigo}\" (Turma {form.NomeTurma}) carregada com sucesso!", "Pronto", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                }

                string[] ns = ultimo.Nomes.Split('|');
                string[] cs = ultimo.Cores.Split('|');

                ComboFormacaoPreJogo.SelectedIndex = 0;
                TxtTurma.Text = ultimo.Turma;
                NomeEq1.Text = ns[0]; CorEq1.SelectedColor = (Color)ColorConverter.ConvertFromString(cs[0]);
                NomeEq2.Text = ns[1]; CorEq2.SelectedColor = (Color)ColorConverter.ConvertFromString(cs[1]);
                NomeEq3.Text = ns[2]; CorEq3.SelectedColor = (Color)ColorConverter.ConvertFromString(cs[2]);
                NomeEq4.Text = ns[3]; CorEq4.SelectedColor = (Color)ColorConverter.ConvertFromString(cs[3]);

                await MostrarAlerta("Nomes e cores das equipes carregados com sucesso!", "Pronto", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                await MostrarAlerta("Nenhum jogo anterior encontrado para copiar as equipes.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void AtualizarPlacarUI()
        {
            // Textos dos placares
            PlacarEq1.Text = $"{nomesEquipes[0]}: {pontosEquipes[0]}";
            PlacarEq2.Text = $"{nomesEquipes[1]}: {pontosEquipes[1]}";
            PlacarEq3.Text = $"{nomesEquipes[2]}: {pontosEquipes[2]}";
            PlacarEq4.Text = $"{nomesEquipes[3]}: {pontosEquipes[3]}";

            // Aplica as cores de fundo
            ((Border)PlacarEq1.Parent).Background = new SolidColorBrush(coresEquipes[0]);
            ((Border)PlacarEq2.Parent).Background = new SolidColorBrush(coresEquipes[1]);
            ((Border)PlacarEq3.Parent).Background = new SolidColorBrush(coresEquipes[2]);
            ((Border)PlacarEq4.Parent).Background = new SolidColorBrush(coresEquipes[3]);

            // Aplica a regra de contraste YIQ para a cor da fonte do placar
            PlacarEq1.Foreground = ObterCorContraste(coresEquipes[0]);
            PlacarEq2.Foreground = ObterCorContraste(coresEquipes[1]);
            PlacarEq3.Foreground = ObterCorContraste(coresEquipes[2]);
            PlacarEq4.Foreground = ObterCorContraste(coresEquipes[3]);
        }

        // Função auxiliar para calcular o YIQ e retornar Branco ou Cinza Escuro
        private SolidColorBrush ObterCorContraste(Color cor)
        {
            double yiq = ((cor.R * 299) + (cor.G * 587) + (cor.B * 114)) / 1000.0;
            return yiq >= 128 ? new SolidColorBrush(Color.FromRgb(51, 51, 51)) : new SolidColorBrush(Colors.White);
        }

        private void SalvarPartidaAtual()
        {
            string nomes = string.Join("|", nomesEquipes);
            string cores = string.Join("|", coresEquipes.Select(c => c.ToString()));
            string pontos = string.Join("|", pontosEquipes);
            string ids = string.Join(",", perguntasPartida.Where(p => p != null).Select(p => p.Id));

            partidaAtualId = GerenciadorSaves.SalvarPartida(
                partidaAtualId, turmaAtual, packAtual, nomes, cores, pontos, ids, indexPerguntaAtual,
                formacaoAtualId, codigoFormacaoAtual);
        }

        private void ResetarBloqueiosEquipes()
        {
            for (int i = 0; i < 4; i++) equipePodeResponder[i] = true;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if ((e.Key == Key.Enter || e.Key == Key.Return) &&
                OverlayAlerta.Visibility != Visibility.Visible &&
                (TelaCalibracao.Visibility == Visibility.Visible || TelaJogo.Visibility == Visibility.Visible))
            {
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        // LÓGICA DO ESPAÇO
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (OverlayAlerta.Visibility == Visibility.Visible) return;

            if (e.Key == Key.Space)
            {
                if (estadoAtual == EstadoJogo.Travado && TelaCalibracao.Visibility == Visibility.Visible)
                {
                    OcultarTodasTelas();
                    TelaJogo.Visibility = Visibility.Visible;
                    AtualizarPlacarUI();
                    ResetarBloqueiosEquipes();
                    ApresentarVinheta(); // Inicia mostrando a vinheta
                }
                else if (estadoAtual == EstadoJogo.Vinheta)
                {
                    IniciarLeituraPergunta(); // Sai da vinheta e mostra a pergunta
                }
                else if (estadoAtual == EstadoJogo.LendoPergunta)
                {
                    AvancarLeituraPergunta(); // Revela as alternativas A, B, C, D
                }
                else if (estadoAtual == EstadoJogo.Travado && TelaJogo.Visibility == Visibility.Visible) // Veio de um erro (duas equipes erraram)
                {
                    ApresentarVinheta(); // Mostra a vinheta da próxima pergunta
                }
                else if (estadoAtual == EstadoJogo.Preparado)
                {
                    PainelPergunta.Visibility = Visibility.Collapsed;
                    TextoPrincipal.Visibility = Visibility.Visible;
                    IniciarContagem(); // Começa o 3, 2, 1
                }
            }
        }

        private void FecharDropdownRepresentante()
        {
            if (BordaPopupRep != null)
            {
                BordaPopupRep.Visibility = Visibility.Collapsed;
            }
            placarDropdownAtual = null;
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            if (BordaPopupRep != null && BordaPopupRep.Visibility == Visibility.Visible &&
                !EhFilhoDe(e.OriginalSource as DependencyObject, BordaPopupRep, BordaPlacarEq1, BordaPlacarEq2, BordaPlacarEq3, BordaPlacarEq4))
            {
                FecharDropdownRepresentante();
            }

            base.OnPreviewMouseDown(e);
        }

        protected override void OnDeactivated(EventArgs e)
        {
            FecharDropdownRepresentante();
            base.OnDeactivated(e);
        }

        private void BordaPopupRep_Click(object sender, MouseButtonEventArgs e)
        {
            FecharDropdownRepresentante();
            e.Handled = true;
        }

        private void PlacarEquipe_Click(object sender, MouseButtonEventArgs e)
        {
            if (formacaoAtual == null) return;
            if (sender is not Border bordaPlacar || !int.TryParse(bordaPlacar.Tag?.ToString(), out int indiceEquipe)) return;

            e.Handled = true;

            if (BordaPopupRep.Visibility == Visibility.Visible && ReferenceEquals(placarDropdownAtual, bordaPlacar))
            {
                FecharDropdownRepresentante();
                return;
            }

            var rep = ObterRepresentanteAtualEquipe(indiceEquipe);
            AplicarEstiloRepresentantePopup(indiceEquipe, rep);

            BordaPopupRep.Visibility = Visibility.Visible;
            BordaPopupRep.UpdateLayout();
            double larguraCard = BordaPopupRep.ActualWidth > 0
                ? BordaPopupRep.ActualWidth
                : BordaPopupRep.DesiredSize.Width;

            Point pos = bordaPlacar.TranslatePoint(new Point(0, bordaPlacar.ActualHeight + 6), CanvasPopupRep);
            double left = pos.X;
            if (left + larguraCard > CanvasPopupRep.ActualWidth)
            {
                left = Math.Max(0, Math.Min(pos.X + bordaPlacar.ActualWidth, CanvasPopupRep.ActualWidth) - larguraCard);
            }

            Canvas.SetLeft(BordaPopupRep, left);
            Canvas.SetTop(BordaPopupRep, pos.Y);

            placarDropdownAtual = bordaPlacar;
        }

        private void ApresentarVinheta()
        {
            FecharDropdownRepresentante();
            AplicarDuckingBGM(false);
            if (indexPerguntaAtual >= perguntasPartida.Count)
            {
                MostrarAlerta("FIM DE JOGO!\nTodas as perguntas foram respondidas.", "Parabéns");
                Nav_ParaInicial(null, null);
                return;
            }

            estadoAtual = EstadoJogo.Vinheta;
            PainelVidro.Background = new SolidColorBrush(Color.FromArgb(153, 255, 255, 255));

            TextoPrincipal.Visibility = Visibility.Collapsed;
            PainelPergunta.Visibility = Visibility.Collapsed;
            PainelVinheta.Visibility = Visibility.Visible; // Revela a vinheta gigante

            TxtVinhetaNumero.Text = $"Pergunta {indexPerguntaAtual + 1}";
            AtualizarRepresentantesUI();
            TextoInstrucaoJogo.Text = "Pressione ESPAÇO para exibir o enunciado";
            TextoInstrucaoJogo.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
        }

        // 1. Inicia a aparição da Pergunta
        private void IniciarLeituraPergunta()
        {
            FecharDropdownRepresentante();
            AplicarDuckingBGM(false);
            estadoAtual = EstadoJogo.LendoPergunta;
            passoLeitura = 0;
            tentativasRodada = 0;
            PainelVidro.Background = new SolidColorBrush(Color.FromArgb(153, 255, 255, 255));

            // Aqui está a chave: Colapsa a Vinheta e o Texto Principal, e mostra só o Painel da Pergunta
            TextoPrincipal.Visibility = Visibility.Collapsed;
            PainelVinheta.Visibility = Visibility.Collapsed;
            PainelPergunta.Visibility = Visibility.Visible;

            TxtEnunciado.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));
            TxtContadorPergunta.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
            TextoInstrucaoJogo.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));

            Pergunta pAtual = perguntasPartida[indexPerguntaAtual];

            // Preenche o contador visual e o texto
            TxtContadorPergunta.Text = $"Pergunta {indexPerguntaAtual + 1} de {perguntasPartida.Count}";
            TxtEnunciado.Text = pAtual.Enunciado;
            somMilho.Position = TimeSpan.Zero; // Reseta o áudio para o início
            TocarAudio(somMilho); // Dispara o som

            // Embaralha as alternativas usando a lógica da Tag que fizemos
            List<string> altsSorteio = new List<string> { pAtual.Alt1, pAtual.Alt2, pAtual.Alt3, pAtual.Alt4 };
            altsSorteio = altsSorteio.OrderBy(x => Guid.NewGuid()).ToList();

            // Preenche os TextBlocks internos e oculta preservando a estrutura física do layout
            TxtAlt1.Text = "A) " + altsSorteio[0]; BtnAlt1.Tag = altsSorteio[0]; BtnAlt1.Visibility = Visibility.Hidden;
            TxtAlt2.Text = "B) " + altsSorteio[1]; BtnAlt2.Tag = altsSorteio[1]; BtnAlt2.Visibility = Visibility.Hidden;
            TxtAlt3.Text = "C) " + altsSorteio[2]; BtnAlt3.Tag = altsSorteio[2]; BtnAlt3.Visibility = Visibility.Hidden;
            TxtAlt4.Text = "D) " + altsSorteio[3]; BtnAlt4.Tag = altsSorteio[3]; BtnAlt4.Visibility = Visibility.Hidden;

            TextoInstrucaoJogo.Text = "Pressione ESPAÇO para mostrar as alternativas";
            AtualizarRepresentantesUI();
        }
        // Revela as alternativas passo a passo
        private void AvancarLeituraPergunta()
        {
            passoLeitura++;
            if (passoLeitura == 1) BtnAlt1.Visibility = Visibility.Visible;
            else if (passoLeitura == 2) BtnAlt2.Visibility = Visibility.Visible;
            else if (passoLeitura == 3) BtnAlt3.Visibility = Visibility.Visible;
            else if (passoLeitura == 4) BtnAlt4.Visibility = Visibility.Visible;
            else if (passoLeitura == 5)
            {
                // Após a letra D, o próximo espaço aciona o PREPARE-SE
                estadoAtual = EstadoJogo.Travado;
                ResetarRodada();
            }
        }

        // 2. Prepare-se
        private void ResetarRodada()
        {
            FecharDropdownRepresentante();
            AplicarDuckingBGM(true);
            estadoAtual = EstadoJogo.Preparado;
            PainelVidro.Background = new SolidColorBrush(Color.FromArgb(153, 255, 255, 255));
            PainelPergunta.Visibility = Visibility.Collapsed;
            TextoPrincipal.Visibility = Visibility.Visible;
            TextoPrincipal.Text = "PREPARE-SE";
            TextoPrincipal.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));

            TextoPrincipal.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = Colors.White,
                BlurRadius = 15,
                Opacity = 1.0,
                Direction = 0,
                ShadowDepth = 0
            };

            TextoInstrucaoJogo.Text = "Pressione ESPAÇO para iniciar a rodada";
            // Força a restauração da cor azul durante a repescagem e o reinício
            TextoInstrucaoJogo.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));

            TocarAudio(somRoundStart);
        }

        // 3. Contagem Randômica e JÁ
        private async void IniciarContagem()
        {
            estadoAtual = EstadoJogo.Contagem;
            TextoInstrucaoJogo.Text = "Aguarde o JÁ!...";

            TextoPrincipal.Text = "3"; TextoPrincipal.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFD42A")); TocarAudio(somBip);
            await Task.Delay(random.Next(1000, 5000));
            if (estadoAtual != EstadoJogo.Contagem) return;

            TextoPrincipal.Text = "2"; TocarAudio(somBip);
            await Task.Delay(random.Next(1000, 5000));
            if (estadoAtual != EstadoJogo.Contagem) return;

            TextoPrincipal.Text = "1"; TocarAudio(somBip);
            await Task.Delay(random.Next(500, 7000));
            if (estadoAtual != EstadoJogo.Contagem) return;

            estadoAtual = EstadoJogo.Valendo;
            TextoPrincipal.Text = "JÁ!"; TextoPrincipal.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0094D9"));
            TocarAudio(somFa);

            // Verifica quem não está bloqueado
            int aptos = equipePodeResponder.Count(x => x);
            if (aptos == 0)
            {
                await MostrarAlerta("Nenhuma equipe acertou! Passando para a próxima pergunta.", "Acabaram as chances");
                indexPerguntaAtual++;
                ResetarBloqueiosEquipes();
                SalvarPartidaAtual();
                IniciarLeituraPergunta();
            }
            else
            {
                TextoInstrucaoJogo.Text = $"Aguardando botoeiras... ({aptos} equipes aptas)";
            }
        }

        // 4. Identifica a equipe (mostra o nome por 3s com contraste responsivo antes da pergunta)
        private async void IdentificarEquipe(string idApertado)
        {
            int indexEquipe = -1;
            if (idApertado == idEquipe1) indexEquipe = 0;
            else if (idApertado == idEquipe2) indexEquipe = 1;
            else if (idApertado == idEquipe3) indexEquipe = 2;
            else if (idApertado == idEquipe4) indexEquipe = 3;

            if (indexEquipe != -1 && equipePodeResponder[indexEquipe])
            {
                estadoAtual = EstadoJogo.MostrandoEquipe;
                equipeRespondendoIndex = indexEquipe;
                TocarAudio(somCorrect);
                AplicarDuckingBGM(false);

                Color cor = coresEquipes[indexEquipe];
                PainelVidro.Background = new SolidColorBrush(Color.FromArgb(153, cor.R, cor.G, cor.B));

                // Cálculo de luminância YIQ (mesma lógica do jpr.html)
                double yiq = ((cor.R * 299) + (cor.G * 587) + (cor.B * 114)) / 1000.0;
                bool fundoClaro = yiq >= 128;
                SolidColorBrush corContraste = fundoClaro
                    ? new SolidColorBrush(Color.FromRgb(51, 51, 51))
                    : new SolidColorBrush(Colors.White);

                // 1) EXIBE O NOME DA EQUIPE POR 3 SEGUNDOS
                PainelPergunta.Visibility = Visibility.Collapsed;
                TextoPrincipal.Visibility = Visibility.Visible;
                TextoPrincipal.Text = nomesEquipes[indexEquipe].ToUpper();
                TextoPrincipal.Foreground = corContraste;

                // Sombra responsiva: escura para letra branca, branca para letra escura
                TextoPrincipal.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = fundoClaro ? Colors.White : Colors.Black,
                    BlurRadius = 15,
                    Opacity = fundoClaro ? 1.0 : 0.85,
                    Direction = 0,
                    ShadowDepth = 0
                };

                TextoInstrucaoJogo.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
                TextoInstrucaoJogo.Text = $"{nomesEquipes[indexEquipe]} BATEU PRIMEIRO!";

                await Task.Delay(3000);

                // Se o professor saiu da partida durante os 3 segundos, cancela a transição
                if (estadoAtual != EstadoJogo.MostrandoEquipe) return;

                // 2) REVELA A PERGUNTA E AS ALTERNATIVAS PARA O PROFESSOR JULGAR
                estadoAtual = EstadoJogo.Respondendo;
                TxtEnunciado.Foreground = corContraste;
                TxtContadorPergunta.Foreground = corContraste;

                TextoPrincipal.Visibility = Visibility.Collapsed;
                PainelPergunta.Visibility = Visibility.Visible;
                TextoInstrucaoJogo.Text = $"{nomesEquipes[indexEquipe]} VAI RESPONDER! Professor, clique na alternativa.";
            }
        }

        // 5. O Professor clica na alternativa (Julgamento)
        private void BtnAlternativa_Click(object sender, RoutedEventArgs e)
        {
            if (estadoAtual != EstadoJogo.Respondendo || equipeRespondendoIndex == -1) return;

            if (sender is not Button btnClicado) return;

            // Puxa o texto limpo (sem o "A) ") que guardamos de forma invisível
            string textoAlt = btnClicado.Tag?.ToString() ?? "";
            Pergunta pAtual = perguntasPartida[indexPerguntaAtual];

            if (textoAlt == pAtual.RespostaCorreta)
            {
                TocarAudio(somCorrect);
                pontosEquipes[equipeRespondendoIndex]++;
                if (sessaoAtualId > 0)
                {
                    RepositorioTurmasEquipes.IncrementarPontoSessao(sessaoAtualId, equipeRespondendoIndex);
                }
                AtualizarPlacarUI();
                SalvarPartidaAtual();
                //... resto do código permanece igual

                MostrarAlerta($"Correto! Ponto para {nomesEquipes[equipeRespondendoIndex]}.", "Acertou!", MessageBoxButton.OK, MessageBoxImage.Information);

                indexPerguntaAtual++;
                ResetarBloqueiosEquipes();
                SalvarPartidaAtual();
                ApresentarVinheta(); // Próxima questão
            }
            else
            {
                TocarAudio(somBuzzer); // Som de erro
                equipePodeResponder[equipeRespondendoIndex] = false; // Bloqueia esta equipe
                tentativasRodada++; // Registra a tentativa falha
                SalvarPartidaAtual();

                if (tentativasRodada >= 2)
                {
                    // Duas equipes erraram. Encerra a pergunta e passa para a próxima.
                    MostrarAlerta("Segunda tentativa incorreta! Nenhuma equipe pontuou.", "Fim da chance", MessageBoxButton.OK, MessageBoxImage.Warning);
                    indexPerguntaAtual++;
                    ResetarBloqueiosEquipes();
                    SalvarPartidaAtual();
                    ApresentarVinheta();
                }
                else
                {
                    // Primeira equipe errou. As outras têm direito a uma repescagem.
                    MostrarAlerta("Resposta Errada! As outras equipes têm direito a mais UMA tentativa.", "Atenção", MessageBoxButton.OK, MessageBoxImage.Warning);
                    estadoAtual = EstadoJogo.Travado;
                    ResetarRodada();
                }
            }
        }







        // ---- CONTROLES DE NAVEGAÇÃO DE TELAS ----

        private void OcultarTodasTelas()
        {
            TelaInicial.Visibility = Visibility.Collapsed;
            TelaPreJogo.Visibility = Visibility.Collapsed;
            TelaCalibracao.Visibility = Visibility.Collapsed;
            TelaJogo.Visibility = Visibility.Collapsed;
            TelaConfig.Visibility = Visibility.Collapsed;
            TelaRevisao.Visibility = Visibility.Collapsed;
            TelaSaves.Visibility = Visibility.Collapsed;
            TelaGerenciador.Visibility = Visibility.Collapsed; // Essa linha desliga a tela bugada!
            TelaAudios.Visibility = Visibility.Collapsed;
            TelaSobre.Visibility = Visibility.Collapsed;
            TelaTurmas.Visibility = Visibility.Collapsed;
            TelaEquipes.Visibility = Visibility.Collapsed;
            TelaResultados.Visibility = Visibility.Collapsed;
            TelaMenuQuestoes.Visibility = Visibility.Collapsed;
            TelaMenuTurmas.Visibility = Visibility.Collapsed;

            PainelVidro.Background = new SolidColorBrush(Color.FromArgb(153, 255, 255, 255)); // Reseta o fundo translúcido
        }

        private void Nav_ParaInicial(object? sender, RoutedEventArgs? e)
        {
            FecharDropdownRepresentante();
            // Quando volta para a tela inicial vindo de uma partida, a música do jogo para e é rebobinada
            if (somBGM != null)
            {
                AplicarDuckingBGM(false);
                somBGM.Stop();
                somBGM.Position = TimeSpan.Zero;
            }

            // Garante que o som da intro comece a tocar (ou CONTINÚE tocando se já estava)
            TocarBGM(somIntro);


            janelaChamada?.Hide();
            formacaoAtual = null;
            sessaoAtualId = 0;

            OcultarTodasTelas();
            TelaInicial.Visibility = Visibility.Visible;
            estadoAtual = EstadoJogo.Travado; // Pausa o hardware
        }
        private async void BtnSair_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult confirmar = await MostrarAlerta("Tem certeza que deseja sair do JPR?", "Sair", MessageBoxButton.YesNo);

            if (confirmar == MessageBoxResult.Yes)
            {
                System.Windows.Application.Current.Shutdown();
            }
        }

        private void Nav_ParaConfig(object? sender, System.Windows.RoutedEventArgs? e)
        {
            // MÁGICA: Se estávamos na Tela de Áudios e apertamos voltar, essa é a hora de salvar no banco!
            if (TelaAudios.Visibility == System.Windows.Visibility.Visible)
            {
                if (SliderVolume != null) RepositorioConfiguracoes.Salvar("VolumeEfeitos", SliderVolume.Value.ToString());
                if (SliderVolumeBGM != null) RepositorioConfiguracoes.Salvar("VolumeBGM", SliderVolumeBGM.Value.ToString());
            }

            OcultarTodasTelas();
            TelaConfig.Visibility = System.Windows.Visibility.Visible;
        }

        private void Nav_ParaMenuQuestoes(object? sender, RoutedEventArgs? e)
        {
            OcultarTodasTelas();
            TelaMenuQuestoes.Visibility = Visibility.Visible;
        }

        private void Nav_ParaMenuTurmas(object? sender, RoutedEventArgs? e)
        {
            OcultarTodasTelas();
            TelaMenuTurmas.Visibility = Visibility.Visible;
        }

        private void Nav_ParaSobre(object sender, RoutedEventArgs e)
        {
            OcultarTodasTelas();
            TelaSobre.Visibility = Visibility.Visible;
        }

        private async void BtnVerificarAtualizacoes_Click(object sender, RoutedEventArgs e)
        {
            await VerificarAtualizacoesAsync(silencioso: false);
        }

        private async Task VerificarAtualizacoesAsync(bool silencioso)
        {
            if (!silencioso)
            {
                BtnVerificarAtualizacoes.IsEnabled = false;
                BtnVerificarAtualizacoes.Content = "VERIFICANDO...";
            }

            ResultadoAtualizacao resultado = await VerificadorAtualizacao.VerificarAsync();

            if (!silencioso)
            {
                BtnVerificarAtualizacoes.Content = "VERIFICAR ATUALIZAÇÕES";
                BtnVerificarAtualizacoes.IsEnabled = true;
            }

            if (resultado.TemAtualizacao)
            {
                string novidades = resultado.Novidades;
                if (novidades.Length > 350)
                {
                    novidades = novidades.Substring(0, 350) + "...";
                }

                string textoNovidades = string.IsNullOrWhiteSpace(novidades)
                    ? ""
                    : $"\n\nNovidades:\n{novidades}";

                MessageBoxResult resposta = await MostrarAlerta(
                    $"Nova versão disponível: {resultado.VersaoNova} (sua versão atual é {resultado.VersaoAtual}).{textoNovidades}\n\nDeseja baixar a atualização agora?",
                    "Atualização Disponível",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (resposta == MessageBoxResult.Yes && !string.IsNullOrWhiteSpace(resultado.UrlDownload))
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = resultado.UrlDownload,
                        UseShellExecute = true
                    });
                }
            }
            else if (!silencioso)
            {
                if (resultado.HouveErro)
                {
                    await MostrarAlerta(resultado.MensagemErro, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                else
                {
                    await MostrarAlerta(
                        $"Você já está utilizando a versão mais recente do JPR ({resultado.VersaoAtual})!",
                        "Tudo Atualizado",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
        }

        private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = e.Uri.AbsoluteUri,
                UseShellExecute = true
            });
            e.Handled = true;
        }
        private TaskCompletionSource<string?>? _inputTask;

        private Task<string?> SolicitarInput(string titulo, string mensagem, string valorInicial = "")
        {
            PainelLoading.Visibility = Visibility.Collapsed;
            OverlayLinkTexto.Visibility = Visibility.Collapsed;
            BtnAlertaContinuar.Visibility = Visibility.Collapsed;
            PainelAlertaBotoesConfirmacao.Visibility = Visibility.Collapsed;

            _inputTask = new TaskCompletionSource<string?>();

            OverlayBorda.Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)); // #006EA1
            OverlayTexto.FontSize = 32;
            PreencherTextoAlertaComMarkdown(mensagem);
            OverlayScroll?.ScrollToTop();

            TxtOverlayInput.Text = valorInicial;
            PainelAlertaInput.Visibility = Visibility.Visible;
            OcultarJanelasFlutuantesParaAlerta();
            OverlayAlerta.Visibility = Visibility.Visible;

            // Coloca o cursor piscando dentro da caixa de texto automaticamente
            Dispatcher.BeginInvoke(new Action(() =>
            {
                TxtOverlayInput.Focus();
                Keyboard.Focus(TxtOverlayInput);
                TxtOverlayInput.SelectAll();
            }), System.Windows.Threading.DispatcherPriority.Input);

            return _inputTask.Task;
        }

        private void BtnAlertaInputOk_Click(object sender, RoutedEventArgs e)
        {
            PainelAlertaInput.Visibility = Visibility.Collapsed;
            OverlayAlerta.Visibility = Visibility.Collapsed;
            _inputTask?.TrySetResult(TxtOverlayInput.Text.Trim());
            RestaurarJanelasFlutuantesAposAlerta();
        }

        private void BtnAlertaInputCancelar_Click(object sender, RoutedEventArgs e)
        {
            PainelAlertaInput.Visibility = Visibility.Collapsed;
            OverlayAlerta.Visibility = Visibility.Collapsed;
            _inputTask?.TrySetResult(null);
            RestaurarJanelasFlutuantesAposAlerta();
        }

        private void TxtOverlayInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnAlertaInputOk_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                BtnAlertaInputCancelar_Click(sender, e);
                e.Handled = true;
            }
        }

        private bool ValidarFormatoTxt(string[] linhasBrutas, out string motivoErro)
        {
            motivoErro = "";
            List<string> linhasLimpas = new List<string>();

            foreach (var l in linhasBrutas)
            {
                string linhaTrim = l.Trim();
                if (!string.IsNullOrWhiteSpace(linhaTrim) && !linhaTrim.StartsWith("Gabarito:", StringComparison.OrdinalIgnoreCase))
                {
                    linhasLimpas.Add(linhaTrim);
                }
            }

            if (linhasLimpas.Count == 0)
            {
                motivoErro = "O arquivo está vazio.";
                return false;
            }

            if (linhasLimpas.Count % 5 != 0)
            {
                motivoErro = "O arquivo não forma blocos completos de 5 linhas (1 enunciado + 4 alternativas A, B, C, D).";
                return false;
            }

            string[] letrasEsperadas = { "A", "B", "C", "D" };

            for (int i = 0; i < linhasLimpas.Count; i += 5)
            {
                int numQuestao = (i / 5) + 1;
                string enunciado = linhasLimpas[i];

                // Enunciado não pode ser uma alternativa perdida
                if (Regex.IsMatch(enunciado.Replace("**", "").Trim(), @"^[a-d]\)\s*", RegexOptions.IgnoreCase))
                {
                    motivoErro = $"Questão {numQuestao}: enunciado inválido ou fora de ordem.";
                    return false;
                }

                int corretasNoBloco = 0;

                for (int j = 0; j < 4; j++)
                {
                    string alt = linhasLimpas[i + 1 + j];

                    if (alt.StartsWith("**") && alt.EndsWith("**") && alt.Length > 4)
                    {
                        corretasNoBloco++;
                        alt = alt.Substring(2, alt.Length - 4).Trim();
                    }

                    // Exige "A) texto", "B) texto", "C) texto", "D) texto" na ordem correta
                    if (!Regex.IsMatch(alt, $@"^{letrasEsperadas[j]}\)\s*\S", RegexOptions.IgnoreCase))
                    {
                        motivoErro = $"Questão {numQuestao}: alternativa {letrasEsperadas[j]}) ausente ou fora do padrão.";
                        return false;
                    }
                }

                if (corretasNoBloco == 0)
                {
                    motivoErro = $"Questão {numQuestao}: nenhuma alternativa correta marcada com **...**.";
                    return false;
                }

                if (corretasNoBloco > 1)
                {
                    motivoErro = $"Questão {numQuestao}: mais de uma alternativa marcada como correta (**...**).";
                    return false;
                }
            }

            return true;
        }

        private async void BtnImportar_Click(object sender, RoutedEventArgs e)
        {
            Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();
            openFileDialog.Filter = "Arquivos de Texto (*.txt)|*.txt";
            openFileDialog.Title = "Selecione o arquivo de perguntas";

            if (openFileDialog.ShowDialog() == true)
            {
                // Valida o formato do TXT antes de pedir Tema e Pack
                string[] linhasValidacao;
                try
                {
                    linhasValidacao = File.ReadAllLines(openFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    await MostrarAlerta($"Não foi possível abrir o arquivo.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!ValidarFormatoTxt(linhasValidacao, out string motivoErro))
                {
                    // Troque o link abaixo pela postagem específica quando ela estiver no ar
                    string urlExplicacao = "https://matematica-ivosilveira.blogspot.com/p/tutorial-formatacao-de-pacote-de.html";

                    await MostrarAlertaComLink(
                        $"Formato inválido!\n\n{motivoErro}",
                        "Erro",
                        "Clique aqui para ver o formato aceito pelo JPR",
                        urlExplicacao);
                    return;
                }

                string? temaInput = await SolicitarInput("Importação", "Digite o(s) TEMA(S) separados por vírgula (deixe em branco para 'Sem Tema'):");
                if (temaInput == null) return; // Só cancela se clicou em Cancelar ou fechou no X
                if (string.IsNullOrWhiteSpace(temaInput)) temaInput = "Sem Tema";

                string? packInput = await SolicitarInput("Importação", "Digite o nome do CONJUNTO (Pack) (deixe em branco para usar o nome do arquivo):");
                if (packInput == null) return; // Só cancela se clicou em Cancelar ou fechou no X
                if (string.IsNullOrWhiteSpace(packInput)) packInput = System.IO.Path.GetFileNameWithoutExtension(openFileDialog.FileName);

                string[] listaTemasGerais = temaInput.Split(',');

                // LIGA O LOADING ANTES DA TASK
                MostrarLoading("Analisando e importando as questões...");

                string filePath = openFileDialog.FileName; // Captura o nome do arquivo para usar na thread

                try
                {
                    // INICIA UMA THREAD EM SEGUNDO PLANO PARA NÃO CONGELAR O SPINNER!
                    var resultadoImportacao = await System.Threading.Tasks.Task.Run(() =>
                    {
                        string[] linhasBrutas = System.IO.File.ReadAllLines(filePath);
                        System.Collections.Generic.List<string> linhasLimpas = new System.Collections.Generic.List<string>();

                        foreach (var l in linhasBrutas)
                        {
                            string linhaTrim = l.Trim();
                            if (!string.IsNullOrWhiteSpace(linhaTrim) && !linhaTrim.StartsWith("Gabarito:"))
                            {
                                linhasLimpas.Add(linhaTrim);
                            }
                        }

                        System.Collections.Generic.List<Pergunta> ineditas = new System.Collections.Generic.List<Pergunta>();
                        System.Collections.Generic.List<Pergunta> divergentes = new System.Collections.Generic.List<Pergunta>();
                        int ignoradas = 0;

                        for (int i = 0; i <= linhasLimpas.Count - 5; i += 5)
                        {
                            string enunciado = System.Text.RegularExpressions.Regex.Replace(linhasLimpas[i], @"^\d+-\s*", "");
                            string[] alts = { linhasLimpas[i + 1], linhasLimpas[i + 2], linhasLimpas[i + 3], linhasLimpas[i + 4] };
                            string respostaCorreta = "";

                            for (int j = 0; j < 4; j++)
                            {
                                if (alts[j].StartsWith("**") && alts[j].EndsWith("**"))
                                {
                                    alts[j] = alts[j].Replace("**", "").Trim();
                                    alts[j] = System.Text.RegularExpressions.Regex.Replace(alts[j], @"^[A-D]\)\s*", "", RegexOptions.IgnoreCase);
                                    respostaCorreta = alts[j];
                                }
                                else
                                {
                                    alts[j] = System.Text.RegularExpressions.Regex.Replace(alts[j], @"^[A-D]\)\s*", "", RegexOptions.IgnoreCase);
                                }
                            }

                            Pergunta pLida = new Pergunta
                            {
                                TemaVisual = temaInput,
                                PackVisual = packInput,
                                PackChave = RepositorioPerguntas.NormalizarTexto(packInput),
                                Enunciado = enunciado,
                                Alt1 = alts[0],
                                Alt2 = alts[1],
                                Alt3 = alts[2],
                                Alt4 = alts[3],
                                RespostaCorreta = respostaCorreta
                            };

                            Pergunta? existente = RepositorioPerguntas.BuscarPerguntaPorEnunciado(enunciado);

                            if (existente != null)
                            {
                                if (existente.TemaVisual.Contains(temaInput) && existente.PackVisual.Contains(packInput))
                                {
                                    ignoradas++;
                                }
                                else
                                {
                                    pLida.Id = existente.Id;
                                    if (!existente.TemaVisual.Contains(temaInput)) pLida.TemaVisual = existente.TemaVisual + ", " + temaInput;
                                    else pLida.TemaVisual = existente.TemaVisual;

                                    if (!existente.PackVisual.Contains(packInput)) pLida.PackVisual = existente.PackVisual + ", " + packInput;
                                    else pLida.PackVisual = existente.PackVisual;

                                    divergentes.Add(pLida);
                                }
                            }
                            else
                            {
                                ineditas.Add(pLida);
                            }
                        }

                        // Retorna os dados processados para a thread principal
                        return new { ineditas, divergentes, ignoradas };
                    }); // FIM DA TASK EM SEGUNDO PLANO

                    // O CÓDIGO VOLTA PARA A TELA AQUI:
                    var ineditas = resultadoImportacao.ineditas;
                    var divergentes = resultadoImportacao.divergentes;
                    int ignoradas = resultadoImportacao.ignoradas;

                    bool jogarDivergentesParaRevisao = false;

                    // OcultarLoading é chamado antes de cada tela de alerta
                    if (divergentes.Count > 0)
                    {
                        OcultarLoading();
                        MessageBoxResult querChecar = await MostrarAlerta(
                        $"{divergentes.Count} questões do arquivo já existiam no banco, mas com temas/packs diferentes.\n\nDeseja abrir a Tela de Revisão para checar os temas delas individualmente?\n\n(Clicando em NÃO, o sistema apenas adicionará os novos temas a elas de forma automática).",
                        "Atenção",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Warning);

                        if (querChecar == MessageBoxResult.Cancel) return;
                        if (querChecar == MessageBoxResult.Yes)
                        {
                            jogarDivergentesParaRevisao = true;
                        }
                        else
                        {
                            MostrarLoading("Atualizando temas antigos...");
                            await System.Threading.Tasks.Task.Run(() =>
                            {
                                foreach (var d in divergentes)
                                {
                                    RepositorioPerguntas.AtualizarTemasEPack(d.Id, d.TemaVisual, RepositorioPerguntas.NormalizarTexto(d.TemaVisual), d.PackVisual, RepositorioPerguntas.NormalizarTexto(d.PackVisual));
                                }
                            });
                            OcultarLoading();
                        }
                    }

                    System.Collections.Generic.List<Pergunta> filaRevisao = new System.Collections.Generic.List<Pergunta>(ineditas);
                    if (jogarDivergentesParaRevisao) filaRevisao.AddRange(divergentes);

                    if (filaRevisao.Count > 0)
                    {
                        OcultarLoading(); // Prepara tela para o alerta
                        MessageBoxResult querRevisarIneditas = await MostrarAlerta(
                        $"Há {filaRevisao.Count} questões prontas para importar com {listaTemasGerais.Length} tema(s).\nDeseja revisar e escolher o tema de cada questão individualmente antes de salvar?",
                        "Revisão",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);

                        if (querRevisarIneditas == MessageBoxResult.Cancel) return;

                        if (querRevisarIneditas == MessageBoxResult.No)
                        {
                            MostrarLoading("Salvando no banco de dados...");

                            int salvasDireto = 0;
                            await System.Threading.Tasks.Task.Run(() =>
                            {
                                foreach (var p in filaRevisao)
                                {
                                    p.TemaChave = RepositorioPerguntas.NormalizarTexto(p.TemaVisual);

                                    if (p.Id > 0)
                                    {
                                        RepositorioPerguntas.AtualizarTemasEPack(p.Id, p.TemaVisual, p.TemaChave, p.PackVisual, p.PackChave);
                                        salvasDireto++;
                                    }
                                    else if (RepositorioPerguntas.InserirPergunta(p)) salvasDireto++;
                                }
                            });

                            OcultarLoading();
                            string msgDireta = $"{salvasDireto} questões salvas/mescladas com sucesso!";
                            if (ignoradas > 0) msgDireta += $"\n{ignoradas} questões foram 100% ignoradas (já estavam idênticas no banco).";
                            if (divergentes.Count > 0 && !jogarDivergentesParaRevisao) msgDireta += $"\n{divergentes.Count} questões antigas receberam temas adicionais.";

                            await MostrarAlerta(msgDireta, "Concluído", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            // Lógica de Tela de Revisão (Interface não trava)
                            itensRevisao.Clear();
                            PainelListaRevisao.Children.Clear();

                            foreach (var p in filaRevisao)
                            {
                                ItemRevisao item = new ItemRevisao { Pergunta = p };

                                Border caixaQuestao = new Border { Background = new SolidColorBrush(Colors.White), BorderBrush = new SolidColorBrush(Color.FromRgb(0, 148, 217)), BorderThickness = new Thickness(4, 0, 0, 0), Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(10) };
                                StackPanel painelQuestao = new StackPanel();

                                string textoResumo = p.Enunciado.Length > 80 ? p.Enunciado.Substring(0, 80) + "..." : p.Enunciado;
                                if (p.Id > 0) textoResumo = "[ATUALIZAÇÃO DE TEMA] " + textoResumo;

                                painelQuestao.Children.Add(new TextBlock { Text = textoResumo, FontWeight = FontWeights.Bold, FontSize = 16, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });

                                StackPanel painelChecks = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };

                                foreach (string t in listaTemasGerais)
                                {
                                    System.Windows.Controls.CheckBox cb = new System.Windows.Controls.CheckBox { Content = t.Trim(), IsChecked = true, Margin = new Thickness(0, 0, 15, 0), FontSize = 14 };
                                    painelChecks.Children.Add(cb);
                                    item.CheckBoxes.Add(cb);
                                }

                                painelQuestao.Children.Add(painelChecks);
                                caixaQuestao.Child = painelQuestao;

                                PainelListaRevisao.Children.Add(caixaQuestao);
                                itensRevisao.Add(item);
                            }

                            OcultarTodasTelas();
                            TelaRevisao.Visibility = Visibility.Visible;
                        }
                    }
                    else
                    {
                        OcultarLoading();
                        string msgMuda = $"Processo finalizado!";
                        if (ignoradas > 0) msgMuda += $"\n{ignoradas} questões foram ignoradas (idênticas).";
                        if (divergentes.Count > 0) msgMuda += $"\n{divergentes.Count} questões antigas receberam os novos temas automaticamente.";
                        await MostrarAlerta(msgMuda, "Concluído", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    OcultarLoading();
                    await MostrarAlerta($"Erro ao ler o arquivo.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Atualiza a memória e os tocadores da MÚSICA na hora (sem salvar no banco)
        private void SliderVolumeBGM_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtValorVolumeBGM != null)
            {
                int valorUsuario = (int)e.NewValue;
                TxtValorVolumeBGM.Text = $"Volume da Música (BGM): {valorUsuario}";
                volumeGlobalBGM = (valorUsuario / 100.0) * 0.4;

                AtualizarVolumeDuckingBGM();
            }
        }

        // Atualiza a memória dos EFEITOS na hora, dá o "ducking" na música e toca o teste (sem salvar no banco)
        // 1. Apenas atualiza a memória e o texto enquanto arrasta
        private void SliderVolume_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtValorVolume != null)
            {
                int valorUsuario = (int)e.NewValue;
                TxtValorVolume.Text = $"Volume dos Efeitos Sonoros: {valorUsuario}";
                volumeGlobal = (valorUsuario / 100.0) * 1.5;

                // Atualiza todos os players de efeito
                if (somRoundStart != null) somRoundStart.Volume = volumeGlobal;
                if (somBip != null) somBip.Volume = volumeGlobal;
                if (somFa != null) somFa.Volume = volumeGlobal;
                if (somMilho != null) somMilho.Volume = volumeGlobal;
                if (somCorrect != null) somCorrect.Volume = volumeGlobal;
                if (somBuzzer != null) somBuzzer.Volume = volumeGlobal;
            }
        }

        // 2. Quando o botão do mouse é solto, silencia a música, toca o teste sonoro e aguarda! (Sem lag)
        private async void SliderVolume_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
        {
            if (this.IsLoaded && somCorrect != null)
            {
                // A música é silenciada SÓ QUANDO SOLTA o clique
                if (somIntro != null) somIntro.Volume = 0;
                if (somBGM != null) somBGM.Volume = 0;

                TocarAudio(somCorrect);

                // Aguarda os 700ms 
                await System.Threading.Tasks.Task.Delay(700);

                // Restaura a música de fundo
                if (somIntro != null) somIntro.Volume = volumeGlobalBGM;
                if (somBGM != null) somBGM.Volume = volumeGlobalBGM;
            }
        }

        private async void BtnSalvarRevisao_Click(object sender, RoutedEventArgs e)
        {
            // 1. LIGA O LOADING IMEDIATAMENTE
            MostrarLoading("Salvando as questões revisadas no banco de dados...");

            int salvas = 0;
            int duplicatas = 0;

            try
            {
                // 2. RODA O PROCESSAMENTO PESADO EM SEGUNDO PLANO
                await System.Threading.Tasks.Task.Run(() =>
                {
                    foreach (var item in itensRevisao)
                    {
                        System.Collections.Generic.List<string> temasMarcados = new System.Collections.Generic.List<string>();

                        // Extrai os dados dos checkboxes consultando a interface principal rapidinho
                        foreach (var cb in item.CheckBoxes)
                        {
                            bool estaMarcado = false;
                            string textoCheckBox = "";

                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                estaMarcado = cb.IsChecked == true;
                                textoCheckBox = cb.Content?.ToString() ?? "";
                            });

                            if (estaMarcado)
                            {
                                temasMarcados.Add(textoCheckBox);
                            }
                        }

                        string temaFinal = string.Join(", ", temasMarcados);
                        if (string.IsNullOrWhiteSpace(temaFinal)) temaFinal = "Sem Tema";

                        item.Pergunta.TemaVisual = temaFinal;
                        item.Pergunta.TemaChave = RepositorioPerguntas.NormalizarTexto(temaFinal);

                        // Tenta inserir no banco. Se retornar true, aumentamos as salvas; senão, duplicata.
                        if (item.Pergunta.Id > 0)
                        {
                            RepositorioPerguntas.AtualizarTemasEPack(
                                item.Pergunta.Id,
                                item.Pergunta.TemaVisual,
                                item.Pergunta.TemaChave,
                                item.Pergunta.PackVisual,
                                item.Pergunta.PackChave);
                            salvas++;
                        }
                        else if (RepositorioPerguntas.InserirPergunta(item.Pergunta))
                        {
                            salvas++;
                        }
                        else
                        {
                            duplicatas++;
                        }
                    }
                });

                // 3. DESLIGA O LOADING E APRESENTA O RESULTADO
                OcultarLoading();

                string mensagem = $"{salvas} questões importadas com sucesso!";
                if (duplicatas > 0)
                {
                    mensagem += $"\n\n{duplicatas} questões foram ignoradas porque já existiam no banco de dados.";
                }

                await MostrarAlerta(mensagem, "Relatório de Importação", MessageBoxButton.OK, MessageBoxImage.Information);
                Nav_ParaMenuQuestoes(null, null);
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao salvar as revisões.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 1. Navegar para a nova tela de Áudios
        private void Nav_ParaAudios(object sender, RoutedEventArgs e)
        {
            OcultarTodasTelas();
            TelaAudios.Visibility = Visibility.Visible;
            CarregarListasDeAudios(); // Atualiza os dropdowns toda vez que a tela abre
        }

        // 2. Preencher cada ComboBox SÓ com os áudios da sua categoria específica
        private void CarregarListasDeAudios()
        {
            // Carrega BGM
            PreencherComboBoxCategoria(ComboAudioBGMIntro, @"BGM\intro");
            PreencherComboBoxCategoria(ComboAudioBGMPerguntas, @"BGM\bgm-perguntas");

            // Carrega Efeitos Sonoros
            PreencherComboBoxCategoria(ComboAudioRoundStart, "roundstart");
            PreencherComboBoxCategoria(ComboAudioBip, "bip");
            PreencherComboBoxCategoria(ComboAudioFa, "fa");
            PreencherComboBoxCategoria(ComboAudioMilho, "milho");
            PreencherComboBoxCategoria(ComboAudioCorrect, "correct");
            PreencherComboBoxCategoria(ComboAudioBuzzer, "buzzer");
        }
        private void OrganizarPastasDeAudio()
        {
            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");

            // Dicionário com o nome original do arquivo e a subpasta onde ele deve ficar
            var arquivosOriginais = new System.Collections.Generic.Dictionary<string, string>
            {
                { "roundstart.mp3", "roundstart" },
                { "bip.mp3", "bip" },
                { "fa.mp3", "fa" },
                { "milho.mp3", "milho" },
                { "correct.mp3", "correct" },
                { "buzzer.mp3", "buzzer" },
                { "intro.mp3", @"BGM\intro" },
                { "bgm-perguntas.mp3", @"BGM\bgm-perguntas" }
            };

            foreach (var item in arquivosOriginais)
            {
                string arquivoSolto = System.IO.Path.Combine(pastaMidias, item.Key);
                string pastaDestino = System.IO.Path.Combine(pastaMidias, item.Value);
                string arquivoDestino = System.IO.Path.Combine(pastaDestino, item.Key);

                // Cria a subpasta se não existir
                if (!System.IO.Directory.Exists(pastaDestino))
                {
                    System.IO.Directory.CreateDirectory(pastaDestino);
                }

                // Move o arquivo solto para a subpasta
                if (System.IO.File.Exists(arquivoSolto) && !System.IO.File.Exists(arquivoDestino))
                {
                    System.IO.File.Move(arquivoSolto, arquivoDestino);
                }
            }
        }
        // Função que varre SÓ a subpasta certa
        private void PreencherComboBoxCategoria(System.Windows.Controls.ComboBox comboBox, string nomeCategoria)
        {
            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");
            string pastaCategoria = System.IO.Path.Combine(pastaMidias, nomeCategoria);

            // Se a subpasta não existe, nós a criamos de forma silenciosa
            if (!System.IO.Directory.Exists(pastaCategoria))
            {
                System.IO.Directory.CreateDirectory(pastaCategoria);
            }

            // Pega apenas os mp3 dessa subpasta!
            var arquivosMp3 = System.IO.Directory.GetFiles(pastaCategoria, "*.mp3");

            List<string> listaOpcoes = new List<string> { "Padrão" };

            foreach (var arquivo in arquivosMp3)
            {
                listaOpcoes.Add(System.IO.Path.GetFileName(arquivo));
            }

            listaOpcoes.Add("Adicionar Novo...");

            // Desliga o evento rápido para não bugar ao preencher
            comboBox.SelectionChanged -= ComboAudio_SelectionChanged;

            comboBox.ItemsSource = null;
            comboBox.ItemsSource = listaOpcoes;

            string audioSalvo = RepositorioConfiguracoes.Ler($"Audio_{nomeCategoria}", "Padrão");

            if (listaOpcoes.Contains(audioSalvo)) comboBox.SelectedItem = audioSalvo;
            else comboBox.SelectedIndex = 0;

            comboBox.SelectionChanged += ComboAudio_SelectionChanged;
        }

        // Função auxiliar para evitar código repetido em cada combobox
        private void ConfigurarComboBoxAudio(System.Windows.Controls.ComboBox comboBox, List<string> opcoes, string tagChaveBanco)
        {
            // Remove o evento temporariamente para evitar salvar durante a carga
            comboBox.SelectionChanged -= ComboAudio_SelectionChanged;

            comboBox.ItemsSource = null;
            comboBox.ItemsSource = opcoes;

            // Busca qual arquivo foi salvo no banco (se não houver, assume "Padrão")
            string audioSalvo = RepositorioConfiguracoes.Ler($"Audio_{tagChaveBanco}", "Padrão");

            if (opcoes.Contains(audioSalvo)) comboBox.SelectedItem = audioSalvo;
            else comboBox.SelectedIndex = 0; // Padrão

            comboBox.SelectionChanged += ComboAudio_SelectionChanged;
        }

        // 3. Salvar o arquivo apenas na subpasta da categoria escolhida
        private void ComboAudio_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (sender is System.Windows.Controls.ComboBox comboBox && comboBox.SelectedItem != null)
            {
                string opcaoEscolhida = comboBox.SelectedItem?.ToString() ?? "";
                string tagCategoria = comboBox.Tag?.ToString() ?? "";
                if (string.IsNullOrEmpty(opcaoEscolhida) || string.IsNullOrEmpty(tagCategoria)) return;

                if (opcaoEscolhida == "Adicionar Novo...")
                {
                    Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog();
                    openFileDialog.Filter = "Arquivos de Áudio MP3 (*.mp3)|*.mp3";
                    openFileDialog.Title = "Selecione o novo efeito sonoro";

                    if (openFileDialog.ShowDialog() == true)
                    {
                        try
                        {
                            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");
                            string pastaCategoria = System.IO.Path.Combine(pastaMidias, tagCategoria);

                            if (!System.IO.Directory.Exists(pastaCategoria)) System.IO.Directory.CreateDirectory(pastaCategoria);

                            string nomeOriginal = System.IO.Path.GetFileName(openFileDialog.FileName);
                            // Salva dentro da subpasta! (ex: Midias/bip/meu_bip_novo.mp3)
                            string caminhoDestino = System.IO.Path.Combine(pastaCategoria, nomeOriginal);

                            System.IO.File.Copy(openFileDialog.FileName, caminhoDestino, true);

                            RepositorioConfiguracoes.Salvar($"Audio_{tagCategoria}", nomeOriginal);
                            CarregarListasDeAudios();

                            MediaPlayer preview = new MediaPlayer();
                            preview.Open(new Uri(caminhoDestino));
                            TocarAudio(preview);
                        }
                        catch (Exception ex)
                        {
                            System.Windows.MessageBox.Show($"Erro ao importar áudio: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                            comboBox.SelectedIndex = 0;
                        }
                    }
                    else
                    {
                        string audioSalvoAnterior = RepositorioConfiguracoes.Ler($"Audio_{tagCategoria}", "Padrão");
                        comboBox.SelectedItem = audioSalvoAnterior;
                    }
                }
                else
                {
                    RepositorioConfiguracoes.Salvar($"Audio_{tagCategoria}", opcaoEscolhida);
                    CarregarAudios();
                }
            }
        }

        // 4. Apagar o arquivo da subpasta
        private void BtnExcluirAudio_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btnExcluir)
            {
                string nomeComboBoxLigado = btnExcluir.Tag?.ToString() ?? "";
                if (string.IsNullOrEmpty(nomeComboBoxLigado)) return;
                var comboBox = this.FindName(nomeComboBoxLigado) as System.Windows.Controls.ComboBox;

                if (comboBox != null && comboBox.SelectedItem != null)
                {
                    string audioSelecionado = comboBox.SelectedItem.ToString() ?? "";

                    if (audioSelecionado == "Padrão" || audioSelecionado == "Adicionar Novo...")
                    {
                        System.Windows.MessageBox.Show("Você não pode excluir as opções do sistema.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    MessageBoxResult confirmar = System.Windows.MessageBox.Show($"Deseja realmente apagar o áudio '{audioSelecionado}'? Ele voltará para o padrão.", "Excluir Áudio", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (confirmar == MessageBoxResult.Yes)
                    {
                        try
                        {
                            string tagCategoria = comboBox.Tag?.ToString() ?? "";
                            if (string.IsNullOrEmpty(tagCategoria) || string.IsNullOrEmpty(audioSelecionado)) return;
                            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");
                            string caminhoArquivo = System.IO.Path.Combine(pastaMidias, tagCategoria, audioSelecionado);

                            if (System.IO.File.Exists(caminhoArquivo))
                            {
                                System.IO.File.Delete(caminhoArquivo);
                            }

                            RepositorioConfiguracoes.Salvar($"Audio_{tagCategoria}", "Padrão");
                            CarregarListasDeAudios();
                        }
                        catch (Exception ex)
                        {
                            System.Windows.MessageBox.Show($"Erro ao apagar arquivo:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
        }

        private void Nav_ParaGerenciador(object sender, RoutedEventArgs e)
        {
            OcultarTodasTelas();
            if (TxtPesquisaGerenciador != null) TxtPesquisaGerenciador.Text = "";
            TelaGerenciador.Visibility = Visibility.Visible;
            PainelListaEdicao.Children.Clear();
            ComboTipoFiltro_SelectionChanged(null, null); // Força o carregamento inicial do ComboBox
        }

        private void ComboTipoFiltro_SelectionChanged(object? sender, System.Windows.Controls.SelectionChangedEventArgs? e)
        {
            if (ComboValorFiltro == null) return;

            string tipoSelecionado = (ComboTipoFiltro.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Tema";
            ComboValorFiltro.ItemsSource = tipoSelecionado == "Tema" 
                ? RepositorioPerguntas.ObterTemas() 
                : RepositorioPerguntas.ObterPacks();

            if (ComboValorFiltro.Items.Count > 0) ComboValorFiltro.SelectedIndex = 0;
            
            // Mostra o botão de excluir pack apenas quando o filtro for "Pack (Conjunto)"
            if (BtnExcluirPack != null)
            {
                BtnExcluirPack.Visibility = tipoSelecionado != "Tema" ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        private async void BtnExcluirPack_Click(object sender, RoutedEventArgs e)
        {
            if (ComboValorFiltro.SelectedItem == null) return;

            string packSelecionado = ComboValorFiltro.SelectedItem.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(packSelecionado)) return;

            MessageBoxResult confirmar = await MostrarAlerta(
                $"Tem certeza que deseja excluir TODAS as perguntas do pack '{packSelecionado}'?\n\nEssa ação não pode ser desfeita.",
                "Atenção",
                MessageBoxButton.YesNo);

            if (confirmar == MessageBoxResult.Yes)
            {
                MostrarLoading($"Excluindo pack '{packSelecionado}'...");

                try
                {
                    int removidas = await System.Threading.Tasks.Task.Run(() =>
                        RepositorioPerguntas.ExcluirPack(packSelecionado));

                    OcultarLoading();

                    PainelListaEdicao.Children.Clear();
                    itensEdicao.Clear();
                    ComboTipoFiltro_SelectionChanged(null, null);

                    await MostrarAlerta($"Pack '{packSelecionado}' excluído ({removidas} perguntas removidas).", "Concluído", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    OcultarLoading();
                    await MostrarAlerta($"Erro ao excluir o pack.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnBuscarGerenciador_Click(object? sender, RoutedEventArgs? e)
        {
            if (ComboValorFiltro.SelectedItem == null) return;

            string tipoFiltro = (ComboTipoFiltro.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Tema";
            string valorFiltro = ComboValorFiltro.SelectedItem.ToString() ?? "";

            var perguntas = RepositorioPerguntas.FiltrarPerguntas(tipoFiltro, valorFiltro);
            RenderizarListaGerenciador(perguntas);

            // Se já houver algo digitado na barra de pesquisa, aplica o filtro visual na hora
            AplicarFiltroVisualPesquisa();

            if (perguntas.Count == 0)
            {
                await MostrarAlerta("Nenhuma pergunta encontrada para este filtro.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void BtnPesquisarBanco_Click(object sender, RoutedEventArgs e)
        {
            string termo = TxtPesquisaGerenciador.Text.Trim();
            if (string.IsNullOrWhiteSpace(termo))
            {
                await MostrarAlerta("Digite uma palavra para pesquisar no banco de questões.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MostrarLoading($"Pesquisando por \"{termo}\"...");

            try
            {
                var perguntas = await System.Threading.Tasks.Task.Run(() =>
                    RepositorioPerguntas.PesquisarPerguntas(termo));

                OcultarLoading();
                RenderizarListaGerenciador(perguntas);

                if (perguntas.Count == 0)
                {
                    await MostrarAlerta($"Nenhuma pergunta encontrada contendo \"{termo}\".", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao pesquisar no banco.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TxtPesquisaGerenciador_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            AplicarFiltroVisualPesquisa();
        }

        private void TxtPesquisaGerenciador_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnPesquisarBanco_Click(sender, e);
                e.Handled = true;
            }
        }

        private void BtnLimparPesquisa_Click(object sender, RoutedEventArgs e)
        {
            TxtPesquisaGerenciador.Text = "";
            AplicarFiltroVisualPesquisa();
        }

        private void AplicarFiltroVisualPesquisa()
        {
            if (PainelListaEdicao == null || TxtPesquisaGerenciador == null) return;

            string termoNorm = RepositorioPerguntas.NormalizarTexto(TxtPesquisaGerenciador.Text);

            foreach (UIElement elemento in PainelListaEdicao.Children)
            {
                if (elemento is Border caixa)
                {
                    if (string.IsNullOrWhiteSpace(termoNorm))
                    {
                        caixa.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        string textoCard = caixa.Tag?.ToString() ?? "";
                        caixa.Visibility = textoCard.Contains(termoNorm)
                            ? Visibility.Visible
                            : Visibility.Collapsed;
                    }
                }
            }
        }

        private void RenderizarListaGerenciador(List<Pergunta> perguntas)
        {
            PainelListaEdicao.Children.Clear();
            ScrollGerenciador.ScrollToTop();
            itensEdicao.Clear();

            foreach (var p in perguntas)
            {
                ItemEdicao itemEdicao = new ItemEdicao { IdPergunta = p.Id };

                Border caixa = new Border
                {
                    Background = new SolidColorBrush(Colors.White),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0, 148, 217)), // #0094D9
                    BorderThickness = new Thickness(5, 0, 0, 0),
                    Margin = new Thickness(0, 0, 0, 10),
                    Padding = new Thickness(12),
                    Tag = RepositorioPerguntas.NormalizarTexto($"{p.Enunciado} {p.Alt1} {p.Alt2} {p.Alt3} {p.Alt4} {p.TemaVisual} {p.PackVisual}")
                };
                RenderOptions.SetClearTypeHint(caixa, ClearTypeHint.Enabled);
                caixa.Effect = null;

                Grid gridCard = new Grid();
                gridCard.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                gridCard.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                StackPanel painel = new StackPanel();

                string textoResumo = p.Enunciado.Length > 100 ? p.Enunciado.Substring(0, 100) + "..." : p.Enunciado;
                painel.Children.Add(new TextBlock { Text = textoResumo, FontWeight = FontWeights.Bold, FontSize = 14, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 10, 10) });

                // Checkboxes dos temas atuais
                System.Windows.Controls.WrapPanel painelTemasAtuais = new System.Windows.Controls.WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                string[] temasAtuais = p.TemaVisual.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                foreach (string t in temasAtuais)
                {
                    string temaLimpo = t.Trim();
                    if (!string.IsNullOrWhiteSpace(temaLimpo))
                    {
                        System.Windows.Controls.CheckBox cb = new System.Windows.Controls.CheckBox
                        {
                            Content = temaLimpo,
                            IsChecked = true,
                            Margin = new Thickness(0, 0, 15, 5),
                            FontSize = 14,
                            Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51))
                        };
                        painelTemasAtuais.Children.Add(cb);
                        itemEdicao.CheckBoxes.Add(cb);
                    }
                }
                painel.Children.Add(painelTemasAtuais);

                // Caixa para adicionar novos temas
                StackPanel painelNovos = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                painelNovos.Children.Add(new TextBlock { Text = "+ Adicionar (separados por vírgula): ", VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161)) });

                System.Windows.Controls.TextBox txtNovos = new System.Windows.Controls.TextBox { Width = 300, FontSize = 14, Padding = new Thickness(3) };
                painelNovos.Children.Add(txtNovos);
                itemEdicao.TxtNovosTemas = txtNovos;

                painel.Children.Add(painelNovos);
                Grid.SetColumn(painel, 0);
                gridCard.Children.Add(painel);

                // Botão de excluir pergunta individual (#D8261D)
                Button btnExcluirPergunta = new Button
                {
                    Content = "🗑",
                    Width = 42,
                    Height = 42,
                    FontSize = 20,
                    Background = new SolidColorBrush(Color.FromRgb(216, 38, 29)),
                    Foreground = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0),
                    ToolTip = "Excluir esta pergunta",
                    Style = null
                };

                btnExcluirPergunta.Click += async (s, ev) =>
                {
                    MessageBoxResult confirmar = await MostrarAlerta(
                        $"Deseja excluir esta pergunta permanentemente?\n\n\"{textoResumo}\"",
                        "Atenção",
                        MessageBoxButton.YesNo);

                    if (confirmar == MessageBoxResult.Yes)
                    {
                        MostrarLoading("Excluindo pergunta...");

                        try
                        {
                            bool excluida = await System.Threading.Tasks.Task.Run(() =>
                                RepositorioPerguntas.ExcluirPergunta(p.Id));

                            OcultarLoading();

                            if (excluida)
                            {
                                PainelListaEdicao.Children.Remove(caixa);
                                itensEdicao.Remove(itemEdicao);
                            }
                            else
                            {
                                await MostrarAlerta("Não foi possível excluir a pergunta do banco de dados.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        catch (Exception ex)
                        {
                            OcultarLoading();
                            await MostrarAlerta($"Erro ao excluir pergunta.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                };

                Grid.SetColumn(btnExcluirPergunta, 1);
                gridCard.Children.Add(btnExcluirPergunta);

                caixa.Child = gridCard;
                PainelListaEdicao.Children.Add(caixa);
                itensEdicao.Add(itemEdicao);
            }
        }

        private async void BtnSalvarEdicoes_Click(object sender, RoutedEventArgs e)
        {
            // 1. LIGA O LOADING IMEDIATAMENTE (O DoEvents garante que o giro apareça na tela)
            MostrarLoading("Salvando edições no banco de dados...");

            int atualizadas = 0;

            try
            {
                // 2. ENCAPSULA A ROTINA PESADA EM SEGUNDO PLANO
                await System.Threading.Tasks.Task.Run(() =>
                {
                    foreach (var item in itensEdicao)
                    {
                        System.Collections.Generic.List<string> temasFinais = new System.Collections.Generic.List<string>();

                        // Mantém apenas os temas originais cujas checkboxes NÃO foram desmarcadas
                        foreach (var cb in item.CheckBoxes)
                        {
                            // Como o checkbox é um elemento da tela (Thread UI), o Task.Run não consegue acessá-lo diretamente.
                            // Precisamos despachar a leitura de volta para a UI (Thread Dispatcher) rapidinho:
                            bool estaMarcado = false;
                            string textoCheckBox = "";

                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                estaMarcado = cb.IsChecked == true;
                                textoCheckBox = cb.Content?.ToString() ?? "";
                            });

                            if (estaMarcado) temasFinais.Add(textoCheckBox);
                        }

                        // Extrai os temas digitados na caixa de novos temas (que também precisa ser lida do Dispatcher)
                        string novos = "";
                        System.Windows.Application.Current.Dispatcher.Invoke(() =>
                        {
                            novos = item.TxtNovosTemas.Text;
                        });

                        if (!string.IsNullOrWhiteSpace(novos))
                        {
                            string[] pedacos = novos.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            foreach (string p in pedacos)
                            {
                                string limpo = p.Trim();
                                // Impede a adição de um tema que já está na lista
                                if (!string.IsNullOrEmpty(limpo) && !temasFinais.Contains(limpo))
                                {
                                    temasFinais.Add(limpo);
                                }
                            }
                        }

                        // Monta o texto final
                        string temaFinalTexto = string.Join(", ", temasFinais);
                        if (string.IsNullOrWhiteSpace(temaFinalTexto)) temaFinalTexto = "Sem Tema";

                        // Chama a atualização pesada no Banco de Dados
                        RepositorioPerguntas.AtualizarTemaPergunta(item.IdPergunta, temaFinalTexto);
                        atualizadas++;
                    }
                });

                // 3. DESLIGA O LOADING E APRESENTA O SUCESSO
                OcultarLoading();
                await MostrarAlerta($"{atualizadas} questões foram atualizadas no banco de dados!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);

                // Recarrega a busca na tela automaticamente para você ver as caixinhas já atualizadas
                BtnBuscarGerenciador_Click(null, null);
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao atualizar as questões.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Função inteligente que substitui o MessageBox nativo
        private TaskCompletionSource<MessageBoxResult>? _alertaTask;

        // A função agora é assíncrona (Task<MessageBoxResult>)
        private Task<MessageBoxResult> MostrarAlerta(string mensagem, string titulo = "", MessageBoxButton botoes = MessageBoxButton.OK, params object[] ignorados)
        {
            
            PainelAlertaInput.Visibility = Visibility.Collapsed;
            OverlayLinkTexto.Visibility = Visibility.Collapsed;
            PainelLoading.Visibility = Visibility.Collapsed;
            _alertaTask = new TaskCompletionSource<MessageBoxResult>();

            PreencherTextoAlertaComMarkdown(mensagem);
            OverlayScroll?.ScrollToTop();

            // Analisa o texto antigo para definir a cor do painel de forma automática
            string tit = titulo.ToLower();
            if (tit.Contains("parabéns") || tit.Contains("correto") || tit.Contains("sucesso") || tit.Contains("pronto"))
                OverlayBorda.Background = new SolidColorBrush(Color.FromRgb(39, 174, 96)); // Fundo Verde
            else if (tit.Contains("erro") || tit.Contains("errado") || tit.Contains("incorreto")) 
                OverlayBorda.Background = new SolidColorBrush(Color.FromRgb(227, 38, 46)); // Fundo Vermelho
            else
                OverlayBorda.Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)); // Fundo Azul (Neutro)

            // Configura os botões visíveis
            if (botoes == MessageBoxButton.YesNo || botoes == MessageBoxButton.YesNoCancel)
            {
                BtnAlertaContinuar.Visibility = Visibility.Collapsed;
                PainelAlertaBotoesConfirmacao.Visibility = Visibility.Visible;
                BtnAlertaCancelar.Visibility = botoes == MessageBoxButton.YesNoCancel
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            else
            {
                BtnAlertaContinuar.Visibility = Visibility.Visible;
                PainelAlertaBotoesConfirmacao.Visibility = Visibility.Collapsed;
                BtnAlertaCancelar.Visibility = Visibility.Collapsed;
            }
            OcultarJanelasFlutuantesParaAlerta();
            OverlayAlerta.Visibility = Visibility.Visible;


            return _alertaTask.Task;
        }
        private void PreencherTextoAlertaComMarkdown(string texto)
        {
            OverlayTexto.Inlines.Clear();

            bool textoLongo = texto.Length > 120 || texto.Contains('\n');
            OverlayTexto.FontSize = textoLongo ? 24 : 50;
            OverlayTexto.FontWeight = textoLongo ? FontWeights.Normal : FontWeights.Bold;

            string[] linhas = texto.Replace("\r\n", "\n").Split('\n');

            for (int i = 0; i < linhas.Length; i++)
            {
                string linha = linhas[i].Replace("`", "");
                bool ehTitulo = false;

                string linhaLimpa = linha.TrimStart();
                if (linhaLimpa.StartsWith("### ") || linhaLimpa.StartsWith("## ") || linhaLimpa.StartsWith("# "))
                {
                    ehTitulo = true;
                    linha = linhaLimpa.TrimStart('#').TrimStart();
                }
                else if (linhaLimpa.StartsWith("* ") || linhaLimpa.StartsWith("- "))
                {
                    linha = "• " + linhaLimpa.Substring(2);
                }

                // Interpreta trechos em **negrito**
                string[] partes = System.Text.RegularExpressions.Regex.Split(linha, @"(\*\*.*?\*\*)");
                foreach (string parte in partes)
                {
                    if (string.IsNullOrEmpty(parte)) continue;

                    if (parte.StartsWith("**") && parte.EndsWith("**") && parte.Length > 4)
                    {
                        OverlayTexto.Inlines.Add(new System.Windows.Documents.Run(parte.Substring(2, parte.Length - 4))
                        {
                            FontWeight = FontWeights.Bold
                        });
                    }
                    else
                    {
                        OverlayTexto.Inlines.Add(new System.Windows.Documents.Run(parte.Replace("**", ""))
                        {
                            FontWeight = ehTitulo ? FontWeights.Bold : OverlayTexto.FontWeight
                        });
                    }
                }

                if (i < linhas.Length - 1)
                {
                    OverlayTexto.Inlines.Add(new System.Windows.Documents.LineBreak());
                }
            }
        }
        private Task<MessageBoxResult> MostrarAlertaComLink(string mensagem, string titulo, string textoLink, string urlLink)
        {
            var task = MostrarAlerta(mensagem, titulo, MessageBoxButton.OK, MessageBoxImage.Error);

            OverlayHyperlink.NavigateUri = new Uri(urlLink);
            OverlayLinkRun.Text = textoLink;
            OverlayLinkTexto.Visibility = Visibility.Visible;

            return task;
        }

        // Adicione junto à função MostrarAlerta:
        private void MostrarLoading(string mensagem = "Processando, aguarde...")
        {
            

            PainelAlertaInput.Visibility = Visibility.Collapsed;
            OverlayTexto.FontSize = 50;
            OverlayLinkTexto.Visibility = Visibility.Collapsed;
            OverlayTexto.Text = mensagem;
            OverlayBorda.Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)); // Azul Neutro

            BtnAlertaContinuar.Visibility = Visibility.Collapsed;
            PainelAlertaBotoesConfirmacao.Visibility = Visibility.Collapsed;
            PainelLoading.Visibility = Visibility.Visible; // Mostra a bolinha girando

            OcultarJanelasFlutuantesParaAlerta();
            OverlayAlerta.Visibility = Visibility.Visible;

            // Força a tela a desenhar o loading AGORA, antes que a leitura do arquivo comece e trave o software
            DoEvents();
        }

        private void OcultarLoading()
        {
            
            PainelLoading.Visibility = Visibility.Collapsed;
            OverlayAlerta.Visibility = Visibility.Collapsed;
            RestaurarJanelasFlutuantesAposAlerta();
        }

        // Função de baixo nível que obriga o WPF a renderizar a tela mesmo se estiver prestes a travar
        public static void DoEvents()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, new Action(delegate { }));
        }
        private void BtnFecharOverlay_Click(object sender, RoutedEventArgs e)
        {
            OverlayAlerta.Visibility = Visibility.Collapsed;
            _alertaTask?.TrySetResult(MessageBoxResult.OK);
            RestaurarJanelasFlutuantesAposAlerta();
        }
        private void BtnAlertaSim_Click(object sender, RoutedEventArgs e)
        {
            OverlayAlerta.Visibility = Visibility.Collapsed;
            
            _alertaTask?.TrySetResult(MessageBoxResult.Yes);
            RestaurarJanelasFlutuantesAposAlerta();
        }
        private void BtnAlertaNao_Click(object sender, RoutedEventArgs e)
        {
            OverlayAlerta.Visibility = Visibility.Collapsed;
            _alertaTask?.TrySetResult(MessageBoxResult.No);
            RestaurarJanelasFlutuantesAposAlerta();

        }
        private void BtnAlertaCancelar_Click(object sender, RoutedEventArgs e)
        {
            OverlayAlerta.Visibility = Visibility.Collapsed;
            _alertaTask?.TrySetResult(MessageBoxResult.Cancel);
            RestaurarJanelasFlutuantesAposAlerta();

        }
        // Aplica as propriedades da janela de acordo com a escolha
        private void AplicarModoTela(bool fullscreen)
        {
            if (fullscreen)
            {
                this.WindowStyle = WindowStyle.None;
                this.ResizeMode = ResizeMode.NoResize;
                this.WindowState = WindowState.Maximized;
            }
            else
            {
                this.WindowStyle = WindowStyle.SingleBorderWindow;
                this.ResizeMode = ResizeMode.CanResize;
                this.WindowState = WindowState.Normal;
            }
        }

        // Evento ativado sempre que o professor marcar ou desmarcar a caixinha
        private void CheckTelaCheia_Changed(object sender, RoutedEventArgs e)
        {
            if (!this.IsLoaded) return; // Impede que dispare antes da tela carregar 100%

            bool isFullscreen = CheckTelaCheia.IsChecked == true;
            RepositorioConfiguracoes.Salvar("TelaCheia", isFullscreen ? "Sim" : "Não");
            AplicarModoTela(isFullscreen);
        }

        private JanelaFerramentas? janelaFerramentas;
        private JanelaTemporizador? janelaTemporizador;

        private void ConfigurarPersistenciaPosicao(Window janela, string chave)
        {
            string leftSalvo = RepositorioConfiguracoes.Ler($"{chave}_Left", "");
            string topSalvo = RepositorioConfiguracoes.Ler($"{chave}_Top", "");

            if (double.TryParse(leftSalvo, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double left) &&
                double.TryParse(topSalvo, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double top))
            {
                double minX = SystemParameters.VirtualScreenLeft;
                double minY = SystemParameters.VirtualScreenTop;
                double maxX = minX + SystemParameters.VirtualScreenWidth - 60;
                double maxY = minY + SystemParameters.VirtualScreenHeight - 60;

                if (left >= minX && left <= maxX && top >= minY && top <= maxY)
                {
                    janela.WindowStartupLocation = WindowStartupLocation.Manual;
                    janela.Left = left;
                    janela.Top = top;
                }
            }
        }

        private void SalvarPosicaoJanela(Window? janela, string chave)
        {
            if (janela == null || double.IsNaN(janela.Left) || double.IsNaN(janela.Top)) return;

            RepositorioConfiguracoes.Salvar($"{chave}_Left", janela.Left.ToString(System.Globalization.CultureInfo.InvariantCulture));
            RepositorioConfiguracoes.Salvar($"{chave}_Top", janela.Top.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        protected override void OnClosed(EventArgs e)
        {
            SalvarPosicaoJanela(janelaFerramentas, "Pos_Painel");
            SalvarPosicaoJanela(janelaTemporizador, "Pos_Temporizador");
            SalvarPosicaoJanela(janelaMesaSom, "Pos_MesaSom");
            janelaRoleta?.SalvarEstadoJanela();
            filtroBotoesGigantes?.Dispose();
            base.OnClosed(e);
            }

        private JanelaMesaSom? janelaMesaSom;

        private Point pontoInicialMouseBtnPainel;
        private Point offsetInicialBtnPainel;
        private bool arrastouBtnPainel = false;

        private void BtnPainel_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (this.Content is not FrameworkElement raiz) return;

            pontoInicialMouseBtnPainel = e.GetPosition(raiz);
            offsetInicialBtnPainel = new Point(TransformBtnPainel.X, TransformBtnPainel.Y);
            arrastouBtnPainel = false;

            BtnPainelApresentador.CaptureMouse();
            e.Handled = true;
        }

        private void BtnPainel_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (!BtnPainelApresentador.IsMouseCaptured || this.Content is not FrameworkElement raiz) return;

            Point posAtual = e.GetPosition(raiz);
            double dx = posAtual.X - pontoInicialMouseBtnPainel.X;
            double dy = posAtual.Y - pontoInicialMouseBtnPainel.Y;

            // Só considera arraste se mover mais de 5 pixels (evita falso arraste em clique rápido)
            if (!arrastouBtnPainel && (Math.Abs(dx) > 5 || Math.Abs(dy) > 5))
            {
                arrastouBtnPainel = true;
            }

            if (arrastouBtnPainel)
            {
                TransformBtnPainel.X = offsetInicialBtnPainel.X + dx;
                TransformBtnPainel.Y = offsetInicialBtnPainel.Y + dy;
                GarantirBotaoPainelDentroDaTela();
            }
        }

        private void BtnPainel_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!BtnPainelApresentador.IsMouseCaptured) return;

            BtnPainelApresentador.ReleaseMouseCapture();
            e.Handled = true;

            if (!arrastouBtnPainel)
            {
                BtnPainelApresentador_Click(sender, e);
            }
        }

        private void GarantirBotaoPainelDentroDaTela()
        {
            if (!IsLoaded || BtnPainelApresentador == null || TransformBtnPainel == null) return;
            if (this.Content is not FrameworkElement raiz) return;
            if (raiz.ActualWidth <= 0 || raiz.ActualHeight <= 0 || BtnPainelApresentador.ActualWidth <= 0) return;

            Point posVisual = BtnPainelApresentador.TranslatePoint(new Point(0, 0), raiz);
            double baseX = posVisual.X - TransformBtnPainel.X;
            double baseY = posVisual.Y - TransformBtnPainel.Y;

            double minX = -baseX;
            double maxX = (raiz.ActualWidth - BtnPainelApresentador.ActualWidth) - baseX;
            double minY = -baseY;
            double maxY = (raiz.ActualHeight - BtnPainelApresentador.ActualHeight) - baseY;

            if (maxX >= minX) TransformBtnPainel.X = Math.Clamp(TransformBtnPainel.X, minX, maxX);
            if (maxY >= minY) TransformBtnPainel.Y = Math.Clamp(TransformBtnPainel.Y, minY, maxY);
        }

        private void BtnPainelApresentador_Click(object sender, RoutedEventArgs e)
        {
            if (janelaFerramentas == null)
            {
                janelaFerramentas = new JanelaFerramentas(AbrirTemporizador, AbrirMesaSom, AbrirChamada, AbrirRoleta)
                {
                    Owner = this
                };
                ConfigurarPersistenciaPosicao(janelaFerramentas, "Pos_Painel");
            }

            if (janelaFerramentas.IsVisible)
            {
                janelaFerramentas.Hide();
            }
            else
            {
                janelaFerramentas.Show();
            }
        }

        private void AbrirTemporizador()
        {
            if (janelaTemporizador == null)
            {
                janelaTemporizador = new JanelaTemporizador(() => TocarAudio(somBuzzer))
                {
                    Owner = this
                };
                ConfigurarPersistenciaPosicao(janelaTemporizador, "Pos_Temporizador");
            }

            if (janelaTemporizador.IsVisible)
            {
                janelaTemporizador.Activate();
            }
            else
            {
                janelaTemporizador.Show();
            }
        }

        private void AbrirMesaSom()
        {
            if (janelaMesaSom == null)
            {
                janelaMesaSom = new JanelaMesaSom(ativar => AplicarDuckingBGM(ativar))
                {
                    Owner = this
                };
                ConfigurarPersistenciaPosicao(janelaMesaSom, "Pos_MesaSom");
            }

            if (janelaMesaSom.IsVisible)
            {
                janelaMesaSom.Activate();
            }
            else
            {
                janelaMesaSom.Show();
            }
        }

        private void AbrirRoleta()
        {
            if (janelaRoleta == null)
            {
                janelaRoleta = new JanelaRoleta(
                    () => (nomesEquipes, coresEquipes),
                    () => volumeGlobal,
                    ativar => AplicarDuckingBGM(ativar))
                {
                    Owner = this
                };
            }
            else
            {
                janelaRoleta.AtualizarListaTurmas();
            }

            if (janelaRoleta.IsVisible)
            {
                janelaRoleta.Activate();
            }
            else
            {
                janelaRoleta.Show();
            }
        }

        private bool painelEstavaVisivelAntesAlerta = false;
        private bool temporizadorEstavaVisivelAntesAlerta = false;
        private bool mesaSomEstavaVisivelAntesAlerta = false;

        private void OcultarJanelasFlutuantesParaAlerta()
        {
            if (IsVisible) Activate();
            painelEstavaVisivelAntesAlerta = janelaFerramentas?.IsVisible == true;
            temporizadorEstavaVisivelAntesAlerta = janelaTemporizador?.IsVisible == true;
            mesaSomEstavaVisivelAntesAlerta = janelaMesaSom?.IsVisible == true;

            if (painelEstavaVisivelAntesAlerta) janelaFerramentas?.Hide();
            if (temporizadorEstavaVisivelAntesAlerta) janelaTemporizador?.Hide();
            if (mesaSomEstavaVisivelAntesAlerta) janelaMesaSom?.Hide();

            chamadaEstavaVisivelAntesAlerta = janelaChamada?.IsVisible == true;
            if (chamadaEstavaVisivelAntesAlerta) janelaChamada?.Hide();

            roletaEstavaVisivelAntesAlerta = janelaRoleta?.IsVisible == true;
            if (roletaEstavaVisivelAntesAlerta) janelaRoleta?.Hide();
        }

        private void RestaurarJanelasFlutuantesAposAlerta()
        {
            if (painelEstavaVisivelAntesAlerta) janelaFerramentas?.Show();
            if (temporizadorEstavaVisivelAntesAlerta) janelaTemporizador?.Show();
            if (mesaSomEstavaVisivelAntesAlerta) janelaMesaSom?.Show();

            painelEstavaVisivelAntesAlerta = false;
            temporizadorEstavaVisivelAntesAlerta = false;
            mesaSomEstavaVisivelAntesAlerta = false;

            if (chamadaEstavaVisivelAntesAlerta) janelaChamada?.Show();
            chamadaEstavaVisivelAntesAlerta = false;

            if (roletaEstavaVisivelAntesAlerta) janelaRoleta?.Show();
            roletaEstavaVisivelAntesAlerta = false;
        }

        private void PosicionarNaTelaPrincipal()
        {
            Rect areaPrincipal = SystemParameters.WorkArea;
            this.WindowStartupLocation = WindowStartupLocation.Manual;
            this.Left = areaPrincipal.Left + (areaPrincipal.Width - this.Width) / 2;
            this.Top = areaPrincipal.Top + (areaPrincipal.Height - this.Height) / 2;
        }

        // ==================== GERENCIAR TURMAS E ALUNOS (v1.1.0 - Etapa 1) ====================

        private void Nav_ParaTurmas(object? sender, RoutedEventArgs? e)
        {
            OcultarTodasTelas();
            TelaTurmas.Visibility = Visibility.Visible;
            TxtNovosAlunos.Text = "";
            CarregarTurmasUI();
        }

        private void CarregarTurmasUI(int? selecionarTurmaId = null)
        {
            var turmas = RepositorioTurmasEquipes.ListarTurmas();

            ComboTurmaGerenciar.SelectionChanged -= ComboTurmaGerenciar_SelectionChanged;
            ComboTurmaGerenciar.ItemsSource = turmas;

            if (turmas.Count > 0)
            {
                Turma? alvo = selecionarTurmaId.HasValue
                    ? turmas.FirstOrDefault(t => t.Id == selecionarTurmaId.Value)
                    : turmas[0];

                ComboTurmaGerenciar.SelectedItem = alvo ?? turmas[0];
            }
            else
            {
                ComboTurmaGerenciar.SelectedItem = null;
            }

            ComboTurmaGerenciar.SelectionChanged += ComboTurmaGerenciar_SelectionChanged;

            bool temTurma = ComboTurmaGerenciar.SelectedItem is Turma;
            BtnRenomearTurma.IsEnabled = temTurma;
            BtnExcluirTurma.IsEnabled = temTurma;

            AtualizarListaAlunosUI();
        }

        private void ComboTurmaGerenciar_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool temTurma = ComboTurmaGerenciar.SelectedItem is Turma;
            BtnRenomearTurma.IsEnabled = temTurma;
            BtnExcluirTurma.IsEnabled = temTurma;
            AtualizarListaAlunosUI();
        }

        private void AtualizarListaAlunosUI()
        {
            PainelListaAlunos.Children.Clear();

            if (ComboTurmaGerenciar.SelectedItem is not Turma turmaSelecionada)
            {
                TxtTituloListaAlunos.Text = "ALUNOS DA TURMA (0)";
                PainelListaAlunos.Children.Add(new TextBlock
                {
                    Text = "Clique em \"+ NOVA TURMA\" acima ou em \"IMPORTAR CSV\" abaixo para cadastrar suas turmas e alunos.",
                    FontSize = 16,
                    FontWeight = FontWeights.Normal,
                    Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(5, 10, 5, 0)
                });
                return;
            }

            var alunos = RepositorioTurmasEquipes.ListarAlunosPorTurma(turmaSelecionada.Id);
            TxtTituloListaAlunos.Text = $"ALUNOS — {turmaSelecionada.Nome} ({alunos.Count})";

            if (alunos.Count == 0)
            {
                PainelListaAlunos.Children.Add(new TextBlock
                {
                    Text = "Nenhum aluno cadastrado nesta turma ainda. Cole a lista de nomes na caixa ao lado ou use \"IMPORTAR CSV\".",
                    FontSize = 15,
                    FontWeight = FontWeights.Normal,
                    Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(5, 10, 5, 0)
                });
                return;
            }

            int numero = 1;
            foreach (var aluno in alunos)
            {
                Border linha = new Border
                {
                    Background = new SolidColorBrush(numero % 2 == 0 ? Color.FromRgb(245, 248, 250) : Colors.White),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(225, 225, 225)),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(10, 8, 10, 8)
                };

                Grid grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                string prefixoNum = aluno.NumeroChamada > 0 ? $"{aluno.NumeroChamada:D2}. " : "--. ";
                TextBlock txtNome = new TextBlock
                {
                    Text = $"{prefixoNum}{aluno.Nome}",
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
                Grid.SetColumn(txtNome, 0);
                grid.Children.Add(txtNome);

                Button btnNumero = new Button
                {
                    Content = "Nº",
                    Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                    Foreground = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(12, 5, 12, 5),
                    Margin = new Thickness(8, 0, 6, 0),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Cursor = Cursors.Hand,
                    ToolTip = "Editar número da chamada",
                    Style = null
                };
                btnNumero.Click += async (s, ev) =>
                {
                    string valorAtual = aluno.NumeroChamada > 0 ? aluno.NumeroChamada.ToString() : "";
                    string? entrada = await SolicitarInput(
                        "Editar Número",
                        $"Digite o número da chamada de \"{aluno.Nome}\" (deixe em branco ou 0 para remover):",
                        valorAtual);

                    if (entrada == null) return;

                    int novoNumero = 0;
                    if (!string.IsNullOrWhiteSpace(entrada))
                    {
                        if (!int.TryParse(entrada, out novoNumero) || novoNumero < 0)
                        {
                            await MostrarAlerta("Digite um número inteiro válido (ex: 15).", "Aviso");
                            return;
                        }
                    }

                    if (novoNumero > 0)
                    {
                        var outroComMesmoNum = alunos.FirstOrDefault(a => a.Id != aluno.Id && a.NumeroChamada == novoNumero);
                        if (outroComMesmoNum != null)
                        {
                            MessageBoxResult confirmar = await MostrarAlerta(
                                $"O número {novoNumero:D2} já está atribuído a \"{outroComMesmoNum.Nome}\" na turma {turmaSelecionada.Nome}.\n\nDeseja usar esse número mesmo assim?",
                                "Atenção",
                                MessageBoxButton.YesNo);

                            if (confirmar != MessageBoxResult.Yes) return;
                        }
                    }

                    MostrarLoading("Atualizando número do aluno...");
                    try
                    {
                        await Task.Run(() =>
                            RepositorioTurmasEquipes.AtualizarNumeroAluno(aluno.Id, novoNumero));
                        OcultarLoading();
                        AtualizarListaAlunosUI();
                    }
                    catch (Exception ex)
                    {
                        OcultarLoading();
                        await MostrarAlerta($"Erro ao atualizar número do aluno.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                Grid.SetColumn(btnNumero, 1);
                grid.Children.Add(btnNumero);

                Button btnEditar = new Button
                {
                    Content = "EDITAR",
                    Background = new SolidColorBrush(Color.FromRgb(0, 148, 217)),
                    Foreground = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(12, 5, 12, 5),
                    Margin = new Thickness(0, 0, 6, 0),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Cursor = Cursors.Hand,
                    ToolTip = "Editar nome do aluno",
                    Style = null
                };
                btnEditar.Click += async (s, ev) =>
                {
                    string? novoNome = await SolicitarInput("Renomear Aluno", $"Digite o novo nome para \"{aluno.Nome}\":", aluno.Nome);
                    if (novoNome == null) return;

                    MostrarLoading("Atualizando nome do aluno...");
                    try
                    {
                        var res = await Task.Run(() =>
                            RepositorioTurmasEquipes.RenomearAluno(aluno.Id, turmaSelecionada.Id, novoNome));
                        OcultarLoading();

                        if (!res.Sucesso)
                        {
                            await MostrarAlerta(res.Erro, "Aviso");
                            return;
                        }
                        AtualizarListaAlunosUI();
                    }
                    catch (Exception ex)
                    {
                        OcultarLoading();
                        await MostrarAlerta($"Erro ao renomear aluno.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                Grid.SetColumn(btnEditar, 2);
                grid.Children.Add(btnEditar);

                Button btnExcluir = new Button
                {
                    Content = "🗑",
                    Width = 34,
                    Height = 32,
                    FontSize = 16,
                    Background = new SolidColorBrush(Color.FromRgb(216, 38, 29)),
                    Foreground = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    ToolTip = "Excluir aluno",
                    Style = null
                };
                btnExcluir.Click += async (s, ev) =>
                {
                    MessageBoxResult confirmar = await MostrarAlerta(
                        $"Deseja remover \"{aluno.Nome}\" da turma {turmaSelecionada.Nome}?",
                        "Atenção",
                        MessageBoxButton.YesNo);

                    if (confirmar == MessageBoxResult.Yes)
                    {
                        MostrarLoading("Removendo aluno...");
                        try
                        {
                            await Task.Run(() => RepositorioTurmasEquipes.ExcluirAluno(aluno.Id));
                            OcultarLoading();
                            AtualizarListaAlunosUI();
                        }
                        catch (Exception ex)
                        {
                            OcultarLoading();
                            await MostrarAlerta($"Erro ao remover aluno.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                };
                Grid.SetColumn(btnExcluir, 3);
                grid.Children.Add(btnExcluir);

                linha.Child = grid;
                PainelListaAlunos.Children.Add(linha);
                numero++;
            }
        }

        private async void BtnNovaTurma_Click(object sender, RoutedEventArgs e)
        {
            string? nome = await SolicitarInput("Nova Turma", "Digite o nome da nova turma (ex: 902):");
            if (nome == null) return;

            MostrarLoading("Criando turma...");
            try
            {
                var res = await Task.Run(() => RepositorioTurmasEquipes.CriarTurma(nome));
                OcultarLoading();

                if (!res.Sucesso)
                {
                    await MostrarAlerta(res.Erro, "Aviso");
                    return;
                }

                CarregarTurmasUI(res.Id);
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao criar turma.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnRenomearTurma_Click(object sender, RoutedEventArgs e)
        {
            if (ComboTurmaGerenciar.SelectedItem is not Turma turma) return;

            string? novoNome = await SolicitarInput("Renomear Turma", $"Digite o novo nome para a turma \"{turma.Nome}\":", turma.Nome);
            if (novoNome == null) return;

            MostrarLoading("Renomeando turma...");
            try
            {
                var res = await Task.Run(() => RepositorioTurmasEquipes.RenomearTurma(turma.Id, novoNome));
                OcultarLoading();

                if (!res.Sucesso)
                {
                    await MostrarAlerta(res.Erro, "Aviso");
                    return;
                }

                CarregarTurmasUI(turma.Id);
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao renomear turma.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnExcluirTurma_Click(object sender, RoutedEventArgs e)
        {
            if (ComboTurmaGerenciar.SelectedItem is not Turma turma) return;

            MessageBoxResult confirmar = await MostrarAlerta(
                $"Tem certeza que deseja excluir a turma \"{turma.Nome}\" e TODOS os seus alunos e formações de equipes?\n\nEssa ação não pode ser desfeita.",
                "Atenção",
                MessageBoxButton.YesNo);

            if (confirmar == MessageBoxResult.Yes)
            {
                MostrarLoading($"Excluindo turma {turma.Nome}...");
                try
                {
                    await Task.Run(() => RepositorioTurmasEquipes.ExcluirTurma(turma.Id));
                    OcultarLoading();
                    CarregarTurmasUI();
                }
                catch (Exception ex)
                {
                    OcultarLoading();
                    await MostrarAlerta($"Erro ao excluir turma.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnAdicionarAlunos_Click(object sender, RoutedEventArgs e)
        {
            if (ComboTurmaGerenciar.SelectedItem is not Turma turma)
            {
                await MostrarAlerta("Crie ou selecione uma turma antes de adicionar alunos.", "Aviso");
                return;
            }

            string texto = TxtNovosAlunos.Text;
            if (string.IsNullOrWhiteSpace(texto))
            {
                await MostrarAlerta("Digite ou cole pelo menos um nome de aluno na caixa à esquerda.", "Aviso");
                return;
            }

            string[] linhas = texto.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

            MostrarLoading($"Adicionando alunos à turma {turma.Nome}...");
            try
            {
                var (adicionados, ignorados) = await Task.Run(() =>
                    RepositorioTurmasEquipes.AdicionarAlunosEmLote(turma.Id, linhas));

                OcultarLoading();
                TxtNovosAlunos.Text = "";
                CarregarTurmasUI(turma.Id);

                string msg = $"{adicionados} aluno(s) adicionado(s) à turma {turma.Nome}.";
                if (ignorados > 0) msg += $"\n{ignorados} nome(s) duplicado(s) foram ignorados.";

                await MostrarAlerta(msg, "Sucesso");
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao adicionar alunos.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnImportarTurmasCsv_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Arquivos CSV (*.csv)|*.csv",
                Title = "Selecione o arquivo CSV de Turmas e Alunos"
            };

            if (openFileDialog.ShowDialog() != true) return;

            string caminho = openFileDialog.FileName;

            MostrarLoading("Validando e importando CSV...");
            try
            {
                var validacao = await Task.Run(() =>
                {
                    bool ok = RepositorioTurmasEquipes.LerEValidarCsvTurmas(
                        caminho,
                        out var registros,
                        out string erro);
                    return (ok, registros, erro);
                });

                if (!validacao.ok)
                {
                    OcultarLoading();
                    await MostrarAlerta(validacao.erro, "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var resultado = await Task.Run(() =>
                    RepositorioTurmasEquipes.ImportarTurmasEAlunosCsv(validacao.registros));

                OcultarLoading();
                CarregarTurmasUI(resultado.PrimeiraTurmaId);

                string msg = $"Importação concluída!\n\n" +
                             $"• {resultado.TurmasCriadas} turma(s) nova(s) criada(s)\n" +
                             $"• {resultado.AlunosAdicionados} aluno(s) adicionado(s)";
                if (resultado.DuplicadosIgnorados > 0)
                {
                    msg += $"\n• {resultado.DuplicadosIgnorados} registro(s) duplicado(s) ignorado(s)";
                }

                await MostrarAlerta(msg, "Sucesso");
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao importar o arquivo CSV.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // ==================== GERENCIAR EQUIPES / FORMAÇÕES (v1.1.0 - Etapa 2) ====================

        private int formacaoEditandoId = -1; // -1 = Nova formação
        private bool ordemFoiSorteadaNaEdicao = false;
        private List<Aluno> alunosTurmaFormacaoAtual = new List<Aluno>();
        private readonly List<Aluno>[] membrosEquipesEdicao =
        {
            new List<Aluno>(),
            new List<Aluno>(),
            new List<Aluno>(),
            new List<Aluno>()
        };

        private async void Nav_ParaEquipes(object sender, RoutedEventArgs e)
        {
            OcultarTodasTelas();
            TelaEquipes.Visibility = Visibility.Visible;

            MostrarLoading("Carregando turmas e formações...");
            try
            {
                var dados = await Task.Run(() =>
                {
                    var turmas = RepositorioTurmasEquipes.ListarTurmas();
                    var formacoes = RepositorioTurmasEquipes.ListarFormacoes();
                    return (turmas, formacoes);
                });
                OcultarLoading();

                if (dados.turmas.Count == 0)
                {
                    await MostrarAlerta("Cadastre pelo menos uma turma e seus alunos antes de montar equipes.", "Aviso");
                    Nav_ParaTurmas(null, null);
                    return;
                }

                ComboTurmaFormacao.SelectionChanged -= ComboTurmaFormacao_SelectionChanged;
                ComboTurmaFormacao.ItemsSource = dados.turmas;
                ComboTurmaFormacao.SelectedIndex = 0;
                ComboTurmaFormacao.SelectionChanged += ComboTurmaFormacao_SelectionChanged;

                AtualizarComboFormacoes(dados.formacoes, dados.formacoes.Count > 0 ? dados.formacoes[0].Id : null);

                if (dados.formacoes.Count > 0)
                {
                    await CarregarFormacaoExistenteAsync(dados.formacoes[0].Id);
                }
                else
                {
                    await IniciarNovaFormacaoAsync();
                }
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar formações de equipes.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AtualizarComboFormacoes(List<FormacaoEquipes> formacoes, int? selecionarId)
        {
            ComboFormacaoEquipes.SelectionChanged -= ComboFormacaoEquipes_SelectionChanged;
            ComboFormacaoEquipes.ItemsSource = formacoes;

            if (selecionarId.HasValue)
            {
                ComboFormacaoEquipes.SelectedItem = formacoes.FirstOrDefault(f => f.Id == selecionarId.Value);
            }
            else
            {
                ComboFormacaoEquipes.SelectedItem = null;
            }

            ComboFormacaoEquipes.SelectionChanged += ComboFormacaoEquipes_SelectionChanged;
            BtnExcluirFormacao.IsEnabled = ComboFormacaoEquipes.SelectedItem is FormacaoEquipes;
        }

        private async void ComboFormacaoEquipes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ComboFormacaoEquipes.SelectedItem is FormacaoEquipes formacao)
            {
                BtnExcluirFormacao.IsEnabled = true;
                await CarregarFormacaoExistenteAsync(formacao.Id);
            }
            else
            {
                BtnExcluirFormacao.IsEnabled = false;
            }
        }

        private async void BtnNovaFormacao_Click(object sender, RoutedEventArgs e)
        {
            await IniciarNovaFormacaoAsync();
        }

        private async Task IniciarNovaFormacaoAsync()
        {
            formacaoEditandoId = -1;
            ordemFoiSorteadaNaEdicao = false;

            ComboFormacaoEquipes.SelectionChanged -= ComboFormacaoEquipes_SelectionChanged;
            ComboFormacaoEquipes.SelectedItem = null;
            ComboFormacaoEquipes.SelectionChanged += ComboFormacaoEquipes_SelectionChanged;
            BtnExcluirFormacao.IsEnabled = false;

            ComboTurmaFormacao.IsEnabled = true;

            TxtFormNomeEq1.Text = "Equipe 1"; CorFormEq1.SelectedColor = (Color)ColorConverter.ConvertFromString("#e3262e");
            TxtFormNomeEq2.Text = "Equipe 2"; CorFormEq2.SelectedColor = (Color)ColorConverter.ConvertFromString("#0094D9");
            TxtFormNomeEq3.Text = "Equipe 3"; CorFormEq3.SelectedColor = (Color)ColorConverter.ConvertFromString("#27ae60");
            TxtFormNomeEq4.Text = "Equipe 4"; CorFormEq4.SelectedColor = (Color)ColorConverter.ConvertFromString("#FFD42A");

            for (int i = 0; i < 4; i++) membrosEquipesEdicao[i].Clear();

            if (ComboTurmaFormacao.SelectedItem is Turma turma)
            {
                await CarregarAlunosESugestaoNovaFormacaoAsync(turma);
            }
        }

        private async Task CarregarAlunosESugestaoNovaFormacaoAsync(Turma turma)
        {
            MostrarLoading($"Carregando alunos da turma {turma.Nome}...");
            try
            {
                var res = await Task.Run(() =>
                {
                    var alunos = RepositorioTurmasEquipes.ListarAlunosPorTurma(turma.Id);
                    string sugestao = RepositorioTurmasEquipes.SugerirProximoCodigo(turma.Id, turma.Nome);
                    return (alunos, sugestao);
                });
                OcultarLoading();

                alunosTurmaFormacaoAtual = res.alunos;
                TxtCodigoFormacao.Text = res.sugestao;

                for (int i = 0; i < 4; i++) membrosEquipesEdicao[i].Clear();
                ordemFoiSorteadaNaEdicao = false;

                RenderizarMontagemEquipesUI();
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar alunos da turma.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void ComboTurmaFormacao_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (formacaoEditandoId != -1) return;
            if (ComboTurmaFormacao.SelectedItem is Turma turma)
            {
                await CarregarAlunosESugestaoNovaFormacaoAsync(turma);
            }
        }

        private async Task CarregarFormacaoExistenteAsync(int formacaoId)
        {
            MostrarLoading("Carregando formação de equipes...");
            try
            {
                var dados = await Task.Run(() =>
                {
                    var form = RepositorioTurmasEquipes.ObterFormacaoCompleta(formacaoId);
                    var alunos = form != null
                        ? RepositorioTurmasEquipes.ListarAlunosPorTurma(form.TurmaId)
                        : new List<Aluno>();
                    return (form, alunos);
                });
                OcultarLoading();

                if (dados.form == null) return;

                formacaoEditandoId = dados.form.Id;
                ordemFoiSorteadaNaEdicao = true;
                alunosTurmaFormacaoAtual = dados.alunos;

                // Seleciona e trava a turma da formação carregada
                ComboTurmaFormacao.SelectionChanged -= ComboTurmaFormacao_SelectionChanged;
                if (ComboTurmaFormacao.ItemsSource is List<Turma> listaTurmas)
                {
                    ComboTurmaFormacao.SelectedItem = listaTurmas.FirstOrDefault(t => t.Id == dados.form.TurmaId);
                }
                ComboTurmaFormacao.IsEnabled = false;
                ComboTurmaFormacao.SelectionChanged += ComboTurmaFormacao_SelectionChanged;

                TxtCodigoFormacao.Text = dados.form.Codigo;

                TxtFormNomeEq1.Text = dados.form.NomesEquipes[0];
                TxtFormNomeEq2.Text = dados.form.NomesEquipes[1];
                TxtFormNomeEq3.Text = dados.form.NomesEquipes[2];
                TxtFormNomeEq4.Text = dados.form.NomesEquipes[3];

                CorFormEq1.SelectedColor = (Color)ColorConverter.ConvertFromString(dados.form.CoresEquipes[0]);
                CorFormEq2.SelectedColor = (Color)ColorConverter.ConvertFromString(dados.form.CoresEquipes[1]);
                CorFormEq3.SelectedColor = (Color)ColorConverter.ConvertFromString(dados.form.CoresEquipes[2]);
                CorFormEq4.SelectedColor = (Color)ColorConverter.ConvertFromString(dados.form.CoresEquipes[3]);

                for (int i = 0; i < 4; i++) membrosEquipesEdicao[i].Clear();

                var mapaAlunos = alunosTurmaFormacaoAtual.ToDictionary(a => a.Id);
                foreach (var membro in dados.form.Membros.OrderBy(m => m.OrdemSorteada))
                {
                    if (membro.IndiceEquipe < 0 || membro.IndiceEquipe >= 4) continue;

                    if (membro.EhCoringa)
                    {
                        membrosEquipesEdicao[membro.IndiceEquipe].Add(new Aluno
                        {
                            Id = 0,
                            TurmaId = dados.form.TurmaId,
                            NumeroChamada = 0,
                            Nome = "CORINGA"
                        });
                    }
                    else if (mapaAlunos.TryGetValue(membro.AlunoId, out Aluno? aluno))
                    {
                        membrosEquipesEdicao[membro.IndiceEquipe].Add(aluno);
                    }
                }

                RenderizarMontagemEquipesUI();
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar formação.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private Color ObterCorEquipeFormacao(int indice)
        {
            return indice switch
            {
                0 => CorFormEq1.SelectedColor ?? (Color)ColorConverter.ConvertFromString("#e3262e"),
                1 => CorFormEq2.SelectedColor ?? (Color)ColorConverter.ConvertFromString("#0094D9"),
                2 => CorFormEq3.SelectedColor ?? (Color)ColorConverter.ConvertFromString("#27ae60"),
                _ => CorFormEq4.SelectedColor ?? (Color)ColorConverter.ConvertFromString("#FFD42A")
            };
        }

        private void CorFormEq_SelectedColorChanged(object sender, RoutedPropertyChangedEventArgs<Color?> e)
        {
            if (!IsLoaded || PainelAlunosDisponiveis == null) return;
            RenderizarMontagemEquipesUI();
        }

        private void RenderizarMontagemEquipesUI()
        {
            // Atualiza a cor da borda de cada card de equipe
            BordaCardEq1.BorderBrush = new SolidColorBrush(ObterCorEquipeFormacao(0));
            BordaCardEq2.BorderBrush = new SolidColorBrush(ObterCorEquipeFormacao(1));
            BordaCardEq3.BorderBrush = new SolidColorBrush(ObterCorEquipeFormacao(2));
            BordaCardEq4.BorderBrush = new SolidColorBrush(ObterCorEquipeFormacao(3));

            var alocados = new HashSet<int>();
            for (int eq = 0; eq < 4; eq++)
            {
                foreach (var a in membrosEquipesEdicao[eq])
                {
                    if (!a.EhCoringa) alocados.Add(a.Id);
                }
            }

            // 1. Lista de alunos disponíveis
            PainelAlunosDisponiveis.Children.Clear();
            var disponiveis = alunosTurmaFormacaoAtual.Where(a => !alocados.Contains(a.Id)).ToList();
            TxtTituloDisponiveis.Text = $"DISPONÍVEIS ({disponiveis.Count})";

            if (disponiveis.Count == 0)
            {
                PainelAlunosDisponiveis.Children.Add(new TextBlock
                {
                    Text = alunosTurmaFormacaoAtual.Count == 0
                        ? "Esta turma não possui alunos cadastrados."
                        : "Todos os alunos da turma já foram alocados nas equipes!",
                    FontSize = 14,
                    FontWeight = FontWeights.Normal,
                    Foreground = new SolidColorBrush(Color.FromRgb(102, 102, 102)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 8, 4, 0)
                });
            }
            else
            {
                Color[] coresAtuais =
                {
                    ObterCorEquipeFormacao(0),
                    ObterCorEquipeFormacao(1),
                    ObterCorEquipeFormacao(2),
                    ObterCorEquipeFormacao(3)
                };

                int idxLinha = 0;
                foreach (var aluno in disponiveis)
                {
                    Border linha = new Border
                    {
                        Background = new SolidColorBrush(idxLinha % 2 == 0 ? Colors.White : Color.FromRgb(245, 248, 250)),
                        BorderBrush = new SolidColorBrush(Color.FromRgb(230, 230, 230)),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(6, 5, 6, 5)
                    };

                    Grid g = new Grid();
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    string prefixo = aluno.NumeroChamada > 0 ? $"{aluno.NumeroChamada:D2}. " : "";
                    TextBlock txt = new TextBlock
                    {
                        Text = $"{prefixo}{aluno.Nome}",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 6, 0)
                    };
                    Grid.SetColumn(txt, 0);
                    g.Children.Add(txt);

                    StackPanel botoesEq = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    for (int eq = 0; eq < 4; eq++)
                    {
                        int equipeDestino = eq;
                        Button btn = new Button
                        {
                            Content = (eq + 1).ToString(),
                            Width = 24,
                            Height = 24,
                            FontSize = 12,
                            FontWeight = FontWeights.Bold,
                            Background = new SolidColorBrush(coresAtuais[eq]),
                            Foreground = ObterCorContraste(coresAtuais[eq]),
                            BorderThickness = new Thickness(0),
                            Margin = new Thickness(2, 0, 0, 0),
                            Cursor = Cursors.Hand,
                            ToolTip = $"Enviar para Equipe {eq + 1}",
                            Style = null
                        };
                        btn.Click += (s, ev) =>
                        {
                            membrosEquipesEdicao[equipeDestino].Add(aluno);
                            if (formacaoEditandoId == -1) ordemFoiSorteadaNaEdicao = false;
                            RenderizarMontagemEquipesUI();
                        };
                        botoesEq.Children.Add(btn);
                    }

                    Grid.SetColumn(botoesEq, 1);
                    g.Children.Add(botoesEq);

                    linha.Child = g;
                    PainelAlunosDisponiveis.Children.Add(linha);
                    idxLinha++;
                }
            }

            // 2. Painéis das 4 equipes com a fila de representantes (1º, 2º, 3º...)
            StackPanel[] paineisEquipes = { PainelMembrosEq1, PainelMembrosEq2, PainelMembrosEq3, PainelMembrosEq4 };
            TextBlock[] titulosQtd = { TxtQtdEq1, TxtQtdEq2, TxtQtdEq3, TxtQtdEq4 };

            for (int eq = 0; eq < 4; eq++)
            {
                int indiceEquipe = eq;
                var listaMembros = membrosEquipesEdicao[eq];
                titulosQtd[eq].Text = $"Eq {eq + 1} ({listaMembros.Count})";

                paineisEquipes[eq].Children.Clear();

                if (listaMembros.Count == 0)
                {
                    paineisEquipes[eq].Children.Add(new TextBlock
                    {
                        Text = "Nenhum integrante ainda.",
                        FontSize = 13,
                        FontWeight = FontWeights.Normal,
                        Foreground = new SolidColorBrush(Color.FromRgb(140, 140, 140)),
                        Margin = new Thickness(4, 10, 4, 0)
                    });
                    continue;
                }

                for (int pos = 0; pos < listaMembros.Count; pos++)
                {
                    int posicaoAtual = pos;
                    Aluno membro = listaMembros[pos];

                    bool ehCoringa = membro.EhCoringa;

                    Border linhaMembro = new Border
                    {
                        Background = new SolidColorBrush(ehCoringa
                                                ? Color.FromRgb(255, 240, 240)
                                                : (pos % 2 == 0 ? Color.FromRgb(248, 250, 252) : Colors.White)),
                        BorderBrush = new SolidColorBrush(ehCoringa ? Color.FromRgb(216, 38, 29) : Color.FromRgb(232, 232, 232)),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(5, 4, 5, 4)
                    };

                    Grid gm = new Grid();
                    gm.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    gm.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock txtMembro = new TextBlock
                    {
                        Text = ehCoringa ? $"{pos + 1}º  ★ CORINGA" : $"{pos + 1}º  {membro.Nome}",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(ehCoringa ? Color.FromRgb(216, 38, 29) : Color.FromRgb(51, 51, 51)),
                        VerticalAlignment = VerticalAlignment.Center,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 0, 4, 0)
                    };
                    Grid.SetColumn(txtMembro, 0);
                    gm.Children.Add(txtMembro);

                    StackPanel acoes = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                    Button btnSubir = new Button
                    {
                        Content = "↑",
                        Width = 22,
                        Height = 22,
                        FontSize = 12,
                        Background = new SolidColorBrush(Color.FromRgb(0, 148, 217)),
                        Foreground = new SolidColorBrush(Colors.White),
                        BorderThickness = new Thickness(0),
                        Margin = new Thickness(0, 0, 2, 0),
                        Cursor = Cursors.Hand,
                        IsEnabled = pos > 0,
                        Opacity = pos > 0 ? 1.0 : 0.35,
                        ToolTip = "Subir na ordem",
                        Style = null
                    };
                    btnSubir.Click += (s, ev) =>
                    {
                        var temp = membrosEquipesEdicao[indiceEquipe][posicaoAtual - 1];
                        membrosEquipesEdicao[indiceEquipe][posicaoAtual - 1] = membrosEquipesEdicao[indiceEquipe][posicaoAtual];
                        membrosEquipesEdicao[indiceEquipe][posicaoAtual] = temp;
                        RenderizarMontagemEquipesUI();
                    };
                    acoes.Children.Add(btnSubir);

                    Button btnDescer = new Button
                    {
                        Content = "↓",
                        Width = 22,
                        Height = 22,
                        FontSize = 12,
                        Background = new SolidColorBrush(Color.FromRgb(0, 148, 217)),
                        Foreground = new SolidColorBrush(Colors.White),
                        BorderThickness = new Thickness(0),
                        Margin = new Thickness(0, 0, 2, 0),
                        Cursor = Cursors.Hand,
                        IsEnabled = pos < listaMembros.Count - 1,
                        Opacity = pos < listaMembros.Count - 1 ? 1.0 : 0.35,
                        ToolTip = "Descer na ordem",
                        Style = null
                    };
                    btnDescer.Click += (s, ev) =>
                    {
                        var temp = membrosEquipesEdicao[indiceEquipe][posicaoAtual + 1];
                        membrosEquipesEdicao[indiceEquipe][posicaoAtual + 1] = membrosEquipesEdicao[indiceEquipe][posicaoAtual];
                        membrosEquipesEdicao[indiceEquipe][posicaoAtual] = temp;
                        RenderizarMontagemEquipesUI();
                    };
                    acoes.Children.Add(btnDescer);

                    Button btnRemover = new Button
                    {
                        Content = "✕",
                        Width = 22,
                        Height = 22,
                        FontSize = 11,
                        Background = new SolidColorBrush(Color.FromRgb(216, 38, 29)),
                        Foreground = new SolidColorBrush(Colors.White),
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand,
                        ToolTip = "Remover da equipe",
                        Style = null
                    };
                    btnRemover.Click += (s, ev) =>
                    {
                        membrosEquipesEdicao[indiceEquipe].RemoveAt(posicaoAtual);
                        RenderizarMontagemEquipesUI();
                    };
                    acoes.Children.Add(btnRemover);

                    Grid.SetColumn(acoes, 1);
                    gm.Children.Add(acoes);

                    linhaMembro.Child = gm;
                    paineisEquipes[eq].Children.Add(linhaMembro);
                }
            }
        }

        private void SortearOrdemEquipesInterno()
        {
            for (int eq = 0; eq < 4; eq++)
            {
                var lista = membrosEquipesEdicao[eq];
                for (int i = lista.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (lista[i], lista[j]) = (lista[j], lista[i]);
                }
            }

            ordemFoiSorteadaNaEdicao = true;
            RenderizarMontagemEquipesUI();
        }

        private void BtnAdicionarCoringa_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || !int.TryParse(btn.Tag?.ToString(), out int indiceEquipe)) return;
            if (indiceEquipe < 0 || indiceEquipe >= 4) return;

            int turmaId = (ComboTurmaFormacao.SelectedItem as Turma)?.Id ?? 0;
            membrosEquipesEdicao[indiceEquipe].Add(new Aluno
            {
                Id = 0,
                TurmaId = turmaId,
                NumeroChamada = 0,
                Nome = "CORINGA"
            });

            ordemFoiSorteadaNaEdicao = false;
            RenderizarMontagemEquipesUI();
        }

        private async void BtnSortearOrdemEquipes_Click(object sender, RoutedEventArgs e)
        {
            int totalAlocados = membrosEquipesEdicao.Sum(l => l.Count);
            if (totalAlocados == 0)
            {
                await MostrarAlerta("Adicione os alunos nas equipes antes de sortear a ordem dos representantes.", "Aviso");
                return;
            }

            SortearOrdemEquipesInterno();
            await MostrarAlerta("Ordem aleatória dos representantes sorteada! Clique em \"SALVAR FORMAÇÃO\" para fixá-la.", "Pronto");
        }

        private async void BtnLimparMembrosEquipes_Click(object sender, RoutedEventArgs e)
        {
            if (membrosEquipesEdicao.Sum(l => l.Count) == 0) return;

            MessageBoxResult confirmar = await MostrarAlerta(
                "Deseja devolver todos os alunos para a lista de disponíveis?",
                "Atenção",
                MessageBoxButton.YesNo);

            if (confirmar == MessageBoxResult.Yes)
            {
                for (int i = 0; i < 4; i++) membrosEquipesEdicao[i].Clear();
                ordemFoiSorteadaNaEdicao = false;
                RenderizarMontagemEquipesUI();
            }
        }

        private async void BtnSalvarFormacao_Click(object sender, RoutedEventArgs e)
        {
            if (ComboTurmaFormacao.SelectedItem is not Turma turma)
            {
                await MostrarAlerta("Selecione uma turma para a formação.", "Aviso");
                return;
            }

            string codigo = TxtCodigoFormacao.Text.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(codigo))
            {
                await MostrarAlerta("Digite o código da formação (ex: 9-T3-JPR01).", "Aviso");
                return;
            }

            int totalAlocados = membrosEquipesEdicao.Sum(l => l.Count);
            if (totalAlocados == 0)
            {
                await MostrarAlerta("Aloque pelo menos um aluno nas equipes antes de salvar.", "Aviso");
                return;
            }

            if (membrosEquipesEdicao.Any(l => l.Count(a => !a.EhCoringa) == 0))
            {
                await MostrarAlerta("Todas as 4 equipes precisam ter pelo menos um aluno cadastrado antes de salvar.", "Aviso");
                return;
            }

            // Regra: todas as 4 equipes precisam ter exatamente o mesmo número de membros
            int maxMembros = membrosEquipesEdicao.Max(l => l.Count);
            int minMembros = membrosEquipesEdicao.Min(l => l.Count);
            if (minMembros != maxMembros)
            {
                MessageBoxResult completar = await MostrarAlerta(
                    $"Todas as equipes precisam ter o mesmo número de membros!\n\n" +
                    $"Atual: Eq 1 ({membrosEquipesEdicao[0].Count}) | Eq 2 ({membrosEquipesEdicao[1].Count}) | Eq 3 ({membrosEquipesEdicao[2].Count}) | Eq 4 ({membrosEquipesEdicao[3].Count}).\n\n" +
                    $"Deseja completar automaticamente as equipes menores com CORINGA(s) para que todas fiquem com {maxMembros} membros?",
                    "Equipes Desiguais",
                    MessageBoxButton.YesNo);

                if (completar != MessageBoxResult.Yes) return;

                for (int eq = 0; eq < 4; eq++)
                {
                    while (membrosEquipesEdicao[eq].Count < maxMembros)
                    {
                        membrosEquipesEdicao[eq].Add(new Aluno
                        {
                            Id = 0,
                            TurmaId = turma.Id,
                            NumeroChamada = 0,
                            Nome = "CORINGA"
                        });
                    }
                }

                ordemFoiSorteadaNaEdicao = false;
                RenderizarMontagemEquipesUI();
            }

            if (!ordemFoiSorteadaNaEdicao)
            {
                MessageBoxResult sortearAgora = await MostrarAlerta(
                    "A ordem aleatória dos representantes ainda não foi sorteada após as alterações.\n\nDeseja sortear agora antes de salvar? (Clicando em NÃO, a ordem atual será mantida.)",
                    "Ordem dos Representantes",
                    MessageBoxButton.YesNoCancel);

                if (sortearAgora == MessageBoxResult.Cancel) return;
                if (sortearAgora == MessageBoxResult.Yes)
                {
                    SortearOrdemEquipesInterno();
                }
            }

            string[] nomes =
            {
                string.IsNullOrWhiteSpace(TxtFormNomeEq1.Text) ? "Equipe 1" : TxtFormNomeEq1.Text.Trim(),
                string.IsNullOrWhiteSpace(TxtFormNomeEq2.Text) ? "Equipe 2" : TxtFormNomeEq2.Text.Trim(),
                string.IsNullOrWhiteSpace(TxtFormNomeEq3.Text) ? "Equipe 3" : TxtFormNomeEq3.Text.Trim(),
                string.IsNullOrWhiteSpace(TxtFormNomeEq4.Text) ? "Equipe 4" : TxtFormNomeEq4.Text.Trim()
            };

            string[] cores =
            {
                ObterCorEquipeFormacao(0).ToString(),
                ObterCorEquipeFormacao(1).ToString(),
                ObterCorEquipeFormacao(2).ToString(),
                ObterCorEquipeFormacao(3).ToString()
            };

            var membrosParaSalvar = new List<(int IndiceEquipe, int? AlunoId, int OrdemSorteada)>();
            for (int eq = 0; eq < 4; eq++)
            {
                for (int pos = 0; pos < membrosEquipesEdicao[eq].Count; pos++)
                {
                    int? alunoId = membrosEquipesEdicao[eq][pos].EhCoringa ? null : membrosEquipesEdicao[eq][pos].Id;
                    membrosParaSalvar.Add((eq, alunoId, pos + 1));
                }
            }

            int idParaSalvar = formacaoEditandoId;
            int turmaId = turma.Id;

            MostrarLoading($"Salvando formação {codigo}...");
            try
            {
                var resultado = await Task.Run(() =>
                    RepositorioTurmasEquipes.SalvarFormacao(idParaSalvar, codigo, turmaId, nomes, cores, membrosParaSalvar));

                if (!resultado.Sucesso)
                {
                    OcultarLoading();
                    await MostrarAlerta(resultado.Erro, "Aviso");
                    return;
                }

                var formacoesAtualizadas = await Task.Run(() => RepositorioTurmasEquipes.ListarFormacoes());
                OcultarLoading();

                formacaoEditandoId = resultado.Id;
                ordemFoiSorteadaNaEdicao = true;
                ComboTurmaFormacao.IsEnabled = false;
                TxtCodigoFormacao.Text = codigo;

                AtualizarComboFormacoes(formacoesAtualizadas, resultado.Id);
                await MostrarAlerta($"Formação \"{codigo}\" salva com sucesso!", "Sucesso");
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao salvar formação.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnExcluirFormacao_Click(object sender, RoutedEventArgs e)
        {
            if (ComboFormacaoEquipes.SelectedItem is not FormacaoEquipes formacao) return;

            MessageBoxResult confirmar = await MostrarAlerta(
                $"Tem certeza que deseja excluir a formação \"{formacao.Codigo}\" (Turma {formacao.NomeTurma})?\n\nAs sessões e registros de faltas vinculados a ela também serão apagados.",
                "Atenção",
                MessageBoxButton.YesNo);

            if (confirmar != MessageBoxResult.Yes) return;

            MostrarLoading($"Excluindo formação {formacao.Codigo}...");
            try
            {
                await Task.Run(() => RepositorioTurmasEquipes.ExcluirFormacao(formacao.Id));
                var restantes = await Task.Run(() => RepositorioTurmasEquipes.ListarFormacoes());
                OcultarLoading();

                if (restantes.Count > 0)
                {
                    AtualizarComboFormacoes(restantes, restantes[0].Id);
                    await CarregarFormacaoExistenteAsync(restantes[0].Id);
                }
                else
                {
                    AtualizarComboFormacoes(restantes, null);
                    await IniciarNovaFormacaoAsync();
                }
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao excluir formação.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ==================== REPRESENTANTES DA RODADA E CHAMADA (v1.1.0 - Etapa 3) ====================

        private FormacaoMembroInfo? ObterRepresentanteAtualEquipe(int indiceEquipe)
        {
            if (formacaoAtual == null || indiceEquipe < 0 || indiceEquipe > 3) return null;

            var membrosEq = formacaoAtual.Membros
                .Where(m => m.IndiceEquipe == indiceEquipe)
                .OrderBy(m => m.OrdemSorteada)
                .ToList();

            if (membrosEq.Count == 0) return null;

            int indiceNaFila = indexPerguntaAtual % membrosEq.Count;
            return membrosEq[indiceNaFila];
        }

        private void AplicarEstiloRepresentantePopup(int indiceEquipe, FormacaoMembroInfo? representante)
        {
            Color corEquipe = coresEquipes[indiceEquipe];
            SolidColorBrush corContraste = ObterCorContraste(corEquipe);

            BordaPopupRep.Background = new SolidColorBrush(Color.FromArgb(235, corEquipe.R, corEquipe.G, corEquipe.B));
            TxtPopupRepCabecalho.Foreground = corContraste;

            if (representante == null)
            {
                TxtPopupRepCabecalho.Text = nomesEquipes[indiceEquipe].ToUpper();
                BordaPopupRepStatus.Background = Brushes.Transparent;
                BordaPopupRepStatus.Padding = new Thickness(0);
                TxtPopupRepNome.Text = "-";
                TxtPopupRepNome.Foreground = corContraste;
                return;
            }

            TxtPopupRepCabecalho.Text = $"{nomesEquipes[indiceEquipe].ToUpper()}  •  {representante.OrdemSorteada}º";

            if (representante.EhCoringa)
            {
                BordaPopupRepStatus.Background = new SolidColorBrush(Color.FromArgb(220, 255, 255, 255));
                BordaPopupRepStatus.Padding = new Thickness(6, 2, 6, 2);
                TxtPopupRepNome.Text = "★ CORINGA";
                TxtPopupRepNome.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
            }
            else if (faltasSessaoAtual.TryGetValue(representante.AlunoId, out bool ehJustificada))
            {
                if (ehJustificada)
                {
                    BordaPopupRepStatus.Background = new SolidColorBrush(Color.FromArgb(235, 235, 244, 250));
                    BordaPopupRepStatus.Padding = new Thickness(6, 2, 6, 2);
                    TxtPopupRepNome.Text = $"{representante.NomeAluno} (JUSTIFICADA)";
                    TxtPopupRepNome.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
                }
                else
                {
                    BordaPopupRepStatus.Background = new SolidColorBrush(Color.FromArgb(235, 255, 240, 240));
                    BordaPopupRepStatus.Padding = new Thickness(6, 2, 6, 2);
                    TxtPopupRepNome.Text = $"{representante.NomeAluno} (FALTOU)";
                    TxtPopupRepNome.Foreground = new SolidColorBrush(Color.FromRgb(216, 38, 29));
                }
            }
            else
            {
                BordaPopupRepStatus.Background = Brushes.Transparent;
                BordaPopupRepStatus.Padding = new Thickness(0);
                TxtPopupRepNome.Text = representante.NomeAluno;
                TxtPopupRepNome.Foreground = corContraste;
            }
        }

        private void AtualizarRepresentantesUI()
        {
            Border[] bordasPlacar = { BordaPlacarEq1, BordaPlacarEq2, BordaPlacarEq3, BordaPlacarEq4 };
            FecharDropdownRepresentante();

            if (formacaoAtual == null)
            {
                TxtAvisoRepresentantesVinheta.Visibility = Visibility.Collapsed;
                BtnChamadaJogo.Visibility = Visibility.Collapsed;

                foreach (var bp in bordasPlacar)
                {
                    bp.Cursor = Cursors.Arrow;
                    bp.ToolTip = null;
                }
                return;
            }

            TxtAvisoRepresentantesVinheta.Visibility = Visibility.Visible;
            BtnChamadaJogo.Visibility = Visibility.Visible;
            TxtBtnChamadaJogo.Text = $"CHAMADA ({dataSessaoAtual})";

            foreach (var bp in bordasPlacar)
            {
                bp.Cursor = Cursors.Hand;
                bp.ToolTip = "Clique para ver o representante desta rodada";
            }
        }

        private bool EhFilhoDe(DependencyObject? origem, params DependencyObject[] alvos)
        {
            DependencyObject? atual = origem;
            while (atual != null)
            {
                foreach (var alvo in alvos)
                {
                    if (ReferenceEquals(atual, alvo)) return true;
                }

                atual = atual is Visual
                    ? VisualTreeHelper.GetParent(atual)
                    : LogicalTreeHelper.GetParent(atual);
            }
            return false;
        }

        private void BtnAbrirChamadaJogo_Click(object sender, RoutedEventArgs e)
        {
            AbrirChamada();
        }

        private async void AbrirChamada()
        {
            if (formacaoAtual == null || sessaoAtualId <= 0)
            {
                await MostrarAlerta("A chamada está disponível apenas em partidas vinculadas a uma formação de equipes.", "Aviso");
                return;
            }

            if (janelaChamada == null)
            {
                janelaChamada = new JanelaChamada(novasFaltas =>
                {
                    faltasSessaoAtual = novasFaltas;
                    AtualizarRepresentantesUI();
                })
                {
                    Owner = this
                };
                ConfigurarPersistenciaPosicao(janelaChamada, "Pos_Chamada");
            }

            janelaChamada.CarregarDados(
                formacaoAtual,
                nomesEquipes,
                coresEquipes,
                sessaoAtualId,
                dataSessaoAtual,
                faltasSessaoAtual);

            if (janelaChamada.IsVisible)
            {
                janelaChamada.Activate();
            }
            else
            {
                janelaChamada.Show();
            }
        }

        // ==================== TELA RESULTADOS / LOG POR DATAS (ETAPA 4) ====================

        private bool carregandoComboResultados = false;
        private FormacaoEquipes? formacaoResultadosAtual = null;
        private List<SessaoResultadoInfo> sessoesResultadosAtuais = new List<SessaoResultadoInfo>();

        private async void Nav_ParaResultados(object sender, RoutedEventArgs e)
        {
            OcultarTodasTelas();
            TelaResultados.Visibility = Visibility.Visible;
            PainelResultadosConteudo.Children.Clear();
            formacaoResultadosAtual = null;
            sessoesResultadosAtuais = new List<SessaoResultadoInfo>();

            MostrarLoading("Carregando formações...");
            List<FormacaoEquipes> formacoes;
            try
            {
                formacoes = await Task.Run(() => RepositorioTurmasEquipes.ListarFormacoes());
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar formações.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                OcultarLoading();
            }

            carregandoComboResultados = true;
            ComboFormacaoResultados.ItemsSource = formacoes;
            if (formacoes.Count > 0)
            {
                ComboFormacaoResultados.SelectedIndex = 0;
            }
            carregandoComboResultados = false;

            if (formacoes.Count == 0)
            {
                PainelResultadosConteudo.Children.Add(CriarAvisoVazioResultados("Nenhuma formação cadastrada ainda. Crie uma formação em 'Gerenciar Equipes' e jogue uma partida vinculada a ela."));
                return;
            }

            await CarregarResultadosFormacaoAsync(formacoes[0].Id);
        }

        private async void ComboFormacaoResultados_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (carregandoComboResultados) return;
            if (ComboFormacaoResultados.SelectedItem is FormacaoEquipes selecionada && selecionada.Id > 0)
            {
                await CarregarResultadosFormacaoAsync(selecionada.Id);
            }
        }

        private async void BtnAtualizarResultados_Click(object sender, RoutedEventArgs e)
        {
            if (ComboFormacaoResultados.SelectedItem is FormacaoEquipes selecionada && selecionada.Id > 0)
            {
                await CarregarResultadosFormacaoAsync(selecionada.Id);
            }
        }

        private async Task CarregarResultadosFormacaoAsync(int formacaoId)
        {
            MostrarLoading("Calculando resultados e faltas...");
            FormacaoEquipes? formacao;
            List<SessaoResultadoInfo> sessoes;

            try
            {
                (formacao, sessoes) = await Task.Run(() =>
                {
                    var f = RepositorioTurmasEquipes.ObterFormacaoCompleta(formacaoId);
                    var s = RepositorioTurmasEquipes.ListarSessoesComFaltasPorFormacao(formacaoId);
                    return (f, s);
                });
            }
            catch (Exception ex)
            {
                OcultarLoading();
                await MostrarAlerta($"Erro ao carregar resultados.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                OcultarLoading();
            }

            if (formacao == null)
            {
                formacaoResultadosAtual = null;
                sessoesResultadosAtuais = new List<SessaoResultadoInfo>();
                PainelResultadosConteudo.Children.Clear();
                PainelResultadosConteudo.Children.Add(CriarAvisoVazioResultados("Formação não encontrada."));
                return;
            }

            formacaoResultadosAtual = formacao;
            sessoesResultadosAtuais = sessoes;
            RenderizarResultadosUI(formacao, sessoes);
        }

        private Color ObterCorEquipeHexSeguro(string hex, int indiceFallback)
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                return indiceFallback switch
                {
                    0 => Color.FromRgb(227, 38, 46),
                    1 => Color.FromRgb(0, 148, 217),
                    2 => Color.FromRgb(39, 174, 96),
                    _ => Color.FromRgb(255, 212, 42)
                };
            }
        }

        private string FormatarPontos(int valor) => valor == 1 ? "1 ponto" : $"{valor} pontos";

        private Border CriarAvisoVazioResultados(string mensagem)
        {
            return new Border
            {
                Background = new SolidColorBrush(Colors.White),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                BorderThickness = new Thickness(5, 0, 0, 0),
                Padding = new Thickness(18, 16, 18, 16),
                Margin = new Thickness(0, 8, 0, 8),
                Child = new TextBlock
                {
                    Text = mensagem,
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                    TextWrapping = TextWrapping.Wrap
                }
            };
        }

        private TextBlock CriarCabecalhoSecaoResultados(string titulo)
        {
            return new TextBlock
            {
                Text = titulo,
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                Margin = new Thickness(0, 14, 0, 8)
            };
        }

        private void RenderizarResultadosUI(FormacaoEquipes formacao, List<SessaoResultadoInfo> sessoes)
        {
            PainelResultadosConteudo.Children.Clear();

            Color[] cores = new Color[4];
            for (int eq = 0; eq < 4; eq++)
            {
                cores[eq] = ObterCorEquipeHexSeguro(formacao.CoresEquipes[eq], eq);
            }

            if (sessoes.Count == 0)
            {
                PainelResultadosConteudo.Children.Add(CriarAvisoVazioResultados(
                    $"Ainda não há nenhuma data/sessão jogada para {formacao.Codigo} (Turma {formacao.NomeTurma}).\nInicie uma partida vinculada a esta formação para gerar o log."));
                return;
            }

            // Agrupa membros reais (sem Coringa) por equipe
            var membrosPorEquipe = new List<FormacaoMembroInfo>[4];
            for (int eq = 0; eq < 4; eq++)
            {
                membrosPorEquipe[eq] = formacao.Membros
                    .Where(m => m.IndiceEquipe == eq && !m.EhCoringa)
                    .OrderBy(m => m.NumeroChamada > 0 ? m.NumeroChamada : int.MaxValue)
                    .ThenBy(m => m.NomeAluno)
                    .ToList();
            }

            // Verifica se alguma data aparece mais de uma vez para numerar Sessão 1, Sessão 2...
            var contagemPorData = sessoes
                .GroupBy(s => s.DataSessao)
                .ToDictionary(g => g.Key, g => g.Count());
            var indicePorData = new Dictionary<string, int>();

            // ==================== 1. HISTÓRICO POR DATAS ====================
            PainelResultadosConteudo.Children.Add(CriarCabecalhoSecaoResultados("1. HISTÓRICO POR DATA"));

            int[] totaisEquipes = new int[4];

            foreach (var sessao in sessoes)
            {
                indicePorData.TryGetValue(sessao.DataSessao, out int numNaData);
                numNaData++;
                indicePorData[sessao.DataSessao] = numNaData;

                string rotuloData = contagemPorData[sessao.DataSessao] > 1
                    ? $"{sessao.DataSessao} (Sessão {numNaData})"
                    : sessao.DataSessao;
                string tituloData = $"DIA {rotuloData}";

                Border cardData = new Border
                {
                    Background = new SolidColorBrush(Colors.White),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                    BorderThickness = new Thickness(5, 0, 0, 0),
                    Padding = new Thickness(14, 12, 14, 12),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                StackPanel corpoData = new StackPanel();

                Grid cabecalhoData = new Grid { Margin = new Thickness(0, 0, 0, 8) };
                cabecalhoData.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cabecalhoData.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock txtTituloData = new TextBlock
                {
                    Text = tituloData,
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(txtTituloData, 0);

                var sessaoLocal = sessao;
                string rotuloLocal = rotuloData;

                Button btnEditarFaltas = new Button
                {
                    Content = "EDITAR FALTAS",
                    Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(12, 5, 12, 5),
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Cursor = Cursors.Hand,
                    Style = null,
                    ToolTip = "Editar faltas e justificativas desta data"
                };
                btnEditarFaltas.Click += (s, ev) => EditarFaltasSessaoHistorico(formacao, sessaoLocal, rotuloLocal);
                Grid.SetColumn(btnEditarFaltas, 1);

                cabecalhoData.Children.Add(txtTituloData);
                cabecalhoData.Children.Add(btnEditarFaltas);
                corpoData.Children.Add(cabecalhoData);

                for (int eq = 0; eq < 4; eq++)
                {
                    int ptsDia = sessao.PontosEquipes[eq];
                    totaisEquipes[eq] += ptsDia;

                    Border linhaEq = new Border
                    {
                        Background = new SolidColorBrush(eq % 2 == 0 ? Color.FromRgb(248, 250, 252) : Colors.White),
                        BorderBrush = new SolidColorBrush(cores[eq]),
                        BorderThickness = new Thickness(5, 0, 0, 0),
                        Padding = new Thickness(10, 7, 10, 7),
                        Margin = new Thickness(0, 0, 0, 5)
                    };

                    TextBlock txtLinha = new TextBlock
                    {
                        FontSize = 14,
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51))
                    };

                    txtLinha.Inlines.Add(new System.Windows.Documents.Run($"{formacao.NomesEquipes[eq]}: ")
                    {
                        FontWeight = FontWeights.Bold
                    });
                    txtLinha.Inlines.Add(new System.Windows.Documents.Run(FormatarPontos(ptsDia))
                    {
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161))
                    });
                    txtLinha.Inlines.Add(new System.Windows.Documents.Run("   |   Alunos faltantes: ")
                    {
                        Foreground = new SolidColorBrush(Color.FromRgb(90, 90, 90))
                    });

                    var faltantesEqNoDia = membrosPorEquipe[eq]
                        .Where(m => sessao.Faltas.ContainsKey(m.AlunoId))
                        .ToList();

                    if (faltantesEqNoDia.Count == 0)
                    {
                        txtLinha.Inlines.Add(new System.Windows.Documents.Run("Nenhum")
                        {
                            Foreground = new SolidColorBrush(Color.FromRgb(120, 120, 120))
                        });
                    }
                    else
                    {
                        for (int i = 0; i < faltantesEqNoDia.Count; i++)
                        {
                            if (i > 0)
                            {
                                txtLinha.Inlines.Add(new System.Windows.Documents.Run(", "));
                            }

                            var aluno = faltantesEqNoDia[i];
                            bool justificada = sessao.Faltas[aluno.AlunoId];
                            string textoAluno = justificada
                                ? $"{aluno.NomeAluno} (Justificada)"
                                : aluno.NomeAluno;

                            txtLinha.Inlines.Add(new System.Windows.Documents.Run(textoAluno)
                            {
                                FontWeight = FontWeights.Bold,
                                Foreground = new SolidColorBrush(justificada
                                    ? Color.FromRgb(0, 110, 161)
                                    : Color.FromRgb(216, 38, 29))
                            });
                        }
                    }

                    linhaEq.Child = txtLinha;
                    corpoData.Children.Add(linhaEq);
                }

                cardData.Child = corpoData;
                PainelResultadosConteudo.Children.Add(cardData);
            }

            // ==================== 2. TOTAL ACUMULADO POR EQUIPE ====================
            PainelResultadosConteudo.Children.Add(CriarCabecalhoSecaoResultados("2. TOTAL ACUMULADO POR EQUIPE"));

            UniformGrid gridTotais = new UniformGrid
            {
                Columns = 4,
                Margin = new Thickness(0, 0, 0, 10)
            };

            for (int eq = 0; eq < 4; eq++)
            {
                Border cardTotal = new Border
                {
                    Background = new SolidColorBrush(Colors.White),
                    BorderBrush = new SolidColorBrush(cores[eq]),
                    BorderThickness = new Thickness(0, 5, 0, 0),
                    Padding = new Thickness(12, 12, 12, 12),
                    Margin = new Thickness(0, 0, eq < 3 ? 8 : 0, 0)
                };

                StackPanel pilhaTotal = new StackPanel();
                pilhaTotal.Children.Add(new TextBlock
                {
                    Text = formacao.NomesEquipes[eq],
                    FontSize = 15,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                pilhaTotal.Children.Add(new TextBlock
                {
                    Text = FormatarPontos(totaisEquipes[eq]),
                    FontSize = 24,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161))
                });
                pilhaTotal.Children.Add(new TextBlock
                {
                    Text = "Nota cheia dos presentes",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(110, 110, 110)),
                    Margin = new Thickness(0, 4, 0, 0)
                });

                cardTotal.Child = pilhaTotal;
                gridTotais.Children.Add(cardTotal);
            }

            PainelResultadosConteudo.Children.Add(gridTotais);

            // ==================== 3. PONTUAÇÃO INDIVIDUAL DOS ALUNOS FALTANTES ====================
            PainelResultadosConteudo.Children.Add(CriarCabecalhoSecaoResultados("3. PONTUAÇÃO INDIVIDUAL DOS ALUNOS FALTANTES (POR EQUIPE)"));

            for (int eq = 0; eq < 4; eq++)
            {
                Border cardEqFaltantes = new Border
                {
                    Background = new SolidColorBrush(Colors.White),
                    BorderBrush = new SolidColorBrush(cores[eq]),
                    BorderThickness = new Thickness(5, 0, 0, 0),
                    Padding = new Thickness(14, 10, 14, 10),
                    Margin = new Thickness(0, 0, 0, 10)
                };

                StackPanel pilhaEq = new StackPanel();
                pilhaEq.Children.Add(new TextBlock
                {
                    Text = $"{formacao.NomesEquipes[eq]}   •   Total da equipe: {FormatarPontos(totaisEquipes[eq])}",
                    FontSize = 16,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                    Margin = new Thickness(0, 0, 0, 8)
                });

                bool teveAlgumFaltante = false;

                foreach (var aluno in membrosPorEquipe[eq])
                {
                    int qtdInjustificadas = 0;
                    int qtdJustificadas = 0;
                    int pontosIndividuais = 0;
                    int pontosDescontados = 0;

                    foreach (var sessao in sessoes)
                    {
                        int ptsDia = sessao.PontosEquipes[eq];
                        if (sessao.Faltas.TryGetValue(aluno.AlunoId, out bool justificada))
                        {
                            if (justificada)
                            {
                                qtdJustificadas++;
                                pontosIndividuais += ptsDia; // Falta justificada recebe os pontos normalmente
                            }
                            else
                            {
                                qtdInjustificadas++;
                                pontosDescontados += ptsDia; // Falta comum desconta os pontos do dia
                            }
                        }
                        else
                        {
                            pontosIndividuais += ptsDia;
                        }
                    }

                    if (qtdInjustificadas == 0 && qtdJustificadas == 0) continue;
                    teveAlgumFaltante = true;

                    bool sofreuDesconto = pontosDescontados > 0;
                    bool temFaltaComum = qtdInjustificadas > 0;

                    var partesDetalhe = new List<string>();
                    if (qtdInjustificadas > 0)
                    {
                        string lblFalta = qtdInjustificadas == 1 ? "1 falta" : $"{qtdInjustificadas} faltas";
                        partesDetalhe.Add(sofreuDesconto
                            ? $"{lblFalta} (-{pontosDescontados} pts)"
                            : $"{lblFalta} (0 pts no dia)");
                    }
                    if (qtdJustificadas > 0)
                    {
                        string lblJust = qtdJustificadas == 1 ? "1 justificada" : $"{qtdJustificadas} justificadas";
                        partesDetalhe.Add($"{lblJust} (sem desconto)");
                    }

                    string nomeExibicao = aluno.NumeroChamada > 0
                        ? $"{aluno.NumeroChamada:D2}. {aluno.NomeAluno}"
                        : aluno.NomeAluno;

                    Border linhaAluno = new Border
                    {
                        Background = new SolidColorBrush(temFaltaComum
                            ? Color.FromRgb(255, 240, 240)
                            : Color.FromRgb(235, 244, 250)),
                        BorderBrush = new SolidColorBrush(temFaltaComum
                            ? Color.FromRgb(216, 38, 29)
                            : Color.FromRgb(0, 110, 161)),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 0, 0, 4)
                    };

                    Grid gradeAluno = new Grid();
                    gradeAluno.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    gradeAluno.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    StackPanel infoEsquerda = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    infoEsquerda.Children.Add(new TextBlock
                    {
                        Text = nomeExibicao,
                        FontSize = 14,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(temFaltaComum
                            ? Color.FromRgb(216, 38, 29)
                            : Color.FromRgb(0, 110, 161)),
                        TextWrapping = TextWrapping.Wrap
                    });
                    infoEsquerda.Children.Add(new TextBlock
                    {
                        Text = string.Join("  •  ", partesDetalhe),
                        FontSize = 12,
                        Foreground = new SolidColorBrush(Color.FromRgb(85, 85, 85))
                    });
                    Grid.SetColumn(infoEsquerda, 0);

                    TextBlock txtNotaFinal = new TextBlock
                    {
                        Text = FormatarPontos(pontosIndividuais),
                        FontSize = 16,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(sofreuDesconto
                            ? Color.FromRgb(216, 38, 29)
                            : Color.FromRgb(0, 110, 161)),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(12, 0, 0, 0)
                    };
                    Grid.SetColumn(txtNotaFinal, 1);

                    gradeAluno.Children.Add(infoEsquerda);
                    gradeAluno.Children.Add(txtNotaFinal);
                    linhaAluno.Child = gradeAluno;
                    pilhaEq.Children.Add(linhaAluno);
                }

                if (!teveAlgumFaltante)
                {
                    pilhaEq.Children.Add(new TextBlock
                    {
                        Text = $"Nenhum aluno faltante nesta equipe — todos ficam com {FormatarPontos(totaisEquipes[eq])}.",
                        FontSize = 14,
                        Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100))
                    });
                }

                cardEqFaltantes.Child = pilhaEq;
                PainelResultadosConteudo.Children.Add(cardEqFaltantes);
            }
        }

        private void EditarFaltasSessaoHistorico(FormacaoEquipes formacao, SessaoResultadoInfo sessao, string rotuloData)
        {
            Color[] cores = new Color[4];
            for (int eq = 0; eq < 4; eq++)
            {
                cores[eq] = ObterCorEquipeHexSeguro(formacao.CoresEquipes[eq], eq);
            }

            var janelaEdicao = new JanelaChamada(novasFaltas =>
            {
                sessao.Faltas = novasFaltas;
                RenderizarResultadosUI(formacao, sessoesResultadosAtuais);
            }, fecharAoConcluir: true)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            janelaEdicao.CarregarDados(
                formacao,
                formacao.NomesEquipes,
                cores,
                sessao.SessaoId,
                rotuloData,
                sessao.Faltas);

            janelaEdicao.ShowDialog();
        }

        private string SanitizarNomeArquivo(string texto)
        {
            char[] invalidos = System.IO.Path.GetInvalidFileNameChars();
            var limpo = new System.Text.StringBuilder(texto.Length);
            foreach (char c in texto)
            {
                limpo.Append(invalidos.Contains(c) ? '_' : c);
            }
            return limpo.ToString().Trim();
        }

        private string EscaparCsv(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return "";
            if (valor.Contains(';') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r'))
            {
                return $"\"{valor.Replace("\"", "\"\"")}\"";
            }
            return valor;
        }

        private List<string> MontarRotulosDatasSessoes(List<SessaoResultadoInfo> sessoes)
        {
            var contagemPorData = sessoes
                .GroupBy(s => s.DataSessao)
                .ToDictionary(g => g.Key, g => g.Count());
            var indicePorData = new Dictionary<string, int>();
            var rotulos = new List<string>(sessoes.Count);

            foreach (var sessao in sessoes)
            {
                indicePorData.TryGetValue(sessao.DataSessao, out int numNaData);
                numNaData++;
                indicePorData[sessao.DataSessao] = numNaData;

                string rotulo = contagemPorData[sessao.DataSessao] > 1
                    ? $"{sessao.DataSessao} (Sessão {numNaData})"
                    : sessao.DataSessao;
                rotulos.Add(rotulo);
            }

            return rotulos;
        }

        private string GerarTextoRelatorioResultados(FormacaoEquipes formacao, List<SessaoResultadoInfo> sessoes)
        {
            var sb = new System.Text.StringBuilder();
            var rotulosDatas = MontarRotulosDatasSessoes(sessoes);

            var membrosPorEquipe = new List<FormacaoMembroInfo>[4];
            for (int eq = 0; eq < 4; eq++)
            {
                membrosPorEquipe[eq] = formacao.Membros
                    .Where(m => m.IndiceEquipe == eq && !m.EhCoringa)
                    .OrderBy(m => m.NumeroChamada > 0 ? m.NumeroChamada : int.MaxValue)
                    .ThenBy(m => m.NomeAluno)
                    .ToList();
            }

            sb.AppendLine("============================================================");
            sb.AppendLine($"JPR DESKTOP — RELATÓRIO E LOG DE PONTUAÇÃO");
            sb.AppendLine($"Formação: {formacao.Codigo}  |  Turma: {formacao.NomeTurma}");
            sb.AppendLine($"Exportado em: {DateTime.Now:dd/MM/yyyy HH:mm}");
            sb.AppendLine("============================================================");
            sb.AppendLine();

            // 1. HISTÓRICO POR DATA
            sb.AppendLine("1. HISTÓRICO POR DATA");
            sb.AppendLine("------------------------------------------------------------");

            int[] totaisEquipes = new int[4];

            for (int idx = 0; idx < sessoes.Count; idx++)
            {
                var sessao = sessoes[idx];
                sb.AppendLine($"DIA {rotulosDatas[idx]}");

                for (int eq = 0; eq < 4; eq++)
                {
                    int ptsDia = sessao.PontosEquipes[eq];
                    totaisEquipes[eq] += ptsDia;

                    var faltantesNoDia = membrosPorEquipe[eq]
                        .Where(m => sessao.Faltas.ContainsKey(m.AlunoId))
                        .Select(m => sessao.Faltas[m.AlunoId]
                            ? $"{m.NomeAluno} (Justificada)"
                            : m.NomeAluno)
                        .ToList();

                    string textoFaltantes = faltantesNoDia.Count == 0
                        ? "Nenhum"
                        : string.Join(", ", faltantesNoDia);

                    sb.AppendLine($"  - {formacao.NomesEquipes[eq]}: {FormatarPontos(ptsDia)} | Alunos faltantes: {textoFaltantes}");
                }

                sb.AppendLine();
            }

            // 2. TOTAL ACUMULADO POR EQUIPE
            sb.AppendLine("2. TOTAL ACUMULADO POR EQUIPE (NOTA CHEIA DOS PRESENTES)");
            sb.AppendLine("------------------------------------------------------------");
            for (int eq = 0; eq < 4; eq++)
            {
                sb.AppendLine($"  - {formacao.NomesEquipes[eq]}: {FormatarPontos(totaisEquipes[eq])}");
            }
            sb.AppendLine();

            // 3. PONTUAÇÃO INDIVIDUAL DOS ALUNOS FALTANTES (POR EQUIPE)
            sb.AppendLine("3. PONTUAÇÃO INDIVIDUAL DOS ALUNOS FALTANTES (POR EQUIPE)");
            sb.AppendLine("------------------------------------------------------------");

            for (int eq = 0; eq < 4; eq++)
            {
                sb.AppendLine($"{formacao.NomesEquipes[eq]} (Total da equipe: {FormatarPontos(totaisEquipes[eq])}):");
                bool teveFaltante = false;

                foreach (var aluno in membrosPorEquipe[eq])
                {
                    int qtdInjustificadas = 0;
                    int qtdJustificadas = 0;
                    int pontosIndividuais = 0;
                    int pontosDescontados = 0;

                    foreach (var sessao in sessoes)
                    {
                        int ptsDia = sessao.PontosEquipes[eq];
                        if (sessao.Faltas.TryGetValue(aluno.AlunoId, out bool justificada))
                        {
                            if (justificada)
                            {
                                qtdJustificadas++;
                                pontosIndividuais += ptsDia;
                            }
                            else
                            {
                                qtdInjustificadas++;
                                pontosDescontados += ptsDia;
                            }
                        }
                        else
                        {
                            pontosIndividuais += ptsDia;
                        }
                    }

                    if (qtdInjustificadas == 0 && qtdJustificadas == 0) continue;
                    teveFaltante = true;

                    var detalhes = new List<string>();
                    if (qtdInjustificadas > 0)
                    {
                        string lbl = qtdInjustificadas == 1 ? "1 falta" : $"{qtdInjustificadas} faltas";
                        detalhes.Add(pontosDescontados > 0 ? $"{lbl}, -{pontosDescontados} pts" : $"{lbl}, 0 pts no dia");
                    }
                    if (qtdJustificadas > 0)
                    {
                        string lbl = qtdJustificadas == 1 ? "1 justificada" : $"{qtdJustificadas} justificadas";
                        detalhes.Add($"{lbl}, sem desconto");
                    }

                    string nomeFmt = aluno.NumeroChamada > 0
                        ? $"{aluno.NumeroChamada:D2}. {aluno.NomeAluno}"
                        : aluno.NomeAluno;

                    sb.AppendLine($"  - {nomeFmt}: {FormatarPontos(pontosIndividuais)} ({string.Join("; ", detalhes)})");
                }

                if (!teveFaltante)
                {
                    sb.AppendLine($"  - Nenhum aluno faltante (todos com {FormatarPontos(totaisEquipes[eq])}).");
                }

                sb.AppendLine();
            }

            return sb.ToString();
        }

        private string GerarCsvResultados(FormacaoEquipes formacao, List<SessaoResultadoInfo> sessoes)
        {
            var sb = new System.Text.StringBuilder();
            var rotulosDatas = MontarRotulosDatasSessoes(sessoes);

            // Cabeçalho
            var colunasCabecalho = new List<string> { "Nº", "Aluno", "faltante", "Equipe" };
            foreach (string rotulo in rotulosDatas)
            {
                colunasCabecalho.Add($"Dia {rotulo}");
            }
            colunasCabecalho.Add("Faltas Comuns");
            colunasCabecalho.Add("Faltas Justificadas");
            colunasCabecalho.Add("Total da Equipe");
            colunasCabecalho.Add("Pontos Individuais");

            sb.AppendLine(string.Join(";", colunasCabecalho.Select(EscaparCsv)));

            int[] totaisEquipes = new int[4];
            foreach (var sessao in sessoes)
            {
                for (int eq = 0; eq < 4; eq++)
                {
                    totaisEquipes[eq] += sessao.PontosEquipes[eq];
                }
            }

            // Todos os alunos reais ordenados pelo número de chamada (pronto para colar na planilha de notas)
            var todosAlunos = formacao.Membros
                .Where(m => !m.EhCoringa)
                .OrderBy(m => m.NumeroChamada > 0 ? m.NumeroChamada : int.MaxValue)
                .ThenBy(m => m.NomeAluno)
                .ToList();

            foreach (var aluno in todosAlunos)
            {
                int eq = aluno.IndiceEquipe;
                int qtdInjustificadas = 0;
                int qtdJustificadas = 0;
                int pontosIndividuais = 0;
                var celulasDias = new List<string>(sessoes.Count);

                foreach (var sessao in sessoes)
                {
                    int ptsDia = sessao.PontosEquipes[eq];
                    if (sessao.Faltas.TryGetValue(aluno.AlunoId, out bool justificada))
                    {
                        if (justificada)
                        {
                            qtdJustificadas++;
                            pontosIndividuais += ptsDia;
                            celulasDias.Add($"{ptsDia} (JUSTIFICADA)");
                        }
                        else
                        {
                            qtdInjustificadas++;
                            celulasDias.Add("FALTA (0)");
                        }
                    }
                    else
                    {
                        pontosIndividuais += ptsDia;
                        celulasDias.Add(ptsDia.ToString());
                    }
                }

                // "sim" se tiver pelo menos 1 falta comum (que altera a nota); "não" se não faltou ou teve apenas justificada
                string faltante = qtdInjustificadas > 0 ? "sim" : "não";

                var linha = new List<string>
                {
                    aluno.NumeroChamada > 0 ? aluno.NumeroChamada.ToString() : "",
                    aluno.NomeAluno,
                    faltante,
                    formacao.NomesEquipes[eq]
                };

                linha.AddRange(celulasDias);
                linha.Add(qtdInjustificadas.ToString());
                linha.Add(qtdJustificadas.ToString());
                linha.Add(totaisEquipes[eq].ToString());
                linha.Add(pontosIndividuais.ToString());

                sb.AppendLine(string.Join(";", linha.Select(EscaparCsv)));
            }

            return sb.ToString();
        }

        private async void BtnExportarResultadosTxt_Click(object sender, RoutedEventArgs e)
        {
            if (formacaoResultadosAtual == null || sessoesResultadosAtuais.Count == 0)
            {
                await MostrarAlerta("Não há nenhuma sessão jogada nesta formação para exportar.", "Aviso");
                return;
            }

            string nomeSugerido = SanitizarNomeArquivo($"JPR_Log_{formacaoResultadosAtual.Codigo}_Turma_{formacaoResultadosAtual.NomeTurma}") + ".txt";
            var dialog = new SaveFileDialog
            {
                Title = "Exportar Relatório de Pontuação (.txt)",
                Filter = "Arquivo de Texto (*.txt)|*.txt",
                FileName = nomeSugerido
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                string conteudo = GerarTextoRelatorioResultados(formacaoResultadosAtual, sessoesResultadosAtuais);
                await Task.Run(() => File.WriteAllText(dialog.FileName, conteudo, new System.Text.UTF8Encoding(true)));
                await MostrarAlerta($"Relatório exportado com sucesso!\n\nArquivo:\n{dialog.FileName}", "Exportação Concluída");
            }
            catch (Exception ex)
            {
                await MostrarAlerta($"Erro ao exportar arquivo .txt.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnExportarResultadosCsv_Click(object sender, RoutedEventArgs e)
        {
            if (formacaoResultadosAtual == null || sessoesResultadosAtuais.Count == 0)
            {
                await MostrarAlerta("Não há nenhuma sessão jogada nesta formação para exportar.", "Aviso");
                return;
            }

            string nomeSugerido = SanitizarNomeArquivo($"JPR_Notas_{formacaoResultadosAtual.Codigo}_Turma_{formacaoResultadosAtual.NomeTurma}") + ".csv";
            var dialog = new SaveFileDialog
            {
                Title = "Exportar Planilha de Notas Individuais (.csv)",
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = nomeSugerido
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                string conteudo = GerarCsvResultados(formacaoResultadosAtual, sessoesResultadosAtuais);
                await Task.Run(() => File.WriteAllText(dialog.FileName, conteudo, new System.Text.UTF8Encoding(true)));
                await MostrarAlerta($"Planilha CSV exportada com sucesso!\n\nArquivo:\n{dialog.FileName}", "Exportação Concluída");
            }
            catch (Exception ex)
            {
                await MostrarAlerta($"Erro ao exportar arquivo .csv.\n\nDetalhe: {ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}