# JPR Desktop — Jogo de Perguntas e Respostas

![Versão](https://img.shields.io/badge/versão-1.1.0-006EA1?style=for-the-badge)
![Plataforma](https://img.shields.io/badge/plataforma-Windows%2010%2F11%20(x64)-0094D9?style=for-the-badge)
![Tecnologia](https://img.shields.io/badge/.NET-10%20WPF-512BD4?style=for-the-badge)
![Licença](https://img.shields.io/badge/licença-MIT-27ae60?style=for-the-badge)

**Jogo de Perguntas e Respostas — Matemática Ivo Silveira (JPR Desktop)** é um software educacional gratuito e de código aberto desenvolvido para transformar aulas, revisões e gincanas em uma dinâmica interativa estilo programa de auditório.

---

## Baixar e Instalar

1. Acesse a página oficial de **[Releases](https://github.com/chronoambulus/JPR_Desktop/releases/latest)**.
2. Na seção **Assets**, baixe o instalador **`JPR_Desktop_Setup_v1.1.0.exe`**.
3. Execute o arquivo e siga as instruções na tela.

> **Requisitos:** Windows 10 ou 11 (64 bits). O instalador já inclui todas as dependências necessárias (não precisa instalar o .NET separadamente) e **não exige permissão de administrador** — ideal para computadores escolares.

---

## Principais Recursos

* **Múltiplas Botoeiras USB (Raw Input):** reconhecimento individual de múltiplos teclados/botões USB conectados ao mesmo computador, com calibração rápida antes da partida.
* **Equipes Personalizáveis:** configure nomes e cores para cada equipe com ajuste automático de contraste na tela.
* **Dinâmica Justa de Disputa:** contagem regressiva (`3, 2, 1, JÁ!`) com intervalos aleatórios para evitar cliques antecipados.
* **Banco de Questões 100% Offline:** armazenamento local em SQLite, importação prática de baterias de questões via arquivo `.txt`, filtros por tema/pack e gerenciador integrado.
* **Partidas Salvas:** salve o placar e o progresso para continuar a gincana em outra aula.
* **Painel do Apresentador:** ferramentas flutuantes que lembram a posição onde você as deixou na tela:
  * **Temporizador:** tempos pré-definidos ou editáveis com alerta sonoro ao zerar.
  * **Mesa de Som:** botões sonoros personalizáveis (nome, cor e áudio próprio), já acompanhados de efeitos nativos.
* **Trilha Sonora e Efeitos:** músicas de fundo (BGM) em loop e efeitos sonoros personalizáveis para cada momento do jogo, com controle independente de volume.
* **Atualizações Automáticas:** verificação integrada ao GitHub Releases para avisar quando houver novidades.

---

## Tecnologias Utilizadas

* **C# / .NET 10 (WPF)** — interface desktop nativa para Windows
* **SQLite (`Microsoft.Data.Sqlite`)** — banco de dados local para questões, partidas salvas e configurações
* **RawInput.Sharp** — captura individual de dispositivos de entrada USB
* **Extended.Wpf.Toolkit** — seleção avançada de cores
* **Inno Setup** — empacotamento e instalador para Windows

---

## Compilando a partir do Código-Fonte

Para desenvolvedores ou professores que desejam estudar ou adaptar o código:

1. Instale o **.NET 10 SDK** e o **Visual Studio** (com a carga de trabalho *Desenvolvimento para desktop com .NET*).
2. Clone o repositório:
   ```bash
   git clone [https://github.com/chronoambulus/JPR_Desktop.git](https://github.com/chronoambulus/JPR_Desktop.git)
   ```
3. Abra a solução (`JPR_Desktop_solucao.slnx`) no Visual Studio e pressione **F5** para compilar e executar.

---

## Autoria e Projeto Pedagógico

Desenvolvido pelo **Prof. Fausto Henrique Moraes Vieira da Silva** como parte do projeto pedagógico **Matemática Ivo Silveira** (CEM Gov. Ivo Silveira).

* **Site Oficial:** [matematica-ivosilveira.blogspot.com](https://matematica-ivosilveira.blogspot.com)

---

## Licença

Este projeto está licenciado sob a **Licença MIT**. Consulte o arquivo [LICENSE](LICENSE) para mais detalhes.
