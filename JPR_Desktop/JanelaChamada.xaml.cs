using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace JPR_Desktop
{
    public partial class JanelaChamada : Window
    {
        private int sessaoIdAtual;
        private readonly bool fecharAoConcluir;
        private readonly Action<Dictionary<int, bool>> onChamadaSalva;
        private readonly Dictionary<int, (CheckBox CbFalta, CheckBox CbJustificada)> controlesPorAlunoId =
            new Dictionary<int, (CheckBox, CheckBox)>();

        public JanelaChamada(Action<Dictionary<int, bool>> aoSalvarChamada, bool fecharAoConcluir = false)
        {
            InitializeComponent();
            onChamadaSalva = aoSalvarChamada;
            this.fecharAoConcluir = fecharAoConcluir;
        }

        public void CarregarDados(
            FormacaoEquipes formacao,
            string[] nomesEquipesAtuais,
            Color[] coresEquipesAtuais,
            int sessaoId,
            string dataSessao,
            Dictionary<int, bool> faltasAtuais)
        {
            sessaoIdAtual = sessaoId;
            controlesPorAlunoId.Clear();

            TxtCabecalhoChamada.Text = $"{formacao.Codigo} — Turma {formacao.NomeTurma}   |   Data: {dataSessao}";

            Border[] bordas = { BordaChamadaEq1, BordaChamadaEq2, BordaChamadaEq3, BordaChamadaEq4 };
            TextBlock[] titulos = { TxtChamadaEq1, TxtChamadaEq2, TxtChamadaEq3, TxtChamadaEq4 };
            StackPanel[] paineis = { PainelChamadaEq1, PainelChamadaEq2, PainelChamadaEq3, PainelChamadaEq4 };

            for (int eq = 0; eq < 4; eq++)
            {
                bordas[eq].BorderBrush = new SolidColorBrush(coresEquipesAtuais[eq]);
                titulos[eq].Text = nomesEquipesAtuais[eq];
                paineis[eq].Children.Clear();

                var membros = formacao.Membros
                    .Where(m => m.IndiceEquipe == eq && !m.EhCoringa)
                    .OrderBy(m => m.OrdemSorteada)
                    .ToList();

                foreach (var membro in membros)
                {
                    bool faltou = faltasAtuais.TryGetValue(membro.AlunoId, out bool justificada);
                    string textoBase = $"{membro.OrdemSorteada}º  {membro.NomeAluno}";

                    Border linha = new Border
                    {
                        BorderBrush = new SolidColorBrush(Color.FromRgb(235, 235, 235)),
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Padding = new Thickness(6, 4, 6, 4)
                    };

                    Grid gradeLinha = new Grid();
                    gradeLinha.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    gradeLinha.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock txtNome = new TextBlock
                    {
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 13,
                        FontWeight = FontWeights.Bold
                    };

                    CheckBox cbFalta = new CheckBox
                    {
                        IsChecked = faltou,
                        Content = txtNome,
                        Cursor = Cursors.Hand,
                        VerticalAlignment = VerticalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0)
                    };
                    Grid.SetColumn(cbFalta, 0);

                    CheckBox cbJustificada = new CheckBox
                    {
                        IsChecked = faltou && justificada,
                        Content = "Justificada",
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161)),
                        Cursor = Cursors.Hand,
                        VerticalAlignment = VerticalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(cbJustificada, 1);

                    void AtualizarVisualLinha()
                    {
                        bool estaFaltando = cbFalta.IsChecked == true;
                        bool estaJustificada = estaFaltando && cbJustificada.IsChecked == true;

                        cbJustificada.Visibility = estaFaltando ? Visibility.Visible : Visibility.Collapsed;

                        if (!estaFaltando)
                        {
                            txtNome.Text = textoBase;
                            txtNome.Foreground = new SolidColorBrush(Color.FromRgb(51, 51, 51));
                            linha.Background = new SolidColorBrush(Colors.White);
                        }
                        else if (estaJustificada)
                        {
                            txtNome.Text = $"{textoBase} (JUSTIFICADA)";
                            txtNome.Foreground = new SolidColorBrush(Color.FromRgb(0, 110, 161));
                            linha.Background = new SolidColorBrush(Color.FromRgb(235, 244, 250));
                        }
                        else
                        {
                            txtNome.Text = $"{textoBase} (FALTOU)";
                            txtNome.Foreground = new SolidColorBrush(Color.FromRgb(216, 38, 29));
                            linha.Background = new SolidColorBrush(Color.FromRgb(255, 240, 240));
                        }
                    }

                    cbFalta.Checked += (s, e) => AtualizarVisualLinha();
                    cbFalta.Unchecked += (s, e) =>
                    {
                        cbJustificada.IsChecked = false;
                        AtualizarVisualLinha();
                    };
                    cbJustificada.Checked += (s, e) => AtualizarVisualLinha();
                    cbJustificada.Unchecked += (s, e) => AtualizarVisualLinha();

                    AtualizarVisualLinha();

                    gradeLinha.Children.Add(cbFalta);
                    gradeLinha.Children.Add(cbJustificada);
                    linha.Child = gradeLinha;
                    paineis[eq].Children.Add(linha);

                    controlesPorAlunoId[membro.AlunoId] = (cbFalta, cbJustificada);
                }
            }
        }

        private void BarraTitulo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private async void BtnSalvarChamada_Click(object sender, RoutedEventArgs e)
        {
            var faltantes = new Dictionary<int, bool>();
            foreach (var par in controlesPorAlunoId)
            {
                if (par.Value.CbFalta.IsChecked == true)
                {
                    faltantes[par.Key] = par.Value.CbJustificada.IsChecked == true;
                }
            }

            BtnSalvarChamada.IsEnabled = false;
            BtnSalvarChamada.Content = "SALVANDO...";

            try
            {
                int sessaoSalvar = sessaoIdAtual;
                await Task.Run(() => RepositorioTurmasEquipes.SalvarFaltasSessao(sessaoSalvar, faltantes));

                onChamadaSalva?.Invoke(faltantes);
                if (fecharAoConcluir) Close();
                else Hide();
                Owner?.Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao salvar chamada:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnSalvarChamada.Content = "SALVAR CHAMADA";
                BtnSalvarChamada.IsEnabled = true;
            }
        }

        private void BtnFechar_Click(object sender, RoutedEventArgs e)
        {
            if (fecharAoConcluir) Close();
            else Hide();
            Owner?.Activate();
        }
    }
}