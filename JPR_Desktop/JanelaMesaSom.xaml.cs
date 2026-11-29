using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace JPR_Desktop
{
    public partial class JanelaMesaSom : Window
    {
        public class ItemMesaSom
        {
            public string Nome { get; set; } = "";
            public string CorHex { get; set; } = "#D8261D";
            public string ArquivoAudio { get; set; } = "";
        }

        private readonly MediaPlayer player = new MediaPlayer();
        private double volumeMesaSom = 1.0;
        private readonly Action<int>? onTocarEfeitoComDucking;
        private readonly Action<bool>? onAlterarDucking;
        private bool duckingAtivo = false;
        private readonly string pastaMesaSom;
        private readonly string caminhoConfigJson;

        private List<ItemMesaSom> itens = new List<ItemMesaSom>();
        private ItemMesaSom? itemEmEdicao = null;
        private string corSelecionadaHex = "#D8261D";
        private string caminhoAudioSelecionado = "";

        private readonly string[] paletaPadrao = new[]
        {
            "#D8261D", "#006EA1", "#0094D9", "#27AE60",
            "#FFD42A", "#E67E22", "#8E44AD", "#E84393",
            "#16A085", "#333333"
        };

        public JanelaMesaSom(Action<bool>? aoAlterarDucking = null)
        {
            InitializeComponent();
            onAlterarDucking = aoAlterarDucking;

            player.MediaEnded += (s, e) => DesativarDucking();
            player.MediaFailed += (s, e) => DesativarDucking();

            // Carrega o volume independente salvo da Mesa de Som
            string volSalvo = RepositorioConfiguracoes.Ler("VolumeMesaSom", "100");
            if (double.TryParse(volSalvo, out double valVol))
            {
                SliderVolumeMesaSom.Value = Math.Clamp(valVol, 0, 100);
            }
            volumeMesaSom = SliderVolumeMesaSom.Value / 100.0;
            TxtVolumeMesaSom.Text = $"{(int)SliderVolumeMesaSom.Value}%";

            pastaMesaSom = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Midias", "MesaSom");
            Directory.CreateDirectory(pastaMesaSom);

            caminhoConfigJson = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mesa_som.json");

            MontarPaletaCores();
            CarregarConfiguracao();
            RenderizarBotoes();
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

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void CarregarConfiguracao()
        {
            if (File.Exists(caminhoConfigJson))
            {
                try
                {
                    string json = File.ReadAllText(caminhoConfigJson);
                    itens = JsonSerializer.Deserialize<List<ItemMesaSom>>(json) ?? new List<ItemMesaSom>();
                    return;
                }
                catch { }
            }

            // Configuração inicial de exemplo (você pode clicar com o botão direito para vincular seus .mp3)
            itens = new List<ItemMesaSom>
            {
                new ItemMesaSom { Nome = "Silêncio", CorHex = "#D8261D", ArquivoAudio = "silencio.mp3" },
                new ItemMesaSom { Nome = "Aplausos", CorHex = "#0094D9", ArquivoAudio = "aplausos.mp3" },
                new ItemMesaSom { Nome = "Rufem os Tambores", CorHex = "#FFD42A", ArquivoAudio = "tambores.mp3" }
            };
            SalvarConfiguracao();
        }

        private void SalvarConfiguracao()
        {
            try
            {
                string json = JsonSerializer.Serialize(itens, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(caminhoConfigJson, json);
            }
            catch { }
        }

        private void RenderizarBotoes()
        {
            PainelBotoesSom.Children.Clear();

            foreach (var item in itens)
            {
                StackPanel container = new StackPanel
                {
                    Width = 128,
                    Margin = new Thickness(6, 6, 6, 12),
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                Color cor = Colors.Red;
                try { cor = (Color)ColorConverter.ConvertFromString(item.CorHex); } catch { }

                Button btnPad = new Button
                {
                    Style = (Style)FindResource("EstiloBotaoSom"),
                    Background = new SolidColorBrush(cor),
                    ToolTip = string.IsNullOrWhiteSpace(item.ArquivoAudio)
                        ? "Sem áudio vinculado (clique direito → Editar)"
                        : item.ArquivoAudio
                };

                btnPad.Click += (s, e) => TocarItem(item);

                // Menu de contexto (botão direito) para editar ou excluir sem poluir a tela
                ContextMenu menu = new ContextMenu();
                MenuItem miEditar = new MenuItem { Header = "✏ Editar nome, cor ou áudio" };
                miEditar.Click += (s, e) => AbrirEditor(item);

                MenuItem miExcluir = new MenuItem { Header = "🗑 Excluir botão" };
                miExcluir.Click += (s, e) =>
                {
                    itens.Remove(item);
                    SalvarConfiguracao();
                    RenderizarBotoes();
                };

                menu.Items.Add(miEditar);
                menu.Items.Add(miExcluir);
                btnPad.ContextMenu = menu;

                TextBlock lblNome = new TextBlock
                {
                    Text = item.Nome,
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51)),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(2, 4, 2, 0)
                };

                container.Children.Add(btnPad);
                container.Children.Add(lblNome);
                PainelBotoesSom.Children.Add(container);
            }
        }

        private void TocarItem(ItemMesaSom item)
        {
            string caminhoCompleto = Path.Combine(pastaMesaSom, item.ArquivoAudio);

            if (string.IsNullOrWhiteSpace(item.ArquivoAudio) || !File.Exists(caminhoCompleto))
            {
                AbrirEditor(item);
                return;
            }

            try
            {
                player.Stop();
                player.Open(new Uri(caminhoCompleto));
                player.Volume = volumeMesaSom;
                player.Position = TimeSpan.Zero;
                AtivarDucking();
                player.Play();
            }
            catch
            {
                DesativarDucking();
            }

            Owner?.Activate();
        }

        private void BtnPararSom_Click(object sender, RoutedEventArgs e)
        {
            player.Stop();
            DesativarDucking();
            Owner?.Activate();
        }

        private void SliderVolumeMesaSom_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtVolumeMesaSom == null) return;

            int valor = (int)e.NewValue;
            TxtVolumeMesaSom.Text = $"{valor}%";
            volumeMesaSom = valor / 100.0;
            player.Volume = volumeMesaSom;
        }

        private void SliderVolumeMesaSom_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
        {
            RepositorioConfiguracoes.Salvar("VolumeMesaSom", ((int)SliderVolumeMesaSom.Value).ToString());
            Owner?.Activate();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            RepositorioConfiguracoes.Salvar("VolumeMesaSom", ((int)SliderVolumeMesaSom.Value).ToString());
            player.Stop();
            DesativarDucking();
            Hide();
            Owner?.Activate();
        }

        private void BtnNovoSom_Click(object sender, RoutedEventArgs e)
        {
            AbrirEditor(null);
        }

        private void AbrirEditor(ItemMesaSom? item)
        {
            itemEmEdicao = item;

            if (item == null)
            {
                TxtTituloEditor.Text = "NOVO BOTÃO DE SOM";
                TxtNomeBotao.Text = "";
                TxtArquivoAudio.Text = "";
                caminhoAudioSelecionado = "";
                corSelecionadaHex = "#D8261D";
            }
            else
            {
                TxtTituloEditor.Text = "EDITAR BOTÃO DE SOM";
                TxtNomeBotao.Text = item.Nome;
                TxtArquivoAudio.Text = item.ArquivoAudio;
                caminhoAudioSelecionado = "";
                corSelecionadaHex = item.CorHex;
            }

            AtualizarDestaquePaleta();
            PainelEditor.Visibility = Visibility.Visible;
            TxtNomeBotao.Focus();
        }

        private void MontarPaletaCores()
        {
            PainelPaletaCores.Children.Clear();

            foreach (string hex in paletaPadrao)
            {
                Button btnCor = new Button
                {
                    Width = 30,
                    Height = 30,
                    Margin = new Thickness(0, 0, 6, 6),
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                    BorderBrush = new SolidColorBrush(Colors.Transparent),
                    BorderThickness = new Thickness(3),
                    Cursor = Cursors.Hand,
                    Tag = hex,
                    Style = null
                };

                btnCor.Click += (s, e) =>
                {
                    corSelecionadaHex = hex;
                    AtualizarDestaquePaleta();
                };

                PainelPaletaCores.Children.Add(btnCor);
            }
        }

        private void AtualizarDestaquePaleta()
        {
            foreach (UIElement el in PainelPaletaCores.Children)
            {
                if (el is Button b)
                {
                    bool selecionada = string.Equals(b.Tag?.ToString(), corSelecionadaHex, StringComparison.OrdinalIgnoreCase);
                    b.BorderBrush = selecionada
                        ? new SolidColorBrush(Colors.Black)
                        : new SolidColorBrush(Colors.LightGray);
                }
            }
        }

        private void BtnEscolherAudio_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Filter = "Arquivos de Áudio (*.mp3;*.wav)|*.mp3;*.wav",
                Title = "Selecione o áudio do botão"
            };

            if (dlg.ShowDialog(this) == true)
            {
                caminhoAudioSelecionado = dlg.FileName;
                TxtArquivoAudio.Text = Path.GetFileName(dlg.FileName);

                // Se o nome estiver vazio, sugere o nome do arquivo automaticamente
                if (string.IsNullOrWhiteSpace(TxtNomeBotao.Text))
                {
                    TxtNomeBotao.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
                }
            }
        }

        private void BtnSalvarEditor_Click(object sender, RoutedEventArgs e)
        {
            string nome = TxtNomeBotao.Text.Trim();
            if (string.IsNullOrWhiteSpace(nome)) nome = "Som";

            string nomeArquivoFinal = itemEmEdicao?.ArquivoAudio ?? "";

            if (!string.IsNullOrWhiteSpace(caminhoAudioSelecionado) && File.Exists(caminhoAudioSelecionado))
            {
                string nomeArquivo = Path.GetFileName(caminhoAudioSelecionado);
                string destino = Path.Combine(pastaMesaSom, nomeArquivo);

                if (!string.Equals(Path.GetFullPath(caminhoAudioSelecionado), Path.GetFullPath(destino), StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(caminhoAudioSelecionado, destino, true);
                }

                nomeArquivoFinal = nomeArquivo;
            }

            if (itemEmEdicao == null)
            {
                itens.Add(new ItemMesaSom
                {
                    Nome = nome,
                    CorHex = corSelecionadaHex,
                    ArquivoAudio = nomeArquivoFinal
                });
            }
            else
            {
                itemEmEdicao.Nome = nome;
                itemEmEdicao.CorHex = corSelecionadaHex;
                itemEmEdicao.ArquivoAudio = nomeArquivoFinal;
            }

            SalvarConfiguracao();
            RenderizarBotoes();
            PainelEditor.Visibility = Visibility.Collapsed;
            Owner?.Activate();
        }

        private void BtnCancelarEditor_Click(object sender, RoutedEventArgs e)
        {
            PainelEditor.Visibility = Visibility.Collapsed;
            Owner?.Activate();
        }


    }
}