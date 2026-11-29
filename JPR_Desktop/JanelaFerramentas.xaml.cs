using System;
using System.Windows;
using System.Windows.Input;

namespace JPR_Desktop
{
    public partial class JanelaFerramentas : Window
    {
        private readonly Action onAbrirTemporizador;
        private readonly Action onAbrirMesaSom;

        public JanelaFerramentas(Action abrirTemporizador, Action abrirMesaSom)
        {
            InitializeComponent();
            onAbrirTemporizador = abrirTemporizador;
            onAbrirMesaSom = abrirMesaSom;
        }

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void BtnAbrirTemporizador_Click(object sender, RoutedEventArgs e)
        {
            //Hide();
            onAbrirTemporizador?.Invoke();
        }

        private void BtnAbrirMesaSom_Click(object sender, RoutedEventArgs e)
        {
            //Hide();
            onAbrirMesaSom?.Invoke();
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            Hide();
            Owner?.Activate();
        }
    }
}