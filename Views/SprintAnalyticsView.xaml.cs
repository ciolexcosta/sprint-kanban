using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint.Views
{
    /// <summary>
    /// Tela de Relatório de Feitos (Analytics da Sprint).
    /// Exibe KPIs reais (total concluído, taxa de entrega e tempo médio), tabela de entregas
    /// com coluna "Sprint" dinâmica no modo consolidado, gráfico de barras por prioridade
    /// e exportação para Relatório Executivo HTML (pronto para PDF) ou CSV.
    /// </summary>
    public partial class SprintAnalyticsView : UserControl
    {
        private readonly AnalyticsService _analyticsService = new();
        private KanbanProject? _currentProject;
        private List<CompletedTaskItem> _tasks = new();
        private SprintAnalyticsSummary _currentSummary = new();
        private bool _isPopulatingSprints = false;

        public event Action? BackToBoardRequested;

        public SprintAnalyticsView()
        {
            InitializeComponent();
        }

        public void LoadData(KanbanProject? project = null)
        {
            _currentProject = project;

            if (TxtReportProjectName != null)
            {
                TxtReportProjectName.Text = project != null
                    ? $"{project.Name} • {project.TemplateName}"
                    : string.Empty;
            }

            PopulateSprintSelector(project);
            RefreshReportForSelectedSprint();
        }

        public void SelectAllSprints()
        {
            if (CmbSprintSelector.Items.Count > 0)
            {
                CmbSprintSelector.SelectedIndex = CmbSprintSelector.Items.Count - 1;
            }
        }

        private void PopulateSprintSelector(KanbanProject? project)
        {
            _isPopulatingSprints = true;
            CmbSprintSelector.Items.Clear();

            if (project != null && project.Sprints.Count > 0)
            {
                var activeSprint = project.Sprints.FirstOrDefault(s => s.Id == project.CurrentSprintId && s.IsActive && !s.IsCompleted)
                                   ?? project.Sprints.LastOrDefault(s => s.IsActive && !s.IsCompleted);

                ComboBoxItem? selectedItem = null;

                // Newest sprints first
                foreach (var sprint in project.Sprints.Reverse())
                {
                    bool isActive = activeSprint != null && sprint.Id == activeSprint.Id;
                    string label = isActive
                        ? $"Sprint Atual ({sprint.Name}): {sprint.StartDate:dd/MM} a {sprint.EndDate:dd/MM}"
                        : $"{sprint.Name} (Encerrada): {sprint.StartDate:dd/MM} a {sprint.EndDate:dd/MM}";

                    var item = new ComboBoxItem { Content = label, Tag = sprint.Id };
                    CmbSprintSelector.Items.Add(item);

                    if (isActive && selectedItem == null)
                    {
                        selectedItem = item;
                    }
                }

                // Option to view all sprints combined
                CmbSprintSelector.Items.Add(new ComboBoxItem { Content = "Todas as Sprints do Projeto", Tag = string.Empty });

                CmbSprintSelector.SelectedItem = selectedItem ?? CmbSprintSelector.Items[0];
            }
            else
            {
                CmbSprintSelector.Items.Add(new ComboBoxItem { Content = "Todas as Sprints do Projeto", Tag = string.Empty });
                CmbSprintSelector.SelectedIndex = 0;
            }

            _isPopulatingSprints = false;
        }

        private void CmbSprintSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isPopulatingSprints) return;
            RefreshReportForSelectedSprint();
        }

        /// <summary>
        /// Recalcula a tabela de tarefas concluídas, KPIs e larguras proporcionais das barras
        /// conforme a sprint selecionada (ou consolidado "Todas as Sprints do Projeto").
        /// </summary>
        private void RefreshReportForSelectedSprint()
        {
            string? selectedSprintId = null;
            if (CmbSprintSelector.SelectedItem is ComboBoxItem item && item.Tag is string tag && !string.IsNullOrEmpty(tag))
            {
                selectedSprintId = tag;
            }

            bool isAllSprints = string.IsNullOrEmpty(selectedSprintId);
            ColHeaderSprint.Width = isAllSprints ? new GridLength(0.95, GridUnitType.Star) : new GridLength(0);
            TxtHeaderSprint.Visibility = isAllSprints ? Visibility.Visible : Visibility.Collapsed;

            _tasks = _analyticsService.GetCompletedTasks(_currentProject, selectedSprintId);
            ItemsCompletedTasks.ItemsSource = null;
            ItemsCompletedTasks.ItemsSource = _tasks;

            bool hasTasks = _tasks.Count > 0;
            GridCompletedTableHeaders.Visibility = hasTasks ? Visibility.Visible : Visibility.Collapsed;
            ItemsCompletedTasks.Visibility = hasTasks ? Visibility.Visible : Visibility.Collapsed;
            BorderEmptyCompletedTasks.Visibility = hasTasks ? Visibility.Collapsed : Visibility.Visible;

            _currentSummary = _analyticsService.CalculateSummary(_currentProject, _tasks, selectedSprintId);

            string taskWord = _currentSummary.TotalCompleted == 1 ? "tarefa" : "tarefas";
            TxtKpiTotalCompleted.Text = $"Total Concluído: {_currentSummary.TotalCompleted} {taskWord}";
            TxtKpiDeliveryRate.Text = $"Taxa de Entrega da Sprint: {_currentSummary.DeliveryRatePercent}%";
            TxtKpiAverageTime.Text = $"Tempo Médio por Tarefa: {_currentSummary.AverageTimeDisplay}";

            TxtCountAlta.Text = _currentSummary.AltaCount.ToString();
            TxtCountMedia.Text = _currentSummary.MediaCount.ToString();
            TxtCountBaixa.Text = _currentSummary.BaixaCount.ToString();
            TxtCountCritica.Text = _currentSummary.CriticaCount.ToString();

            // Set responsive bar widths based on real counts (reset to 0 when count is 0)
            double maxWidth = 200.0;
            int maxCount = Math.Max(
                _currentSummary.AltaCount,
                Math.Max(_currentSummary.MediaCount, Math.Max(_currentSummary.BaixaCount, _currentSummary.CriticaCount))
            );

            if (maxCount > 0)
            {
                BarAlta.Width = _currentSummary.AltaCount > 0 ? Math.Max(14, (_currentSummary.AltaCount / (double)maxCount) * maxWidth) : 0;
                BarMedia.Width = _currentSummary.MediaCount > 0 ? Math.Max(14, (_currentSummary.MediaCount / (double)maxCount) * maxWidth) : 0;
                BarBaixa.Width = _currentSummary.BaixaCount > 0 ? Math.Max(14, (_currentSummary.BaixaCount / (double)maxCount) * maxWidth) : 0;
                BarCritica.Width = _currentSummary.CriticaCount > 0 ? Math.Max(14, (_currentSummary.CriticaCount / (double)maxCount) * maxWidth) : 0;
            }
            else
            {
                BarAlta.Width = 0;
                BarMedia.Width = 0;
                BarBaixa.Width = 0;
                BarCritica.Width = 0;
            }
        }

        private void BtnBackToBoard_Click(object sender, RoutedEventArgs e)
        {
            BackToBoardRequested?.Invoke();
        }

        /// <summary>
        /// Exporta o relatório completo em HTML5 profissional (com anotações e todos os campos)
        /// e oferece abertura imediata no navegador padrão.
        /// </summary>
        private void BtnExportReport_Click(object sender, RoutedEventArgs e)
        {
            if (_currentProject == null)
            {
                ModernDialog.ShowInfo(
                    "Nenhum Projeto Carregado",
                    "Abra um projeto para gerar o relatório HTML completo.");
                return;
            }

            string? selectedSprintId = GetSelectedSprintId();
            int totalTasksInProject = _currentProject.Columns.SelectMany(c => c.Tasks).Count();
            if (_tasks.Count == 0 && totalTasksInProject == 0)
            {
                ModernDialog.ShowInfo(
                    "Relatório Vazio",
                    "Não há tarefas registradas neste projeto para exportar.");
                return;
            }

            string projectSlug = string.IsNullOrWhiteSpace(_currentProject.Name)
                ? "Sprint"
                : SanitizeFileName(_currentProject.Name);

            var dialog = new SaveFileDialog
            {
                Title = "Exportar Relatório Completo em HTML",
                Filter = "Relatório HTML (*.html)|*.html|Arquivo CSV (*.csv)|*.csv|Todos os Arquivos (*.*)|*.*",
                DefaultExt = ".html",
                FileName = $"Relatorio_{projectSlug}_{DateTime.Now:yyyyMMdd}.html"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    if (Path.GetExtension(dialog.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                    {
                        _analyticsService.ExportReportToCsv(dialog.FileName, _tasks, _currentSummary);
                        ModernDialog.ShowSuccess(
                            "Exportação Concluída",
                            $"Relatório CSV exportado com sucesso!\n\nArquivo salvo em:\n{dialog.FileName}");
                    }
                    else
                    {
                        HtmlReportGenerator.ExportToHtml(dialog.FileName, _currentProject, selectedSprintId, _currentSummary);
                        bool openNow = ModernDialog.ConfirmSuccess(
                            "Relatório HTML Gerado",
                            $"Relatório completo exportado com sucesso!\n\nArquivo salvo em:\n{dialog.FileName}\n\nDeseja abrir o relatório no navegador agora?",
                            "Abrir no Navegador",
                            "Fechar");

                        if (openNow)
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = dialog.FileName,
                                UseShellExecute = true
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModernDialog.ShowError(
                        "Erro na Exportação",
                        $"Não foi possível exportar o arquivo:\n{ex.Message}");
                }
            }
        }

        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (_tasks.Count == 0)
            {
                ModernDialog.ShowInfo(
                    "Relatório Vazio",
                    "Não há tarefas concluídas na sprint selecionada para exportar em CSV.");
                return;
            }

            string projectSlug = string.IsNullOrWhiteSpace(_currentProject?.Name)
                ? "Sprint"
                : SanitizeFileName(_currentProject.Name);

            var dialog = new SaveFileDialog
            {
                Title = "Exportar Relatório da Sprint (CSV)",
                Filter = "Arquivo CSV (*.csv)|*.csv|Todos os Arquivos (*.*)|*.*",
                DefaultExt = ".csv",
                FileName = $"Relatorio_{projectSlug}_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _analyticsService.ExportReportToCsv(dialog.FileName, _tasks, _currentSummary);
                    ModernDialog.ShowSuccess(
                        "Exportação Concluída",
                        $"Relatório CSV exportado com sucesso!\n\nArquivo salvo em:\n{dialog.FileName}");
                }
                catch (Exception ex)
                {
                    ModernDialog.ShowError(
                        "Erro na Exportação",
                        $"Não foi possível exportar o arquivo:\n{ex.Message}");
                }
            }
        }

        private string? GetSelectedSprintId()
        {
            if (CmbSprintSelector.SelectedItem is ComboBoxItem item && item.Tag is string tag && !string.IsNullOrEmpty(tag))
            {
                return tag;
            }
            return null;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name.Trim().Replace(' ', '_');
        }
    }
}
