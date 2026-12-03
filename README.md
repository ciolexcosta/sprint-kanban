# 📋 Meu Kanban Sprint

Sistema desktop leve, rápido e **100% local** em **C# / WPF (.NET 9.0)** para gerenciamento ágil pessoal e de pequenas equipes. O projeto une a visualização contínua e o controle de tarefas simultâneas (**WIP — Work in Progress**) do **Kanban** com ciclos de entrega organizados e mensuráveis (**Sprints**) do **Scrum**.

[![License: CC0-1.0](https://img.shields.io/badge/License-CC0_1.0-lightgrey.svg)](https://creativecommons.org/publicdomain/zero/1.0/)
![.NET 9.0](https://img.shields.io/badge/.NET-9.0-512BD4)
![WPF Windows](https://img.shields.io/badge/UI-WPF%20%7C%20Windows-0078D6)

---

## ✨ Principais Funcionalidades

* **4 Modelos (Templates) Prontos + Migração sem Perda:** Escolha o fluxo ideal ao criar um projeto (com tela de prévia interativa) e troque de modelo a qualquer momento sem perder nenhuma tarefa, anotação ou sprint.
* **Controle Estrito de Limite WIP:** Bloqueio automático com alerta visual ao tentar mover mais cartões do que o limite configurado nas colunas ativas, evitando sobrecarga e troca constante de contexto.
* **Ciclo de Vida Real de Sprints:** Apenas uma sprint ativa por vez, com calendários interativos (`pt-BR`), seleção rápida de tarefas da reserva (`+` / `−`) e encerramento formal devolvendo pendências não concluídas para a reserva.
* **Drag-and-Drop Fluido & Anotações Vivas:** Arraste cartões entre colunas ou reordene dentro da mesma coluna. Clique em qualquer cartão a qualquer momento para adicionar ou editar anotações, prioridades, datas e horários.
* **Rastreamento Automático de Tempo:** Registro automático de data/hora de início ao entrar em execução e de término ao concluir, com cálculo do tempo total e opção de ajuste manual.
* **Indicador de Bloqueios e Prioridades:** Classificação visual por prioridade (*Baixa, Média, Alta, Crítica*) e sinalização destacada de impedimentos externos (*Tarefa Bloqueada*), com dica contextual (`ⓘ`).
* **Relatório de Feitos + Exportação HTML/PDF e CSV:** Painel analítico por sprint ou consolidado de todas as sprints com KPIs reais, gráfico por prioridade e exportação para **Relatório Executivo em HTML5** (visual corporativo neutro pronto para impressão/PDF A4 com todas as anotações de cada tarefa) e planilha **CSV** (UTF-8 com BOM para Excel).
* **Sistema Modular de 6 Temas + Escala Segura de Fonte:**
  * Temas: **☀️ Claro**, **🌙 Modo Escuro**, **Matrix (Unix)**, **Tron Azul**, **Tron Laranja** e **Tron Branco** (com integração à barra de título nativa do Windows).
  * Ajuste de fonte (`A-` / `A+` e atalhos globais `Ctrl +`, `Ctrl -`, `Ctrl 0`) entre `95%` e `115%` sem vazamento de layout.
* **Guia Rápido Interativo em HTML (`? Ajuda` / `F1`):** Manual ilustrado com prints reais embutidos no aplicativo, funcionando 100% offline.
* **Persistência Local Simples:** Projetos salvos em arquivos `.kanban` (JSON) no seu computador, com histórico de até 50 projetos recentes (paginação, busca em tempo real e visão em grade ou lista).

---

## 🗂️ Modelos de Fluxo Disponíveis

Ao iniciar um novo quadro (ou ao alternar o modelo no topo do quadro), você pode escolher um dos 4 templates pré-configurados:

| Modelo | Colunas do Fluxo | Limite WIP | Perfil Ideal |
| :--- | :--- | :--- | :--- |
| **Modelo 1: Foco Individual Direto** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Feito` | **1** em *Fazendo* | Uso pessoal, estudos e execução solo com foco total em 1 tarefa por vez. |
| **Modelo 2: Individual com Validação** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Em Revisão` → `Feito` | **1** em *Fazendo*<br>**1** em *Em Revisão* | Freelancers e profissionais que aguardam revisão ou aprovação de clientes/gestores. |
| **Modelo 3: Geral / Multitarefa** | `Ideias / Reserva` → `A Fazer (Sprint)` → `Fazendo` → `Em Revisão` → `Feito` | **3** em *Fazendo*<br>**2** em *Em Revisão* | Pequenas equipes administrativas, marketing ou operações com entregas paralelas. |
| **Modelo 4: Desenvolvimento / Tech** | `Backlog` → `Sprint Atual (A Fazer)` → `Em Andamento` → `Revisão / QA` → `Concluído` | **3** em *Em Andamento*<br>**2** em *Revisão / QA* | Times de software e produto digital (Scrumban) com etapa dedicada de testes/QA. |

---

## 🖥️ Telas do Sistema

1. **Tela Inicial (Hub):** Acesso rápido a projetos recentes paginados (com modal *Ver todos*, busca e alternância Grade/Lista), seletor de **Tema**, controle de fonte **`A- / A+`**, modal **Sobre**, botão **`? Ajuda`** e prévia visual dos 4 modelos.
2. **Quadro Kanban (Board):** Área principal com suporte a *Drag-and-Drop* (com linha indicadora de inserção), contadores de WIP, troca instantânea de modelo, salvamento rápido e indicador da sprint ativa.
3. **Modal de Detalhes da Tarefa:** Edição completa a qualquer momento de título, descrição/anotações, coluna, prioridade, sprint, bloqueio e registro de tempo com calendários.
4. **Gerenciar / Planejar Sprint:** Interface dividida lado a lado para alocar tarefas de *Ideias / Reserva* na sprint ativa, ajustar datas ou encerrar formalmente o ciclo atual antes de iniciar o próximo.
5. **Relatório de Feitos (Analytics):** Dashboard de produtividade por sprint ou consolidado do projeto, com exportação em **HTML executivo (PDF A4)** e **CSV**.

---

## 🛠️ Tecnologias e Arquitetura

* **Plataforma:** C# 13 / .NET 9.0 (`net9.0-windows`) com **WPF (Windows Presentation Foundation)**.
* **Organização em Camadas:**
  ```text
  MeuKanbanSprint/
  ├── Assets/Help/         # Prints reais embutidos (EmbeddedResource) no Guia Rápido HTML
  ├── Models/              # Modelos de domínio (KanbanProject, KanbanTemplate, Sprint, CompletedTaskItem, RecentProject)
  ├── Services/            # Regras de negócio, persistência .kanban, motor de temas, analytics e geradores HTML
  ├── Themes/              # Dicionários ResourceDictionary modulares (Light, Dark, Matrix, TronBlue, TronOrange, TronWhite)
  ├── ViewModels/          # Infraestrutura MVVM (ViewModelBase, RelayCommand, HomeViewModel)
  ├── Views/               # Telas e diálogos customizados WPF (HomeView, KanbanBoardView, SprintAnalyticsView, ModernDialog...)
  ├── App.xaml(.cs)        # Estilos globais dinâmicos, cultura pt-BR e inicialização
  ├── MainWindow.xaml(.cs) # Shell principal, navegação entre telas, escala vetorial e atalhos globais
  └── MeuKanbanSprint.sln  # Solução para Visual Studio e JetBrains Rider
  ```

---

## ⌨️ Atalhos Úteis

| Atalho | Ação |
| :--- | :--- |
| `F1` | Abre o **Guia Rápido & Ajuda** interativo no navegador |
| `Ctrl` + `+` | Aumenta o tamanho da fonte / escala da interface (até `115%`) |
| `Ctrl` + `-` | Diminui o tamanho da fonte / escala da interface (até `95%`) |
| `Ctrl` + `0` | Restaura a escala padrão (`100%`) |

---

## 🚀 Como Executar

### Opção 1 — Visual Studio ou JetBrains Rider
1. Clone este repositório:
   ```bash
   git clone https://github.com/ciolexcosta/sprint-kanban.git
   ```
2. Abra o arquivo **`MeuKanbanSprint.sln`** no **Visual Studio 2022+** ou **JetBrains Rider** (com o SDK do .NET 9.0 instalado).
3. Pressione `F5` para compilar e executar.

### Opção 2 — Linha de Comando (.NET CLI)
```bash
git clone https://github.com/ciolexcosta/sprint-kanban.git
cd sprint-kanban
dotnet run
```

---

## 👤 Autor

* **Ciolex Costa** — [GitHub](https://github.com/ciolexcosta) • [LinkedIn](https://www.linkedin.com/in/ciolex-costa/)

---

## 📄 Licença

Este projeto é dedicado ao **Domínio Público** sob a licença [![License: CC0-1.0](https://img.shields.io/badge/License-CC0_1.0-lightgrey.svg)](https://creativecommons.org/publicdomain/zero/1.0/) ([Creative Commons CC0 1.0 Universal](LICENSE)).  
Você pode copiar, modificar, distribuir e usar o código livremente, inclusive para fins comerciais, sem precisar pedir permissão.
