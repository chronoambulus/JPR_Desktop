using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace JPR_Desktop
{
    public partial class JanelaRoleta : Window
    {
        private class FatiaRoleta
        {
            public string Texto { get; set; } = "";
            public Color Cor { get; set; }
        }

        private class ParticulaConfete
        {
            public Rectangle Elemento { get; set; } = null!;
            public RotateTransform Rotacao { get; set; } = null!;
            public double X { get; set; }
            public double Y { get; set; }
            public double Vx { get; set; }
            public double Vy { get; set; }
            public double Angulo { get; set; }
            public double VelAngulo { get; set; }
            public double FaseOnda { get; set; }
            public double AmplitudeOnda { get; set; }
            public double Gravidade { get; set; }
            public bool EhPurpurina { get; set; }
            public double TempoVida { get; set; }
            public double DuracaoTotal { get; set; }
        }

        private readonly Func<(string[] Nomes, Color[] Cores)> obterEquipesAtuais;
        private readonly Func<double> obterVolumeEfeitos;
        private readonly Action<bool>? onAlterarDucking;

        private readonly Random random = new Random();
        private readonly Stopwatch cronometroGiro = new Stopwatch();
        private readonly Stopwatch cronometroClique = new Stopwatch();
        private readonly Stopwatch cronometroConfete = new Stopwatch();
        private readonly DispatcherTimer timerSalvarEstado;

        // Pool de players para cliques rápidos não cortarem uns aos outros
        private readonly MediaPlayer[] poolClique = { new MediaPlayer(), new MediaPlayer(), new MediaPlayer() };
        private int indicePoolClique = 0;
        private readonly MediaPlayer playerVitoria = new MediaPlayer();

        private string caminhoSomClique = "";
        private string caminhoSomVitoria = "";
        private bool duckingAtivo = false;

        private List<FatiaRoleta> fatias = new List<FatiaRoleta>();
        private readonly List<(string Texto, Color Cor)> itensRemovidosSessao = new List<(string, Color)>();
        private Color? ultimaCorGerada = null;

        // Confetes / Purpurina
        private readonly List<ParticulaConfete> particulasConfete = new List<ParticulaConfete>();
        private bool confeteAtivo = false;
        private double ultimoTempoConfeteSeg = 0;

        // Controle limpo de maximizar/restaurar e persistência de posição/tamanho
        private bool estaMaximizada = false;
        private bool iniciarMaximizada = false;
        private bool janelaProntaParaSalvar = false;
        private Rect limitesAntesMaximizar = Rect.Empty;

        private bool atualizandoTextoInterno = false;
        private bool girando = false;
        private double anguloAtual = 0;
        private double anguloInicialGiro = 0;
        private double deltaTotalGiro = 0;
        private double duracaoGiroSegundos = 5.0;
        private int ultimoIndicePonteiro = -1;
        private int ultimoIndiceVencedor = -1;
        private double impulsoPonteiro = 0;

        // 4 cores fixas padrão das equipes (usadas automaticamente nos 4 primeiros itens)
        private readonly Color[] coresIniciaisFixas = new[]
        {
            Color.FromRgb(227, 38, 46),   // 1. Vermelho (#e3262e)
            Color.FromRgb(0, 148, 217),   // 2. Azul (#0094D9)
            Color.FromRgb(39, 174, 96),   // 3. Verde (#27ae60)
            Color.FromRgb(255, 212, 42)   // 4. Amarelo (#FFD42A)
        };

        // Paleta multicolorida vibrante (20 cores distintas — inclui as 4 fixas no início)
        private readonly Color[] paletaVibrante = new[]
        {
            Color.FromRgb(227, 38, 46),   // 1. Vermelho Equipe 1
            Color.FromRgb(0, 148, 217),   // 2. Azul Equipe 2
            Color.FromRgb(39, 174, 96),   // 3. Verde Equipe 3
            Color.FromRgb(255, 212, 42),  // 4. Amarelo Equipe 4
            Color.FromRgb(142, 68, 173),  // 5. Roxo
            Color.FromRgb(230, 126, 34),  // 6. Laranja
            Color.FromRgb(0, 110, 161),   // 7. Azul Escuro JPR
            Color.FromRgb(232, 67, 147),  // 8. Rosa Vibrante
            Color.FromRgb(22, 160, 133),  // 9. Verde-Água
            Color.FromRgb(52, 73, 94),    // 10. Azul Petróleo
            Color.FromRgb(192, 57, 43),   // 11. Carmim
            Color.FromRgb(46, 134, 222),  // 12. Azul Royal
            Color.FromRgb(139, 195, 74),  // 13. Verde Lima
            Color.FromRgb(255, 87, 34),   // 14. Laranja Coral
            Color.FromRgb(0, 188, 212),   // 15. Ciano
            Color.FromRgb(108, 92, 231),  // 16. Índigo Violeta
            Color.FromRgb(173, 20, 87),   // 17. Vinho Magenta
            Color.FromRgb(243, 156, 18),  // 18. Âmbar
            Color.FromRgb(255, 107, 107), // 19. Salmão
            Color.FromRgb(85, 139, 47)    // 20. Verde Oliva
        };

        public JanelaRoleta(
            Func<(string[] Nomes, Color[] Cores)> funcObterEquipesAtuais,
            Func<double> funcObterVolumeEfeitos,
            Action<bool>? aoAlterarDucking = null)
        {
            InitializeComponent();
            obterEquipesAtuais = funcObterEquipesAtuais;
            obterVolumeEfeitos = funcObterVolumeEfeitos;
            onAlterarDucking = aoAlterarDucking;

            timerSalvarEstado = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            timerSalvarEstado.Tick += (s, e) =>
            {
                timerSalvarEstado.Stop();
                SalvarEstadoJanela();
            };

            playerVitoria.MediaEnded += (s, e) => DesativarDucking();
            playerVitoria.MediaFailed += (s, e) => DesativarDucking();

            RestaurarEstadoJanela();
            LocalizarArquivosAudio();
            CarregarTurmasAsync();

            DefinirTextoItens(new[] { "Equipe 1", "Equipe 2", "Equipe 3", "Equipe 4" });
        }

        // ==================== PERSISTÊNCIA DE POSIÇÃO, TAMANHO E MAXIMIZAÇÃO ====================

        private void RestaurarEstadoJanela()
        {
            string leftSalvo = RepositorioConfiguracoes.Ler("Pos_Roleta_Left", "");
            string topSalvo = RepositorioConfiguracoes.Ler("Pos_Roleta_Top", "");
            string widthSalvo = RepositorioConfiguracoes.Ler("Pos_Roleta_Width", "");
            string heightSalvo = RepositorioConfiguracoes.Ler("Pos_Roleta_Height", "");
            iniciarMaximizada = RepositorioConfiguracoes.Ler("Pos_Roleta_Maximizada", "0") == "1";

            if (double.TryParse(widthSalvo, NumberStyles.Float, CultureInfo.InvariantCulture, out double w) &&
                double.TryParse(heightSalvo, NumberStyles.Float, CultureInfo.InvariantCulture, out double h))
            {
                Width = Math.Clamp(w, MinWidth, Math.Max(MinWidth, SystemParameters.VirtualScreenWidth));
                Height = Math.Clamp(h, MinHeight, Math.Max(MinHeight, SystemParameters.VirtualScreenHeight));
            }

            if (double.TryParse(leftSalvo, NumberStyles.Float, CultureInfo.InvariantCulture, out double left) &&
                double.TryParse(topSalvo, NumberStyles.Float, CultureInfo.InvariantCulture, out double top))
            {
                double minX = SystemParameters.VirtualScreenLeft;
                double minY = SystemParameters.VirtualScreenTop;
                double maxX = minX + SystemParameters.VirtualScreenWidth - 60;
                double maxY = minY + SystemParameters.VirtualScreenHeight - 60;

                if (left >= minX && left <= maxX && top >= minY && top <= maxY)
                {
                    WindowStartupLocation = WindowStartupLocation.Manual;
                    Left = left;
                    Top = top;
                    limitesAntesMaximizar = new Rect(Left, Top, Width, Height);
                }
            }
        }

        public void SalvarEstadoJanela()
        {
            if (!janelaProntaParaSalvar) return;

            Rect limites = estaMaximizada && !limitesAntesMaximizar.IsEmpty
                ? limitesAntesMaximizar
                : new Rect(
                    Left,
                    Top,
                    ActualWidth > 0 ? ActualWidth : Width,
                    ActualHeight > 0 ? ActualHeight : Height);

            if (double.IsNaN(limites.X) || double.IsNaN(limites.Y) || limites.Width <= 0 || limites.Height <= 0)
                return;

            RepositorioConfiguracoes.Salvar("Pos_Roleta_Left", limites.X.ToString(CultureInfo.InvariantCulture));
            RepositorioConfiguracoes.Salvar("Pos_Roleta_Top", limites.Y.ToString(CultureInfo.InvariantCulture));
            RepositorioConfiguracoes.Salvar("Pos_Roleta_Width", limites.Width.ToString(CultureInfo.InvariantCulture));
            RepositorioConfiguracoes.Salvar("Pos_Roleta_Height", limites.Height.ToString(CultureInfo.InvariantCulture));
            RepositorioConfiguracoes.Salvar("Pos_Roleta_Maximizada", estaMaximizada ? "1" : "0");
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (limitesAntesMaximizar.IsEmpty && !double.IsNaN(Left) && !double.IsNaN(Top))
            {
                limitesAntesMaximizar = new Rect(Left, Top, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : Height);
            }

            if (iniciarMaximizada)
            {
                iniciarMaximizada = false;
                AlternarMaximizarRestaurar(salvar: false);
            }

            janelaProntaParaSalvar = true;
        }

        private void Window_BoundsChanged(object? sender, EventArgs e)
        {
            if (!janelaProntaParaSalvar || estaMaximizada || !IsVisible) return;
            timerSalvarEstado.Stop();
            timerSalvarEstado.Start();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SalvarEstadoJanela();
            base.OnClosing(e);
        }

        // ==================== TURMAS E ÁUDIO ====================

        public void AtualizarListaTurmas()
        {
            CarregarTurmasAsync();
        }

        private async void CarregarTurmasAsync()
        {
            try
            {
                var turmas = await Task.Run(() => RepositorioTurmasEquipes.ListarTurmas());
                ComboTurmasRoleta.ItemsSource = turmas;
                if (turmas.Count > 0 && ComboTurmasRoleta.SelectedIndex < 0)
                {
                    ComboTurmasRoleta.SelectedIndex = 0;
                }
            }
            catch { }
        }

        private void LocalizarArquivosAudio()
        {
            string pastaMidias = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias");

            string[] candidatosClique =
            {
                System.IO.Path.Combine(pastaMidias, "roleta_clique.mp3"),
                System.IO.Path.Combine(pastaMidias, "roleta_tick.mp3"),
                System.IO.Path.Combine(pastaMidias, "tick.mp3")
            };
            caminhoSomClique = candidatosClique.FirstOrDefault(File.Exists) ?? "";

            string[] candidatosVitoria =
            {
                System.IO.Path.Combine(pastaMidias, "roleta_vitoria.mp3"),
                System.IO.Path.Combine(pastaMidias, "correct.mp3"),
                System.IO.Path.Combine(pastaMidias, "MesaSom", "aplausos.mp3")
            };
            caminhoSomVitoria = candidatosVitoria.FirstOrDefault(File.Exists) ?? "";
        }

        private void AtivarDucking()
        {
            if (!duckingAtivo)
            {
                duckingAtivo = true;
                onAlterarDucking?.Invoke(true);
            }
        }

        private void DesativarDucking()
        {
            if (duckingAtivo)
            {
                duckingAtivo = false;
                onAlterarDucking?.Invoke(false);
            }
        }

        private void TocarSomClique()
        {
            if (string.IsNullOrEmpty(caminhoSomClique)) return;
            if (cronometroClique.IsRunning && cronometroClique.ElapsedMilliseconds < 38) return;

            cronometroClique.Restart();
            try
            {
                var p = poolClique[indicePoolClique];
                indicePoolClique = (indicePoolClique + 1) % poolClique.Length;

                p.Stop();
                p.Open(new Uri(caminhoSomClique));
                p.Volume = Math.Clamp(obterVolumeEfeitos(), 0, 1);
                p.Position = TimeSpan.Zero;
                p.Play();
            }
            catch { }
        }

        private void TocarSomVitoria()
        {
            if (string.IsNullOrEmpty(caminhoSomVitoria))
            {
                DesativarDucking();
                return;
            }

            try
            {
                playerVitoria.Stop();
                playerVitoria.Open(new Uri(caminhoSomVitoria));
                playerVitoria.Volume = Math.Clamp(obterVolumeEfeitos(), 0, 1);
                playerVitoria.Position = TimeSpan.Zero;
                playerVitoria.Play();
            }
            catch
            {
                DesativarDucking();
            }
        }

        // ==================== MAXIMIZAR / RESTAURAR / ARRASTAR ====================

        private Rect ObterAreaMaximizacao()
        {
            if (Owner != null && Owner.WindowState == WindowState.Maximized)
            {
                try
                {
                    var source = PresentationSource.FromVisual(Owner);
                    if (source?.CompositionTarget != null && Owner.ActualWidth > 0 && Owner.ActualHeight > 0)
                    {
                        Point topoEsq = source.CompositionTarget.TransformFromDevice.Transform(Owner.PointToScreen(new Point(0, 0)));
                        return new Rect(topoEsq.X, topoEsq.Y, Owner.ActualWidth, Owner.ActualHeight);
                    }
                }
                catch { }

                return new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
            }

            return SystemParameters.WorkArea;
        }

        private void AlternarMaximizarRestaurar(bool salvar = true)
        {
            if (!estaMaximizada)
            {
                if (!double.IsNaN(Left) && !double.IsNaN(Top))
                {
                    limitesAntesMaximizar = new Rect(
                        Left,
                        Top,
                        ActualWidth > 0 ? ActualWidth : Width,
                        ActualHeight > 0 ? ActualHeight : Height);
                }

                Rect area = ObterAreaMaximizacao();
                Left = area.Left;
                Top = area.Top;
                Width = area.Width;
                Height = area.Height;

                estaMaximizada = true;
                BtnMaximizarRestaurar.Content = "❐";
            }
            else
            {
                estaMaximizada = false;

                if (!limitesAntesMaximizar.IsEmpty)
                {
                    Left = limitesAntesMaximizar.Left;
                    Top = limitesAntesMaximizar.Top;
                    Width = limitesAntesMaximizar.Width;
                    Height = limitesAntesMaximizar.Height;
                }

                BtnMaximizarRestaurar.Content = "▢";
            }

            if (salvar)
            {
                SalvarEstadoJanela();
            }
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                if (!estaMaximizada)
                {
                    AlternarMaximizarRestaurar();
                }
            }
        }

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                AlternarMaximizarRestaurar();
                return;
            }

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                if (estaMaximizada)
                {
                    Point posMouse = PointToScreen(e.GetPosition(this));
                    AlternarMaximizarRestaurar(salvar: false);
                    Left = posMouse.X - (Width / 2);
                    Top = Math.Max(0, posMouse.Y - 16);
                }
                DragMove();
                SalvarEstadoJanela();
            }
        }

        private void BtnMaximizarRestaurar_Click(object sender, RoutedEventArgs e)
        {
            AlternarMaximizarRestaurar();
        }

        private void BtnModoProjecao_Click(object sender, RoutedEventArgs e)
        {
            bool oculto = PainelLateralEdicao.Visibility == Visibility.Collapsed;
            PainelLateralEdicao.Visibility = oculto ? Visibility.Visible : Visibility.Collapsed;
            BtnModoProjecao.Content = oculto ? "MODO PROJEÇÃO" : "EDITAR ITENS";
        }

        // ==================== FATIAS E CORES ====================

        private void SincronizarTextoEDesenhar()
        {
            atualizandoTextoInterno = true;
            TxtItensRoleta.Text = string.Join(Environment.NewLine, fatias.Select(f => f.Texto));
            atualizandoTextoInterno = false;

            int n = fatias.Count;
            TxtContadorItens.Text = n == 1 ? "1 item" : $"{n} itens";
            ultimoIndiceVencedor = -1;
            DesenharRoleta();
        }

        private void DefinirTextoItens(IEnumerable<string> itens)
        {
            atualizandoTextoInterno = true;
            TxtItensRoleta.Text = string.Join(Environment.NewLine, itens);
            atualizandoTextoInterno = false;
            ReconstruirFatiasEDesenhar();
        }

        private void TxtItensRoleta_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (atualizandoTextoInterno || girando) return;
            ReconstruirFatiasEDesenhar();
        }

        private Color SortearNovaCor(HashSet<Color> coresEmUso, Color? corAnterior, Color? corSeguinte)
        {
            var candidatas = paletaVibrante
                .Where(c => (!corAnterior.HasValue || c != corAnterior.Value) &&
                            (!corSeguinte.HasValue || c != corSeguinte.Value))
                .ToList();

            if (candidatas.Count == 0)
            {
                candidatas = paletaVibrante
                    .Where(c => !corAnterior.HasValue || c != corAnterior.Value)
                    .ToList();
            }

            var naoUsadas = candidatas.Where(c => !coresEmUso.Contains(c)).ToList();
            var pool = naoUsadas.Count > 0 ? naoUsadas : candidatas;

            Color escolhida = pool[random.Next(pool.Count)];
            ultimaCorGerada = escolhida;
            return escolhida;
        }

        private void ReconstruirFatiasEDesenhar()
        {
            var linhas = TxtItensRoleta.Text
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            int n = linhas.Count;
            var novasFatias = new List<FatiaRoleta>(n);

            if (n == fatias.Count)
            {
                // Mesma quantidade de itens (digitando/editando uma linha): mantém a cor sem trocar a cada dígito
                for (int i = 0; i < n; i++)
                {
                    novasFatias.Add(new FatiaRoleta { Texto = linhas[i], Cor = fatias[i].Cor });
                }
            }
            else
            {
                // Preserva as cores dos itens que já existiam
                var coresExistentesPorTexto = new Dictionary<string, Queue<Color>>(StringComparer.OrdinalIgnoreCase);
                foreach (var f in fatias)
                {
                    if (!coresExistentesPorTexto.TryGetValue(f.Texto, out var fila))
                    {
                        fila = new Queue<Color>();
                        coresExistentesPorTexto[f.Texto] = fila;
                    }
                    fila.Enqueue(f.Cor);
                }

                var coresAtribuidas = new Color?[n];
                var coresEmUso = new HashSet<Color>();

                for (int i = 0; i < n; i++)
                {
                    if (coresExistentesPorTexto.TryGetValue(linhas[i], out var fila) && fila.Count > 0)
                    {
                        Color corPreservada = fila.Dequeue();
                        coresAtribuidas[i] = corPreservada;
                        coresEmUso.Add(corPreservada);
                    }
                }

                // Atribui cor apenas para itens novos: 4 primeiros usam as cores fixas das equipes; demais são aleatórios
                for (int i = 0; i < n; i++)
                {
                    if (coresAtribuidas[i].HasValue) continue;

                    Color? corAnterior = i > 0 ? coresAtribuidas[i - 1] : ultimaCorGerada;
                    Color? corSeguinte = null;
                    if (i + 1 < n && coresAtribuidas[i + 1].HasValue)
                    {
                        corSeguinte = coresAtribuidas[i + 1];
                    }
                    else if (n > 2 && i == n - 1 && coresAtribuidas[0].HasValue)
                    {
                        corSeguinte = coresAtribuidas[0];
                    }

                    Color novaCor;
                    if (i < coresIniciaisFixas.Length &&
                        !coresEmUso.Contains(coresIniciaisFixas[i]) &&
                        (!corAnterior.HasValue || coresIniciaisFixas[i] != corAnterior.Value) &&
                        (!corSeguinte.HasValue || coresIniciaisFixas[i] != corSeguinte.Value))
                    {
                        novaCor = coresIniciaisFixas[i];
                        ultimaCorGerada = novaCor;
                    }
                    else
                    {
                        novaCor = SortearNovaCor(coresEmUso, corAnterior, corSeguinte);
                    }

                    coresAtribuidas[i] = novaCor;
                    coresEmUso.Add(novaCor);
                }

                for (int i = 0; i < n; i++)
                {
                    novasFatias.Add(new FatiaRoleta { Texto = linhas[i], Cor = coresAtribuidas[i]!.Value });
                }
            }

            fatias = novasFatias;
            TxtContadorItens.Text = n == 1 ? "1 item" : $"{n} itens";
            ultimoIndiceVencedor = -1;
            DesenharRoleta();
        }

        private Brush ObterCorContraste(Color cor)
        {
            double luminancia = (0.299 * cor.R + 0.587 * cor.G + 0.114 * cor.B) / 255.0;
            return luminancia > 0.62
                ? new SolidColorBrush(Color.FromRgb(40, 40, 40))
                : Brushes.White;
        }

        private void DesenharRoleta()
        {
            CanvasRoleta.Children.Clear();

            const double cx = 205;
            const double cy = 205;
            const double raio = 198;

            Ellipse aroExterno = new Ellipse
            {
                Width = (raio + 5) * 2,
                Height = (raio + 5) * 2,
                Fill = new SolidColorBrush(Color.FromRgb(51, 51, 51))
            };
            Canvas.SetLeft(aroExterno, cx - (raio + 5));
            Canvas.SetTop(aroExterno, cy - (raio + 5));
            CanvasRoleta.Children.Add(aroExterno);

            if (fatias.Count == 0)
            {
                Ellipse vazia = new Ellipse
                {
                    Width = raio * 2,
                    Height = raio * 2,
                    Fill = new SolidColorBrush(Color.FromRgb(230, 230, 230)),
                    Stroke = Brushes.White,
                    StrokeThickness = 3
                };
                Canvas.SetLeft(vazia, cx - raio);
                Canvas.SetTop(vazia, cy - raio);
                CanvasRoleta.Children.Add(vazia);

                TextBlock aviso = new TextBlock
                {
                    Text = "Adicione itens ao lado",
                    FontSize = 18,
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100)),
                    Width = 260,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(aviso, cx - 130);
                Canvas.SetTop(aviso, cy - 65);
                CanvasRoleta.Children.Add(aviso);
                return;
            }

            if (fatias.Count == 1)
            {
                Ellipse unica = new Ellipse
                {
                    Width = raio * 2,
                    Height = raio * 2,
                    Fill = new SolidColorBrush(fatias[0].Cor),
                    Stroke = Brushes.White,
                    StrokeThickness = 3
                };
                Canvas.SetLeft(unica, cx - raio);
                Canvas.SetTop(unica, cy - raio);
                CanvasRoleta.Children.Add(unica);

                TextBlock txtUnico = new TextBlock
                {
                    Text = fatias[0].Texto,
                    FontSize = 22,
                    Foreground = ObterCorContraste(fatias[0].Cor),
                    Width = 280,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                Canvas.SetLeft(txtUnico, cx - 140);
                Canvas.SetTop(txtUnico, cy - 80);
                CanvasRoleta.Children.Add(txtUnico);
                return;
            }

            int n = fatias.Count;
            double anguloFatia = 360.0 / n;
            double tamanhoFonte = n <= 4 ? 19 : n <= 8 ? 16 : n <= 14 ? 13 : n <= 24 ? 11 : 9.5;
            double espessuraBorda = n <= 16 ? 2.0 : 1.0;

            for (int i = 0; i < n; i++)
            {
                double angInicioDeg = i * anguloFatia;
                double angFimDeg = (i + 1) * anguloFatia;

                double radInicio = angInicioDeg * Math.PI / 180.0;
                double radFim = angFimDeg * Math.PI / 180.0;

                Point p1 = new Point(cx + raio * Math.Cos(radInicio), cy + raio * Math.Sin(radInicio));
                Point p2 = new Point(cx + raio * Math.Cos(radFim), cy + raio * Math.Sin(radFim));

                PathFigure figura = new PathFigure { StartPoint = new Point(cx, cy), IsClosed = true };
                figura.Segments.Add(new LineSegment(p1, true));
                figura.Segments.Add(new ArcSegment(
                    p2,
                    new Size(raio, raio),
                    0,
                    anguloFatia > 180.0,
                    SweepDirection.Clockwise,
                    true));

                PathGeometry geometria = new PathGeometry();
                geometria.Figures.Add(figura);

                System.Windows.Shapes.Path caminho = new System.Windows.Shapes.Path
                {
                    Data = geometria,
                    Fill = new SolidColorBrush(fatias[i].Cor),
                    Stroke = Brushes.White,
                    StrokeThickness = espessuraBorda
                };
                CanvasRoleta.Children.Add(caminho);

                double angMeio = angInicioDeg + anguloFatia / 2.0;
                double larguraTexto = raio - 56;
                double alturaTexto = tamanhoFonte + 6;

                TextBlock lbl = new TextBlock
                {
                    Text = fatias[i].Texto,
                    FontSize = tamanhoFonte,
                    Foreground = ObterCorContraste(fatias[i].Cor),
                    Width = larguraTexto,
                    Height = alturaTexto,
                    TextAlignment = TextAlignment.Right,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };

                Canvas.SetLeft(lbl, cx + 44);
                Canvas.SetTop(lbl, cy - alturaTexto / 2.0);
                lbl.RenderTransform = new RotateTransform(angMeio, -44, alturaTexto / 2.0);
                CanvasRoleta.Children.Add(lbl);
            }

            if (n <= 40)
            {
                for (int i = 0; i < n; i++)
                {
                    double rad = (i * anguloFatia) * Math.PI / 180.0;
                    double px = cx + (raio - 6) * Math.Cos(rad);
                    double py = cy + (raio - 6) * Math.Sin(rad);

                    Ellipse pino = new Ellipse
                    {
                        Width = 7,
                        Height = 7,
                        Fill = Brushes.White,
                        Stroke = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                        StrokeThickness = 1
                    };
                    Canvas.SetLeft(pino, px - 3.5);
                    Canvas.SetTop(pino, py - 3.5);
                    CanvasRoleta.Children.Add(pino);
                }
            }
        }

        // ==================== GIRO E RESULTADO ====================

        private int CalcularIndiceSobPonteiro(double angulo)
        {
            if (fatias.Count == 0) return -1;
            double normalizado = ((angulo % 360.0) + 360.0) % 360.0;
            double anguloPonteiro = (360.0 - normalizado) % 360.0;
            double anguloFatia = 360.0 / fatias.Count;
            int idx = (int)(anguloPonteiro / anguloFatia);
            return Math.Clamp(idx, 0, fatias.Count - 1);
        }

        private void CanvasRoleta_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            IniciarGiro();
        }

        private void BtnGirar_Click(object sender, RoutedEventArgs e)
        {
            IniciarGiro();
        }

        private void IniciarGiro()
        {
            if (girando || fatias.Count == 0) return;

            LocalizarArquivosAudio();
            PararConfete();

            girando = true;
            BtnGirar.IsEnabled = false;
            BtnCentroGirar.IsEnabled = false;
            TxtItensRoleta.IsEnabled = false;
            OverlayResultadoRoleta.Visibility = Visibility.Collapsed;

            anguloInicialGiro = anguloAtual;
            int voltasCompletas = random.Next(6, 10);
            double anguloExtra = random.NextDouble() * 360.0;
            deltaTotalGiro = (voltasCompletas * 360.0) + anguloExtra;
            duracaoGiroSegundos = 4.6 + (random.NextDouble() * 1.8);

            ultimoIndicePonteiro = CalcularIndiceSobPonteiro(anguloAtual);
            impulsoPonteiro = 0;

            AtivarDucking();
            cronometroGiro.Restart();
            CompositionTarget.Rendering += OnRenderizarGiro;
        }

        private void OnRenderizarGiro(object? sender, EventArgs e)
        {
            double t = cronometroGiro.Elapsed.TotalSeconds / duracaoGiroSegundos;
            if (t >= 1.0) t = 1.0;

            double progresso = 1.0 - Math.Pow(1.0 - t, 4);
            anguloAtual = anguloInicialGiro + (deltaTotalGiro * progresso);
            RotacaoRoleta.Angle = anguloAtual;

            int indiceAtual = CalcularIndiceSobPonteiro(anguloAtual);
            if (indiceAtual != ultimoIndicePonteiro)
            {
                ultimoIndicePonteiro = indiceAtual;
                impulsoPonteiro = -22.0;
                TocarSomClique();
            }

            impulsoPonteiro *= 0.78;
            RotacaoPonteiro.Angle = Math.Abs(impulsoPonteiro) < 0.3 ? 0 : impulsoPonteiro;

            if (t >= 1.0)
            {
                FinalizarGiro();
            }
        }

        private void FinalizarGiro()
        {
            CompositionTarget.Rendering -= OnRenderizarGiro;
            cronometroGiro.Stop();
            RotacaoPonteiro.Angle = 0;
            anguloAtual = ((anguloAtual % 360.0) + 360.0) % 360.0;
            RotacaoRoleta.Angle = anguloAtual;

            girando = false;
            BtnGirar.IsEnabled = true;
            BtnCentroGirar.IsEnabled = true;
            TxtItensRoleta.IsEnabled = true;

            int idxVencedor = CalcularIndiceSobPonteiro(anguloAtual);
            if (idxVencedor >= 0 && idxVencedor < fatias.Count)
            {
                var vencedora = fatias[idxVencedor];
                string textoVencedor = vencedora.Texto;
                Color corVencedora = vencedora.Cor;
                Brush corTexto = ObterCorContraste(corVencedora);

                ultimoIndiceVencedor = idxVencedor;

                BordaCardResultado.BorderBrush = new SolidColorBrush(corVencedora);
                BordaCorResultado.Background = new SolidColorBrush(corVencedora);
                TxtOverlayNomeSorteado.Text = textoVencedor;
                TxtOverlayNomeSorteado.Foreground = corTexto;

                bool removerAuto = CheckRemoverAutomatico.IsChecked == true;
                if (removerAuto)
                {
                    RemoverItemPorIndice(idxVencedor);
                    BtnOverlayRemover.Visibility = Visibility.Collapsed;
                    TxtOverlayAvisoRemovido.Text = "Item removido automaticamente da roleta.";
                    TxtOverlayAvisoRemovido.Visibility = Visibility.Visible;
                }
                else
                {
                    BtnOverlayRemover.Visibility = Visibility.Visible;
                    TxtOverlayAvisoRemovido.Visibility = Visibility.Collapsed;
                }

                OverlayResultadoRoleta.Visibility = Visibility.Visible;
                TocarSomVitoria();
                IniciarConfete(corVencedora);
            }
            else
            {
                DesativarDucking();
            }
        }

        // ==================== EFEITO DE CONFETE E PURPURINA ====================

        private void IniciarConfete(Color corDestaque)
        {
            PararConfete();

            double largura = CanvasConfete.ActualWidth > 100 ? CanvasConfete.ActualWidth : Math.Max(600, ActualWidth - 10);
            double altura = CanvasConfete.ActualHeight > 100 ? CanvasConfete.ActualHeight : Math.Max(420, ActualHeight - 45);

            Color[] coresConfete =
            {
                corDestaque,
                corDestaque,
                Color.FromRgb(255, 212, 42),
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(0, 148, 217),
                Color.FromRgb(216, 38, 29),
                Color.FromRgb(39, 174, 96),
                Color.FromRgb(232, 67, 147),
                Color.FromRgb(142, 68, 173)
            };

            int totalParticulas = 110;
            for (int i = 0; i < totalParticulas; i++)
            {
                bool ehPurpurina = i % 3 == 0;
                double w = ehPurpurina ? random.Next(4, 7) : random.Next(9, 15);
                double h = ehPurpurina ? w : random.Next(5, 9);

                Color cor = coresConfete[random.Next(coresConfete.Length)];
                var rot = new RotateTransform(random.Next(0, 360), w / 2.0, h / 2.0);
                var rect = new Rectangle
                {
                    Width = w,
                    Height = h,
                    Fill = new SolidColorBrush(cor),
                    RenderTransform = rot
                };

                double x, y, vx, vy;
                if (i < 65)
                {
                    double origemX = (i % 2 == 0) ? largura * 0.25 : largura * 0.75;
                    x = origemX + (random.NextDouble() - 0.5) * 140;
                    y = altura * 0.55 + (random.NextDouble() - 0.5) * 60;
                    vx = (random.NextDouble() - 0.5) * 520;
                    vy = -340 - random.NextDouble() * 380;
                }
                else
                {
                    x = random.NextDouble() * largura;
                    y = -20 - random.NextDouble() * 160;
                    vx = (random.NextDouble() - 0.5) * 140;
                    vy = 70 + random.NextDouble() * 140;
                }

                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, y);
                CanvasConfete.Children.Add(rect);

                particulasConfete.Add(new ParticulaConfete
                {
                    Elemento = rect,
                    Rotacao = rot,
                    X = x,
                    Y = y,
                    Vx = vx,
                    Vy = vy,
                    Angulo = rot.Angle,
                    VelAngulo = (random.NextDouble() - 0.5) * 540,
                    FaseOnda = random.NextDouble() * Math.PI * 2,
                    AmplitudeOnda = 18 + random.NextDouble() * 35,
                    Gravidade = ehPurpurina ? 280 + random.NextDouble() * 140 : 420 + random.NextDouble() * 200,
                    EhPurpurina = ehPurpurina,
                    TempoVida = 0,
                    DuracaoTotal = 2.6 + random.NextDouble() * 1.6
                });
            }

            confeteAtivo = true;
            ultimoTempoConfeteSeg = 0;
            cronometroConfete.Restart();
            CompositionTarget.Rendering += OnRenderizarConfete;
        }

        private void OnRenderizarConfete(object? sender, EventArgs e)
        {
            if (!confeteAtivo) return;

            double agora = cronometroConfete.Elapsed.TotalSeconds;
            double dt = Math.Min(0.05, Math.Max(0.001, agora - ultimoTempoConfeteSeg));
            ultimoTempoConfeteSeg = agora;

            double alturaMax = CanvasConfete.ActualHeight > 100 ? CanvasConfete.ActualHeight : Math.Max(420, ActualHeight);
            int vivas = 0;

            foreach (var p in particulasConfete)
            {
                p.TempoVida += dt;
                if (p.TempoVida >= p.DuracaoTotal || p.Y > alturaMax + 30)
                {
                    p.Elemento.Opacity = 0;
                    continue;
                }

                vivas++;

                p.Vy += p.Gravidade * dt;
                p.Vx *= Math.Pow(0.985, dt * 60.0);
                p.X += (p.Vx + Math.Sin(p.TempoVida * 6.0 + p.FaseOnda) * p.AmplitudeOnda) * dt;
                p.Y += p.Vy * dt;

                p.Angulo += p.VelAngulo * dt;
                p.Rotacao.Angle = p.Angulo;

                Canvas.SetLeft(p.Elemento, p.X);
                Canvas.SetTop(p.Elemento, p.Y);

                double fade = p.TempoVida > p.DuracaoTotal * 0.72
                    ? Math.Max(0, 1.0 - (p.TempoVida - p.DuracaoTotal * 0.72) / (p.DuracaoTotal * 0.28))
                    : 1.0;

                if (p.EhPurpurina)
                {
                    double brilho = 0.55 + 0.45 * Math.Abs(Math.Sin(p.TempoVida * 14.0 + p.FaseOnda));
                    p.Elemento.Opacity = fade * brilho;
                }
                else
                {
                    p.Elemento.Opacity = fade;
                }
            }

            if (vivas == 0)
            {
                PararConfete();
            }
        }

        private void PararConfete()
        {
            if (confeteAtivo)
            {
                CompositionTarget.Rendering -= OnRenderizarConfete;
                cronometroConfete.Stop();
                confeteAtivo = false;
            }

            particulasConfete.Clear();
            CanvasConfete.Children.Clear();
        }

        // ==================== AÇÕES DO OVERLAY E DA LISTA ====================

        private void BtnOverlayVoltar_Click(object sender, RoutedEventArgs e)
        {
            PararConfete();
            OverlayResultadoRoleta.Visibility = Visibility.Collapsed;
            playerVitoria.Stop();
            DesativarDucking();
        }

        private void BtnOverlayRemover_Click(object sender, RoutedEventArgs e)
        {
            if (ultimoIndiceVencedor >= 0 && ultimoIndiceVencedor < fatias.Count)
            {
                RemoverItemPorIndice(ultimoIndiceVencedor);
                BtnOverlayRemover.Visibility = Visibility.Collapsed;
                TxtOverlayAvisoRemovido.Text = "Item removido da roleta.";
                TxtOverlayAvisoRemovido.Visibility = Visibility.Visible;
            }
        }

        private void RemoverItemPorIndice(int indice)
        {
            if (indice < 0 || indice >= fatias.Count) return;

            var removida = fatias[indice];
            itensRemovidosSessao.Add((removida.Texto, removida.Cor));
            fatias.RemoveAt(indice);

            SincronizarTextoEDesenhar();
        }

        private void BtnCarregarEquipes_Click(object sender, RoutedEventArgs e)
        {
            if (girando) return;

            var (nomes, cores) = obterEquipesAtuais();
            itensRemovidosSessao.Clear();
            fatias.Clear();

            for (int i = 0; i < Math.Min(nomes.Length, cores.Length); i++)
            {
                string nome = string.IsNullOrWhiteSpace(nomes[i]) ? $"Equipe {i + 1}" : nomes[i].Trim();
                fatias.Add(new FatiaRoleta { Texto = nome, Cor = cores[i] });
            }

            ultimaCorGerada = fatias.Count > 0 ? fatias[^1].Cor : null;
            SincronizarTextoEDesenhar();
        }

        private async void BtnCarregarTurma_Click(object sender, RoutedEventArgs e)
        {
            if (girando) return;
            if (ComboTurmasRoleta.SelectedItem is not Turma turma) return;

            try
            {
                var alunos = await Task.Run(() => RepositorioTurmasEquipes.ListarAlunosPorTurma(turma.Id));
                if (alunos.Count == 0) return;

                itensRemovidosSessao.Clear();
                fatias.Clear();
                ultimaCorGerada = null;
                DefinirTextoItens(alunos.Select(a => a.Nome));
            }
            catch { }
        }

        private void BtnEmbaralhar_Click(object sender, RoutedEventArgs e)
        {
            if (girando || fatias.Count <= 1) return;

            for (int i = fatias.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (fatias[i], fatias[j]) = (fatias[j], fatias[i]);
            }

            SincronizarTextoEDesenhar();
        }

        private void BtnRestaurarRemovidos_Click(object sender, RoutedEventArgs e)
        {
            if (girando || itensRemovidosSessao.Count == 0) return;

            foreach (var item in itensRemovidosSessao)
            {
                fatias.Add(new FatiaRoleta { Texto = item.Texto, Cor = item.Cor });
            }
            itensRemovidosSessao.Clear();
            SincronizarTextoEDesenhar();
        }

        private void BtnLimparItens_Click(object sender, RoutedEventArgs e)
        {
            if (girando) return;
            fatias.Clear();
            itensRemovidosSessao.Clear();
            ultimaCorGerada = null;
            SincronizarTextoEDesenhar();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            if (girando)
            {
                CompositionTarget.Rendering -= OnRenderizarGiro;
                cronometroGiro.Stop();
                girando = false;
                BtnGirar.IsEnabled = true;
                BtnCentroGirar.IsEnabled = true;
                TxtItensRoleta.IsEnabled = true;
            }

            PararConfete();
            OverlayResultadoRoleta.Visibility = Visibility.Collapsed;
            playerVitoria.Stop();
            foreach (var p in poolClique) p.Stop();
            DesativarDucking();

            SalvarEstadoJanela();
            Owner?.Activate();
            Hide();
        }
    }
}