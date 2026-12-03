using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint
{
    /// <summary>
    /// Ponto de entrada principal da aplicação WPF "Meu Kanban Sprint".
    /// Configura a cultura global pt-BR, inicializa o motor de temas/escala
    /// e oferece argumentos de linha de comando para testes automatizados e captura de telas.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Executado na inicialização da aplicação: define pt-BR como idioma global
        /// (garantindo calendários e datas no formato brasileiro), aplica tema/escala
        /// persistidos e processa eventuais flags CLI de diagnóstico.
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            // Força cultura brasileira em toda a árvore WPF (incluindo DatePicker e formatações numéricas)
            var ptBr = new CultureInfo("pt-BR");
            Thread.CurrentThread.CurrentCulture = ptBr;
            Thread.CurrentThread.CurrentUICulture = ptBr;
            CultureInfo.DefaultThreadCurrentCulture = ptBr;
            CultureInfo.DefaultThreadCurrentUICulture = ptBr;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(ptBr.IetfLanguageTag)));

            base.OnStartup(e);

            // Load persisted theme & UI scale (allow --theme / --scale CLI flags for visual verification)
            ThemeService.Initialize();

            int themeArgIdx = Array.IndexOf(e.Args, "--theme");
            if (themeArgIdx >= 0 && themeArgIdx + 1 < e.Args.Length)
            {
                ThemeService.ApplyTheme(e.Args[themeArgIdx + 1], persist: false);
            }

            int scaleArgIdx = Array.IndexOf(e.Args, "--scale");
            if (scaleArgIdx >= 0 && scaleArgIdx + 1 < e.Args.Length &&
                double.TryParse(e.Args[scaleArgIdx + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double cliScale))
            {
                ThemeService.ApplyScale(cliScale, persist: false);
            }

            int exportHelpIdx = Array.IndexOf(e.Args, "--export-help-test");
            if (exportHelpIdx >= 0 && exportHelpIdx + 1 < e.Args.Length)
            {
                HelpGuideGenerator.GenerateAndSave(e.Args[exportHelpIdx + 1]);
                Console.WriteLine($"Help guide exported to {e.Args[exportHelpIdx + 1]}");
                Shutdown(0);
                return;
            }

            int exportHtmlIdx = Array.IndexOf(e.Args, "--export-html-test");
            if (exportHtmlIdx >= 0 && exportHtmlIdx + 1 < e.Args.Length)
            {
                var projService = new ProjectService();
                var sampleProj = projService.CreateProjectFromTemplate(3, "Painel Executivo de Operações", populateSampleTasks: true);
                var doneTask = sampleProj.Columns.Last().Tasks.FirstOrDefault();
                if (doneTask != null)
                {
                    doneTask.Description = "- Consolidação dos KPIs mensais de vendas e operações.\n- Validação final com a diretoria financeira.\n- Entrega concluída dentro do prazo da sprint.";
                    doneTask.AvatarName = "C. Costa";
                    doneTask.StatusTag = "Aprovado";
                }
                var analytics = new AnalyticsService();
                var completed = analytics.GetCompletedTasks(sampleProj, null);
                var summary = analytics.CalculateSummary(sampleProj, completed, null);
                HtmlReportGenerator.ExportToHtml(e.Args[exportHtmlIdx + 1], sampleProj, null, summary);
                Console.WriteLine($"HTML report exported to {e.Args[exportHtmlIdx + 1]}");
                Shutdown(0);
                return;
            }

            int testTemplateSwitchIdx = Array.IndexOf(e.Args, "--test-template-switch");
            if (testTemplateSwitchIdx >= 0)
            {
                RunTemplateSwitchTest();
                Shutdown(0);
                return;
            }

            int testIdx = Array.IndexOf(e.Args, "--test-improvements");
            if (testIdx >= 0)
            {
                RunImprovementsTest();
                Shutdown(0);
                return;
            }

            int screenshotPlanningIdx = Array.IndexOf(e.Args, "--screenshot-planning");
            if (screenshotPlanningIdx >= 0 && screenshotPlanningIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotPlanningIdx + 1];
                CaptureSprintPlanningScreenshot(outputPath);
                return;
            }

            int screenshotAboutIdx = Array.IndexOf(e.Args, "--screenshot-about");
            if (screenshotAboutIdx >= 0 && screenshotAboutIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotAboutIdx + 1];
                CaptureAboutModalScreenshot(outputPath);
                return;
            }

            int screenshotDialogIdx = Array.IndexOf(e.Args, "--screenshot-dialog");
            if (screenshotDialogIdx >= 0 && screenshotDialogIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotDialogIdx + 1];
                string kind = screenshotDialogIdx + 2 < e.Args.Length ? e.Args[screenshotDialogIdx + 2] : "danger";
                CaptureModernDialogScreenshot(kind, outputPath);
                return;
            }

            int screenshotAllProjectsIdx = Array.IndexOf(e.Args, "--screenshot-all-projects");
            if (screenshotAllProjectsIdx >= 0 && screenshotAllProjectsIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotAllProjectsIdx + 1];
                CaptureAllProjectsModalScreenshot(outputPath);
                return;
            }

            int screenshotTemplatePreviewIdx = Array.IndexOf(e.Args, "--screenshot-template-preview");
            if (screenshotTemplatePreviewIdx >= 0 && screenshotTemplatePreviewIdx + 1 < e.Args.Length)
            {
                int templateId = 1;
                if (screenshotTemplatePreviewIdx + 2 < e.Args.Length && int.TryParse(e.Args[screenshotTemplatePreviewIdx + 2], out int tId))
                {
                    templateId = tId;
                }
                string outputPath = e.Args[screenshotTemplatePreviewIdx + 1];
                CaptureTemplatePreviewScreenshot(templateId, outputPath);
                return;
            }

            int screenshotCreateProjectIdx = Array.IndexOf(e.Args, "--screenshot-create-project");
            if (screenshotCreateProjectIdx >= 0 && screenshotCreateProjectIdx + 1 < e.Args.Length)
            {
                int templateId = 1;
                if (screenshotCreateProjectIdx + 2 < e.Args.Length && int.TryParse(e.Args[screenshotCreateProjectIdx + 2], out int tId))
                {
                    templateId = tId;
                }
                string outputPath = e.Args[screenshotCreateProjectIdx + 1];
                CaptureCreateProjectModalScreenshot(templateId, outputPath);
                return;
            }

            int screenshotReportIdx = Array.IndexOf(e.Args, "--screenshot-report");
            if (screenshotReportIdx >= 0 && screenshotReportIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotReportIdx + 1];
                CaptureReportScreenshot(outputPath);
                return;
            }

            int screenshotEmptyBoardIdx = Array.IndexOf(e.Args, "--screenshot-empty-board");
            if (screenshotEmptyBoardIdx >= 0 && screenshotEmptyBoardIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotEmptyBoardIdx + 1];
                CaptureEmptyBoardScreenshot(outputPath);
                return;
            }

            int screenshotBoardIdx = Array.IndexOf(e.Args, "--screenshot-board");
            if (screenshotBoardIdx >= 0 && screenshotBoardIdx + 2 < e.Args.Length)
            {
                int.TryParse(e.Args[screenshotBoardIdx + 1], out int modelId);
                string outputPath = e.Args[screenshotBoardIdx + 2];
                CaptureBoardScreenshot(modelId > 0 ? modelId : 4, outputPath);
                return;
            }

            int screenshotModalIdx = Array.IndexOf(e.Args, "--screenshot-modal");
            if (screenshotModalIdx >= 0 && screenshotModalIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotModalIdx + 1];
                CaptureModalScreenshot(outputPath);
                return;
            }

            int screenshotIdx = Array.IndexOf(e.Args, "--screenshot");
            if (screenshotIdx >= 0 && screenshotIdx + 1 < e.Args.Length)
            {
                string outputPath = e.Args[screenshotIdx + 1];
                CaptureHomeScreenshot(outputPath);
                return;
            }
        }

        // =========================================================================
        // ROTINAS AUXILIARES DE DIAGNÓSTICO, TESTES E CAPTURA HEADLESS DE TELAS
        // =========================================================================

        /// <summary>
        /// Renderiza a janela principal na tela inicial em modo oculto e salva uma imagem PNG.
        /// </summary>
        private void CaptureHomeScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void RunImprovementsTest()
        {
            var projectService = new ProjectService();

            // Test 1: Creating a project with populateSampleTasks: false (default for new projects)
            var newProject = projectService.CreateProject(
                templateId: 2, 
                projectName: "Projeto Autoteste Melhoria", 
                sprintName: "Sprint 01", 
                startDate: DateTime.Today, 
                endDate: DateTime.Today.AddDays(14), 
                filePath: string.Empty, 
                populateSampleTasks: false
            );

            int totalTasks = newProject.Columns.Sum(c => c.Tasks.Count);
            if (totalTasks != 0)
            {
                throw new Exception($"FAIL: New project expected 0 tasks, but found {totalTasks}");
            }
            if (newProject.Columns.Count != 5) // Template 2 has 5 columns
            {
                throw new Exception($"FAIL: Template 2 expected 5 columns, but found {newProject.Columns.Count}");
            }

            // Test 2: Saving project and checking it appears at index 0 of recent projects
            projectService.SaveProjectToFile(newProject);
            var recents = projectService.GetRecentProjects();
            if (recents.Count == 0 || recents[0].Title != "Projeto Autoteste Melhoria")
            {
                throw new Exception($"FAIL: Expected 'Projeto Autoteste Melhoria' at index 0 of recents, but got '{recents.FirstOrDefault()?.Title}'");
            }

            Console.WriteLine("PASS: Empty project creation and recent projects order verified successfully.");
        }

        private void RunTemplateSwitchTest()
        {
            var projectService = new ProjectService();

            // Start with Template 4 (5 columns) populated with sample tasks
            var project = projectService.CreateProjectFromTemplate(4, "Teste Migração", populateSampleTasks: true);
            string originalFilePath = @"C:\Temp\teste_migracao.kanban";
            project.FilePath = originalFilePath;
            int initialTaskCount = project.Columns.Sum(c => c.Tasks.Count);
            int initialDoneCount = project.Columns.Last().Tasks.Count;
            int initialInProgressPlusReview = project.Columns[2].Tasks.Count + project.Columns[3].Tasks.Count;

            // Switch from Model 4 (5 cols) -> Model 1 (4 cols)
            projectService.MigrateProjectTemplate(project, 1);
            if (project.TemplateId != 1 || project.Columns.Count != 4)
                throw new Exception("FAIL: Expected Template 1 with 4 columns.");
            if (project.FilePath != originalFilePath)
                throw new Exception("FAIL: FilePath was lost on template switch.");
            if (project.Columns.Sum(c => c.Tasks.Count) != initialTaskCount)
                throw new Exception($"FAIL: Tasks lost on 4->1 switch. Expected {initialTaskCount}, got {project.Columns.Sum(c => c.Tasks.Count)}");
            if (project.Columns.Last().Tasks.Count != initialDoneCount)
                throw new Exception("FAIL: Done tasks did not map to last column on 4->1 switch.");
            if (project.Columns[2].Tasks.Count != initialInProgressPlusReview)
                throw new Exception("FAIL: InProgress + Review tasks did not merge into Fazendo on 4->1 switch.");

            // Switch from Model 1 (4 cols) -> Model 3 (5 cols)
            projectService.MigrateProjectTemplate(project, 3);
            if (project.TemplateId != 3 || project.Columns.Count != 5)
                throw new Exception("FAIL: Expected Template 3 with 5 columns.");
            if (project.Columns.Sum(c => c.Tasks.Count) != initialTaskCount)
                throw new Exception($"FAIL: Tasks lost on 1->3 switch. Expected {initialTaskCount}, got {project.Columns.Sum(c => c.Tasks.Count)}");
            if (project.Columns.Last().Tasks.Count != initialDoneCount)
                throw new Exception("FAIL: Done tasks did not map to Feito (index 4) on 1->3 switch.");
        }

        private void CaptureSprintPlanningScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            var projectService = new ProjectService();
            var project = projectService.CreateProjectFromTemplate(1, "Meu Kanban Sprint (Foco Individual)", populateSampleTasks: true);
            window.ShowSprintPlanningSample(project);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureEmptyBoardScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            var projectService = new ProjectService();
            // New empty project (populateSampleTasks: false)
            var project = projectService.CreateProjectFromTemplate(2, "Novo Projeto Em Branco (Modelo 2)", populateSampleTasks: false);
            window.ShowKanbanBoard(project);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureBoardScreenshot(int modelId, string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            var projectService = new ProjectService();
            var project = projectService.CreateProjectFromTemplate(modelId, "Painel Kanban com Sprint", populateSampleTasks: true);
            window.ShowKanbanBoard(project);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureModalScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            var projectService = new ProjectService();
            var project = projectService.CreateProjectFromTemplate(4, "Agile Sprint Kanban Board (Scrumban)", populateSampleTasks: true);
            window.ShowModalSample(project);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureAboutModalScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            window.ShowAboutModal();

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureModernDialogScreenshot(string kind, string outputPath)
        {
            Views.ModernDialog dlg = kind == "success"
                ? new Views.ModernDialog("Projeto Salvo", "O projeto \"Sistema pessoal C#\" foi salvo com sucesso!", Views.ModernDialogType.Success)
                : new Views.ModernDialog("Excluir Projeto", "Deseja realmente excluir o projeto \"Sistema pessoal C#\"?\n\nO projeto será removido dos recentes e o arquivo local será excluído permanentemente.", Views.ModernDialogType.ConfirmDanger, "Excluir Projeto", "Cancelar");

            dlg.ShowActivated = false;
            dlg.ShowInTaskbar = false;
            dlg.Width = 540;
            dlg.Height = 320;
            dlg.Loaded += (s, e) =>
            {
                try
                {
                    dlg.Measure(new Size(540, 320));
                    dlg.Arrange(new Rect(0, 0, 540, 320));
                    dlg.UpdateLayout();

                    var renderBitmap = new RenderTargetBitmap(540, 320, 96, 96, PixelFormats.Pbgra32);
                    renderBitmap.Render(dlg);

                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                    using var fs = new FileStream(outputPath, FileMode.Create);
                    encoder.Save(fs);
                    Console.WriteLine($"Dialog screenshot saved to {outputPath}");
                }
                finally
                {
                    Shutdown(0);
                }
            };
            dlg.Show();
        }

        private void CaptureAllProjectsModalScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            window.ShowAllProjectsModal();

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureTemplatePreviewScreenshot(int templateId, string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            window.ShowTemplatePreview(templateId);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureCreateProjectModalScreenshot(int templateId, string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            window.ShowCreateProjectModal(templateId);

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        private void CaptureReportScreenshot(string outputPath)
        {
            var window = new MainWindow();
            window.ShowActivated = false;
            window.ShowInTaskbar = false;
            window.WindowStyle = WindowStyle.None;
            window.Width = 1260;
            window.Height = 760;

            var projectService = new ProjectService();
            var project = projectService.CreateProjectFromTemplate(3, "Painel Kanban com Sprint (Geral)", populateSampleTasks: true);
            var sprint2 = new Models.Sprint { Name = "Sprint 02", StartDate = DateTime.Today, EndDate = DateTime.Today.AddDays(14), IsActive = true };
            project.Sprints[0].IsActive = false;
            project.Sprints[0].IsCompleted = true;
            project.Sprints.Add(sprint2);
            project.CurrentSprintId = sprint2.Id;
            if (project.Columns.Last().Tasks.Count > 0)
            {
                project.Columns.Last().Tasks[0].SprintId = sprint2.Id;
            }
            window.ShowDoneReport(project);
            window.SprintAnalyticsViewControl.SelectAllSprints();

            window.Loaded += (s, e) =>
            {
                RenderAndSave(window, outputPath);
            };

            window.Show();
        }

        /// <summary>
        /// Renderiza qualquer Window WPF fora da tela com dimensões fixas (1260x760)
        /// e grava o resultado em PNG, encerrando o processo ao final.
        /// </summary>
        private void RenderAndSave(Window window, string outputPath)
        {
            try
            {
                window.Measure(new Size(1260, 760));
                window.Arrange(new Rect(0, 0, 1260, 760));
                window.UpdateLayout();

                var renderBitmap = new RenderTargetBitmap(1260, 760, 96, 96, PixelFormats.Pbgra32);
                renderBitmap.Render(window);

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                string? dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                {
                    encoder.Save(fs);
                }

                Console.WriteLine($"Screenshot saved successfully to {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error capturing screenshot: {ex.Message}");
            }
            finally
            {
                Shutdown(0);
            }
        }
    }
}
