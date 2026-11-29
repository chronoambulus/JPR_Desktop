using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace JPR_Desktop
{
    public partial class JanelaTemporizador : Window
    {
        private readonly DispatcherTimer timer;
        private readonly Action? onTempoEsgotado;
        private int segundosConfigurados = 60;
        private int segundosRestantes = 60;
        private bool rodando = false;

        public JanelaTemporizador(Action? aoEsgotarTempo = null)
        {
            InitializeComponent();
            onTempoEsgotado = aoEsgotarTempo;

            timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            timer.Tick += Timer_Tick;

            AtualizarDisplay();
        }

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void ApenasNumeros_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !int.TryParse(e.Text, out _);
        }

        private void BtnPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int segs))
            {
                PararTimer();
                segundosConfigurados = segs;
                segundosRestantes = segs;
                SincronizarCaixasTexto();
                AtualizarDisplay();
            }
        }

        private void BtnDefinir_Click(object sender, RoutedEventArgs e)
        {
            PararTimer();
            int.TryParse(TxtMinutos.Text, out int min);
            int.TryParse(TxtSegundos.Text, out int seg);

            int total = (min * 60) + seg;
            if (total <= 0) total = 10;

            segundosConfigurados = total;
            segundosRestantes = total;
            SincronizarCaixasTexto();
            AtualizarDisplay();
        }

        private void BtnIniciarPausar_Click(object sender, RoutedEventArgs e)
        {
            if (rodando)
            {
                PararTimer();
            }
            else
            {
                if (segundosRestantes <= 0)
                {
                    segundosRestantes = segundosConfigurados;
                    AtualizarDisplay();
                }

                rodando = true;
                BtnIniciarPausar.Content = "PAUSAR";
                BtnIniciarPausar.Background = new SolidColorBrush(Color.FromRgb(0, 110, 161)); // #006EA1
                timer.Start();

                // Devolve o foco para a janela do jogo para os botões gigantes/Espaço continuarem funcionando
                Owner?.Activate();
            }
        }

        private void BtnReiniciar_Click(object sender, RoutedEventArgs e)
        {
            PararTimer();
            segundosRestantes = segundosConfigurados;
            AtualizarDisplay();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            segundosRestantes--;
            AtualizarDisplay();

            if (segundosRestantes <= 0)
            {
                PararTimer();
                onTempoEsgotado?.Invoke();
            }
        }

        private void PararTimer()
        {
            timer.Stop();
            rodando = false;
            BtnIniciarPausar.Content = "INICIAR";
            BtnIniciarPausar.Background = new SolidColorBrush(Color.FromRgb(216, 38, 29)); // #D8261D
        }

        private void SincronizarCaixasTexto()
        {
            int min = segundosConfigurados / 60;
            int seg = segundosConfigurados % 60;
            TxtMinutos.Text = min.ToString("D2");
            TxtSegundos.Text = seg.ToString("D2");
        }

        private void AtualizarDisplay()
        {
            int min = Math.Max(0, segundosRestantes) / 60;
            int seg = Math.Max(0, segundosRestantes) % 60;
            TxtTempo.Text = $"{min:D2}:{seg:D2}";

            // Fica vermelho nos últimos 10 segundos ou quando zera
            TxtTempo.Foreground = segundosRestantes <= 10
                ? new SolidColorBrush(Color.FromRgb(216, 38, 29))  // #D8261D
                : new SolidColorBrush(Color.FromRgb(0, 110, 161)); // #006EA1
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            PararTimer();
            Hide(); // Oculta sem destruir, preservando a posição onde você deixou
            Owner?.Activate();
        }
    }
}