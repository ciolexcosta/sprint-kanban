# Meu Kanban Sprint

Aplicativo desktop em **C# / WPF (.NET 9.0)** que une a clareza visual do **Kanban** com a disciplina e a mensuração de entregas das **Sprints** — 100% local, leve, sem dependência de nuvem e com relatórios executivos prontos para PDF.

---

## Principais Recursos

- **4 Modelos Kanban prontos (com prévia e migração sem perda):**
  1. **Modelo 1 — Foco Individual Direto** (`4 colunas • WIP: 1`)
  2. **Modelo 2 — Individual com Validação** (`5 colunas • Em Revisão • WIP: 1`)
  3. **Modelo 3 — Geral / Multitarefa** (`5 colunas • WIP: 3`)
  4. **Modelo 4 — Desenvolvimento / Tech (Scrumban)** (`Backlog • Sprint Atual • Em Andamento • Revisão / QA • Concluído`)
  - Alterne entre modelos a qualquer momento preservando todas as tarefas, anotações e sprints.
- **Ciclo de Vida Estrito de Sprints:** apenas uma sprint ativa por vez, com calendários `pt-BR`, edição de escopo (`+` / `−`) e encerramento formal devolvendo pendências à reserva.
- **Drag-and-Drop completo + Controle de WIP:** arraste cartões entre colunas, reordene dentro da mesma coluna, receba alertas de limite WIP e marque impedimentos (*Tarefa Bloqueada*) com explicação contextual.
- **Anotações vivas & Registro real de tempo:** clique em qualquer cartão a qualquer momento para editar conteúdo, anotações, prioridade, datas e horários.
- **Relatório de Feitos & Exportação Profissional:**
  - KPIs reais (total concluído, taxa de entrega, tempo médio e entregas por prioridade), filtro por sprint ou consolidado de todas as sprints.
  - Exportação para **Relatório Executivo em HTML5** (tema corporativo fixo, pronto para impressão/PDF A4 com todas as anotações de cada tarefa) e **CSV** (UTF-8 com BOM para Excel).
- **Sistema Modular de 6 Temas + Escala de Fonte Segura:**
  - Temas: **Claro**, **Modo Escuro**, **Matrix (Unix)**, **Tron Azul**, **Tron Laranja** e **Tron Branco** (com barra de título nativa DWM no Windows).
  - Controle de escala (`A-` / `A+` e atalhos `Ctrl +`, `Ctrl -`, `Ctrl 0`) entre `95%` e `115%` sem vazamento de layout.
- **Guia Rápido Interativo em HTML (`? Ajuda` / `F1`):** manual ilustrado com prints reais embutidos e 100% offline.
- **Persistência 100% Local:** projetos salvos em arquivos JSON `.kanban` escolhidos pelo usuário, com histórico de até 50 projetos recentes (paginação, busca e visualização em grade/lista).

---

## Requisitos

- Windows 10 ou Windows 11
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (para compilar a partir do código-fonte)

---

## Como Compilar e Executar

```powershell
# Restaurar e executar em modo Debug
dotnet run

# Compilar versão Release
dotnet build -c Release

# Publicar executável Release na pasta Alpha
dotnet publish -c Release -o Alpha
```

---

## Estrutura do Projeto

```text
MeuKanbanSprint/
├── Assets/Help/         # Prints reais embutidos no Guia Rápido HTML
├── Models/              # Entidades (KanbanProject, KanbanTemplate, Sprint, CompletedTaskItem, RecentProject)
├── Services/            # Regras de negócio, persistência, temas, analytics, relatório HTML e guia de ajuda
├── Themes/              # Dicionários XAML modulares (Light, Dark, Matrix, TronBlue, TronOrange, TronWhite)
├── ViewModels/          # Base MVVM e comandos
├── Views/               # Telas WPF (HomeView, KanbanBoardView, SprintAnalyticsView, TemplatePreviewView, ModernDialog)
├── App.xaml(.cs)        # Estilos globais, cultura pt-BR e inicialização
└── MainWindow.xaml(.cs) # Shell principal, navegação, escala vetorial e atalhos globais
```

---

## Autor & Licença

- **Autor:** Ciolex Costa — [GitHub](https://github.com/ciolexcosta) | [LinkedIn](https://www.linkedin.com/in/ciolex-costa/)
- **Licença:** [Creative Commons CC0 1.0 Universal](LICENSE) (Domínio Público)
