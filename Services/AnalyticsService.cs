using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using MeuKanbanSprint.Models;

namespace MeuKanbanSprint.Services
{
    /// <summary>
    /// Serviço de métricas e consolidação do Relatório de Feitos.
    /// Filtra tarefas concluídas por sprint (ou todas as sprints), calcula KPIs reais
    /// (total concluído, taxa de entrega, tempo médio e distribuição por prioridade) e exporta para CSV (UTF-8 com BOM).
    /// </summary>
    public class AnalyticsService
    {
        /// <summary>
        /// Retorna a lista de tarefas presentes na última coluna (Feito/Concluído) filtradas pela sprint informada.
        /// Quando <paramref name="sprintId"/> é nulo/vazio, retorna entregas de todas as sprints e ativa a coluna "Sprint".
        /// </summary>
        public List<CompletedTaskItem> GetCompletedTasks(KanbanProject? project, string? sprintId = null)
        {
            if (project == null || project.Columns.Count == 0)
            {
                return new List<CompletedTaskItem>();
            }

            var doneColumn = project.Columns.LastOrDefault();
            if (doneColumn == null)
            {
                return new List<CompletedTaskItem>();
            }

            string activeSprintId = GetActiveSprintId(project);
            bool showSprintColumn = string.IsNullOrEmpty(sprintId);

            var matchingTasks = doneColumn.Tasks
                .Where(t => MatchesSprint(t, sprintId, activeSprintId))
                .OrderByDescending(t => t.EndTime ?? t.CreatedAt)
                .ToList();

            var result = new List<CompletedTaskItem>();
            foreach (var task in matchingTasks)
            {
                DateTime start = task.StartTime ?? task.CreatedAt;
                DateTime end = task.EndTime ?? DateTime.Now;
                if (end < start)
                {
                    end = start;
                }

                TimeSpan duration = end - start;
                bool isNeon = ThemeService.IsNeonTheme;
                var theme = ThemeService.CurrentTheme;
                string cardColor = isNeon
                    ? theme.NeonCardBgHex
                    : (string.IsNullOrWhiteSpace(task.CardColor) ? "#59B880" : task.CardColor);
                string cardFg = isNeon ? theme.NeonAccentHex : GetContrastHex(cardColor);
                string sprintName = ResolveSprintName(project, task.SprintId, activeSprintId);

                result.Add(new CompletedTaskItem
                {
                    Title = task.Title,
                    SprintName = sprintName,
                    ShowSprintColumn = showSprintColumn,
                    Priority = task.Priority,
                    CardColor = cardColor,
                    CardForeground = cardFg,
                    StartTime = start,
                    EndTime = end,
                    Duration = duration,
                    StartTimeFormatted = $"{start:dd/MM HH:mm}",
                    EndTimeFormatted = $"{end:dd/MM HH:mm}",
                    TotalDurationFormatted = FormatDuration(duration)
                });
            }

            return result;
        }

        private static string ResolveSprintName(KanbanProject project, string? taskSprintId, string activeSprintId)
        {
            if (!string.IsNullOrEmpty(taskSprintId))
            {
                var found = project.Sprints.FirstOrDefault(s => s.Id == taskSprintId);
                if (found != null) return found.Name;
            }

            if (!string.IsNullOrEmpty(activeSprintId))
            {
                var active = project.Sprints.FirstOrDefault(s => s.Id == activeSprintId);
                if (active != null) return active.Name;
            }

            return project.Sprints.FirstOrDefault()?.Name ?? "—";
        }

        /// <summary>
        /// Calcula os KPIs executivos do relatório: total concluído, total no escopo da sprint
        /// (todas as colunas após Reserva/Backlog), taxa de entrega percentual, tempo médio e contagens por prioridade.
        /// </summary>
        public SprintAnalyticsSummary CalculateSummary(KanbanProject? project, List<CompletedTaskItem> completedTasks, string? sprintId = null)
        {
            int completedCount = completedTasks.Count;
            int totalSprintTasks = completedCount;

            if (project != null && project.Columns.Count > 1)
            {
                string activeSprintId = GetActiveSprintId(project);
                // Sprint scope = all columns after Backlog/Ideias (index 1 .. last)
                totalSprintTasks = project.Columns
                    .Skip(1)
                    .SelectMany(c => c.Tasks)
                    .Count(t => MatchesSprint(t, sprintId, activeSprintId));

                if (totalSprintTasks < completedCount)
                {
                    totalSprintTasks = completedCount;
                }
            }

            int deliveryRate = totalSprintTasks > 0
                ? (int)Math.Round(completedCount * 100.0 / totalSprintTasks)
                : 0;

            double avgDays = 0;
            string avgDisplay = "—";
            if (completedCount > 0)
            {
                double avgSeconds = completedTasks.Average(t => t.Duration.TotalSeconds);
                TimeSpan avgSpan = TimeSpan.FromSeconds(avgSeconds);
                avgDays = avgSpan.TotalDays;
                avgDisplay = FormatAverageTime(avgSpan);
            }

            return new SprintAnalyticsSummary
            {
                TotalCompleted = completedCount,
                TotalSprintTasks = totalSprintTasks,
                DeliveryRatePercent = deliveryRate,
                AverageDaysPerTask = avgDays,
                AverageTimeDisplay = avgDisplay,
                AltaCount = completedTasks.Count(t => t.Priority == TaskPriority.Alta),
                MediaCount = completedTasks.Count(t => t.Priority == TaskPriority.Media),
                BaixaCount = completedTasks.Count(t => t.Priority == TaskPriority.Baixa),
                CriticaCount = completedTasks.Count(t => t.Priority == TaskPriority.Critica)
            };
        }

        /// <summary>
        /// Exporta a tabela resumida de tarefas concluídas e os KPIs para CSV separado por ponto e vírgula
        /// em UTF-8 com BOM (compatível direto com Microsoft Excel em português).
        /// </summary>
        public void ExportReportToCsv(string filePath, List<CompletedTaskItem> tasks, SprintAnalyticsSummary? summary = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Tarefa Concluída;Sprint;Prioridade;Início;Término;Tempo Total");

            foreach (var task in tasks)
            {
                string safeTitle = task.Title.Replace("\"", "\"\"");
                string safeSprint = task.SprintName.Replace("\"", "\"\"");
                sb.AppendLine($"\"{safeTitle}\";\"{safeSprint}\";\"{task.PriorityText}\";\"{task.StartTimeFormatted}\";\"{task.EndTimeFormatted}\";\"{task.TotalDurationFormatted}\"");
            }

            if (summary != null)
            {
                sb.AppendLine();
                sb.AppendLine($"\"Total Concluído\";\"{summary.TotalCompleted}\"");
                sb.AppendLine($"\"Taxa de Entrega da Sprint\";\"{summary.DeliveryRatePercent}%\"");
                sb.AppendLine($"\"Tempo Médio por Tarefa\";\"{summary.AverageTimeDisplay}\"");
            }

            // UTF-8 with BOM so Excel renders accents cleanly
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        private static string GetActiveSprintId(KanbanProject project)
        {
            if (!string.IsNullOrEmpty(project.CurrentSprintId))
                return project.CurrentSprintId;

            return project.Sprints.FirstOrDefault(s => s.IsActive)?.Id
                   ?? project.Sprints.LastOrDefault()?.Id
                   ?? string.Empty;
        }

        private static bool MatchesSprint(KanbanTask task, string? sprintId, string activeSprintId)
        {
            if (string.IsNullOrEmpty(sprintId))
            {
                return true; // "Todas as Sprints"
            }

            if (string.IsNullOrEmpty(task.SprintId))
            {
                return sprintId == activeSprintId;
            }

            return task.SprintId == sprintId;
        }

        private static string FormatDuration(TimeSpan span)
        {
            if (span.TotalMinutes < 1) return "< 1m";
            if (span.TotalDays >= 1)
            {
                if (span.Minutes > 0)
                    return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
                if (span.Hours > 0)
                    return $"{(int)span.TotalDays}d {span.Hours}h";
                return $"{(int)span.TotalDays}d";
            }
            if (span.TotalHours >= 1)
            {
                return span.Minutes > 0
                    ? $"{span.Hours}h {span.Minutes}m"
                    : $"{span.Hours}h";
            }
            return $"{span.Minutes}m";
        }

        private static string FormatAverageTime(TimeSpan avgSpan)
        {
            var ptBr = new CultureInfo("pt-BR");
            if (avgSpan.TotalDays >= 1.0)
            {
                return $"{avgSpan.TotalDays.ToString("F1", ptBr)} dias";
            }
            if (avgSpan.TotalHours >= 1.0)
            {
                return avgSpan.Minutes > 0
                    ? $"{(int)avgSpan.TotalHours}h {avgSpan.Minutes:D2}m"
                    : $"{(int)avgSpan.TotalHours}h";
            }
            if (avgSpan.TotalMinutes >= 1.0)
            {
                return $"{(int)Math.Round(avgSpan.TotalMinutes)} min";
            }
            return "< 1 min";
        }

        private static string GetContrastHex(string hexColor)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hexColor);
                double luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
                return luminance > 0.55 ? "#1E293B" : "#FFFFFF";
            }
            catch
            {
                return "#1E293B";
            }
        }
    }
}
