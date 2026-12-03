using System.Windows;
using System.Windows.Input;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint
{
    /// <summary>
    /// Janela principal (shell) da aplicação.
    /// Gerencia a navegação entre as 4 telas principais (Home, Quadro Kanban,
    /// Relatório de Sprints e Prévia de Modelos), além da escala global da interface
    /// e atalhos de teclado globais (Ctrl + / Ctrl - / Ctrl 0 / F1).
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ProjectService _projectService;

        public MainWindow()
        {
            InitializeComponent();

            // Sincroniza a barra de título nativa do Windows (DWM) com o modo claro/escuro atual
            ThemeService.ApplyWindowTitleBarTheme(this);

            // Aplica a escala inicial da interface (95%..115%) e escuta futuras alterações
            ApplyUiScale(ThemeService.CurrentScale);
            ThemeService.ScaleChanged += ApplyUiScale;
            Closed += (_, _) => ThemeService.ScaleChanged -= ApplyUiScale;
            _projectService = new ProjectService();

            // Liga eventos de navegação da Tela Inicial (HomeView)
            HomeViewControl.OpenProjectRequested += ShowKanbanBoard;
            HomeViewControl.CreateNewProjectRequested += OnCreateNewProjectRequested;
            HomeViewControl.PreviewTemplateRequested += ShowTemplatePreview;

            // Liga eventos de navegação do Quadro Kanban (KanbanBoardView)
            KanbanBoardViewControl.BackToHomeRequested += ShowHomeView;
            KanbanBoardViewControl.DoneReportRequested += ShowDoneReport;

            // Liga eventos de retorno do Relatório de Sprints (SprintAnalyticsView)
            SprintAnalyticsViewControl.BackToBoardRequested += OnBackToBoardRequested;

            // Liga eventos da Prévia de Modelo (TemplatePreviewView)
            TemplatePreviewViewControl.BackToHomeRequested += ShowHomeView;
            TemplatePreviewViewControl.UseTemplateRequested += templateId => ShowCreateProjectModal(templateId);
        }

        /// <summary>
        /// Exibe o quadro Kanban carregando o projeto informado.
        /// </summary>
        public void ShowKanbanBoard(KanbanProject project)
        {
            HomeViewControl.Visibility = Visibility.Collapsed;
            SprintAnalyticsViewControl.Visibility = Visibility.Collapsed;
            TemplatePreviewViewControl.Visibility = Visibility.Collapsed;
            KanbanBoardViewControl.Visibility = Visibility.Visible;
            KanbanBoardViewControl.LoadProject(project);
        }

        /// <summary>
        /// Retorna para a tela inicial atualizando a lista de projetos recentes.
        /// </summary>
        public void ShowHomeView()
        {
            KanbanBoardViewControl.Visibility = Visibility.Collapsed;
            SprintAnalyticsViewControl.Visibility = Visibility.Collapsed;
            TemplatePreviewViewControl.Visibility = Visibility.Collapsed;
            HomeViewControl.Visibility = Visibility.Visible;
            HomeViewControl.RefreshRecentProjects();
        }

        /// <summary>
        /// Exibe a tela de prévia somente leitura com dados de exemplo do modelo escolhido.
        /// </summary>
        public void ShowTemplatePreview(int templateId)
        {
            HomeViewControl.Visibility = Visibility.Collapsed;
            KanbanBoardViewControl.Visibility = Visibility.Collapsed;
            SprintAnalyticsViewControl.Visibility = Visibility.Collapsed;
            TemplatePreviewViewControl.Visibility = Visibility.Visible;
            TemplatePreviewViewControl.LoadTemplateSample(templateId);
        }

        /// <summary>
        /// Abre a tela de Relatório de Feitos / Analytics para o projeto ativo.
        /// </summary>
        public void ShowDoneReport(KanbanProject? project = null)
        {
            HomeViewControl.Visibility = Visibility.Collapsed;
            KanbanBoardViewControl.Visibility = Visibility.Collapsed;
            TemplatePreviewViewControl.Visibility = Visibility.Collapsed;
            SprintAnalyticsViewControl.Visibility = Visibility.Visible;
            SprintAnalyticsViewControl.LoadData(project);
        }

        /// <summary>
        /// Retorna da tela de Relatório para o quadro Kanban mantendo o estado carregado.
        /// </summary>
        private void OnBackToBoardRequested()
        {
            SprintAnalyticsViewControl.Visibility = Visibility.Collapsed;
            KanbanBoardViewControl.Visibility = Visibility.Visible;
        }

        // Métodos auxiliares utilizados para abrir modais específicos diretamente (ex.: prévia e testes CLI)
        public void ShowModalSample(KanbanProject project)
        {
            ShowKanbanBoard(project);
            KanbanBoardViewControl.OpenSampleModal();
        }

        public void ShowSprintPlanningSample(KanbanProject project)
        {
            ShowKanbanBoard(project);
            KanbanBoardViewControl.OpenSprintPlanningModal();
        }

        public void ShowCreateProjectModal(int? templateId = null)
        {
            ShowHomeView();
            HomeViewControl.OpenCreateProjectModal(templateId);
        }

        public void ShowAllProjectsModal()
        {
            ShowHomeView();
            HomeViewControl.OpenAllProjectsModal();
        }

        public void ShowAboutModal()
        {
            ShowHomeView();
            HomeViewControl.OpenAboutModal();
        }

        /// <summary>
        /// Aplica o fator de escala vetorial via LayoutTransform no container raiz,
        /// garantindo que o WPF recalcule o layout interno sem vazar os limites da janela.
        /// </summary>
        private void ApplyUiScale(double scale)
        {
            if (UiScaleTransform != null)
            {
                UiScaleTransform.ScaleX = scale;
                UiScaleTransform.ScaleY = scale;
            }
        }

        /// <summary>
        /// Intercepta atalhos globais de teclado em qualquer tela:
        /// F1 (Guia de Ajuda), Ctrl+ (aumentar fonte), Ctrl- (diminuir fonte) e Ctrl+0 (restaurar 100%).
        /// </summary>
        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F1)
            {
                try
                {
                    HelpGuideGenerator.OpenInBrowser();
                }
                catch
                {
                    // Ignore shell launch errors
                }
                e.Handled = true;
                return;
            }

            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                if (e.Key == Key.OemPlus || e.Key == Key.Add)
                {
                    ThemeService.IncreaseScale();
                    e.Handled = true;
                }
                else if (e.Key == Key.OemMinus || e.Key == Key.Subtract)
                {
                    ThemeService.DecreaseScale();
                    e.Handled = true;
                }
                else if (e.Key == Key.D0 || e.Key == Key.NumPad0)
                {
                    ThemeService.ResetScale();
                    e.Handled = true;
                }
            }
        }

        private void OnCreateNewProjectRequested()
        {
            // Event notification from HomeView
        }
    }
}
