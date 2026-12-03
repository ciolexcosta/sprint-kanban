using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using MeuKanbanSprint.Models;

namespace MeuKanbanSprint.Services
{
    /// <summary>
    /// Serviço responsável pelo ciclo de vida dos projetos Kanban:
    /// criação a partir dos 4 modelos, migração sem perda entre modelos,
    /// persistência local em JSON (<c>.kanban</c>) e gerenciamento da lista de projetos recentes (até 50 itens).
    /// </summary>
    public class ProjectService
    {
        /// <summary>Pasta padrão em <c>%AppData%\MeuKanbanSprint</c> para configurações, recentes e guia HTML.</summary>
        public static readonly string AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MeuKanbanSprint"
        );
        private static readonly string RecentProjectsFile = Path.Combine(AppDataFolder, "recent_projects.json");

        public ProjectService()
        {
            if (!Directory.Exists(AppDataFolder))
            {
                Directory.CreateDirectory(AppDataFolder);
            }
        }

        /// <summary>Retorna a lista dos 4 modelos Kanban pré-definidos.</summary>
        public List<KanbanTemplate> GetTemplates()
        {
            return KanbanTemplate.GetPredefinedTemplates();
        }

        /// <summary>
        /// Lê a lista de projetos recentes do arquivo <c>recent_projects.json</c>.
        /// Caso o arquivo ainda não exista na primeira execução, cria projetos de exemplo iniciais.
        /// Se existir (mesmo vazio, ex.: após o usuário excluir todos), respeita a lista gravada.
        /// </summary>
        public List<RecentProject> GetRecentProjects()
        {
            try
            {
                if (File.Exists(RecentProjectsFile))
                {
                    var json = File.ReadAllText(RecentProjectsFile);
                    var list = JsonSerializer.Deserialize<List<RecentProject>>(json);
                    if (list != null)
                    {
                        return list;
                    }
                }
            }
            catch
            {
                // Fallback to sample projects
            }

            var defaultProjects = new List<RecentProject>
            {
                new RecentProject
                {
                    Title = "Relatório Mensal de Marketing",
                    TemplateId = 3,
                    ModelBadge = "Modelo 3: Geral",
                    LastModified = new DateTime(2024, 6, 1, 14, 30, 0),
                    FilePath = Path.Combine(AppDataFolder, "marketing.kanban")
                },
                new RecentProject
                {
                    Title = "Refatoração do Componente de Usuário",
                    TemplateId = 4,
                    ModelBadge = "Modelo 4: Tech/Scrumban",
                    LastModified = new DateTime(2024, 5, 31, 10, 15, 0),
                    FilePath = Path.Combine(AppDataFolder, "refatoracao.kanban")
                },
                new RecentProject
                {
                    Title = "Documentação de TI",
                    TemplateId = 1,
                    ModelBadge = "Modelo 1: Foco Individual",
                    LastModified = new DateTime(2024, 5, 30, 16, 0, 0),
                    FilePath = Path.Combine(AppDataFolder, "documentacao.kanban")
                }
            };

            SaveRecentProjects(defaultProjects);
            return defaultProjects;
        }

        /// <summary>Grava a lista de projetos recentes em JSON formatado no AppData.</summary>
        public void SaveRecentProjects(List<RecentProject> recentProjects)
        {
            try
            {
                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(recentProjects, options);
                File.WriteAllText(RecentProjectsFile, json);
            }
            catch
            {
                // Ignora silenciosamente em ambientes com permissão restrita
            }
        }

        /// <summary>
        /// Insere ou move um projeto para o topo (índice 0) da lista de recentes,
        /// removendo duplicatas por caminho de arquivo ou título e limitando a 50 registros.
        /// </summary>
        public void AddOrUpdateRecentProject(RecentProject project)
        {
            var list = GetRecentProjects();
            list.RemoveAll(p => (!string.IsNullOrEmpty(p.FilePath) && p.FilePath.Equals(project.FilePath, StringComparison.OrdinalIgnoreCase)) || 
                                p.Title.Equals(project.Title, StringComparison.OrdinalIgnoreCase));
            
            // Garante que o projeto mais recentemente salvo/aberto fique sempre em primeiro lugar
            list.Insert(0, project);
            if (list.Count > 50)
            {
                list = list.GetRange(0, 50);
            }
            SaveRecentProjects(list);
        }

        /// <summary>
        /// Remove o projeto da lista de recentes e, opcionalmente, exclui o arquivo <c>.kanban</c> local.
        /// </summary>
        public void DeleteRecentProject(RecentProject project, bool deleteFile = true)
        {
            var list = GetRecentProjects();
            list.RemoveAll(p => (!string.IsNullOrEmpty(p.FilePath) && !string.IsNullOrEmpty(project.FilePath) &&
                                 p.FilePath.Equals(project.FilePath, StringComparison.OrdinalIgnoreCase)) ||
                                p.Title.Equals(project.Title, StringComparison.OrdinalIgnoreCase));
            SaveRecentProjects(list);

            if (deleteFile && !string.IsNullOrEmpty(project.FilePath))
            {
                try
                {
                    if (File.Exists(project.FilePath))
                    {
                        File.Delete(project.FilePath);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error deleting project file: {ex.Message}");
                }
            }
        }

        /// <summary>Atalho para criar um projeto com sprint padrão de 14 dias a partir de hoje.</summary>
        public KanbanProject CreateProjectFromTemplate(int templateId, string projectName, bool populateSampleTasks = false)
        {
            return CreateProject(templateId, projectName, "Sprint 01", DateTime.Today, DateTime.Today.AddDays(14), string.Empty, populateSampleTasks);
        }

        /// <summary>
        /// Cria um novo <see cref="KanbanProject"/> com colunas do modelo escolhido e a 1ª Sprint ativa.
        /// Por padrão (<paramref name="populateSampleTasks"/> = false), projetos novos nascem em branco;
        /// o parâmetro <c>true</c> é usado na tela de prévia de modelos e em capturas de demonstração.
        /// </summary>
        public KanbanProject CreateProject(int templateId, string projectName, string sprintName, DateTime startDate, DateTime endDate, string filePath, bool populateSampleTasks = false)
        {
            var templates = GetTemplates();
            var template = templates.Find(t => t.Id == templateId) ?? templates[0];

            if (string.IsNullOrWhiteSpace(filePath))
            {
                string safeName = SanitizeFileName(projectName);
                filePath = Path.Combine(AppDataFolder, $"{safeName}.kanban");
            }

            var project = new KanbanProject
            {
                Name = string.IsNullOrWhiteSpace(projectName) ? template.Name : projectName,
                TemplateId = template.Id,
                TemplateName = template.Name,
                LastModified = DateTime.Now,
                FilePath = filePath
            };

            var firstSprint = new Sprint
            {
                Name = string.IsNullOrWhiteSpace(sprintName) ? "Sprint 01" : sprintName,
                StartDate = startDate,
                EndDate = endDate,
                IsActive = true
            };
            project.Sprints.Add(firstSprint);
            project.CurrentSprintId = firstSprint.Id;

            // Generate Columns for each template according to the chosen model
            foreach (var colDef in template.Columns)
            {
                var col = new KanbanColumn
                {
                    Title = colDef.Title,
                    WipLimit = colDef.WipLimit,
                    HeaderColor = colDef.HeaderColor,
                    Tasks = new ObservableCollection<KanbanTask>()
                };
                project.Columns.Add(col);
            }

            // ONLY populate sample tasks if explicitly requested (e.g. for demo projects)
            // When creating a new project, populateSampleTasks is false -> starts completely empty!
            if (populateSampleTasks)
            {
                PopulateTemplateTasks(project, template.Id, firstSprint.Id);
            }

            foreach (var col in project.Columns)
            {
                col.NotifyTasksChanged();
            }

            return project;
        }

        /// <summary>
        /// Migra um projeto existente para outro modelo (1..4) preservando 100% das tarefas,
        /// anotações, sprints e <see cref="KanbanProject.FilePath"/>.
        /// Mapeia semanticamente colunas equivalentes: Reserva→0, A Fazer→1, Fazendo→2,
        /// Revisão/QA→3 (ou funde em Fazendo ao migrar de 5 para 4 colunas) e Feito/Concluído→última coluna.
        /// </summary>
        public KanbanProject MigrateProjectTemplate(KanbanProject project, int newTemplateId)
        {
            var templates = GetTemplates();
            var newTemplate = templates.Find(t => t.Id == newTemplateId);
            if (newTemplate == null || project.TemplateId == newTemplateId)
            {
                return project;
            }

            var oldColumns = project.Columns.ToList();
            var newColumns = new ObservableCollection<KanbanColumn>();

            foreach (var colDef in newTemplate.Columns)
            {
                newColumns.Add(new KanbanColumn
                {
                    Title = colDef.Title,
                    WipLimit = colDef.WipLimit,
                    HeaderColor = colDef.HeaderColor,
                    Tasks = new ObservableCollection<KanbanTask>()
                });
            }

            if (newColumns.Count > 0)
            {
                int oldCount = oldColumns.Count;
                int newCount = newColumns.Count;

                for (int i = 0; i < oldCount; i++)
                {
                    var oldCol = oldColumns[i];
                    int targetIndex;

                    if (i == oldCount - 1)
                    {
                        // Last column (Feito / Concluído) always maps to the last column
                        targetIndex = newCount - 1;
                    }
                    else if (i == 0)
                    {
                        // First column (Ideias / Reserva / Backlog) always maps to index 0
                        targetIndex = 0;
                    }
                    else if (i == 1)
                    {
                        // Second column (A Fazer / Sprint Atual) always maps to index 1
                        targetIndex = Math.Min(1, newCount - 1);
                    }
                    else if (i == 2)
                    {
                        // Third column (Fazendo / Em Andamento) always maps to index 2
                        targetIndex = Math.Min(2, newCount - 1);
                    }
                    else
                    {
                        // Review / QA column (index 3 in 5-column templates):
                        // Maps to index 3 if new model has 5+ columns, or falls back to In Progress (index 2) in 4-column Model 1
                        targetIndex = newCount >= 5 ? 3 : Math.Min(2, newCount - 1);
                    }

                    var targetCol = newColumns[targetIndex];
                    foreach (var task in oldCol.Tasks)
                    {
                        task.ColumnId = targetCol.Id;
                        targetCol.Tasks.Add(task);
                    }
                }
            }

            project.TemplateId = newTemplate.Id;
            project.TemplateName = newTemplate.Name;
            project.Columns = newColumns;
            project.LastModified = DateTime.Now;

            foreach (var col in project.Columns)
            {
                col.NotifyTasksChanged();
            }

            return project;
        }

        /// <summary>
        /// Serializa o projeto em JSON indentado (<c>.kanban</c>) e atualiza o topo da lista de recentes.
        /// </summary>
        public void SaveProjectToFile(KanbanProject project, string? filePath = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    filePath = project.FilePath;
                }

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    string safeName = SanitizeFileName(project.Name);
                    filePath = Path.Combine(AppDataFolder, $"{safeName}.kanban");
                }

                project.FilePath = filePath;
                project.LastModified = DateTime.Now;

                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var options = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(project, options);
                File.WriteAllText(filePath, json);

                var template = GetTemplates().Find(t => t.Id == project.TemplateId);
                AddOrUpdateRecentProject(new RecentProject
                {
                    Title = project.Name,
                    TemplateId = project.TemplateId,
                    ModelBadge = template?.ShortName ?? $"Modelo {project.TemplateId}",
                    LastModified = project.LastModified,
                    FilePath = filePath
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving project: {ex.Message}");
            }
        }

        /// <summary>
        /// Carrega e desserializa um arquivo <c>.kanban</c> do disco, atualizando contadores WIP
        /// e promovendo o projeto para o topo dos projetos recentes.
        /// </summary>
        public KanbanProject? LoadProjectFromFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    var json = File.ReadAllText(filePath);
                    var project = JsonSerializer.Deserialize<KanbanProject>(json);
                    if (project != null)
                    {
                        project.FilePath = filePath;
                        foreach (var col in project.Columns)
                        {
                            col.NotifyTasksChanged();
                        }

                        var template = GetTemplates().Find(t => t.Id == project.TemplateId);
                        AddOrUpdateRecentProject(new RecentProject
                        {
                            Title = project.Name,
                            TemplateId = project.TemplateId,
                            ModelBadge = template?.ShortName ?? $"Modelo {project.TemplateId}",
                            LastModified = project.LastModified,
                            FilePath = filePath
                        });

                        return project;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading project: {ex.Message}");
            }
            return null;
        }

        /// <summary>Remove caracteres inválidos para nome de arquivo no Windows.</summary>
        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "projeto";
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return name.Trim();
        }

        /// <summary>
        /// Popula tarefas fictícias de demonstração conforme o modelo (1..4).
        /// Utilizado exclusivamente na tela de Prévia de Modelos e em testes/capturas CLI.
        /// </summary>
        private void PopulateTemplateTasks(KanbanProject project, int templateId, string sprintId)
        {
            if (project.Columns.Count == 0) return;

            if (templateId == 1) // Modelo 1: 4 colunas (Ideias, A Fazer, Fazendo (1), Feito)
            {
                // Coluna 0: Ideias / Reserva
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Pesquisar novos fornecedores", Priority = TaskPriority.Alta, CardColor = "#53A7E8", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Otimizar processos internos", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Propor ideias de treinamento", Priority = TaskPriority.Media, CardColor = "#59B880", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Revisar políticas da empresa", Priority = TaskPriority.Alta, IsBlocked = true, CardColor = "#EF4444", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Avaliar software de gestão", Priority = TaskPriority.Baixa, CardColor = "#53A7E8", ColumnId = project.Columns[0].Id, SprintId = sprintId });

                // Coluna 1: A Fazer (Sprint)
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Organizar documentos", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Preparar apresentação", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: B. Costa", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Revisar orçamento trimestral", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Refatorar componente de usuário", Priority = TaskPriority.Media, CardColor = "#F48B36", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Pesquisar novos mercados", Priority = TaskPriority.Media, CardColor = "#F8D149", AvatarName = "Avatar: D. Pereira", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Agendar reuniões com clientes", Priority = TaskPriority.Media, CardColor = "#59B880", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[1].Id, SprintId = sprintId });

                // Coluna 2: Fazendo (WIP: 1)
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Escrever relatório mensal", Priority = TaskPriority.Alta, StatusTag = "Ativo", CardColor = "#F8D149", ColumnId = project.Columns[2].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-2) });

                // Coluna 3: Feito
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Definir metas da semana", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 12/05", CardColor = "#59B880", ColumnId = project.Columns[3].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-3).AddHours(9), EndTime = DateTime.Today.AddDays(-1).AddHours(14).AddMinutes(30) });
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Atualizar cadastro de clientes", Priority = TaskPriority.Media, CompletedDateText = "Concluído em 11/05", CardColor = "#59B880", ColumnId = project.Columns[3].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-4).AddHours(8).AddMinutes(15), EndTime = DateTime.Today.AddDays(-3).AddHours(11) });
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Limpar caixa de entrada de e-mails", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 10/05", CardColor = "#59B880", ColumnId = project.Columns[3].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-5).AddHours(10), EndTime = DateTime.Today.AddDays(-4).AddHours(13).AddMinutes(20) });
            }
            else if (templateId == 2) // Modelo 2: 5 colunas (Ideias, A Fazer, Fazendo (1), Em Revisão (1), Feito)
            {
                // Coluna 0: Ideias
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Pesquisar novos fornecedores", Priority = TaskPriority.Alta, CardColor = "#53A7E8", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Otimizar processos internos", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Propor ideias de treinamento", Priority = TaskPriority.Media, CardColor = "#59B880", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Revisar políticas da empresa", Priority = TaskPriority.Alta, IsBlocked = true, CardColor = "#EF4444", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Avaliar software de gestão", Priority = TaskPriority.Baixa, CardColor = "#53A7E8", ColumnId = project.Columns[0].Id, SprintId = sprintId });

                // Coluna 1: A Fazer
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Organizar documentos", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Preparar apresentação", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: B. Costa", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Revisar orçamento trimestral", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[1].Id, SprintId = sprintId });

                // Coluna 2: Fazendo (WIP: 1)
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Escrever relatório mensal", Priority = TaskPriority.Alta, StatusTag = "Ativo", CardColor = "#F8D149", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[2].Id, SprintId = sprintId });

                // Coluna 3: Em Revisão (WIP: 1)
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Conferir planilha de custos", Priority = TaskPriority.Alta, StatusTag = "Em Revisão", CardColor = "#53A7E8", AvatarName = "Avatar: E. Oliveira", ColumnId = project.Columns[3].Id, SprintId = sprintId });

                // Coluna 4: Feito
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Definir metas da semana", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 12/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-3).AddHours(9), EndTime = DateTime.Today.AddDays(-1).AddHours(14).AddMinutes(30) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Atualizar cadastro de clientes", Priority = TaskPriority.Media, CompletedDateText = "Concluído em 11/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-4).AddHours(8).AddMinutes(15), EndTime = DateTime.Today.AddDays(-3).AddHours(11) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Limpar caixa de entrada de e-mails", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 10/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-5).AddHours(10), EndTime = DateTime.Today.AddDays(-4).AddHours(13).AddMinutes(20) });
            }
            else if (templateId == 3) // Modelo 3: Geral (Fazendo WIP: 3, Em Revisão WIP: 2)
            {
                // Coluna 0: Ideias
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Pesquisar novos fornecedores", Priority = TaskPriority.Alta, CardColor = "#53A7E8", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Otimizar processos internos", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Propor ideias de treinamento", Priority = TaskPriority.Media, CardColor = "#59B880", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Revisar políticas da empresa", Priority = TaskPriority.Alta, IsBlocked = true, CardColor = "#EF4444", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Avaliar software de gestão", Priority = TaskPriority.Baixa, CardColor = "#53A7E8", ColumnId = project.Columns[0].Id, SprintId = sprintId });

                // Coluna 1: A Fazer
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Organizar documentos", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Preparar apresentação", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: B. Costa", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Revisar orçamento trimestral", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[1].Id, SprintId = sprintId });

                // Coluna 2: Fazendo (WIP: 3)
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Escrever relatório mensal", Priority = TaskPriority.Alta, StatusTag = "Ativo", CardColor = "#F8D149", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[2].Id, SprintId = sprintId });
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Pesquisar novos mercados", Priority = TaskPriority.Media, StatusTag = "Ativo", CardColor = "#F8D149", AvatarName = "Avatar: D. Pereira", ColumnId = project.Columns[2].Id, SprintId = sprintId });
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Agendar reuniões com clientes", Priority = TaskPriority.Media, StatusTag = "Ativo", CardColor = "#59B880", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[2].Id, SprintId = sprintId });

                // Coluna 3: Em Revisão (WIP: 2)
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Conferir planilha de custos", Priority = TaskPriority.Alta, StatusTag = "Em Revisão", CardColor = "#53A7E8", AvatarName = "Avatar: E. Oliveira", ColumnId = project.Columns[3].Id, SprintId = sprintId });
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Aprovar material de marketing", Priority = TaskPriority.Media, StatusTag = "Aguardando Aprovação", CardColor = "#F48B36", AvatarName = "Avatar: F. Souza", ColumnId = project.Columns[3].Id, SprintId = sprintId });

                // Coluna 4: Feito
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Definir metas da semana", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 12/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-3).AddHours(9), EndTime = DateTime.Today.AddDays(-1).AddHours(14).AddMinutes(30) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Atualizar cadastro de clientes", Priority = TaskPriority.Media, CompletedDateText = "Concluído em 11/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-4).AddHours(8).AddMinutes(15), EndTime = DateTime.Today.AddDays(-3).AddHours(11) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Limpar caixa de entrada de e-mails", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 10/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-5).AddHours(10), EndTime = DateTime.Today.AddDays(-4).AddHours(13).AddMinutes(20) });
            }
            else // Modelo 4: Tech / Scrumban (Backlog, Sprint Atual, Em Andamento WIP: 3, Revisão/QA WIP: 2, Concluído)
            {
                // Coluna 0: Backlog
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Criar novas integrações de API", Priority = TaskPriority.Alta, CardColor = "#53A7E8", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Melhorar a velocidade da página principal", Priority = TaskPriority.Media, CardColor = "#F8D149", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Pesquisa de satisfação do cliente", Priority = TaskPriority.Media, CardColor = "#59B880", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Configurar ambiente de staging", Priority = TaskPriority.Critica, IsBlocked = true, CardColor = "#EF4444", ColumnId = project.Columns[0].Id, SprintId = sprintId });
                project.Columns[0].Tasks.Add(new KanbanTask { Title = "Atualizar documentação do sistema", Priority = TaskPriority.Baixa, CardColor = "#53A7E8", ColumnId = project.Columns[0].Id, SprintId = sprintId });

                // Coluna 1: Sprint Atual (A Fazer)
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Desenvolver fluxo de checkout", Priority = TaskPriority.Alta, CardColor = "#F48B36", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Design das telas do novo dashboard", Priority = TaskPriority.Media, CardColor = "#A855F7", AvatarName = "Avatar: B. Costa", ColumnId = project.Columns[1].Id, SprintId = sprintId });
                project.Columns[1].Tasks.Add(new KanbanTask { Title = "Implementar autenticação OAuth2", Priority = TaskPriority.Alta, CardColor = "#53A7E8", ColumnId = project.Columns[1].Id, SprintId = sprintId });

                // Coluna 2: Em Andamento (WIP: 3)
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Refatorar componente de usuário", Priority = TaskPriority.Media, StatusTag = "Ativo", CardColor = "#F8D149", AvatarName = "Avatar: A. Silva", ColumnId = project.Columns[2].Id, SprintId = sprintId });
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Corrigir bugs de login (iOS)", Priority = TaskPriority.Critica, StatusTag = "Ativo", CardColor = "#EF4444", AvatarName = "Avatar: D. Pereira", ColumnId = project.Columns[2].Id, SprintId = sprintId });
                project.Columns[2].Tasks.Add(new KanbanTask { Title = "Configurar CI/CD pipeline", Priority = TaskPriority.Baixa, StatusTag = "Ativo", CardColor = "#59B880", AvatarName = "Avatar: C. Martins", ColumnId = project.Columns[2].Id, SprintId = sprintId });

                // Coluna 3: Revisão / QA (WIP: 2)
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Testar API de pagamento", Priority = TaskPriority.Alta, StatusTag = "Em Revisão", CardColor = "#53A7E8", AvatarName = "Avatar: E. Oliveira", ColumnId = project.Columns[3].Id, SprintId = sprintId });
                project.Columns[3].Tasks.Add(new KanbanTask { Title = "Revisão de código: Novo checkout", Priority = TaskPriority.Media, StatusTag = "Aguardando QA", CardColor = "#F48B36", AvatarName = "Avatar: F. Souza", ColumnId = project.Columns[3].Id, SprintId = sprintId });

                // Coluna 4: Concluído
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Planejamento da Sprint 14", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 12/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-3).AddHours(9), EndTime = DateTime.Today.AddDays(-1).AddHours(14).AddMinutes(30) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Criar protótipo de alta fidelidade", Priority = TaskPriority.Media, CompletedDateText = "Concluído em 11/05", CardColor = "#A855F7", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-4).AddHours(8).AddMinutes(15), EndTime = DateTime.Today.AddDays(-3).AddHours(11) });
                project.Columns[4].Tasks.Add(new KanbanTask { Title = "Configurar servidor de banco de dados", Priority = TaskPriority.Baixa, CompletedDateText = "Concluído em 10/05", CardColor = "#59B880", ColumnId = project.Columns[4].Id, SprintId = sprintId, StartTime = DateTime.Today.AddDays(-5).AddHours(10), EndTime = DateTime.Today.AddDays(-4).AddHours(13).AddMinutes(20) });
            }

            foreach (var col in project.Columns)
            {
                col.NotifyTasksChanged();
            }
        }
    }
}
