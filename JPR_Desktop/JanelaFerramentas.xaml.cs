using System;
using System.Windows;
using System.Windows.Input;

namespace JPR_Desktop
{
    public partial class JanelaFerramentas : Window
    {
        private readonly Action onAbrirTemporizador;
        private readonly Action onAbrirMesaSom;
        private readonly Action onAbrirChamada;
        private readonly Action onAbrirRoleta;

        public JanelaFerramentas(Action abrirTemporizador, Action abrirMesaSom, Action abrirChamada, Action abrirRoleta)
        {
            InitializeComponent();
            onAbrirTemporizador = abrirTemporizador;
            onAbrirMesaSom = abrirMesaSom;
            onAbrirChamada = abrirChamada;
            onAbrirRoleta = abrirRoleta;
        }

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void BtnAbrirTemporizador_Click(object sender, RoutedEventArgs e)
        {
            onAbrirTemporizador?.Invoke();
        }

        private void BtnAbrirMesaSom_Click(object sender, RoutedEventArgs e)
        {
            onAbrirMesaSom?.Invoke();
        }

        private void BtnAbrirChamada_Click(object sender, RoutedEventArgs e)
        {
            Owner?.Activate();
            Hide();
            onAbrirChamada?.Invoke();
        }

        private void BtnAbrirRoleta_Click(object sender, RoutedEventArgs e)
        {
            onAbrirRoleta?.Invoke();
            Hide();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Owner?.Activate();
            Hide();
        }
    }
}