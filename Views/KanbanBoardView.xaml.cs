using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint.Views
{
    /// <summary>
    /// Tela principal do Quadro Kanban com Sprints.
    /// Gerencia a renderização dinâmica das colunas e cartões (adaptados aos 6 temas),
    /// arrastar e soltar (drag-and-drop) com reordenação interna e controle estrito de WIP,
    /// edição completa de tarefas (anotações, prioridade, registro de tempo e bloqueio),
    /// migração de modelo sem perda de dados e ciclo de vida estrito das Sprints.
    /// </summary>
    public partial class KanbanBoardView : UserControl
    {
        private readonly ProjectService _projectService;
        private KanbanProject _currentProject = new();
        private KanbanTask? _editingTask = null;
        private KanbanColumn? _editingColumn = null;
        private bool _isNewTaskMode = false;
        private bool _isUpdatingModalDates = false;

        // Estado interno do Drag-and-Drop (evita confundir clique simples de edição com arrasto)
        private Point _dragStartPoint;
        private KanbanTask? _draggedTask;
        private KanbanColumn? _sourceColumn;
        private bool _isDragging = false;
        private readonly Dictionary<KanbanColumn, Border> _columnBorders = new();
        private readonly Dictionary<KanbanColumn, StackPanel> _columnStacks = new();
        private Border? _dropIndicator;

        /// <summary>Solicita à janela principal o retorno para a tela inicial.</summary>
        public event Action? BackToHomeRequested;
        /// <summary>Solicita à janela principal a abertura do Relatório de Feitos do projeto atual.</summary>
        public event Action<KanbanProject>? DoneReportRequested;

        public KanbanBoardView()
        {
            InitializeComponent();
            _projectService = new ProjectService();

            // Re-renderiza colunas e cartões em tempo real ao trocar de tema (ex.: Claro -> Tron/Matrix)
            ThemeService.ThemeChanged += _ =>
            {
                if (_currentProject != null && _currentProject.Columns.Count > 0)
                {
                    RenderBoard();
                }
            };
        }

        /// <summary>
        /// Carrega o projeto no quadro, normaliza o estado das sprints (garantindo no máximo 1 ativa),
        /// sincroniza o seletor de modelos e desenha todas as colunas e cartões.
        /// </summary>
        public void LoadProject(KanbanProject project)
        {
            _currentProject = project;
            NormalizeProjectSprints();

            TxtProjectTitle.Text = project.Name;
            UpdateSprintHeaderDisplay();

            // Sync ComboBox without triggering selection event loop
            CmbModelSelector.SelectionChanged -= CmbModelSelector_SelectionChanged;
            foreach (ComboBoxItem item in CmbModelSelector.Items)
            {
                if (item.Tag?.ToString() == project.TemplateId.ToString())
                {
                    CmbModelSelector.SelectedItem = item;
                    break;
                }
            }
            CmbModelSelector.SelectionChanged += CmbModelSelector_SelectionChanged;

            RenderBoard();
        }

        private Sprint? GetActiveSprint()
        {
            if (_currentProject == null || _currentProject.Sprints.Count == 0) return null;

            if (!string.IsNullOrEmpty(_currentProject.CurrentSprintId))
            {
                var current = _currentProject.Sprints.FirstOrDefault(s => s.Id == _currentProject.CurrentSprintId);
                if (current != null && current.IsActive && !current.IsCompleted)
                {
                    return current;
                }
            }

            return _currentProject.Sprints.LastOrDefault(s => s.IsActive && !s.IsCompleted);
        }

        private void NormalizeProjectSprints()
        {
            if (_currentProject == null || _currentProject.Sprints.Count == 0) return;

            // Guarantee at most ONE sprint is active at any time
            var activeSprints = _currentProject.Sprints.Where(s => s.IsActive && !s.IsCompleted).ToList();
            if (activeSprints.Count > 1)
            {
                var keeper = activeSprints.FirstOrDefault(s => s.Id == _currentProject.CurrentSprintId)
                             ?? activeSprints.Last();

                foreach (var sprint in activeSprints)
                {
                    if (sprint != keeper)
                    {
                        sprint.IsActive = false;
                        sprint.IsCompleted = true;
                        sprint.CompletedAt ??= DateTime.Now;
                    }
                }
                _currentProject.CurrentSprintId = keeper.Id;
            }
            else if (activeSprints.Count == 1)
            {
                _currentProject.CurrentSprintId = activeSprints[0].Id;
            }
            else
            {
                _currentProject.CurrentSprintId = string.Empty;
            }
        }

        private void UpdateSprintHeaderDisplay()
        {
            var activeSprint = GetActiveSprint();
            if (activeSprint != null)
            {
                TxtSprintDisplay.Text = activeSprint.DateRangeDisplay;
                TxtSprintDisplay.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
                BtnManageSprint.Content = "Gerenciar Sprint";
            }
            else
            {
                TxtSprintDisplay.Text = "Nenhuma sprint ativa";
                TxtSprintDisplay.SetResourceReference(TextBlock.ForegroundProperty, "NoSprintTextBrush");
                BtnManageSprint.Content = "+ Nova Sprint";
            }
        }

        public void SwitchToTemplate(int templateId)
        {
            if (_currentProject == null || _currentProject.TemplateId == templateId) return;

            _projectService.MigrateProjectTemplate(_currentProject, templateId);
            LoadProject(_currentProject);
            SaveCurrentProject(false);

            var exceededCols = _currentProject.Columns
                .Where(c => c.WipLimit.HasValue && c.Tasks.Count > c.WipLimit.Value)
                .ToList();

            if (exceededCols.Count > 0)
            {
                var colNames = string.Join(", ", exceededCols.Select(c => $"'{c.Title}' ({c.Tasks.Count}/{c.WipLimit})"));
                ShowWipAlert($"Modelo alterado (todas as tarefas foram mantidas). Atenção: limite WIP excedido em {colNames}.");
            }
            else
            {
                HideWipAlert();
            }
        }

        private void RenderBoard()
        {
            GridKanbanColumns.Children.Clear();
            GridKanbanColumns.ColumnDefinitions.Clear();
            _columnBorders.Clear();
            _columnStacks.Clear();
            RemoveDropIndicator();

            int colIndex = 0;
            int totalCols = _currentProject.Columns.Count;

            foreach (var col in _currentProject.Columns)
            {
                GridKanbanColumns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var colBorder = new Border
                {
                    BorderThickness = new Thickness(0, 0, colIndex < totalCols - 1 ? 1 : 0, 0),
                    Background = new SolidColorBrush(Colors.Transparent),
                    AllowDrop = true,
                    Tag = col
                };
                colBorder.SetResourceReference(Border.BorderBrushProperty, "BorderCardBrush");

                colBorder.DragOver += Column_DragOver;
                colBorder.Drop += Column_Drop;

                var colGrid = new Grid();
                colGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                colGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

                // Column Header
                bool isNeon = ThemeService.IsNeonTheme;
                var theme = ThemeService.CurrentTheme;
                var headerBorder = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonHeaderBgHex : col.HeaderColor)),
                    Padding = new Thickness(14, 12, 14, 12),
                    BorderThickness = new Thickness(0, 0, 0, 1)
                };
                headerBorder.SetResourceReference(Border.BorderBrushProperty, "BorderCardBrush");

                var headerPanel = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
                
                var txtTitle = new TextBlock
                {
                    Text = theme.UseUnixPromptStyle ? $"[ {col.Title.ToUpperInvariant()} ]" : (isNeon ? col.Title.ToUpperInvariant() : col.Title),
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Foreground = isNeon
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonAccentHex))
                        : GetContrastBrush(col.HeaderColor),
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };

                var txtWip = new TextBlock
                {
                    Text = col.WipLimit.HasValue ? $"(Limite: {col.WipLimit.Value}) - {col.Tasks.Count} itens" : $"({col.Tasks.Count} itens)",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isNeon
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonMutedHex))
                        : GetContrastBrush(col.HeaderColor, 0.85),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 3, 0, 0)
                };

                headerPanel.Children.Add(txtTitle);
                headerPanel.Children.Add(txtWip);
                headerBorder.Child = headerPanel;

                Grid.SetRow(headerBorder, 0);
                colGrid.Children.Add(headerBorder);

                // Column Tasks Scroll Area (Transparent background ensures reliable drop hit-testing everywhere)
                var scrollViewer = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Background = Brushes.Transparent,
                    Padding = new Thickness(10, 12, 10, 12)
                };

                var tasksStack = new StackPanel
                {
                    Background = Brushes.Transparent,
                    MinHeight = 120
                };

                foreach (var task in col.Tasks)
                {
                    var cardElement = CreateTaskCard(task, col);
                    tasksStack.Children.Add(cardElement);
                }

                scrollViewer.Content = tasksStack;
                Grid.SetRow(scrollViewer, 1);
                colGrid.Children.Add(scrollViewer);

                colBorder.Child = colGrid;
                Grid.SetColumn(colBorder, colIndex);
                GridKanbanColumns.Children.Add(colBorder);

                _columnBorders[col] = colBorder;
                _columnStacks[col] = tasksStack;

                colIndex++;
            }
        }

        private FrameworkElement CreateTaskCard(KanbanTask task, KanbanColumn column)
        {
            bool isNeon = ThemeService.IsNeonTheme;
            var theme = ThemeService.CurrentTheme;
            var cardBorder = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonCardBgHex : task.CardColor)),
                BorderBrush = isNeon
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonBorderHex))
                    : Brushes.Transparent,
                BorderThickness = new Thickness(isNeon ? 1 : 0),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10),
                Cursor = Cursors.Hand,
                Tag = task
            };

            cardBorder.Effect = new DropShadowEffect
            {
                BlurRadius = isNeon ? 10 : 8,
                ShadowDepth = isNeon ? 0 : 1.5,
                Direction = 270,
                Opacity = isNeon ? 0.22 : 0.15,
                Color = isNeon ? (Color)ColorConverter.ConvertFromString(theme.NeonAccentHex) : Colors.Black
            };

            // Drag Start Handlers
            cardBorder.PreviewMouseLeftButtonDown += (s, e) =>
            {
                _dragStartPoint = e.GetPosition(null);
                _draggedTask = task;
                _sourceColumn = column;
                _isDragging = false;
            };

            cardBorder.PreviewMouseMove += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed && _draggedTask == task && !_isDragging)
                {
                    Point position = e.GetPosition(null);
                    if (Math.Abs(position.X - _dragStartPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                        Math.Abs(position.Y - _dragStartPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                    {
                        _isDragging = true;
                        cardBorder.Opacity = 0.45;
                        try
                        {
                            DragDrop.DoDragDrop(cardBorder, task, DragDropEffects.Move);
                        }
                        finally
                        {
                            cardBorder.Opacity = 1.0;
                            ClearDragVisuals();
                            _draggedTask = null;
                            _sourceColumn = null;
                            _isDragging = false;
                        }
                    }
                }
            };

            // Click to Edit (ignored if a drag just occurred)
            cardBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (_isDragging) return;
                Point position = e.GetPosition(null);
                if (Math.Abs(position.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(position.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                {
                    _draggedTask = null;
                    _sourceColumn = null;
                    OpenEditTaskModal(task, column);
                }
            };

            var contentGrid = new Grid();
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Task Title
            var txtTitle = new TextBlock
            {
                Text = theme.UseUnixPromptStyle ? $"> {task.Title}" : task.Title,
                FontWeight = FontWeights.Bold,
                FontSize = 13,
                Foreground = isNeon
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonAccentHex))
                    : GetContrastBrush(task.CardColor),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 8)
            };
            Grid.SetRow(txtTitle, 0);
            contentGrid.Children.Add(txtTitle);

            // Badges Line (Priority, Avatar, Status, Blocked, Completed Date)
            var footerWrap = new WrapPanel { Orientation = Orientation.Horizontal };

            // Priority Badge
            var prioBadge = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonPrioBgHex : task.PriorityBadgeBackground)),
                BorderBrush = isNeon ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonBorderHex)) : Brushes.Transparent,
                BorderThickness = new Thickness(isNeon ? 1 : 0),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 6, 4)
            };
            prioBadge.Child = new TextBlock
            {
                Text = task.PriorityText,
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonAccentHex : task.PriorityBadgeForeground))
            };
            footerWrap.Children.Add(prioBadge);

            // Blocked Badge (if blocked)
            if (task.IsBlocked)
            {
                var blockedBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonAccentHex : "#DC2626")),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 6, 4),
                    ToolTip = "Tarefa bloqueada por impedimento ou dependência externa — clique no cartão para ver notas ou desbloquear."
                };
                blockedBadge.Child = new TextBlock
                {
                    Text = isNeon ? "BLOQUEADO" : "Bloqueado",
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(isNeon ? (Color)ColorConverter.ConvertFromString(theme.NeonInvertedFgHex) : Colors.White)
                };
                footerWrap.Children.Add(blockedBadge);
            }

            // Completed Date (in Feito / Concluído)
            if (!string.IsNullOrEmpty(task.CompletedDateText))
            {
                var completedBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonSoftBgHex : "#D1FADF")),
                    BorderBrush = isNeon ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonAccentHex)) : Brushes.Transparent,
                    BorderThickness = new Thickness(isNeon ? 1 : 0),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 6, 4)
                };
                completedBadge.Child = new TextBlock
                {
                    Text = task.CompletedDateText,
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonAccentHex : "#085D3A"))
                };
                footerWrap.Children.Add(completedBadge);
            }

            // Avatar / Responsible
            if (!string.IsNullOrEmpty(task.AvatarName))
            {
                var avatarText = new TextBlock
                {
                    Text = task.AvatarName,
                    FontSize = 10,
                    FontWeight = FontWeights.Medium,
                    Foreground = isNeon
                        ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonMutedHex))
                        : GetContrastBrush(task.CardColor, 0.8),
                    Margin = new Thickness(0, 0, 6, 4),
                    VerticalAlignment = VerticalAlignment.Center
                };
                footerWrap.Children.Add(avatarText);
            }

            // Status Tag (Ativo, Em Revisão, etc.)
            if (!string.IsNullOrEmpty(task.StatusTag))
            {
                var statusBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonStatusBgHex : "#E2E8F0")),
                    BorderBrush = isNeon ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonBorderHex)) : Brushes.Transparent,
                    BorderThickness = new Thickness(isNeon ? 1 : 0),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 6, 4)
                };
                statusBadge.Child = new TextBlock
                {
                    Text = task.StatusTag,
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonStatusFgHex : "#334155"))
                };
                footerWrap.Children.Add(statusBadge);
            }

            Grid.SetRow(footerWrap, 1);
            contentGrid.Children.Add(footerWrap);

            cardBorder.Child = contentGrid;
            return cardBorder;
        }

        // ==========================================
        // DRAG AND DROP & WIP ENFORCEMENT
        // ==========================================
        private void ClearDragVisuals()
        {
            foreach (var colBorder in _columnBorders.Values)
            {
                colBorder.Background = Brushes.Transparent;
            }
            RemoveDropIndicator();
        }

        private void RemoveDropIndicator()
        {
            if (_dropIndicator != null && _dropIndicator.Parent is Panel parent)
            {
                parent.Children.Remove(_dropIndicator);
            }
        }

        private int CalculateDropIndex(StackPanel stack, Point dropPoint)
        {
            int index = 0;
            foreach (UIElement child in stack.Children)
            {
                if (child == _dropIndicator) continue;
                if (child is FrameworkElement fe)
                {
                    Point childPos = fe.TranslatePoint(new Point(0, 0), stack);
                    double midY = childPos.Y + (fe.ActualHeight / 2.0);
                    if (dropPoint.Y < midY)
                    {
                        return index;
                    }
                    index++;
                }
            }
            return index;
        }

        private void ShowDropIndicatorAt(KanbanColumn targetColumn, int logicalIndex)
        {
            if (!_columnStacks.TryGetValue(targetColumn, out var stack)) return;

            _dropIndicator ??= new Border
            {
                Height = 4,
                CornerRadius = new CornerRadius(2),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")),
                Margin = new Thickness(2, 0, 2, 8),
                IsHitTestVisible = false
            };

            RemoveDropIndicator();

            int clamped = Math.Max(0, Math.Min(logicalIndex, stack.Children.Count));
            stack.Children.Insert(clamped, _dropIndicator);
        }

        /// <summary>
        /// Trata o arrasto sobre uma coluna: destaca a coluna alvo (válida ou cheia por WIP)
        /// e posiciona a linha indicadora horizontal no ponto exato onde o cartão será inserido.
        /// </summary>
        private void Column_DragOver(object sender, DragEventArgs e)
        {
            if (sender is Border border && border.Tag is KanbanColumn targetColumn && _draggedTask != null && _sourceColumn != null)
            {
                bool isWipFull = targetColumn != _sourceColumn &&
                                 targetColumn.WipLimit.HasValue &&
                                 targetColumn.Tasks.Count >= targetColumn.WipLimit.Value;

                // Highlight only the active target column (avoids WPF DragLeave flicker on child elements)
                foreach (var kvp in _columnBorders)
                {
                    if (kvp.Key == targetColumn)
                    {
                        kvp.Value.SetResourceReference(Border.BackgroundProperty, isWipFull ? "ColumnDragFullBrush" : "ColumnDragValidBrush");
                    }
                    else
                    {
                        kvp.Value.Background = Brushes.Transparent;
                    }
                }

                if (isWipFull)
                {
                    RemoveDropIndicator();
                    // Allow Drop to fire so the clear red WIP alert banner is shown if the user releases here
                    e.Effects = DragDropEffects.Move;
                    e.Handled = true;
                    return;
                }

                if (_columnStacks.TryGetValue(targetColumn, out var stack))
                {
                    int insertIdx = CalculateDropIndex(stack, e.GetPosition(stack));
                    ShowDropIndicatorAt(targetColumn, insertIdx);
                }

                e.Effects = DragDropEffects.Move;
                e.Handled = true;
            }
        }

        /// <summary>
        /// Conclui a operação de soltar (Drop): reordena dentro da mesma coluna ou move para outra coluna
        /// validando o limite WIP, atualizando metadados automáticos de tempo/conclusão e salvando o projeto.
        /// </summary>
        private void Column_Drop(object sender, DragEventArgs e)
        {
            if (sender is Border border && border.Tag is KanbanColumn targetColumn && _draggedTask != null && _sourceColumn != null)
            {
                int insertIndex = targetColumn.Tasks.Count;
                if (_columnStacks.TryGetValue(targetColumn, out var stack))
                {
                    insertIndex = CalculateDropIndex(stack, e.GetPosition(stack));
                }

                ClearDragVisuals();

                // Reorder inside the SAME column
                if (targetColumn == _sourceColumn)
                {
                    int oldIndex = targetColumn.Tasks.IndexOf(_draggedTask);
                    if (oldIndex >= 0)
                    {
                        if (insertIndex > oldIndex) insertIndex--;
                        insertIndex = Math.Max(0, Math.Min(insertIndex, targetColumn.Tasks.Count - 1));

                        if (insertIndex != oldIndex)
                        {
                            targetColumn.Tasks.RemoveAt(oldIndex);
                            targetColumn.Tasks.Insert(insertIndex, _draggedTask);
                            RenderBoard();
                            SaveCurrentProject(false);
                        }
                    }
                    e.Handled = true;
                    return;
                }

                // STRICT WIP LIMIT ENFORCEMENT (shows clear red banner when full)
                if (targetColumn.WipLimit.HasValue && targetColumn.Tasks.Count >= targetColumn.WipLimit.Value)
                {
                    ShowWipAlert($"Limite de WIP atingido para a coluna '{targetColumn.Title}'! Limite máximo: {targetColumn.WipLimit.Value}. Conclua ou mova uma tarefa existente antes de puxar uma nova.");
                    e.Handled = true;
                    return;
                }

                // Execute move to target column at the chosen position
                _sourceColumn.Tasks.Remove(_draggedTask);
                _draggedTask.ColumnId = targetColumn.Id;

                ApplyColumnTransitionMetadata(_draggedTask, targetColumn);

                insertIndex = Math.Max(0, Math.Min(insertIndex, targetColumn.Tasks.Count));
                targetColumn.Tasks.Insert(insertIndex, _draggedTask);

                _sourceColumn.NotifyTasksChanged();
                targetColumn.NotifyTasksChanged();

                HideWipAlert();
                RenderBoard();
                SaveCurrentProject(false);
                e.Handled = true;
            }
        }

        private void ApplyColumnTransitionMetadata(KanbanTask task, KanbanColumn targetColumn)
        {
            var activeSprintId = _currentProject.CurrentSprintId;
            if (string.IsNullOrEmpty(activeSprintId))
            {
                activeSprintId = _currentProject.Sprints.FirstOrDefault(s => s.IsActive)?.Id
                                 ?? _currentProject.Sprints.LastOrDefault()?.Id
                                 ?? string.Empty;
            }

            bool isDoneColumn = _currentProject.Columns.Count > 0 && targetColumn == _currentProject.Columns.Last();
            bool isBacklogColumn = _currentProject.Columns.Count > 0 && targetColumn == _currentProject.Columns.First();

            if (!isBacklogColumn && string.IsNullOrEmpty(task.SprintId))
            {
                task.SprintId = activeSprintId;
            }

            if (isDoneColumn || targetColumn.Title.Contains("Feito") || targetColumn.Title.Contains("Concluído"))
            {
                if (task.StartTime == null)
                {
                    task.StartTime = task.CreatedAt;
                }
                if (task.EndTime == null)
                {
                    task.EndTime = DateTime.Now;
                }
                task.CompletedDateText = $"Concluído em {task.EndTime.Value:dd/MM}";
                task.StatusTag = string.Empty;
            }
            else if (targetColumn.Title.Contains("Fazendo") || targetColumn.Title.Contains("Andamento"))
            {
                task.StatusTag = "Ativo";
                task.CompletedDateText = string.Empty;
                task.EndTime = null;
                if (task.StartTime == null) task.StartTime = DateTime.Now;
            }
            else if (targetColumn.Title.Contains("Revisão") || targetColumn.Title.Contains("QA"))
            {
                task.StatusTag = "Em Revisão";
                task.CompletedDateText = string.Empty;
                task.EndTime = null;
                if (task.StartTime == null) task.StartTime = DateTime.Now;
            }
            else
            {
                task.StatusTag = string.Empty;
                task.CompletedDateText = string.Empty;
                task.EndTime = null;
            }
        }

        private void PopulateModalSprints(string? selectedSprintId)
        {
            CmbModalSprint.Items.Clear();
            ComboBoxItem? itemToSelect = null;

            foreach (var sprint in _currentProject.Sprints)
            {
                string statusSuffix = sprint.IsCompleted ? " (Encerrada)" : (sprint.IsActive ? " (Ativa)" : "");
                var item = new ComboBoxItem
                {
                    Content = $"{sprint.Name}{statusSuffix}: {sprint.StartDate:dd/MM} a {sprint.EndDate:dd/MM}",
                    Tag = sprint.Id
                };
                CmbModalSprint.Items.Add(item);

                if (!string.IsNullOrEmpty(selectedSprintId) && sprint.Id == selectedSprintId)
                {
                    itemToSelect = item;
                }
                else if (itemToSelect == null && sprint.Id == _currentProject.CurrentSprintId)
                {
                    itemToSelect = item;
                }
            }

            if (itemToSelect != null)
            {
                CmbModalSprint.SelectedItem = itemToSelect;
            }
            else if (CmbModalSprint.Items.Count > 0)
            {
                CmbModalSprint.SelectedIndex = CmbModalSprint.Items.Count - 1;
            }
        }

        private static string FormatElapsed(DateTime? start, DateTime? end)
        {
            if (!start.HasValue) return "0h 00m";
            var effectiveEnd = end ?? DateTime.Now;
            var span = effectiveEnd - start.Value;
            if (span.TotalMinutes < 1) return "< 1m";
            if (span.TotalDays >= 1)
                return $"{(int)span.TotalDays}d {span.Hours}h {span.Minutes}m";
            if (span.TotalHours >= 1)
                return $"{span.Hours}h {span.Minutes:D2}m";
            return $"{span.Minutes}m";
        }

        private void ShowWipAlert(string message)
        {
            TxtWipAlertMessage.Text = message;
            BrdWipAlert.Visibility = Visibility.Visible;
        }

        private void HideWipAlert()
        {
            BrdWipAlert.Visibility = Visibility.Collapsed;
        }

        private void BtnCloseAlert_Click(object sender, RoutedEventArgs e)
        {
            HideWipAlert();
        }

        private void TxtModalTaskTitle_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (TxtModalTaskTitlePlaceholder != null)
            {
                TxtModalTaskTitlePlaceholder.Visibility = string.IsNullOrEmpty(TxtModalTaskTitle.Text) 
                    ? Visibility.Visible 
                    : Visibility.Collapsed;
            }
        }

        // ==========================================
        // MODAL DE DETALHES / EDIÇÃO DE TAREFA
        // ==========================================
        public void OpenSampleModal()
        {
            var sampleTask = new KanbanTask
            {
                Title = "",
                Description = "- Coletar dados de progresso das equipes.\n- Analisar KPIs de desempenho.\n- Gerar gráficos e conclusões para apresentação.\n- Revisar feedback da Sprint anterior.",
                Priority = TaskPriority.Media,
                IsBlocked = false,
                StartTime = DateTime.Today.AddDays(-1).AddHours(9)
            };
            var col = _currentProject.Columns.FirstOrDefault(c => c.Title.Contains("Fazendo") || c.Title.Contains("Andamento")) 
                      ?? _currentProject.Columns.FirstOrDefault() ?? new KanbanColumn { Title = "Fazendo" };
            
            OpenEditTaskModal(sampleTask, col);
            TxtModalTaskTitle.Text = "";
        }

        private void SetModalTimeFields(DateTime? start, DateTime? end)
        {
            _isUpdatingModalDates = true;
            DateTime effectiveStart = start ?? DateTime.Now;
            DpModalStartDate.SelectedDate = effectiveStart.Date;
            TxtModalStartClock.Text = effectiveStart.ToString("HH:mm");

            if (end.HasValue)
            {
                DpModalEndDate.SelectedDate = end.Value.Date;
                TxtModalEndClock.Text = end.Value.ToString("HH:mm");
                BtnClearModalEndDate.Visibility = Visibility.Visible;
            }
            else
            {
                DpModalEndDate.SelectedDate = null;
                TxtModalEndClock.Text = string.Empty;
                BtnClearModalEndDate.Visibility = Visibility.Collapsed;
            }
            _isUpdatingModalDates = false;

            UpdateModalElapsedPreview();
        }

        private DateTime? CombineDateAndClock(DateTime? date, string? clockText, TimeSpan fallbackTime)
        {
            if (!date.HasValue) return null;
            TimeSpan time = fallbackTime;
            if (!string.IsNullOrWhiteSpace(clockText) &&
                TimeSpan.TryParseExact(clockText.Trim(), new[] { @"hh\:mm", @"h\:mm" }, null, out var parsed))
            {
                time = parsed;
            }
            return date.Value.Date.Add(time);
        }

        private void UpdateModalElapsedPreview()
        {
            if (TxtModalElapsedTime == null || DpModalStartDate == null) return;

            var start = CombineDateAndClock(DpModalStartDate.SelectedDate, TxtModalStartClock?.Text, TimeSpan.Zero);
            var end = CombineDateAndClock(DpModalEndDate?.SelectedDate, TxtModalEndClock?.Text, DateTime.Now.TimeOfDay);

            if (BtnClearModalEndDate != null)
            {
                BtnClearModalEndDate.Visibility = DpModalEndDate?.SelectedDate.HasValue == true
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (!start.HasValue)
            {
                TxtModalElapsedTime.Text = "—";
                return;
            }

            if (end.HasValue && end.Value < start.Value)
            {
                TxtModalElapsedTime.Text = "Data inválida";
                return;
            }

            TxtModalElapsedTime.Text = end.HasValue
                ? FormatElapsed(start, end)
                : $"{FormatElapsed(start, null)}";
        }

        private void ModalTimeField_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingModalDates) return;
            if (sender == DpModalEndDate && DpModalEndDate.SelectedDate.HasValue && string.IsNullOrWhiteSpace(TxtModalEndClock.Text))
            {
                _isUpdatingModalDates = true;
                TxtModalEndClock.Text = DateTime.Now.ToString("HH:mm");
                _isUpdatingModalDates = false;
            }
            UpdateModalElapsedPreview();
        }

        private void ModalTimeClock_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingModalDates) return;
            UpdateModalElapsedPreview();
        }

        private void BtnClearModalEndDate_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingModalDates = true;
            DpModalEndDate.SelectedDate = null;
            TxtModalEndClock.Text = string.Empty;
            BtnClearModalEndDate.Visibility = Visibility.Collapsed;
            _isUpdatingModalDates = false;
            UpdateModalElapsedPreview();
        }

        private void OpenEditTaskModal(KanbanTask task, KanbanColumn column)
        {
            _editingTask = task;
            _editingColumn = column;
            _isNewTaskMode = false;

            TxtModalTitle.Text = "Detalhes da Tarefa";
            TxtModalTaskTitle.Text = task.Title;
            TxtModalTaskDescription.Text = task.Description;
            ChkModalBlocked.IsChecked = task.IsBlocked;

            // Populate Column ComboBox
            CmbModalColumn.Items.Clear();
            foreach (var col in _currentProject.Columns)
            {
                var item = new ComboBoxItem { Content = col.Title, Tag = col };
                CmbModalColumn.Items.Add(item);
                if (col.Id == column.Id)
                {
                    CmbModalColumn.SelectedItem = item;
                }
            }

            // Priority Radio Buttons
            RbPrioAlta.IsChecked = task.Priority == TaskPriority.Alta;
            RbPrioMedia.IsChecked = task.Priority == TaskPriority.Media;
            RbPrioBaixa.IsChecked = task.Priority == TaskPriority.Baixa;
            RbPrioCritica.IsChecked = task.Priority == TaskPriority.Critica;

            // Sprint ComboBox
            PopulateModalSprints(task.SprintId);

            // Time Tracking (calendar DatePickers + clock)
            SetModalTimeFields(task.StartTime ?? task.CreatedAt, task.EndTime);

            BtnDeleteTask.Visibility = Visibility.Visible;
            ModalBackdrop.Visibility = Visibility.Visible;
        }

        private void BtnNewTask_Click(object sender, RoutedEventArgs e)
        {
            _editingTask = new KanbanTask
            {
                Title = "",
                Priority = TaskPriority.Media,
                CardColor = "#53A7E8",
                SprintId = _currentProject.CurrentSprintId,
                CreatedAt = DateTime.Now
            };
            _editingColumn = _currentProject.Columns.FirstOrDefault();
            _isNewTaskMode = true;

            TxtModalTitle.Text = "Nova Tarefa";
            TxtModalTaskTitle.Text = string.Empty;
            TxtModalTaskDescription.Text = string.Empty;
            ChkModalBlocked.IsChecked = false;

            CmbModalColumn.Items.Clear();
            foreach (var col in _currentProject.Columns)
            {
                var item = new ComboBoxItem { Content = col.Title, Tag = col };
                CmbModalColumn.Items.Add(item);
            }
            if (CmbModalColumn.Items.Count > 0)
            {
                CmbModalColumn.SelectedIndex = 0;
            }

            PopulateModalSprints(_currentProject.CurrentSprintId);

            RbPrioMedia.IsChecked = true;

            SetModalTimeFields(DateTime.Now, null);

            BtnDeleteTask.Visibility = Visibility.Collapsed;
            ModalBackdrop.Visibility = Visibility.Visible;
        }

        private void BtnSaveModal_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtModalTaskTitle.Text))
            {
                ModernDialog.ShowWarning("Campo Obrigatório", "Por favor, digite o título da tarefa antes de salvar.");
                return;
            }

            var selectedItem = CmbModalColumn.SelectedItem as ComboBoxItem;
            var targetCol = selectedItem?.Tag as KanbanColumn ?? _currentProject.Columns.FirstOrDefault();

            if (targetCol == null) return;

            // Check WIP limit if moving to another column or creating into a full column
            if ((_isNewTaskMode || targetCol != _editingColumn) &&
                targetCol.WipLimit.HasValue && targetCol.Tasks.Count >= targetCol.WipLimit.Value)
            {
                ModernDialog.ShowWarning(
                    "Limite de WIP Excedido",
                    $"Limite de WIP atingido para a coluna '{targetCol.Title}' (Limite: {targetCol.WipLimit.Value}).\n\nNão é possível adicionar ou mover tarefas para esta coluna enquanto o limite estiver cheio.");
                return;
            }

            _editingTask ??= new KanbanTask();
            _editingTask.Title = TxtModalTaskTitle.Text.Trim();
            _editingTask.Description = TxtModalTaskDescription.Text.Trim();
            _editingTask.IsBlocked = ChkModalBlocked.IsChecked == true;

            if (RbPrioAlta.IsChecked == true) _editingTask.Priority = TaskPriority.Alta;
            else if (RbPrioBaixa.IsChecked == true) _editingTask.Priority = TaskPriority.Baixa;
            else if (RbPrioCritica.IsChecked == true) _editingTask.Priority = TaskPriority.Critica;
            else _editingTask.Priority = TaskPriority.Media;

            if (CmbModalSprint.SelectedItem is ComboBoxItem sprintItem && sprintItem.Tag is string sprintId)
            {
                _editingTask.SprintId = sprintId;
            }

            // Apply edited StartTime / EndTime from calendar DatePickers
            var editedStart = CombineDateAndClock(DpModalStartDate.SelectedDate, TxtModalStartClock.Text, DateTime.Now.TimeOfDay);
            var editedEnd = CombineDateAndClock(DpModalEndDate.SelectedDate, TxtModalEndClock.Text, DateTime.Now.TimeOfDay);
            if (editedStart.HasValue && editedEnd.HasValue && editedEnd.Value < editedStart.Value)
            {
                ModernDialog.ShowWarning("Data Inválida", "A data/hora de término não pode ser anterior ao início da tarefa.");
                return;
            }
            if (editedStart.HasValue) _editingTask.StartTime = editedStart;
            _editingTask.EndTime = editedEnd;

            if (_isNewTaskMode)
            {
                _editingTask.CardColor = GetColorForPriority(_editingTask.Priority);
                _editingTask.ColumnId = targetCol.Id;
                ApplyColumnTransitionMetadata(_editingTask, targetCol);
                targetCol.Tasks.Add(_editingTask);
                targetCol.NotifyTasksChanged();
            }
            else
            {
                if (targetCol != _editingColumn && _editingColumn != null)
                {
                    _editingColumn.Tasks.Remove(_editingTask);
                    _editingTask.ColumnId = targetCol.Id;
                    ApplyColumnTransitionMetadata(_editingTask, targetCol);
                    targetCol.Tasks.Add(_editingTask);
                    _editingColumn.NotifyTasksChanged();
                    targetCol.NotifyTasksChanged();
                }
                else if (_editingTask.EndTime.HasValue && targetCol == _currentProject.Columns.LastOrDefault())
                {
                    _editingTask.CompletedDateText = $"Concluído em {_editingTask.EndTime.Value:dd/MM}";
                }
            }

            ModalBackdrop.Visibility = Visibility.Collapsed;
            RenderBoard();
            SaveCurrentProject(false);
        }

        private void BtnDeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (_editingTask != null && _editingColumn != null)
            {
                bool confirmed = ModernDialog.ConfirmDanger(
                    "Excluir Tarefa",
                    $"Deseja realmente excluir a tarefa \"{_editingTask.Title}\"?\n\nEsta ação não pode ser desfeita.",
                    confirmText: "Excluir Tarefa",
                    cancelText: "Cancelar");

                if (confirmed)
                {
                    _editingColumn.Tasks.Remove(_editingTask);
                    _editingColumn.NotifyTasksChanged();
                    ModalBackdrop.Visibility = Visibility.Collapsed;
                    RenderBoard();
                    SaveCurrentProject(false);
                }
            }
        }

        private void BtnCancelModal_Click(object sender, RoutedEventArgs e) => ModalBackdrop.Visibility = Visibility.Collapsed;
        private void BtnCloseModal_Click(object sender, RoutedEventArgs e) => ModalBackdrop.Visibility = Visibility.Collapsed;
        private void ModalBackdrop_MouseDown(object sender, MouseButtonEventArgs e) => ModalBackdrop.Visibility = Visibility.Collapsed;
        private void ModalContent_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

        // ==========================================
        // HEADER ACTIONS & TEMPLATE SWITCHER
        // ==========================================
        public void SaveCurrentProject(bool showNotification = false)
        {
            if (_currentProject == null) return;
            _projectService.SaveProjectToFile(_currentProject);
            if (showNotification)
            {
                ModernDialog.ShowSuccess(
                    "Projeto Salvo",
                    $"O projeto \"{_currentProject.Name}\" foi salvo com sucesso!");
            }
        }

        private void BtnSaveProject_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentProject(true);
        }

        private void BtnBackToHome_Click(object sender, RoutedEventArgs e)
        {
            SaveCurrentProject(false);
            BackToHomeRequested?.Invoke();
        }

        private void CmbModelSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbModelSelector.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int templateId))
            {
                if (templateId != _currentProject.TemplateId)
                {
                    SwitchToTemplate(templateId);
                }
            }
        }

        private void BtnManageSprint_Click(object sender, RoutedEventArgs e)
        {
            OpenSprintPlanningModal();
        }

        // ==========================================
        // PROMPT 6: MODAL PLANEJAMENTO DE SPRINT
        // ==========================================
        private System.Collections.ObjectModel.ObservableCollection<KanbanTask> _planningReserveTasks = new();
        private System.Collections.ObjectModel.ObservableCollection<KanbanTask> _planningSelectedTasks = new();

        /// <summary>
        /// Abre o modal de Gerenciamento / Planejamento de Sprint.
        /// Se houver uma sprint ativa, abre em modo edição ("Gerenciar Sprint Atual") com opção de encerrá-la;
        /// se todas estiverem encerradas, abre em modo criação ("Planejar Nova Sprint").
        /// </summary>
        public void OpenSprintPlanningModal()
        {
            if (_currentProject.Columns.Count < 2) return;

            var colReserve = _currentProject.Columns[0];
            var colSprint = _currentProject.Columns[1];

            _planningReserveTasks = new System.Collections.ObjectModel.ObservableCollection<KanbanTask>(colReserve.Tasks);
            _planningSelectedTasks = new System.Collections.ObjectModel.ObservableCollection<KanbanTask>(colSprint.Tasks);

            ItemsReserveTasks.ItemsSource = _planningReserveTasks;
            ItemsSelectedTasks.ItemsSource = _planningSelectedTasks;

            var activeSprint = GetActiveSprint();
            if (activeSprint != null)
            {
                // ACTIVE SPRINT MODE: Edit current sprint; cannot create a new one until this one finishes
                TxtSprintPlanningModalTitle.Text = "Gerenciar Sprint Atual";
                TxtSprintCycleName.Text = activeSprint.Name;
                DpSprintStartDate.SelectedDate = activeSprint.StartDate;
                DpSprintEndDate.SelectedDate = activeSprint.EndDate;

                BrdSprintStatusBanner.SetResourceReference(Border.BackgroundProperty, "SprintActiveBannerBgBrush");
                BrdSprintStatusBanner.SetResourceReference(Border.BorderBrushProperty, "SprintActiveBannerBorderBrush");
                TxtSprintStatusBanner.SetResourceReference(TextBlock.ForegroundProperty, "SprintActiveBannerFgBrush");
                TxtSprintStatusBanner.Text = $"● Sprint em andamento — Você está editando \"{activeSprint.Name}\". Para iniciar a próxima sprint, encerre esta primeiro.";

                BtnEndCurrentSprint.Visibility = Visibility.Visible;
                TxtSprintPlanningHint.Visibility = Visibility.Collapsed;
                BtnStartSprint.Content = "Salvar Alterações";
            }
            else
            {
                // NEW SPRINT MODE: Previous sprint was completed, ready to start the next one
                int nextSprintNumber = _currentProject.Sprints.Count + 1;
                TxtSprintPlanningModalTitle.Text = "Planejar Nova Sprint";
                TxtSprintCycleName.Text = $"Sprint {nextSprintNumber:D2}";

                DateTime startDate = DateTime.Today;
                DateTime endDate = startDate.AddDays(14);

                DpSprintStartDate.SelectedDate = startDate;
                DpSprintEndDate.SelectedDate = endDate;

                BrdSprintStatusBanner.SetResourceReference(Border.BackgroundProperty, "SprintReadyBannerBgBrush");
                BrdSprintStatusBanner.SetResourceReference(Border.BorderBrushProperty, "SprintReadyBannerBorderBrush");
                TxtSprintStatusBanner.SetResourceReference(TextBlock.ForegroundProperty, "SprintReadyBannerFgBrush");
                TxtSprintStatusBanner.Text = "○ Nenhuma sprint ativa — Selecione as tarefas desejadas e clique em \"Iniciar Sprint\" para começar este ciclo.";

                BtnEndCurrentSprint.Visibility = Visibility.Collapsed;
                TxtSprintPlanningHint.Visibility = Visibility.Visible;
                BtnStartSprint.Content = "Iniciar Sprint";
            }

            UpdatePlanningCounters();
            SprintPlanningModalBackdrop.Visibility = Visibility.Visible;
        }

        private void UpdatePlanningCounters()
        {
            TxtReserveCount.Text = $"({_planningReserveTasks.Count} disponíveis)";
            TxtSelectedCount.Text = _planningSelectedTasks.Count == 1
                ? "1 tarefa selecionada"
                : $"{_planningSelectedTasks.Count} tarefas selecionadas";
        }

        private void BtnMoveToSprint_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is KanbanTask task)
            {
                _planningReserveTasks.Remove(task);
                _planningSelectedTasks.Add(task);
                UpdatePlanningCounters();
            }
        }

        private void BtnRemoveFromSprint_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is KanbanTask task)
            {
                _planningSelectedTasks.Remove(task);
                _planningReserveTasks.Add(task);
                UpdatePlanningCounters();
            }
        }

        /// <summary>
        /// Encerra formalmente a sprint atual após confirmação: marca a sprint como concluída,
        /// devolve tarefas não finalizadas das colunas intermediárias para a coluna Reserva e salva o projeto.
        /// </summary>
        private void BtnEndCurrentSprint_Click(object sender, RoutedEventArgs e)
        {
            var activeSprint = GetActiveSprint();
            if (activeSprint == null || _currentProject.Columns.Count < 2) return;

            var colReserve = _currentProject.Columns[0];
            var colDone = _currentProject.Columns.Last();

            int completedCount = colDone.Tasks.Count(t =>
                t.SprintId == activeSprint.Id || string.IsNullOrEmpty(t.SprintId));

            // Pending tasks across A Fazer, Fazendo, Em Revisão (all columns between Reserve and Done)
            int pendingCount = 0;
            for (int i = 1; i < _currentProject.Columns.Count - 1; i++)
            {
                pendingCount += _currentProject.Columns[i].Tasks.Count;
            }

            bool confirmed = ModernDialog.ConfirmDanger(
                "Encerrar Sprint Atual",
                $"Deseja encerrar a sprint \"{activeSprint.Name}\" ({activeSprint.StartDate:dd/MM} a {activeSprint.EndDate:dd/MM})?\n\n" +
                $"• {completedCount} {(completedCount == 1 ? "tarefa concluída ficará registrada" : "tarefas concluídas ficarão registradas")} no Relatório de Feitos.\n" +
                $"• {pendingCount} {(pendingCount == 1 ? "pendência não concluída voltará" : "pendências não concluídas voltarão")} para '{colReserve.Title}'.\n\n" +
                "Após encerrar, você poderá iniciar a próxima sprint.",
                confirmText: "Encerrar Sprint",
                cancelText: "Cancelar");

            if (!confirmed) return;

            // Lock completed tasks in Done column to this sprint before closing
            foreach (var doneTask in colDone.Tasks)
            {
                if (string.IsNullOrEmpty(doneTask.SprintId))
                {
                    doneTask.SprintId = activeSprint.Id;
                }
            }

            // Return all unfinished tasks (from A Fazer .. Em Revisão) back to Reserve
            for (int i = 1; i < _currentProject.Columns.Count - 1; i++)
            {
                var col = _currentProject.Columns[i];
                var pendingList = col.Tasks.ToList();
                foreach (var pendingTask in pendingList)
                {
                    col.Tasks.Remove(pendingTask);
                    pendingTask.ColumnId = colReserve.Id;
                    pendingTask.StatusTag = string.Empty;
                    pendingTask.CompletedDateText = string.Empty;
                    pendingTask.EndTime = null;
                    pendingTask.SprintId = string.Empty;
                    colReserve.Tasks.Add(pendingTask);
                }
                col.NotifyTasksChanged();
            }
            colReserve.NotifyTasksChanged();

            // Mark sprint as completed
            activeSprint.IsActive = false;
            activeSprint.IsCompleted = true;
            activeSprint.CompletedAt = DateTime.Now;
            _currentProject.CurrentSprintId = string.Empty;

            UpdateSprintHeaderDisplay();
            RenderBoard();
            SaveCurrentProject(false);

            ModernDialog.ShowSuccess(
                "Sprint Encerrada",
                $"A sprint \"{activeSprint.Name}\" foi encerrada com sucesso!\n\nAgora você já pode selecionar as tarefas e iniciar a próxima sprint.");

            // Refresh modal directly into "Plan New Sprint" mode
            OpenSprintPlanningModal();
        }

        private void BtnStartSprint_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSprintCycleName.Text))
            {
                ModernDialog.ShowWarning("Campo Obrigatório", "Por favor, informe o nome do ciclo da sprint.");
                return;
            }

            if (!DpSprintStartDate.SelectedDate.HasValue)
            {
                ModernDialog.ShowWarning("Data Obrigatória", "Por favor, selecione a data de início no calendário.");
                return;
            }

            if (!DpSprintEndDate.SelectedDate.HasValue)
            {
                ModernDialog.ShowWarning("Data Obrigatória", "Por favor, selecione a data de término no calendário.");
                return;
            }

            DateTime startDate = DpSprintStartDate.SelectedDate.Value;
            DateTime endDate = DpSprintEndDate.SelectedDate.Value;

            if (endDate < startDate)
            {
                ModernDialog.ShowWarning("Data Inválida", "A data de término não pode ser anterior à data de início.");
                return;
            }

            if (_currentProject.Columns.Count < 2) return;

            var colReserve = _currentProject.Columns[0];
            var colSprint = _currentProject.Columns[1];
            var activeSprint = GetActiveSprint();

            if (activeSprint != null)
            {
                // UPDATE ACTIVE SPRINT IN PLACE (never creates a new sprint while one is running!)
                activeSprint.Name = TxtSprintCycleName.Text.Trim();
                activeSprint.StartDate = startDate;
                activeSprint.EndDate = endDate;

                colReserve.Tasks.Clear();
                foreach (var task in _planningReserveTasks)
                {
                    task.ColumnId = colReserve.Id;
                    task.SprintId = string.Empty;
                    colReserve.Tasks.Add(task);
                }
                colReserve.NotifyTasksChanged();

                colSprint.Tasks.Clear();
                foreach (var task in _planningSelectedTasks)
                {
                    task.ColumnId = colSprint.Id;
                    task.SprintId = activeSprint.Id;
                    colSprint.Tasks.Add(task);
                }
                colSprint.NotifyTasksChanged();

                UpdateSprintHeaderDisplay();
                SprintPlanningModalBackdrop.Visibility = Visibility.Collapsed;
                RenderBoard();
                SaveCurrentProject(false);

                ModernDialog.ShowSuccess(
                    "Sprint Atualizada",
                    $"As alterações da sprint \"{activeSprint.Name}\" ({startDate:dd/MM} a {endDate:dd/MM}) foram salvas!\n\n{_planningSelectedTasks.Count} {(_planningSelectedTasks.Count == 1 ? "tarefa está alocada" : "tarefas estão alocadas")} em '{colSprint.Title}'.");
                return;
            }

            // START NEW SPRINT (only reachable when NO sprint is active!)
            var newSprint = new Sprint
            {
                Name = TxtSprintCycleName.Text.Trim(),
                StartDate = startDate,
                EndDate = endDate,
                IsActive = true,
                IsCompleted = false
            };
            _currentProject.Sprints.Add(newSprint);
            _currentProject.CurrentSprintId = newSprint.Id;

            colReserve.Tasks.Clear();
            foreach (var task in _planningReserveTasks)
            {
                task.ColumnId = colReserve.Id;
                task.SprintId = string.Empty;
                colReserve.Tasks.Add(task);
            }
            colReserve.NotifyTasksChanged();

            colSprint.Tasks.Clear();
            foreach (var task in _planningSelectedTasks)
            {
                task.ColumnId = colSprint.Id;
                task.SprintId = newSprint.Id;
                colSprint.Tasks.Add(task);
            }
            colSprint.NotifyTasksChanged();

            UpdateSprintHeaderDisplay();
            SprintPlanningModalBackdrop.Visibility = Visibility.Collapsed;
            RenderBoard();
            SaveCurrentProject(false);

            ModernDialog.ShowSuccess(
                "Sprint Iniciada",
                $"A nova sprint \"{newSprint.Name}\" ({startDate:dd/MM} a {endDate:dd/MM}) foi iniciada!\n\n{_planningSelectedTasks.Count} {(_planningSelectedTasks.Count == 1 ? "tarefa foi alocada" : "tarefas foram alocadas")} na coluna '{colSprint.Title}'.");
        }

        private void BtnCloseSprintPlanning_Click(object sender, RoutedEventArgs e) => SprintPlanningModalBackdrop.Visibility = Visibility.Collapsed;
        private void BtnCancelSprintPlanning_Click(object sender, RoutedEventArgs e) => SprintPlanningModalBackdrop.Visibility = Visibility.Collapsed;
        private void SprintPlanningBackdrop_MouseDown(object sender, MouseButtonEventArgs e) => SprintPlanningModalBackdrop.Visibility = Visibility.Collapsed;
        private void SprintPlanningContent_MouseDown(object sender, MouseButtonEventArgs e) => e.Handled = true;

        private void BtnDoneReport_Click(object sender, RoutedEventArgs e)
        {
            DoneReportRequested?.Invoke(_currentProject);
        }

        // ==========================================
        // HELPERS
        // ==========================================
        private Brush GetContrastBrush(string hexColor, double opacity = 1.0)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hexColor);
                double luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
                var textColor = luminance > 0.55 ? Colors.Black : Colors.White;
                return new SolidColorBrush(Color.FromArgb((byte)(opacity * 255), textColor.R, textColor.G, textColor.B));
            }
            catch
            {
                return Brushes.Black;
            }
        }

        private string GetColorForPriority(TaskPriority priority) => priority switch
        {
            TaskPriority.Alta => "#F48B36",
            TaskPriority.Critica => "#EF4444",
            TaskPriority.Baixa => "#59B880",
            TaskPriority.Media => "#F8D149",
            _ => "#53A7E8"
        };
    }
}
