using System;
using System.Windows;

namespace MeuKanbanSprint.Models
{
    /// <summary>
    /// Modelo de visualização (DTO) de uma tarefa concluída exibida na tabela do Relatório de Feitos.
    /// Inclui propriedades calculadas para exibição condicional da coluna "Sprint" e cores adaptadas ao tema ativo.
    /// </summary>
    public class CompletedTaskItem
    {
        public string Title { get; set; } = string.Empty;
        public string SprintName { get; set; } = string.Empty;

        /// <summary>Define se a coluna "Sprint" deve aparecer (ativa quando o filtro é "Todas as Sprints").</summary>
        public bool ShowSprintColumn { get; set; } = false;
        public Visibility SprintColumnVisibility => ShowSprintColumn ? Visibility.Visible : Visibility.Collapsed;
        public GridLength SprintColumnWidth => ShowSprintColumn ? new GridLength(0.95, GridUnitType.Star) : new GridLength(0);
        public TaskPriority Priority { get; set; } = TaskPriority.Media;
        public string CardColor { get; set; } = "#59B880";
        public string CardForeground { get; set; } = "#1E293B";
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan Duration { get; set; }
        public string StartTimeFormatted { get; set; } = string.Empty;
        public string EndTimeFormatted { get; set; } = string.Empty;
        public string TotalDurationFormatted { get; set; } = string.Empty;

        public string PriorityText => Priority switch
        {
            TaskPriority.Alta => "Prio: Alta",
            TaskPriority.Media => "Prio: Média",
            TaskPriority.Baixa => "Prio: Baixa",
            TaskPriority.Critica => "Prio: Crítica",
            _ => "Prio: Média"
        };

        /// <summary>Cor de fundo do selo de prioridade (monocromática neon nos temas Matrix/Tron).</summary>
        public string PriorityBadgeBg => Services.ThemeService.IsNeonTheme
            ? Services.ThemeService.CurrentTheme.NeonPrioBgHex
            : Priority switch
            {
                TaskPriority.Alta => "#EF4444",
                TaskPriority.Media => "#EAB308",
                TaskPriority.Baixa => "#10B981",
                TaskPriority.Critica => "#8B5CF6",
                _ => "#EAB308"
            };

        /// <summary>Cor do texto do selo de prioridade (adaptada ao contraste de cada tema).</summary>
        public string PriorityBadgeFg => Services.ThemeService.IsNeonTheme
            ? Services.ThemeService.CurrentTheme.NeonAccentHex
            : Priority switch
            {
                TaskPriority.Alta => "#FFFFFF",
                TaskPriority.Media => "#1F2937",
                TaskPriority.Baixa => "#FFFFFF",
                TaskPriority.Critica => "#FFFFFF",
                _ => "#1F2937"
            };

        public bool HasPriorityBadge => !string.IsNullOrEmpty(PriorityText);
    }

    /// <summary>
    /// Indicadores consolidados (KPIs) calculados pelo <see cref="Services.AnalyticsService"/>
    /// para a sprint selecionada ou para o projeto inteiro.
    /// </summary>
    public class SprintAnalyticsSummary
    {
        public int TotalCompleted { get; set; } = 0;
        public int TotalSprintTasks { get; set; } = 0;
        public int DeliveryRatePercent { get; set; } = 0;
        public double AverageDaysPerTask { get; set; } = 0;
        public string AverageTimeDisplay { get; set; } = "—";

        public int AltaCount { get; set; } = 0;
        public int MediaCount { get; set; } = 0;
        public int BaixaCount { get; set; } = 0;
        public int CriticaCount { get; set; } = 0;
    }
}
