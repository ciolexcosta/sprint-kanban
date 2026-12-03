using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using MeuKanbanSprint.Models;

namespace MeuKanbanSprint.Services
{
    /// <summary>
    /// Gerador de Relatório Executivo completo em HTML5 autossuficiente (arquivo único offline).
    /// Mantém sempre uma paleta corporativa neutra e sóbria — independente do tema ativo no app —
    /// com regras otimizadas de impressão A4 (<c>@media print</c>), indicadores KPI, gráficos por prioridade,
    /// resumo por sprint/coluna, tabela consolidada e fichas individuais com todas as anotações de cada tarefa.
    /// </summary>
    public static class HtmlReportGenerator
    {
        private static readonly CultureInfo PtBr = new("pt-BR");

        /// <summary>Gera o documento HTML completo e grava no caminho especificado em UTF-8 com BOM.</summary>
        public static void ExportToHtml(
            string filePath,
            KanbanProject project,
            string? selectedSprintId,
            SprintAnalyticsSummary summary)
        {
            string html = GenerateHtml(project, selectedSprintId, summary);
            File.WriteAllText(filePath, html, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        /// <summary>
        /// Monta o HTML completo do relatório executivo para uma sprint específica ou consolidado do projeto.
        /// Todos os textos fornecidos pelo usuário passam por <see cref="WebUtility.HtmlEncode"/> para segurança.
        /// </summary>
        public static string GenerateHtml(
            KanbanProject project,
            string? selectedSprintId,
            SprintAnalyticsSummary summary)
        {
            string activeSprintId = ResolveActiveSprintId(project);
            bool isAllSprints = string.IsNullOrEmpty(selectedSprintId);
            Sprint? selectedSprint = isAllSprints
                ? null
                : project.Sprints.FirstOrDefault(s => s.Id == selectedSprintId);

            var doneColumn = project.Columns.LastOrDefault();
            var completedTasks = (doneColumn?.Tasks ?? Enumerable.Empty<KanbanTask>())
                .Where(t => MatchesSprint(t, selectedSprintId, activeSprintId))
                .OrderByDescending(t => t.EndTime ?? t.CreatedAt)
                .ToList();

            // Active / pending tasks in the sprint scope (columns after Backlog up to before Done)
            var inProgressEntries = new List<(KanbanTask Task, string ColumnTitle)>();
            if (project.Columns.Count > 1)
            {
                for (int i = 1; i < project.Columns.Count - 1; i++)
                {
                    var col = project.Columns[i];
                    foreach (var task in col.Tasks.Where(t => MatchesSprint(t, selectedSprintId, activeSprintId)))
                    {
                        inProgressEntries.Add((task, col.Title));
                    }
                }
            }

            // Backlog tasks (only included when viewing all sprints or if specifically assigned to the sprint)
            var backlogColumn = project.Columns.FirstOrDefault();
            var backlogTasks = (backlogColumn != null && project.Columns.Count > 1)
                ? backlogColumn.Tasks
                    .Where(t => isAllSprints || (!string.IsNullOrEmpty(t.SprintId) && t.SprintId == selectedSprintId))
                    .ToList()
                : new List<KanbanTask>();

            int blockedInScope = completedTasks.Count(t => t.IsBlocked)
                + inProgressEntries.Count(e => e.Task.IsBlocked);

            TimeSpan totalDuration = TimeSpan.Zero;
            foreach (var t in completedTasks)
            {
                totalDuration += GetTaskDuration(t);
            }

            string scopeTitle = isAllSprints
                ? "Todas as Sprints do Projeto (Consolidado)"
                : selectedSprint != null
                    ? $"{selectedSprint.Name}"
                    : "Sprint Selecionada";

            string periodText = ResolvePeriodText(project, selectedSprint, isAllSprints);
            string sprintStatusLabel = ResolveSprintStatusLabel(project, selectedSprint, isAllSprints);
            string generatedAt = DateTime.Now.ToString("dd/MM/yyyy 'às' HH:mm", PtBr);

            var sb = new StringBuilder(16384);
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang=\"pt-BR\">");
            sb.AppendLine("<head>");
            sb.AppendLine("  <meta charset=\"UTF-8\">");
            sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
            sb.AppendLine($"  <title>Relatório Executivo — {Enc(project.Name)} ({Enc(scopeTitle)})</title>");
            AppendStyles(sb);
            sb.AppendLine("</head>");
            sb.AppendLine("<body>");
            sb.AppendLine("  <div class=\"page\">");

            // 1. HEADER
            sb.AppendLine("    <header class=\"doc-header\">");
            sb.AppendLine("      <div class=\"header-top\">");
            sb.AppendLine("        <div>");
            sb.AppendLine("          <div class=\"doc-kicker\">RELATÓRIO EXECUTIVO DE PRODUTIVIDADE &amp; ENTREGAS</div>");
            sb.AppendLine($"          <h1 class=\"doc-title\">{Enc(project.Name)}</h1>");
            sb.AppendLine($"          <p class=\"doc-subtitle\">{Enc(project.TemplateName)} &bull; Escopo: <strong>{Enc(scopeTitle)}</strong></p>");
            sb.AppendLine("        </div>");
            sb.AppendLine("        <div class=\"header-actions no-print\">");
            sb.AppendLine("          <button class=\"btn-print\" onclick=\"window.print()\">Imprimir / Salvar PDF</button>");
            sb.AppendLine("        </div>");
            sb.AppendLine("      </div>");

            sb.AppendLine("      <div class=\"meta-strip\">");
            sb.AppendLine($"        <div class=\"meta-item\"><span class=\"meta-label\">Período</span><span class=\"meta-value\">{Enc(periodText)}</span></div>");
            sb.AppendLine($"        <div class=\"meta-item\"><span class=\"meta-label\">Situação do Ciclo</span><span class=\"meta-value\">{Enc(sprintStatusLabel)}</span></div>");
            sb.AppendLine($"        <div class=\"meta-item\"><span class=\"meta-label\">Escopo Analisado</span><span class=\"meta-value\">{summary.TotalSprintTasks} {(summary.TotalSprintTasks == 1 ? "tarefa" : "tarefas")}</span></div>");
            sb.AppendLine($"        <div class=\"meta-item\"><span class=\"meta-label\">Emitido em</span><span class=\"meta-value\">{Enc(generatedAt)}</span></div>");
            sb.AppendLine("      </div>");
            sb.AppendLine("    </header>");

            // 2. KPI SUMMARY
            sb.AppendLine("    <section class=\"section\">");
            sb.AppendLine("      <h2 class=\"section-title\">1. Resumo Executivo de Indicadores</h2>");
            sb.AppendLine("      <div class=\"kpi-grid\">");

            sb.AppendLine("        <div class=\"kpi-card kpi-navy\">");
            sb.AppendLine("          <div class=\"kpi-label\">Tarefas Concluídas</div>");
            sb.AppendLine($"          <div class=\"kpi-value\">{summary.TotalCompleted}</div>");
            sb.AppendLine($"          <div class=\"kpi-note\">de {summary.TotalSprintTasks} {(summary.TotalSprintTasks == 1 ? "tarefa alocada" : "tarefas alocadas")} no escopo</div>");
            sb.AppendLine("        </div>");

            sb.AppendLine("        <div class=\"kpi-card kpi-emerald\">");
            sb.AppendLine("          <div class=\"kpi-label\">Taxa de Entrega</div>");
            sb.AppendLine($"          <div class=\"kpi-value\">{summary.DeliveryRatePercent}%</div>");
            sb.AppendLine("          <div class=\"progress-track\"><div class=\"progress-fill\" style=\"width:" + Math.Clamp(summary.DeliveryRatePercent, 0, 100) + "%\"></div></div>");
            sb.AppendLine("        </div>");

            sb.AppendLine("        <div class=\"kpi-card kpi-slate\">");
            sb.AppendLine("          <div class=\"kpi-label\">Tempo Médio por Tarefa</div>");
            sb.AppendLine($"          <div class=\"kpi-value\">{Enc(summary.AverageTimeDisplay)}</div>");
            sb.AppendLine("          <div class=\"kpi-note\">ciclo médio início → conclusão</div>");
            sb.AppendLine("        </div>");

            sb.AppendLine("        <div class=\"kpi-card kpi-amber\">");
            sb.AppendLine("          <div class=\"kpi-label\">Tempo Acumulado / Impedimentos</div>");
            sb.AppendLine($"          <div class=\"kpi-value\">{Enc(completedTasks.Count > 0 ? FormatDuration(totalDuration) : "—")}</div>");
            string blockNote = blockedInScope == 0
                ? "Nenhum bloqueio ativo no escopo"
                : $"{blockedInScope} {(blockedInScope == 1 ? "tarefa marcada como bloqueada" : "tarefas marcadas como bloqueadas")}";
            sb.AppendLine($"          <div class=\"kpi-note{(blockedInScope > 0 ? " text-danger" : "")}\">{Enc(blockNote)}</div>");
            sb.AppendLine("        </div>");

            sb.AppendLine("      </div>");
            sb.AppendLine("    </section>");

            // 3. ANALYTICAL BREAKDOWN (2 COLUMNS)
            sb.AppendLine("    <section class=\"section\">");
            sb.AppendLine("      <h2 class=\"section-title\">2. Análise Gerencial</h2>");
            sb.AppendLine("      <div class=\"two-col\">");

            // Left: Priority distribution
            sb.AppendLine("        <div class=\"panel\">");
            sb.AppendLine("          <h3 class=\"panel-title\">Entregas Concluídas por Prioridade</h3>");
            AppendPriorityChart(sb, summary);
            sb.AppendLine("        </div>");

            // Right: Sprints overview (if all sprints) or Column distribution (if single sprint)
            sb.AppendLine("        <div class=\"panel\">");
            if (isAllSprints && project.Sprints.Count > 0)
            {
                sb.AppendLine("          <h3 class=\"panel-title\">Desempenho por Sprint</h3>");
                AppendSprintsBreakdownTable(sb, project, activeSprintId);
            }
            else
            {
                sb.AppendLine("          <h3 class=\"panel-title\">Distribuição Atual por Coluna</h3>");
                AppendColumnsBreakdownTable(sb, project, selectedSprintId, activeSprintId);
            }
            sb.AppendLine("        </div>");

            sb.AppendLine("      </div>");
            sb.AppendLine("    </section>");

            // 4. CONSOLIDATED COMPLETED TABLE
            sb.AppendLine("    <section class=\"section\">");
            sb.AppendLine($"      <h2 class=\"section-title\">3. Quadro Consolidado de Tarefas Concluídas ({completedTasks.Count})</h2>");
            if (completedTasks.Count == 0)
            {
                sb.AppendLine("      <div class=\"empty-box\">Nenhuma tarefa concluída registrada para o escopo selecionado.</div>");
            }
            else
            {
                sb.AppendLine("      <div class=\"table-wrap\">");
                sb.AppendLine("        <table class=\"data-table\">");
                sb.AppendLine("          <thead>");
                sb.AppendLine("            <tr>");
                sb.AppendLine("              <th class=\"col-num\">#</th>");
                sb.AppendLine("              <th>Tarefa</th>");
                sb.AppendLine("              <th>Sprint</th>");
                sb.AppendLine("              <th>Prioridade</th>");
                sb.AppendLine("              <th>Responsável</th>");
                sb.AppendLine("              <th>Início</th>");
                sb.AppendLine("              <th>Término</th>");
                sb.AppendLine("              <th>Duração</th>");
                sb.AppendLine("              <th>Situação</th>");
                sb.AppendLine("            </tr>");
                sb.AppendLine("          </thead>");
                sb.AppendLine("          <tbody>");
                int idx = 1;
                foreach (var task in completedTasks)
                {
                    DateTime start = task.StartTime ?? task.CreatedAt;
                    DateTime end = task.EndTime ?? start;
                    if (end < start) end = start;
                    TimeSpan dur = end - start;
                    string sprintName = ResolveSprintName(project, task.SprintId, activeSprintId);
                    string responsible = string.IsNullOrWhiteSpace(task.AvatarName) ? "—" : task.AvatarName;
                    string statusHtml = task.IsBlocked
                        ? "<span class=\"badge badge-blocked\">Bloqueada</span>"
                        : "<span class=\"badge badge-done\">Concluída</span>";

                    sb.AppendLine("            <tr>");
                    sb.AppendLine($"              <td class=\"col-num\">{idx:D2}</td>");
                    sb.AppendLine($"              <td class=\"cell-title\">{Enc(task.Title)}</td>");
                    sb.AppendLine($"              <td>{Enc(sprintName)}</td>");
                    sb.AppendLine($"              <td>{RenderPriorityBadge(task.Priority)}</td>");
                    sb.AppendLine($"              <td>{Enc(responsible)}</td>");
                    sb.AppendLine($"              <td class=\"nowrap\">{start:dd/MM/yyyy HH:mm}</td>");
                    sb.AppendLine($"              <td class=\"nowrap\">{end:dd/MM/yyyy HH:mm}</td>");
                    sb.AppendLine($"              <td class=\"nowrap strong\">{Enc(FormatDuration(dur))}</td>");
                    sb.AppendLine($"              <td>{statusHtml}</td>");
                    sb.AppendLine("            </tr>");
                    idx++;
                }
                sb.AppendLine("          </tbody>");
                sb.AppendLine("        </table>");
                sb.AppendLine("      </div>");
            }
            sb.AppendLine("    </section>");

            // 5. DETAILED COMPLETED TASK CARDS (INCLUDING NOTES & ALL METADATA)
            if (completedTasks.Count > 0)
            {
                sb.AppendLine("    <section class=\"section\">");
                sb.AppendLine("      <h2 class=\"section-title\">4. Detalhamento Completo das Tarefas Concluídas</h2>");
                sb.AppendLine("      <div class=\"task-cards\">");
                int cardIndex = 1;
                string doneColName = doneColumn?.Title ?? "Concluído";
                foreach (var task in completedTasks)
                {
                    AppendTaskDetailCard(sb, task, cardIndex, doneColName, project, activeSprintId, isCompleted: true);
                    cardIndex++;
                }
                sb.AppendLine("      </div>");
                sb.AppendLine("    </section>");
            }

            // 6. IN-PROGRESS / PENDING TASKS IN SCOPE
            int nextSectionNumber = completedTasks.Count > 0 ? 5 : 4;
            if (inProgressEntries.Count > 0)
            {
                sb.AppendLine("    <section class=\"section\">");
                sb.AppendLine($"      <h2 class=\"section-title\">{nextSectionNumber}. Tarefas em Andamento / Pendentes no Escopo ({inProgressEntries.Count})</h2>");
                sb.AppendLine("      <div class=\"task-cards\">");
                int pendingIndex = 1;
                foreach (var entry in inProgressEntries)
                {
                    AppendTaskDetailCard(sb, entry.Task, pendingIndex, entry.ColumnTitle, project, activeSprintId, isCompleted: false);
                    pendingIndex++;
                }
                sb.AppendLine("      </div>");
                sb.AppendLine("    </section>");
                nextSectionNumber++;
            }

            // 7. BACKLOG ITEMS (IF PRESENT IN SCOPE)
            if (backlogTasks.Count > 0)
            {
                string backlogTitle = backlogColumn?.Title ?? "Backlog / Reserva";
                sb.AppendLine("    <section class=\"section\">");
                sb.AppendLine($"      <h2 class=\"section-title\">{nextSectionNumber}. Itens em {Enc(backlogTitle)} ({backlogTasks.Count})</h2>");
                sb.AppendLine("      <div class=\"table-wrap\">");
                sb.AppendLine("        <table class=\"data-table\">");
                sb.AppendLine("          <thead>");
                sb.AppendLine("            <tr>");
                sb.AppendLine("              <th class=\"col-num\">#</th>");
                sb.AppendLine("              <th>Tarefa</th>");
                sb.AppendLine("              <th>Prioridade</th>");
                sb.AppendLine("              <th>Responsável</th>");
                sb.AppendLine("              <th>Criada em</th>");
                sb.AppendLine("              <th>Situação</th>");
                sb.AppendLine("              <th>Anotações / Descrição</th>");
                sb.AppendLine("            </tr>");
                sb.AppendLine("          </thead>");
                sb.AppendLine("          <tbody>");
                int bIdx = 1;
                foreach (var task in backlogTasks)
                {
                    string responsible = string.IsNullOrWhiteSpace(task.AvatarName) ? "—" : task.AvatarName;
                    string statusHtml = task.IsBlocked
                        ? "<span class=\"badge badge-blocked\">Bloqueada</span>"
                        : "<span class=\"badge badge-neutral\">Na Reserva</span>";
                    string descHtml = string.IsNullOrWhiteSpace(task.Description)
                        ? "<span class=\"muted-italic\">Sem anotações</span>"
                        : $"<div class=\"inline-notes\">{Enc(task.Description.Trim())}</div>";

                    sb.AppendLine("            <tr>");
                    sb.AppendLine($"              <td class=\"col-num\">{bIdx:D2}</td>");
                    sb.AppendLine($"              <td class=\"cell-title\">{Enc(task.Title)}</td>");
                    sb.AppendLine($"              <td>{RenderPriorityBadge(task.Priority)}</td>");
                    sb.AppendLine($"              <td>{Enc(responsible)}</td>");
                    sb.AppendLine($"              <td class=\"nowrap\">{task.CreatedAt:dd/MM/yyyy HH:mm}</td>");
                    sb.AppendLine($"              <td>{statusHtml}</td>");
                    sb.AppendLine($"              <td>{descHtml}</td>");
                    sb.AppendLine("            </tr>");
                    bIdx++;
                }
                sb.AppendLine("          </tbody>");
                sb.AppendLine("        </table>");
                sb.AppendLine("      </div>");
                sb.AppendLine("    </section>");
            }

            // FOOTER
            sb.AppendLine("    <footer class=\"doc-footer\">");
            sb.AppendLine($"      <span><strong>Meu Kanban Sprint</strong> &bull; Relatório gerado em {Enc(generatedAt)}</span>");
            sb.AppendLine($"      <span>Projeto: {Enc(project.Name)} &bull; Última modificação: {project.LastModified:dd/MM/yyyy HH:mm}</span>");
            sb.AppendLine("    </footer>");

            sb.AppendLine("  </div>");
            sb.AppendLine("</body>");
            sb.AppendLine("</html>");

            return sb.ToString();
        }

        private static void AppendTaskDetailCard(
            StringBuilder sb,
            KanbanTask task,
            int index,
            string columnTitle,
            KanbanProject project,
            string activeSprintId,
            bool isCompleted)
        {
            string sprintName = ResolveSprintName(project, task.SprintId, activeSprintId);
            string responsible = string.IsNullOrWhiteSpace(task.AvatarName) ? "Não atribuído" : task.AvatarName;
            string createdText = task.CreatedAt.ToString("dd/MM/yyyy HH:mm", PtBr);
            string startText = task.StartTime.HasValue
                ? task.StartTime.Value.ToString("dd/MM/yyyy HH:mm", PtBr)
                : (isCompleted ? task.CreatedAt.ToString("dd/MM/yyyy HH:mm", PtBr) : "Não iniciado");
            string endText = task.EndTime.HasValue
                ? task.EndTime.Value.ToString("dd/MM/yyyy HH:mm", PtBr)
                : (isCompleted ? "Registrado sem data final" : "Em aberto");

            string durationText;
            if (isCompleted)
            {
                durationText = FormatDuration(GetTaskDuration(task));
            }
            else if (task.StartTime.HasValue)
            {
                var elapsed = DateTime.Now - task.StartTime.Value;
                durationText = elapsed.TotalMinutes > 0 ? $"{FormatDuration(elapsed)} (decorrido)" : "< 1m (decorrido)";
            }
            else
            {
                durationText = "—";
            }

            string cardStateClass = task.IsBlocked
                ? " task-card-blocked"
                : (isCompleted ? " task-card-done" : " task-card-progress");

            sb.AppendLine($"        <article class=\"task-card{cardStateClass}\">");
            sb.AppendLine("          <div class=\"task-card-header\">");
            sb.AppendLine("            <div class=\"task-card-title-wrap\">");
            sb.AppendLine($"              <span class=\"task-seq\">#{index:D2}</span>");
            sb.AppendLine($"              <h3 class=\"task-card-title\">{Enc(task.Title)}</h3>");
            sb.AppendLine("            </div>");
            sb.AppendLine("            <div class=\"task-card-badges\">");
            sb.AppendLine($"              {RenderPriorityBadge(task.Priority)}");
            sb.AppendLine($"              <span class=\"badge badge-column\">{Enc(columnTitle)}</span>");
            if (!string.IsNullOrWhiteSpace(task.StatusTag))
            {
                sb.AppendLine($"              <span class=\"badge badge-neutral\">{Enc(task.StatusTag)}</span>");
            }
            if (task.IsBlocked)
            {
                sb.AppendLine("              <span class=\"badge badge-blocked\">Bloqueada</span>");
            }
            else if (isCompleted)
            {
                sb.AppendLine("              <span class=\"badge badge-done\">Concluída</span>");
            }
            sb.AppendLine("            </div>");
            sb.AppendLine("          </div>");

            sb.AppendLine("          <div class=\"task-meta-grid\">");
            sb.AppendLine($"            <div><span class=\"field-label\">Sprint</span><span class=\"field-val\">{Enc(sprintName)}</span></div>");
            sb.AppendLine($"            <div><span class=\"field-label\">Responsável</span><span class=\"field-val\">{Enc(responsible)}</span></div>");
            sb.AppendLine($"            <div><span class=\"field-label\">Criada em</span><span class=\"field-val\">{Enc(createdText)}</span></div>");
            sb.AppendLine($"            <div><span class=\"field-label\">Início</span><span class=\"field-val\">{Enc(startText)}</span></div>");
            sb.AppendLine($"            <div><span class=\"field-label\">Término</span><span class=\"field-val\">{Enc(endText)}</span></div>");
            sb.AppendLine($"            <div><span class=\"field-label\">Tempo de Execução</span><span class=\"field-val strong\">{Enc(durationText)}</span></div>");
            sb.AppendLine("          </div>");

            sb.AppendLine("          <div class=\"task-notes-box\">");
            sb.AppendLine("            <div class=\"field-label\">Anotações / Descrição</div>");
            if (string.IsNullOrWhiteSpace(task.Description))
            {
                sb.AppendLine("            <div class=\"task-notes-empty\">Sem anotações registradas para esta tarefa.</div>");
            }
            else
            {
                sb.AppendLine($"            <div class=\"task-notes-content\">{Enc(task.Description.Trim())}</div>");
            }
            sb.AppendLine("          </div>");

            sb.AppendLine("        </article>");
        }

        private static void AppendPriorityChart(StringBuilder sb, SprintAnalyticsSummary summary)
        {
            int total = Math.Max(1, summary.TotalCompleted);
            var rows = new (string Label, int Count, string BarClass)[]
            {
                ("Crítica", summary.CriticaCount, "bar-critica"),
                ("Alta", summary.AltaCount, "bar-alta"),
                ("Média", summary.MediaCount, "bar-media"),
                ("Baixa", summary.BaixaCount, "bar-baixa")
            };

            sb.AppendLine("          <div class=\"chart-list\">");
            foreach (var row in rows)
            {
                int pct = summary.TotalCompleted > 0
                    ? (int)Math.Round(row.Count * 100.0 / total)
                    : 0;

                sb.AppendLine("            <div class=\"chart-row\">");
                sb.AppendLine($"              <span class=\"chart-label\">{row.Label}</span>");
                sb.AppendLine($"              <div class=\"chart-track\"><div class=\"chart-bar {row.BarClass}\" style=\"width:{pct}%\"></div></div>");
                sb.AppendLine($"              <span class=\"chart-val\">{row.Count} <small>({pct}%)</small></span>");
                sb.AppendLine("            </div>");
            }
            sb.AppendLine("          </div>");
        }

        private static void AppendSprintsBreakdownTable(StringBuilder sb, KanbanProject project, string activeSprintId)
        {
            var doneColumn = project.Columns.LastOrDefault();
            sb.AppendLine("          <table class=\"mini-table\">");
            sb.AppendLine("            <thead><tr><th>Sprint</th><th>Período</th><th>Status</th><th class=\"num\">Feitas</th><th class=\"num\">Taxa</th></tr></thead>");
            sb.AppendLine("            <tbody>");
            foreach (var sprint in project.Sprints.AsEnumerable().Reverse())
            {
                int done = (doneColumn?.Tasks ?? Enumerable.Empty<KanbanTask>())
                    .Count(t => MatchesSprint(t, sprint.Id, activeSprintId));
                int totalScope = project.Columns.Skip(1).SelectMany(c => c.Tasks)
                    .Count(t => MatchesSprint(t, sprint.Id, activeSprintId));
                if (totalScope < done) totalScope = done;
                int rate = totalScope > 0 ? (int)Math.Round(done * 100.0 / totalScope) : 0;

                string status = (sprint.IsActive && !sprint.IsCompleted) ? "Ativa" : "Encerrada";
                string statusClass = (sprint.IsActive && !sprint.IsCompleted) ? "badge-progress" : "badge-neutral";

                sb.AppendLine("              <tr>");
                sb.AppendLine($"                <td class=\"strong\">{Enc(sprint.Name)}</td>");
                sb.AppendLine($"                <td class=\"nowrap\">{sprint.StartDate:dd/MM} – {sprint.EndDate:dd/MM/yy}</td>");
                sb.AppendLine($"                <td><span class=\"badge {statusClass}\">{status}</span></td>");
                sb.AppendLine($"                <td class=\"num\">{done}/{totalScope}</td>");
                sb.AppendLine($"                <td class=\"num strong\">{rate}%</td>");
                sb.AppendLine("              </tr>");
            }
            sb.AppendLine("            </tbody>");
            sb.AppendLine("          </table>");
        }

        private static void AppendColumnsBreakdownTable(
            StringBuilder sb,
            KanbanProject project,
            string? selectedSprintId,
            string activeSprintId)
        {
            sb.AppendLine("          <table class=\"mini-table\">");
            sb.AppendLine("            <thead><tr><th>Coluna</th><th class=\"num\">Limite WIP</th><th class=\"num\">Tarefas no Escopo</th></tr></thead>");
            sb.AppendLine("            <tbody>");
            foreach (var col in project.Columns)
            {
                int count = col.Tasks.Count(t => MatchesSprint(t, selectedSprintId, activeSprintId));
                string wip = col.WipLimit.HasValue ? col.WipLimit.Value.ToString() : "Livre";
                sb.AppendLine("              <tr>");
                sb.AppendLine($"                <td class=\"strong\">{Enc(col.Title)}</td>");
                sb.AppendLine($"                <td class=\"num\">{wip}</td>");
                sb.AppendLine($"                <td class=\"num strong\">{count}</td>");
                sb.AppendLine("              </tr>");
            }
            sb.AppendLine("            </tbody>");
            sb.AppendLine("          </table>");
        }

        private static string RenderPriorityBadge(TaskPriority priority) => priority switch
        {
            TaskPriority.Critica => "<span class=\"badge badge-prio-critica\">Crítica</span>",
            TaskPriority.Alta => "<span class=\"badge badge-prio-alta\">Alta</span>",
            TaskPriority.Media => "<span class=\"badge badge-prio-media\">Média</span>",
            TaskPriority.Baixa => "<span class=\"badge badge-prio-baixa\">Baixa</span>",
            _ => "<span class=\"badge badge-prio-media\">Média</span>"
        };

        private static string ResolvePeriodText(KanbanProject project, Sprint? selectedSprint, bool isAllSprints)
        {
            if (!isAllSprints && selectedSprint != null)
            {
                return $"{selectedSprint.StartDate:dd/MM/yyyy} a {selectedSprint.EndDate:dd/MM/yyyy}";
            }
            if (project.Sprints.Count > 0)
            {
                var first = project.Sprints.Min(s => s.StartDate);
                var last = project.Sprints.Max(s => s.EndDate);
                return $"{first:dd/MM/yyyy} a {last:dd/MM/yyyy} ({project.Sprints.Count} {(project.Sprints.Count == 1 ? "sprint" : "sprints")})";
            }
            return $"Atualizado em {project.LastModified:dd/MM/yyyy}";
        }

        private static string ResolveSprintStatusLabel(KanbanProject project, Sprint? selectedSprint, bool isAllSprints)
        {
            if (isAllSprints)
            {
                int activeCount = project.Sprints.Count(s => s.IsActive && !s.IsCompleted);
                int closedCount = project.Sprints.Count(s => s.IsCompleted || !s.IsActive);
                return $"Consolidado ({activeCount} ativa, {closedCount} encerradas)";
            }
            if (selectedSprint == null) return "—";
            if (selectedSprint.IsCompleted || !selectedSprint.IsActive)
            {
                return selectedSprint.CompletedAt.HasValue
                    ? $"Encerrada em {selectedSprint.CompletedAt.Value:dd/MM/yyyy}"
                    : "Encerrada";
            }
            return "Em andamento";
        }

        private static string ResolveActiveSprintId(KanbanProject project)
        {
            if (!string.IsNullOrEmpty(project.CurrentSprintId))
                return project.CurrentSprintId;

            return project.Sprints.FirstOrDefault(s => s.IsActive)?.Id
                   ?? project.Sprints.LastOrDefault()?.Id
                   ?? string.Empty;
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

        private static bool MatchesSprint(KanbanTask task, string? sprintId, string activeSprintId)
        {
            if (string.IsNullOrEmpty(sprintId)) return true;
            if (string.IsNullOrEmpty(task.SprintId)) return sprintId == activeSprintId;
            return task.SprintId == sprintId;
        }

        private static TimeSpan GetTaskDuration(KanbanTask task)
        {
            DateTime start = task.StartTime ?? task.CreatedAt;
            DateTime end = task.EndTime ?? start;
            return end >= start ? (end - start) : TimeSpan.Zero;
        }

        private static string FormatDuration(TimeSpan span)
        {
            if (span.TotalMinutes < 1) return "< 1m";
            if (span.TotalDays >= 1)
            {
                if (span.Minutes > 0) return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
                if (span.Hours > 0) return $"{(int)span.TotalDays}d {span.Hours}h";
                return $"{(int)span.TotalDays}d";
            }
            if (span.TotalHours >= 1)
            {
                return span.Minutes > 0 ? $"{span.Hours}h {span.Minutes}m" : $"{span.Hours}h";
            }
            return $"{span.Minutes}m";
        }

        private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        private static void AppendStyles(StringBuilder sb)
        {
            sb.AppendLine(@"  <style>
    :root {
      --navy: #0F172A;
      --slate-800: #1E293B;
      --slate-600: #475569;
      --slate-500: #64748B;
      --border: #E2E8F0;
      --border-strong: #CBD5E1;
      --bg-page: #F1F5F9;
      --bg-paper: #FFFFFF;
      --bg-subtle: #F8FAFC;
      --accent-navy: #1E3A5F;
      --accent-emerald: #0F766E;
      --accent-amber: #B45309;
      --accent-danger: #B91C1C;
    }

    * { box-sizing: border-box; margin: 0; padding: 0; }

    body {
      font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, 'Helvetica Neue', Arial, sans-serif;
      background: var(--bg-page);
      color: var(--slate-800);
      line-height: 1.5;
      font-size: 13.5px;
      padding: 28px 16px 48px;
      -webkit-font-smoothing: antialiased;
    }

    .page {
      max-width: 1080px;
      margin: 0 auto;
      background: var(--bg-paper);
      border: 1px solid var(--border);
      border-radius: 10px;
      box-shadow: 0 8px 30px rgba(15, 23, 42, 0.06);
      overflow: hidden;
    }

    /* Header */
    .doc-header {
      background: linear-gradient(135deg, #0F172A 0%, #1E293B 100%);
      color: #F8FAFC;
      padding: 28px 36px 24px;
      border-bottom: 4px solid #0F766E;
    }

    .header-top {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 20px;
      margin-bottom: 20px;
    }

    .doc-kicker {
      font-size: 10.5px;
      font-weight: 700;
      letter-spacing: 1.4px;
      text-transform: uppercase;
      color: #94A3B8;
      margin-bottom: 6px;
    }

    .doc-title {
      font-size: 26px;
      font-weight: 700;
      color: #FFFFFF;
      letter-spacing: -0.3px;
      margin-bottom: 4px;
    }

    .doc-subtitle {
      font-size: 13.5px;
      color: #CBD5E1;
    }

    .doc-subtitle strong { color: #FFFFFF; }

    .btn-print {
      background: rgba(255, 255, 255, 0.1);
      color: #FFFFFF;
      border: 1px solid rgba(255, 255, 255, 0.25);
      border-radius: 6px;
      padding: 9px 16px;
      font-size: 12.5px;
      font-weight: 600;
      cursor: pointer;
      white-space: nowrap;
      transition: background 0.15s ease;
    }

    .btn-print:hover { background: rgba(255, 255, 255, 0.2); }

    .meta-strip {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 12px;
      padding-top: 16px;
      border-top: 1px solid rgba(255, 255, 255, 0.14);
    }

    .meta-item { display: flex; flex-direction: column; gap: 2px; }
    .meta-label { font-size: 10.5px; text-transform: uppercase; letter-spacing: 0.7px; color: #94A3B8; font-weight: 600; }
    .meta-value { font-size: 13px; color: #F8FAFC; font-weight: 600; }

    /* Sections */
    .section {
      padding: 24px 36px;
      border-bottom: 1px solid var(--border);
    }

    .section-title {
      font-size: 15px;
      font-weight: 700;
      color: var(--navy);
      text-transform: uppercase;
      letter-spacing: 0.5px;
      margin-bottom: 16px;
      padding-bottom: 8px;
      border-bottom: 2px solid var(--border);
    }

    /* KPIs */
    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 14px;
    }

    .kpi-card {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-top: 3px solid var(--accent-navy);
      border-radius: 8px;
      padding: 15px 16px;
    }

    .kpi-navy { border-top-color: #1E3A5F; }
    .kpi-emerald { border-top-color: #0F766E; }
    .kpi-slate { border-top-color: #475569; }
    .kpi-amber { border-top-color: #B45309; }

    .kpi-label {
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      color: var(--slate-500);
      margin-bottom: 6px;
    }

    .kpi-value {
      font-size: 24px;
      font-weight: 700;
      color: var(--navy);
      line-height: 1.15;
      margin-bottom: 6px;
    }

    .kpi-note { font-size: 11.5px; color: var(--slate-600); }
    .text-danger { color: var(--accent-danger); font-weight: 600; }

    .progress-track {
      height: 7px;
      background: #E2E8F0;
      border-radius: 99px;
      overflow: hidden;
      margin-top: 8px;
    }

    .progress-fill {
      height: 100%;
      background: #0F766E;
      border-radius: 99px;
    }

    /* Two-column analytical panels */
    .two-col {
      display: grid;
      grid-template-columns: 1fr 1.25fr;
      gap: 18px;
    }

    .panel {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: 8px;
      padding: 16px 18px;
    }

    .panel-title {
      font-size: 13px;
      font-weight: 700;
      color: var(--navy);
      margin-bottom: 12px;
    }

    /* Priority Chart */
    .chart-list { display: flex; flex-direction: column; gap: 10px; }
    .chart-row { display: grid; grid-template-columns: 62px 1fr 70px; align-items: center; gap: 10px; }
    .chart-label { font-size: 12.5px; font-weight: 600; color: var(--slate-800); }
    .chart-track { height: 11px; background: #E2E8F0; border-radius: 4px; overflow: hidden; }
    .chart-bar { height: 100%; border-radius: 4px; min-width: 0; }
    .bar-critica { background: #6D28D9; }
    .bar-alta { background: #B91C1C; }
    .bar-media { background: #D97706; }
    .bar-baixa { background: #0F766E; }
    .chart-val { font-size: 12px; font-weight: 700; color: var(--navy); text-align: right; }
    .chart-val small { font-weight: 500; color: var(--slate-500); }

    /* Tables */
    .table-wrap { overflow-x: auto; }
    .data-table, .mini-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 12.5px;
    }

    .data-table th, .mini-table th {
      background: #F8FAFC;
      color: var(--slate-600);
      font-size: 11px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.4px;
      text-align: left;
      padding: 9px 10px;
      border-top: 1px solid var(--border);
      border-bottom: 2px solid var(--border-strong);
    }

    .data-table td, .mini-table td {
      padding: 9px 10px;
      border-bottom: 1px solid var(--border);
      vertical-align: top;
    }

    .data-table tbody tr:nth-child(even) { background: #FAFCFF; }
    .col-num { width: 36px; text-align: center !important; color: var(--slate-500); font-weight: 600; }
    .num { text-align: right !important; }
    .cell-title { font-weight: 600; color: var(--navy); }
    .nowrap { white-space: nowrap; }
    .strong { font-weight: 700; color: var(--navy); }

    /* Badges */
    .badge {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 4px;
      font-size: 11px;
      font-weight: 700;
      letter-spacing: 0.2px;
      white-space: nowrap;
      border: 1px solid transparent;
    }

    .badge-prio-critica { background: #F5F3FF; color: #5B21B6; border-color: #DDD6FE; }
    .badge-prio-alta { background: #FEF2F2; color: #991B1B; border-color: #FECACA; }
    .badge-prio-media { background: #FFFBEB; color: #92400E; border-color: #FDE68A; }
    .badge-prio-baixa { background: #F0FDFA; color: #115E59; border-color: #99F6E4; }

    .badge-done { background: #ECFDF5; color: #065F46; border-color: #A7F3D0; }
    .badge-progress { background: #EFF6FF; color: #1E40AF; border-color: #BFDBFE; }
    .badge-blocked { background: #FEF2F2; color: #991B1B; border-color: #FCA5A5; }
    .badge-column { background: #F1F5F9; color: #334155; border-color: #CBD5E1; }
    .badge-neutral { background: #F8FAFC; color: #475569; border-color: #E2E8F0; }

    /* Detailed Task Cards */
    .task-cards { display: flex; flex-direction: column; gap: 14px; }

    .task-card {
      background: #FFFFFF;
      border: 1px solid var(--border);
      border-left: 4px solid #1E3A5F;
      border-radius: 8px;
      padding: 16px 18px;
      break-inside: avoid;
      page-break-inside: avoid;
    }

    .task-card-done { border-left-color: #0F766E; }
    .task-card-progress { border-left-color: #1D4ED8; }
    .task-card-blocked { border-left-color: #B91C1C; }

    .task-card-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      gap: 12px;
      margin-bottom: 12px;
      padding-bottom: 10px;
      border-bottom: 1px solid var(--border);
    }

    .task-card-title-wrap { display: flex; align-items: baseline; gap: 8px; }
    .task-seq { font-size: 12px; font-weight: 700; color: var(--slate-500); }
    .task-card-title { font-size: 15px; font-weight: 700; color: var(--navy); }
    .task-card-badges { display: flex; flex-wrap: wrap; gap: 6px; justify-content: flex-end; }

    .task-meta-grid {
      display: grid;
      grid-template-columns: repeat(6, 1fr);
      gap: 10px;
      margin-bottom: 12px;
    }

    .field-label {
      display: block;
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.5px;
      color: var(--slate-500);
      margin-bottom: 2px;
    }

    .field-val { font-size: 12.5px; color: var(--slate-800); }

    .task-notes-box {
      background: var(--bg-subtle);
      border: 1px solid var(--border);
      border-radius: 6px;
      padding: 10px 12px;
    }

    .task-notes-content {
      margin-top: 4px;
      font-size: 13px;
      color: var(--slate-800);
      white-space: pre-wrap;
      word-break: break-word;
    }

    .task-notes-empty, .muted-italic {
      margin-top: 4px;
      font-size: 12.5px;
      color: var(--slate-500);
      font-style: italic;
    }

    .inline-notes {
      white-space: pre-wrap;
      word-break: break-word;
      max-width: 320px;
      font-size: 12px;
      color: var(--slate-600);
    }

    .empty-box {
      background: var(--bg-subtle);
      border: 1px dashed var(--border-strong);
      border-radius: 8px;
      padding: 20px;
      text-align: center;
      color: var(--slate-500);
      font-style: italic;
    }

    .doc-footer {
      background: var(--bg-subtle);
      padding: 16px 36px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 11.5px;
      color: var(--slate-500);
      gap: 12px;
      flex-wrap: wrap;
    }

    @media screen and (max-width: 860px) {
      .meta-strip, .kpi-grid { grid-template-columns: repeat(2, 1fr); }
      .two-col { grid-template-columns: 1fr; }
      .task-meta-grid { grid-template-columns: repeat(3, 1fr); }
    }

    @media print {
      @page { size: A4 portrait; margin: 11mm 10mm; }

      * {
        -webkit-print-color-adjust: exact !important;
        print-color-adjust: exact !important;
      }

      body {
        background: #FFFFFF;
        padding: 0;
        font-size: 10.5px;
        line-height: 1.4;
      }

      .page {
        box-shadow: none;
        border: none;
        border-radius: 0;
        max-width: none;
        overflow: visible;
      }

      .no-print { display: none !important; }

      /* Executive print header: razor-sharp even with background graphics disabled */
      .doc-header {
        background: #FFFFFF !important;
        color: #0F172A !important;
        border-top: 4px solid #0F172A;
        border-bottom: 2px solid #0F766E;
        padding: 12px 0 12px;
        margin-bottom: 4px;
      }

      .header-top { margin-bottom: 10px; }
      .doc-kicker { color: #475569 !important; font-size: 9px; margin-bottom: 3px; }
      .doc-title { color: #0F172A !important; font-size: 20px; margin-bottom: 2px; }
      .doc-subtitle { color: #334155 !important; font-size: 11px; }
      .doc-subtitle strong { color: #0F172A !important; }

      .meta-strip {
        grid-template-columns: repeat(4, 1fr) !important;
        gap: 8px;
        padding-top: 8px;
        border-top: 1px solid #CBD5E1;
      }

      .meta-label { color: #64748B !important; font-size: 8.5px; }
      .meta-value { color: #0F172A !important; font-size: 10.5px; }

      /* Sections & Page-Break Control */
      .section {
        padding: 12px 0;
        border-bottom: 1px solid #E2E8F0;
      }

      .section-title {
        font-size: 11.5px;
        margin-bottom: 10px;
        padding-bottom: 5px;
        break-after: avoid;
        page-break-after: avoid;
      }

      /* Keep 4 KPIs on one neat row */
      .kpi-grid {
        grid-template-columns: repeat(4, 1fr) !important;
        gap: 8px;
        break-inside: avoid;
        page-break-inside: avoid;
      }

      .kpi-card {
        padding: 9px 10px;
        border: 1px solid #CBD5E1;
        border-top-width: 3px;
      }

      .kpi-label { font-size: 8.5px; margin-bottom: 4px; }
      .kpi-value { font-size: 17px; margin-bottom: 3px; }
      .kpi-note { font-size: 9px; }
      .progress-track { height: 5px; margin-top: 5px; border: 1px solid #CBD5E1; }

      /* Keep 2 analytical panels side-by-side and intact on Page 1 */
      .two-col {
        grid-template-columns: 1fr 1.25fr !important;
        gap: 10px;
        break-inside: avoid;
        page-break-inside: avoid;
      }

      .panel {
        padding: 10px 12px;
        border: 1px solid #CBD5E1;
        break-inside: avoid;
        page-break-inside: avoid;
      }

      .panel-title { font-size: 10.5px; margin-bottom: 8px; }
      .chart-list { gap: 6px; }
      .chart-row { grid-template-columns: 48px 1fr 56px; gap: 6px; }
      .chart-label, .chart-val { font-size: 9.5px; }
      .chart-track { height: 8px; border: 1px solid #CBD5E1; }

      /* NEVER clip or show horizontal scrollbars in PDF tables */
      .table-wrap {
        overflow: visible !important;
      }

      .data-table, .mini-table {
        width: 100%;
        table-layout: auto;
        font-size: 9.2px;
      }

      .data-table thead, .mini-table thead { display: table-header-group; }
      .data-table tr, .mini-table tr {
        break-inside: avoid;
        page-break-inside: avoid;
      }

      .data-table th, .mini-table th {
        font-size: 8.2px;
        padding: 5px 5px;
        white-space: nowrap;
      }

      .data-table td, .mini-table td {
        padding: 5px 5px;
        word-break: break-word;
      }

      .data-table td.nowrap {
        white-space: normal !important;
        font-size: 8.8px;
      }

      .col-num { width: 22px; }

      .badge {
        font-size: 8.5px;
        padding: 1px 5px;
      }

      /* Detailed Task Cards */
      .task-cards { gap: 10px; }

      .task-card {
        padding: 10px 12px;
        border: 1px solid #CBD5E1;
        border-left-width: 4px;
        break-inside: avoid;
        page-break-inside: avoid;
      }

      .task-card-header { margin-bottom: 8px; padding-bottom: 6px; }
      .task-card-title { font-size: 12px; }
      .task-seq { font-size: 10px; }

      .task-meta-grid {
        grid-template-columns: repeat(3, 1fr) !important;
        gap: 6px 10px;
        margin-bottom: 8px;
      }

      .field-label { font-size: 8px; }
      .field-val { font-size: 9.8px; }

      .task-notes-box {
        padding: 7px 9px;
        border: 1px solid #CBD5E1;
      }

      .task-notes-content, .task-notes-empty { font-size: 10px; }
      .inline-notes { max-width: none; font-size: 9px; }

      .doc-footer {
        padding: 10px 0 0;
        background: transparent;
        border-top: 1px solid #CBD5E1;
        font-size: 9px;
      }
    }
  </style>");
        }
    }
}
