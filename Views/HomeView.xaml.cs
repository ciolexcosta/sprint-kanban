using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Microsoft.Win32;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;
using Path = System.IO.Path;

namespace MeuKanbanSprint.Views
{
    /// <summary>
    /// Tela inicial da aplicação ("Meu Kanban Sprint").
    /// Responsável por exibir projetos recentes com paginação e busca completa ("Ver todos"),
    /// cartões dos 4 modelos Kanban, seletor de Tema, controle de escala de fonte (A-/A+),
    /// modal "Configurar Novo Projeto", modal "Sobre o Aplicativo" e abertura do Guia de Ajuda HTML.
    /// </summary>
    public partial class HomeView : UserControl
    {
        private readonly ProjectService _projectService = new();
        private string _selectedSaveDirectory;
        private bool _isUpdatingDatesProgrammatically = false;
        private bool _isSyncingThemeDropdown = false;
        private int _recentPageIndex = 0;
        private const int RecentPageSize = 3;

        /// <summary>Disparado quando o usuário abre um projeto existente ou recém-criado.</summary>
        public event Action<KanbanProject>? OpenProjectRequested;
        /// <summary>Disparado quando o usuário aciona a criação de um novo projeto.</summary>
        public event Action? CreateNewProjectRequested;
        /// <summary>Disparado ao clicar em "Usar Modelo 1..4" para abrir a tela de prévia interativa.</summary>
        public event Action<int>? PreviewTemplateRequested;

        public HomeView()
        {
            _selectedSaveDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "MeuKanban"
            );

            InitializeComponent();

            InitializeThemeSelector();

            // Initialize default dates
            _isUpdatingDatesProgrammatically = true;
            DpSprintStartDate.SelectedDate = DateTime.Today;
            DpSprintEndDate.SelectedDate = DateTime.Today.AddDays(14);
            _isUpdatingDatesProgrammatically = false;

            UpdateTemplateSummary(1);
            UpdateSaveFilePathDisplay();

            RenderRecentProjects();
            SyncFontScaleControls();

            ThemeService.ScaleChanged += _ => SyncFontScaleControls();
            ThemeService.ThemeChanged += _ =>
            {
                RenderRecentProjects();
                if (CmbNewProjectTemplate?.SelectedItem is ComboBoxItem sel && int.TryParse(sel.Tag?.ToString(), out int tId))
                {
                    UpdateTemplateSummary(tId);
                }
                else
                {
                    UpdateTemplateSummary(1);
                }
            };
        }

        /// <summary>Popula dinamicamente o ComboBox de temas a partir de <see cref="ThemeService.AvailableThemes"/>.</summary>
        private void InitializeThemeSelector()
        {
            if (CmbThemeSelector == null) return;
            _isSyncingThemeDropdown = true;
            CmbThemeSelector.Items.Clear();

            ComboBoxItem? selected = null;
            foreach (var theme in ThemeService.AvailableThemes)
            {
                var item = new ComboBoxItem
                {
                    Content = theme.DisplayName,
                    Tag = theme.Key
                };
                CmbThemeSelector.Items.Add(item);
                if (theme.Key.Equals(ThemeService.CurrentThemeKey, StringComparison.OrdinalIgnoreCase))
                {
                    selected = item;
                }
            }
            CmbThemeSelector.SelectedItem = selected ?? (CmbThemeSelector.Items.Count > 0 ? CmbThemeSelector.Items[0] : null);
            _isSyncingThemeDropdown = false;
        }

        private void CmbThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isSyncingThemeDropdown) return;
            if (CmbThemeSelector.SelectedItem is ComboBoxItem item && item.Tag is string themeKey)
            {
                ThemeService.ApplyTheme(themeKey, persist: true);
            }
        }

        /// <summary>Atualiza a porcentagem exibida e habilita/desabilita A- e A+ conforme os limites seguros (95%..115%).</summary>
        private void SyncFontScaleControls()
        {
            if (BtnFontReset != null)
            {
                BtnFontReset.Content = $"{ThemeService.CurrentScalePercent}%";
            }
            if (BtnFontDecrease != null)
            {
                BtnFontDecrease.IsEnabled = ThemeService.CanDecreaseScale;
                BtnFontDecrease.Opacity = ThemeService.CanDecreaseScale ? 1.0 : 0.35;
            }
            if (BtnFontIncrease != null)
            {
                BtnFontIncrease.IsEnabled = ThemeService.CanIncreaseScale;
                BtnFontIncrease.Opacity = ThemeService.CanIncreaseScale ? 1.0 : 0.35;
            }
        }

        private void BtnFontDecrease_Click(object sender, RoutedEventArgs e) => ThemeService.DecreaseScale();
        private void BtnFontIncrease_Click(object sender, RoutedEventArgs e) => ThemeService.IncreaseScale();
        private void BtnFontReset_Click(object sender, RoutedEventArgs e) => ThemeService.ResetScale();

        public void RefreshRecentProjects(bool resetPage = false)
        {
            if (resetPage) _recentPageIndex = 0;
            RenderRecentProjects();
            if (AllProjectsModalBackdrop != null && AllProjectsModalBackdrop.Visibility == Visibility.Visible)
            {
                RenderAllProjectsModal();
            }
        }

        /// <summary>
        /// Renderiza a grade de projetos recentes da página atual (3 por página),
        /// gerencia os indicadores de paginação e exibe o estado vazio quando não há projetos salvos.
        /// </summary>
        private void RenderRecentProjects()
        {
            if (GridRecentProjects == null) return;
            GridRecentProjects.Children.Clear();
            StackRecentPageDots?.Children.Clear();

            var recentProjects = _projectService.GetRecentProjects();
            int total = recentProjects.Count;

            // Update count badge & pagination bar visibility
            if (TxtRecentCount != null)
            {
                TxtRecentCount.Text = total == 1 ? "1 projeto" : $"{total} projetos";
            }
            if (BrdRecentCountPill != null)
            {
                BrdRecentCountPill.Visibility = total > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            if (GridRecentPaginationBar != null)
            {
                GridRecentPaginationBar.Visibility = total > 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            if (TxtViewAllProjectsLabel != null)
            {
                TxtViewAllProjectsLabel.Text = total > 3 ? $"Ver todos ({total})" : "Ver todos os projetos";
            }

            if (total == 0)
            {
                if (PanelPaginationControls != null) PanelPaginationControls.Visibility = Visibility.Collapsed;

                var emptyBorder = new Border
                {
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(24, 32, 24, 32),
                    BorderThickness = new Thickness(1)
                };
                emptyBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                emptyBorder.SetResourceReference(Border.BorderBrushProperty, "BorderSubtleBrush");

                var emptyText = new TextBlock
                {
                    Text = "Nenhum projeto recente. Clique em \"+ Novo Projeto\" ou escolha um modelo abaixo para começar.",
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                emptyText.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
                emptyBorder.Child = emptyText;
                Grid.SetColumn(emptyBorder, 0);
                Grid.SetColumnSpan(emptyBorder, 5);
                GridRecentProjects.Children.Add(emptyBorder);
                return;
            }

            int totalPages = (int)Math.Ceiling(total / (double)RecentPageSize);
            if (_recentPageIndex >= totalPages) _recentPageIndex = totalPages - 1;
            if (_recentPageIndex < 0) _recentPageIndex = 0;

            int startIdx = _recentPageIndex * RecentPageSize;
            var pageItems = recentProjects.Skip(startIdx).Take(RecentPageSize).ToList();
            int endIdx = startIdx + pageItems.Count;

            for (int i = 0; i < pageItems.Count; i++)
            {
                var card = CreateRecentProjectCard(pageItems[i]);
                Grid.SetColumn(card, i * 2);
                GridRecentProjects.Children.Add(card);
            }

            // Show pagination bar controls below cards
            bool hasMultiplePages = totalPages > 1;
            if (TxtRecentPageInfo != null)
            {
                TxtRecentPageInfo.Text = hasMultiplePages
                    ? $"Mostrando {startIdx + 1}–{endIdx} de {total} projetos (Página {_recentPageIndex + 1} de {totalPages})"
                    : (total == 1 ? "Mostrando 1 projeto" : $"Mostrando {total} de {total} projetos");
            }
            if (PanelPaginationControls != null)
            {
                PanelPaginationControls.Visibility = hasMultiplePages ? Visibility.Visible : Visibility.Collapsed;
            }
            if (BtnRecentPrev != null)
            {
                BtnRecentPrev.IsEnabled = _recentPageIndex > 0;
                BtnRecentPrev.Opacity = _recentPageIndex > 0 ? 1.0 : 0.45;
            }
            if (BtnRecentNext != null)
            {
                BtnRecentNext.IsEnabled = _recentPageIndex < totalPages - 1;
                BtnRecentNext.Opacity = _recentPageIndex < totalPages - 1 ? 1.0 : 0.45;
            }
            if (StackRecentPageDots != null && hasMultiplePages)
            {
                for (int page = 0; page < totalPages; page++)
                {
                    int targetPage = page;
                    bool isActive = page == _recentPageIndex;
                    var dot = new Border
                    {
                        Width = isActive ? 24 : 9,
                        Height = 9,
                        CornerRadius = new CornerRadius(4.5),
                        Margin = new Thickness(4, 0, 4, 0),
                        Cursor = Cursors.Hand,
                        ToolTip = $"Ir para página {page + 1} de {totalPages}"
                    };
                    if (isActive)
                    {
                        string activeDotHex = ThemeService.IsNeonTheme ? ThemeService.CurrentTheme.NeonAccentHex : "#10B981";
                        dot.Background = (Brush)new BrushConverter().ConvertFromString(activeDotHex)!;
                    }
                    else
                    {
                        dot.SetResourceReference(Border.BackgroundProperty, "DotInactiveBrush");
                    }
                    dot.MouseLeftButtonUp += (s, e) =>
                    {
                        _recentPageIndex = targetPage;
                        RenderRecentProjects();
                    };
                    StackRecentPageDots.Children.Add(dot);
                }
            }
        }

        private void BtnRecentPrev_Click(object sender, RoutedEventArgs e)
        {
            if (_recentPageIndex > 0)
            {
                _recentPageIndex--;
                RenderRecentProjects();
            }
        }

        private void BtnRecentNext_Click(object sender, RoutedEventArgs e)
        {
            var total = _projectService.GetRecentProjects().Count;
            int totalPages = (int)Math.Ceiling(total / (double)RecentPageSize);
            if (_recentPageIndex < totalPages - 1)
            {
                _recentPageIndex++;
                RenderRecentProjects();
            }
        }

        private FrameworkElement CreateRecentProjectCard(RecentProject project)
        {
            var border = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(22, 20, 22, 20)
            };
            border.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
            border.SetResourceReference(Border.BorderBrushProperty, "BorderCardBrush");

            border.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 16,
                ShadowDepth = 2,
                Direction = 270,
                Opacity = 0.08,
                Color = Colors.Black
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top Row: Title + Delete Button
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var txtTitle = new TextBlock
            {
                Text = project.Title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 44,
                Margin = new Thickness(0, 0, 8, 0)
            };
            txtTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            Grid.SetColumn(txtTitle, 0);
            headerGrid.Children.Add(txtTitle);

            var trashIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M3,5 H13 M5,5 V3.5 A0.8,0.8 0 0 1 5.8,2.7 H10.2 A0.8,0.8 0 0 1 11,3.5 V5 M12,5 V12.5 A1.2,1.2 0 0 1 10.8,13.7 H5.2 A1.2,1.2 0 0 1 4,12.5 V5 M6.7,7.5 V11.2 M9.3,7.5 V11.2"),
                StrokeThickness = 1.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform
            };
            trashIcon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1)
            });

            var btnDelete = new Button
            {
                Content = trashIcon,
                Style = (Style)FindResource("CardDeleteIconButton"),
                ToolTip = "Excluir projeto",
                Tag = project
            };
            btnDelete.Click += (s, e) =>
            {
                DeleteSelectedRecentProject(project);
            };
            Grid.SetColumn(btnDelete, 1);
            headerGrid.Children.Add(btnDelete);

            Grid.SetRow(headerGrid, 0);
            grid.Children.Add(headerGrid);

            // Badge with template icon
            var badgeBorder = new Border
            {
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 4, 8, 4),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 4, 0, 18)
            };
            badgeBorder.SetResourceReference(Border.BackgroundProperty, "BadgeBgBrush");

            var badgeStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            badgeStack.Children.Add(GetBadgeIconForTemplate(project.TemplateId));

            var txtBadge = new TextBlock
            {
                Text = project.ModelBadge,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            txtBadge.SetResourceReference(TextBlock.ForegroundProperty, "BadgeFgBrush");
            badgeStack.Children.Add(txtBadge);
            badgeBorder.Child = badgeStack;
            Grid.SetRow(badgeBorder, 1);
            grid.Children.Add(badgeBorder);

            // Bottom Row
            var bottomGrid = new Grid();
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var timeStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var txtModLabel = new TextBlock { Text = "Último modificado:", FontSize = 12 };
            txtModLabel.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            var txtModDate = new TextBlock { Text = project.FormattedLastModified, FontSize = 12, FontWeight = FontWeights.Medium };
            txtModDate.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            timeStack.Children.Add(txtModLabel);
            timeStack.Children.Add(txtModDate);
            Grid.SetColumn(timeStack, 0);
            bottomGrid.Children.Add(timeStack);

            var btnOpen = new Button
            {
                Content = "Abrir",
                Style = (Style)FindResource("CardOpenButton"),
                Tag = project
            };
            btnOpen.Click += (s, e) =>
            {
                OpenSelectedRecentProject(project);
            };
            Grid.SetColumn(btnOpen, 1);
            bottomGrid.Children.Add(btnOpen);

            Grid.SetRow(bottomGrid, 2);
            grid.Children.Add(bottomGrid);

            border.Child = grid;
            return border;
        }

        private UIElement GetBadgeIconForTemplate(int templateId)
        {
            var canvas = new Canvas { Width = 14, Height = 12, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            bool isNeon = ThemeService.IsNeonTheme;
            var theme = ThemeService.CurrentTheme;
            Brush Pick(string fallbackHex, bool secondary = false)
            {
                string hex = isNeon ? (secondary ? theme.NeonMutedHex : theme.NeonAccentHex) : fallbackHex;
                return (Brush)new BrushConverter().ConvertFromString(hex)!;
            }

            if (templateId == 1)
            {
                var r1 = new Rectangle { Width = 4.5, Height = 11, Fill = Pick("#2ECC71"), RadiusX = 1.5, RadiusY = 1.5 };
                Canvas.SetLeft(r1, 1); Canvas.SetTop(r1, 0.5);
                var r2 = new Rectangle { Width = 4.5, Height = 11, Fill = Pick("#27AE60", secondary: true), RadiusX = 1.5, RadiusY = 1.5 };
                Canvas.SetLeft(r2, 7.5); Canvas.SetTop(r2, 0.5);
                canvas.Children.Add(r1); canvas.Children.Add(r2);
            }
            else if (templateId == 2)
            {
                var e1 = new Ellipse { Width = 4, Height = 4, Fill = Pick("#3498DB") };
                Canvas.SetLeft(e1, 1); Canvas.SetTop(e1, 6);
                var e2 = new Ellipse { Width = 6, Height = 6, Fill = Pick("#2980B9", secondary: true) };
                Canvas.SetLeft(e2, 7); Canvas.SetTop(e2, 3);
                canvas.Children.Add(e1); canvas.Children.Add(e2);
            }
            else if (templateId == 3)
            {
                var r1 = new Rectangle { Width = 5, Height = 5, Fill = Pick("#E67E22"), RadiusX = 1, RadiusY = 1 };
                Canvas.SetLeft(r1, 0); Canvas.SetTop(r1, 0);
                var r2 = new Rectangle { Width = 5, Height = 5, Fill = Pick("#F39C12", secondary: true), RadiusX = 1, RadiusY = 1 };
                Canvas.SetLeft(r2, 8); Canvas.SetTop(r2, 0);
                var r3 = new Rectangle { Width = 5, Height = 5, Fill = Pick("#D35400"), RadiusX = 1, RadiusY = 1 };
                Canvas.SetLeft(r3, 4); Canvas.SetTop(r3, 7);
                canvas.Children.Add(r1); canvas.Children.Add(r2); canvas.Children.Add(r3);
            }
            else
            {
                var e1 = new Ellipse { Width = 4, Height = 4, Fill = Pick("#3498DB") };
                Canvas.SetLeft(e1, 0); Canvas.SetTop(e1, 7);
                var e2 = new Ellipse { Width = 4, Height = 4, Fill = Pick("#2980B9", secondary: true) };
                Canvas.SetLeft(e2, 10); Canvas.SetTop(e2, 7);
                var e3 = new Ellipse { Width = 5, Height = 5, Fill = Pick("#1E3A8A") };
                Canvas.SetLeft(e3, 5); Canvas.SetTop(e3, 0);
                canvas.Children.Add(e1); canvas.Children.Add(e2); canvas.Children.Add(e3);
            }
            return canvas;
        }

        private void OpenSelectedRecentProject(RecentProject recent)
        {
            KanbanProject? project = null;
            if (!string.IsNullOrEmpty(recent.FilePath) && File.Exists(recent.FilePath))
            {
                project = _projectService.LoadProjectFromFile(recent.FilePath);
            }

            if (project == null)
            {
                // If it's one of the initial demo projects, load demo data, otherwise empty
                bool isDemo = recent.Title.Contains("Marketing") || recent.Title.Contains("Componente") || recent.Title.Contains("Documentação");
                project = _projectService.CreateProject(recent.TemplateId, recent.Title, "Sprint 01", DateTime.Today, DateTime.Today.AddDays(14), recent.FilePath, populateSampleTasks: isDemo);
            }

            // Put it at front of recent projects
            _projectService.AddOrUpdateRecentProject(new RecentProject
            {
                Title = project.Name,
                TemplateId = project.TemplateId,
                ModelBadge = recent.ModelBadge,
                LastModified = DateTime.Now,
                FilePath = project.FilePath
            });

            CloseAllProjectsModal();
            RefreshRecentProjects(resetPage: true);
            OpenProjectRequested?.Invoke(project);
        }

        private void DeleteSelectedRecentProject(RecentProject recent)
        {
            bool confirmed = ModernDialog.ConfirmDanger(
                "Excluir Projeto",
                $"Deseja realmente excluir o projeto \"{recent.Title}\"?\n\nO projeto será removido dos recentes e o arquivo local será excluído permanentemente.",
                confirmText: "Excluir Projeto",
                cancelText: "Cancelar");

            if (confirmed)
            {
                _projectService.DeleteRecentProject(recent, deleteFile: true);
                RefreshRecentProjects();
            }
        }

        #region All Projects Modal ("Ver todos")

        public void OpenAllProjectsModal()
        {
            TxtSearchProjects.Text = string.Empty;
            TxtSearchProjectsPlaceholder.Visibility = Visibility.Visible;
            AllProjectsModalBackdrop.Visibility = Visibility.Visible;
            RenderAllProjectsModal();
            TxtSearchProjects.Focus();
        }

        private void CloseAllProjectsModal()
        {
            if (AllProjectsModalBackdrop != null)
            {
                AllProjectsModalBackdrop.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnViewAllProjects_Click(object sender, RoutedEventArgs e) => OpenAllProjectsModal();
        private void BtnCloseAllProjectsModal_Click(object sender, RoutedEventArgs e) => CloseAllProjectsModal();
        private void AllProjectsModalBackdrop_MouseDown(object sender, MouseButtonEventArgs e) => CloseAllProjectsModal();
        private void AllProjectsModalContent_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

        private void BtnAllProjectsCreateNew_Click(object sender, RoutedEventArgs e)
        {
            CloseAllProjectsModal();
            OpenCreateProjectModal();
        }

        private void TxtSearchProjects_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtSearchProjectsPlaceholder != null)
            {
                TxtSearchProjectsPlaceholder.Visibility = string.IsNullOrEmpty(TxtSearchProjects.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            RenderAllProjectsModal();
        }

        private void AllProjectsViewMode_Checked(object sender, RoutedEventArgs e)
        {
            if (GridAllProjectsContainer == null) return;
            RenderAllProjectsModal();
        }

        private void RenderAllProjectsModal()
        {
            if (GridAllProjectsContainer == null) return;
            GridAllProjectsContainer.Children.Clear();
            GridAllProjectsContainer.RowDefinitions.Clear();
            GridAllProjectsContainer.ColumnDefinitions.Clear();

            var allProjects = _projectService.GetRecentProjects();
            string query = TxtSearchProjects?.Text?.Trim() ?? string.Empty;

            var filtered = string.IsNullOrWhiteSpace(query)
                ? allProjects
                : allProjects.Where(p =>
                    p.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    p.ModelBadge.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

            if (TxtAllProjectsSubtitle != null)
            {
                TxtAllProjectsSubtitle.Text = string.IsNullOrWhiteSpace(query)
                    ? $"{allProjects.Count} {(allProjects.Count == 1 ? "projeto salvo" : "projetos salvos")} — clique para abrir ou gerenciar"
                    : $"Mostrando {filtered.Count} de {allProjects.Count} projetos";
            }

            if (filtered.Count == 0)
            {
                var emptyMsg = new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(query)
                        ? "Nenhum projeto salvo ainda."
                        : $"Nenhum projeto encontrado para \"{query}\".",
                    FontSize = 14,
                    Foreground = (Brush)new BrushConverter().ConvertFromString("#6B778C")!,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 48, 0, 48)
                };
                GridAllProjectsContainer.Children.Add(emptyMsg);
                return;
            }

            bool isListMode = RbAllProjectsList?.IsChecked == true;
            if (isListMode)
            {
                var listStack = new StackPanel();
                foreach (var p in filtered)
                {
                    listStack.Children.Add(CreateCompactProjectListRow(p));
                }
                GridAllProjectsContainer.Children.Add(listStack);
            }
            else
            {
                // 2-column responsive grid
                GridAllProjectsContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                GridAllProjectsContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                GridAllProjectsContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                int rows = (int)Math.Ceiling(filtered.Count / 2.0);
                for (int r = 0; r < rows; r++)
                {
                    GridAllProjectsContainer.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                for (int i = 0; i < filtered.Count; i++)
                {
                    var card = CreateRecentProjectCard(filtered[i]);
                    if (card is Border b)
                    {
                        b.Margin = new Thickness(0, 0, 0, 14);
                    }
                    Grid.SetRow(card, i / 2);
                    Grid.SetColumn(card, (i % 2) * 2);
                    GridAllProjectsContainer.Children.Add(card);
                }
            }
        }

        private FrameworkElement CreateCompactProjectListRow(RecentProject project)
        {
            var rowBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 8)
            };
            rowBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
            rowBorder.SetResourceReference(Border.BorderBrushProperty, "BorderCardBrush");

            var rowGrid = new Grid();
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Left: Title + Model badge
            var leftStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            var rowTitle = new TextBlock
            {
                Text = project.Title,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            rowTitle.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
            leftStack.Children.Add(rowTitle);

            var badgeBorder = new Border
            {
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(7, 2, 7, 2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 4, 0, 0)
            };
            badgeBorder.SetResourceReference(Border.BackgroundProperty, "BadgeBgBrush");
            var badgeStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            badgeStack.Children.Add(GetBadgeIconForTemplate(project.TemplateId));
            var badgeTxt = new TextBlock
            {
                Text = project.ModelBadge,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            badgeTxt.SetResourceReference(TextBlock.ForegroundProperty, "BadgeFgBrush");
            badgeStack.Children.Add(badgeTxt);
            badgeBorder.Child = badgeStack;
            leftStack.Children.Add(badgeBorder);

            Grid.SetColumn(leftStack, 0);
            rowGrid.Children.Add(leftStack);

            // Middle: Last Modified
            var dateStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
            var modLbl = new TextBlock
            {
                Text = "Modificado em",
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            modLbl.SetResourceReference(TextBlock.ForegroundProperty, "TextPlaceholderBrush");
            dateStack.Children.Add(modLbl);

            var modVal = new TextBlock
            {
                Text = project.FormattedLastModified,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            modVal.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
            dateStack.Children.Add(modVal);
            Grid.SetColumn(dateStack, 1);
            rowGrid.Children.Add(dateStack);

            // Open button
            var btnOpen = new Button
            {
                Content = "Abrir",
                Style = (Style)FindResource("CardOpenButton"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            btnOpen.Click += (s, e) => OpenSelectedRecentProject(project);
            Grid.SetColumn(btnOpen, 2);
            rowGrid.Children.Add(btnOpen);

            // Delete icon button
            var trashIcon = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M3,5 H13 M5,5 V3.5 A0.8,0.8 0 0 1 5.8,2.7 H10.2 A0.8,0.8 0 0 1 11,3.5 V5 M12,5 V12.5 A1.2,1.2 0 0 1 10.8,13.7 H5.2 A1.2,1.2 0 0 1 4,12.5 V5 M6.7,7.5 V11.2 M9.3,7.5 V11.2"),
                StrokeThickness = 1.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform
            };
            trashIcon.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground")
            {
                RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1)
            });

            var btnDelete = new Button
            {
                Content = trashIcon,
                Style = (Style)FindResource("CardDeleteIconButton"),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Excluir projeto"
            };
            btnDelete.Click += (s, e) => DeleteSelectedRecentProject(project);
            Grid.SetColumn(btnDelete, 3);
            rowGrid.Children.Add(btnDelete);

            rowBorder.Child = rowGrid;
            return rowBorder;
        }

        #endregion

        #region Create Project Modal Handling

        /// <summary>
        /// Abre o modal "Configurar Novo Projeto", pré-selecionando o modelo desejado (quando vindo da prévia),
        /// limpando campos anteriores e inicializando as datas da primeira sprint.
        /// </summary>
        public void OpenCreateProjectModal(int? templateId = null)
        {
            TxtNewProjectName.Text = string.Empty;
            TxtNewProjectNamePlaceholder.Visibility = Visibility.Visible;
            TxtProjectNameError.Visibility = Visibility.Collapsed;

            TxtFirstSprintName.Text = "Sprint 01";

            RbDuration2Weeks.IsChecked = true;
            ApplyDurationPreset(14);

            if (templateId.HasValue)
            {
                SelectTemplateInDropdown(templateId.Value);
            }
            else
            {
                SelectTemplateInDropdown(1);
            }

            UpdateSaveFilePathDisplay();

            CreateProjectBackdrop.Visibility = Visibility.Visible;
            TxtNewProjectName.Focus();
        }

        public void CloseCreateProjectModal()
        {
            CreateProjectBackdrop.Visibility = Visibility.Collapsed;
        }

        private void SelectTemplateInDropdown(int templateId)
        {
            foreach (ComboBoxItem item in CmbNewProjectTemplate.Items)
            {
                if (item.Tag?.ToString() == templateId.ToString())
                {
                    CmbNewProjectTemplate.SelectedItem = item;
                    break;
                }
            }
        }

        private void UpdateTemplateSummary(int templateId)
        {
            if (_projectService == null || TxtModelSummaryTitle == null) return;
            var templates = _projectService.GetTemplates();
            var template = templates.Find(t => t.Id == templateId);
            if (template == null) return;

            TxtModelSummaryTitle.Text = template.Name;
            TxtModelSummarySubtitle.Text = template.Subtitle;

            bool isNeon = ThemeService.IsNeonTheme;
            string neonAccent = ThemeService.CurrentTheme.NeonAccentHex;
            try
            {
                BrdModelColorPill.Background = (Brush)new BrushConverter().ConvertFromString(isNeon ? neonAccent : template.CardBackground)!;
            }
            catch
            {
                BrdModelColorPill.Background = new SolidColorBrush(Color.FromRgb(91, 186, 111));
            }

            WrapModelColumnsPreview.Children.Clear();

            foreach (var col in template.Columns)
            {
                var colBorder = new Border
                {
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 8, 6),
                    SnapsToDevicePixels = true
                };
                colBorder.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                colBorder.SetResourceReference(Border.BorderBrushProperty, "BorderSubtleBrush");

                var stack = new StackPanel { Orientation = Orientation.Horizontal };

                var dot = new Border
                {
                    Width = 8,
                    Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Background = (Brush)new BrushConverter().ConvertFromString(isNeon ? neonAccent : col.HeaderColor)!,
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                stack.Children.Add(dot);

                var titleBlock = new TextBlock
                {
                    Text = col.Title,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                titleBlock.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                stack.Children.Add(titleBlock);

                var wipBorder = new Border
                {
                    CornerRadius = new CornerRadius(4),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 1, 6, 1),
                    VerticalAlignment = VerticalAlignment.Center
                };

                var wipBlock = new TextBlock
                {
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold
                };

                if (col.WipLimit.HasValue)
                {
                    wipBorder.SetResourceReference(Border.BackgroundProperty, "WipChipBgBrush");
                    wipBorder.SetResourceReference(Border.BorderBrushProperty, "WipChipBorderBrush");
                    wipBlock.SetResourceReference(TextBlock.ForegroundProperty, "WipChipFgBrush");
                    wipBlock.Text = $"WIP: {col.WipLimit.Value}";
                }
                else
                {
                    wipBorder.SetResourceReference(Border.BackgroundProperty, "BadgeBgBrush");
                    wipBorder.BorderBrush = Brushes.Transparent;
                    wipBlock.SetResourceReference(TextBlock.ForegroundProperty, "BadgeFgBrush");
                    wipBlock.Text = "Livre";
                }

                wipBorder.Child = wipBlock;
                stack.Children.Add(wipBorder);

                colBorder.Child = stack;
                WrapModelColumnsPreview.Children.Add(colBorder);
            }
        }

        private string GetSanitizedFileName()
        {
            string name = TxtNewProjectName?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(name))
            {
                name = "projeto";
            }

            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            return $"{name}.kanban";
        }

        private void UpdateSaveFilePathDisplay()
        {
            if (TxtSaveFilePath == null) return;

            string fileName = GetSanitizedFileName();
            string fullPath = Path.Combine(_selectedSaveDirectory, fileName);

            string docsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string displayText;

            if (fullPath.StartsWith(docsPath, StringComparison.OrdinalIgnoreCase))
            {
                string relative = fullPath.Substring(docsPath.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                displayText = $"Documentos/{relative.Replace('\\', '/')}";
            }
            else
            {
                displayText = fullPath.Replace('\\', '/');
            }

            TxtSaveFilePath.Text = displayText;
            TxtSaveFilePath.ToolTip = fullPath;
        }

        private void CreateProjectBackdrop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == CreateProjectBackdrop)
            {
                CloseCreateProjectModal();
            }
        }

        private void ModalContent_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void BtnCloseCreateProjectModal_Click(object sender, RoutedEventArgs e)
        {
            CloseCreateProjectModal();
        }

        private void TxtNewProjectName_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtNewProjectNamePlaceholder != null)
            {
                TxtNewProjectNamePlaceholder.Visibility = string.IsNullOrEmpty(TxtNewProjectName.Text)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (!string.IsNullOrWhiteSpace(TxtNewProjectName.Text) && TxtProjectNameError != null)
            {
                TxtProjectNameError.Visibility = Visibility.Collapsed;
            }

            UpdateSaveFilePathDisplay();
        }

        private void CmbNewProjectTemplate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbNewProjectTemplate.SelectedItem is ComboBoxItem item &&
                int.TryParse(item.Tag?.ToString(), out int templateId))
            {
                UpdateTemplateSummary(templateId);
            }
        }

        private void DurationPreset_Checked(object sender, RoutedEventArgs e)
        {
            if (sender == RbDuration1Week)
            {
                ApplyDurationPreset(7);
            }
            else if (sender == RbDuration2Weeks)
            {
                ApplyDurationPreset(14);
            }
        }

        private void ApplyDurationPreset(int days)
        {
            if (DpSprintStartDate == null || DpSprintEndDate == null) return;
            _isUpdatingDatesProgrammatically = true;
            DateTime start = DpSprintStartDate.SelectedDate ?? DateTime.Today;
            DpSprintStartDate.SelectedDate = start;
            DpSprintEndDate.SelectedDate = start.AddDays(days);
            _isUpdatingDatesProgrammatically = false;
        }

        private void DpSprintStartDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingDatesProgrammatically) return;

            if (DpSprintStartDate.SelectedDate.HasValue)
            {
                if (RbDuration1Week.IsChecked == true)
                {
                    ApplyDurationPreset(7);
                }
                else if (RbDuration2Weeks.IsChecked == true)
                {
                    ApplyDurationPreset(14);
                }
            }
        }

        private void DpSprintEndDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingDatesProgrammatically) return;

            if (RbDuration1Week.IsChecked == true || RbDuration2Weeks.IsChecked == true)
            {
                RbDurationCustom.IsChecked = true;
            }
        }

        private void BtnChangeSaveDirectory_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "Selecionar pasta para salvar o projeto",
                InitialDirectory = _selectedSaveDirectory
            };

            if (dialog.ShowDialog() == true)
            {
                _selectedSaveDirectory = dialog.FolderName;
                UpdateSaveFilePathDisplay();
            }
        }

        private void BtnCreateAndOpenBoard_Click(object sender, RoutedEventArgs e)
        {
            string projectName = TxtNewProjectName.Text.Trim();
            if (string.IsNullOrWhiteSpace(projectName))
            {
                TxtProjectNameError.Visibility = Visibility.Visible;
                TxtNewProjectName.Focus();
                return;
            }

            int templateId = 1;
            if (CmbNewProjectTemplate.SelectedItem is ComboBoxItem item &&
                int.TryParse(item.Tag?.ToString(), out int parsedId))
            {
                templateId = parsedId;
            }

            string sprintName = string.IsNullOrWhiteSpace(TxtFirstSprintName.Text)
                ? "Sprint 01"
                : TxtFirstSprintName.Text.Trim();

            DateTime startDate = DpSprintStartDate.SelectedDate ?? DateTime.Today;
            DateTime endDate = DpSprintEndDate.SelectedDate ?? DateTime.Today.AddDays(14);
            string fullPath = Path.Combine(_selectedSaveDirectory, GetSanitizedFileName());

            // CREATE NEW EMPTY PROJECT (populateSampleTasks: false)
            var project = _projectService.CreateProject(
                templateId,
                projectName,
                sprintName,
                startDate,
                endDate,
                fullPath,
                populateSampleTasks: false
            );

            // Save to disk immediately and register in front of Recent Projects
            _projectService.SaveProjectToFile(project, fullPath);

            // Refresh recent projects UI so it appears right IN FRONT (index 0)
            RefreshRecentProjects(resetPage: true);

            CloseCreateProjectModal();

            OpenProjectRequested?.Invoke(project);
        }

        #endregion

        #region Home View Navigation and Existing Actions

        private void BtnCreateNewProject_Click(object sender, RoutedEventArgs e)
        {
            CreateNewProjectRequested?.Invoke();
            OpenCreateProjectModal();
        }

        private void BtnOpenExistingProject_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Abrir Projeto Existente",
                Filter = "Arquivos Kanban (*.kanban;*.json)|*.kanban;*.json|Todos os Arquivos (*.*)|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() == true)
            {
                string selectedPath = dialog.FileName;
                var project = _projectService.LoadProjectFromFile(selectedPath);
                if (project == null)
                {
                    string projectName = Path.GetFileNameWithoutExtension(selectedPath);
                    project = _projectService.CreateProjectFromTemplate(1, projectName, populateSampleTasks: false);
                    project.FilePath = selectedPath;
                    _projectService.SaveProjectToFile(project, selectedPath);
                }

                RefreshRecentProjects(resetPage: true);
                OpenProjectRequested?.Invoke(project);
            }
        }

        private void BtnUseTemplate_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && int.TryParse(button.Tag?.ToString(), out int templateId))
            {
                PreviewTemplateRequested?.Invoke(templateId);
            }
        }

        public void OpenAboutModal()
        {
            AboutModalBackdrop.Visibility = Visibility.Visible;
        }

        private void BtnAboutApp_Click(object sender, RoutedEventArgs e) => OpenAboutModal();

        private void BtnHelpGuide_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                HelpGuideGenerator.OpenInBrowser();
            }
            catch (Exception ex)
            {
                ModernDialog.ShowError("Não foi possível abrir o Guia de Ajuda", ex.Message);
            }
        }
        private void BtnCloseAboutModal_Click(object sender, RoutedEventArgs e) => AboutModalBackdrop.Visibility = Visibility.Collapsed;
        private void AboutModalBackdrop_MouseDown(object sender, MouseButtonEventArgs e) => AboutModalBackdrop.Visibility = Visibility.Collapsed;
        private void AboutModalContent_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

        private void AboutHyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ModernDialog.ShowError("Não foi possível abrir o link", ex.Message);
            }
            e.Handled = true;
        }

        #endregion
    }
}
