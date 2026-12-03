using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint.Views
{
    /// <summary>
    /// Tela de prévia somente leitura de um modelo Kanban (Modelos 1 a 4).
    /// Instancia um projeto fictício apenas em memória (nunca salvo em disco nem adicionado aos recentes)
    /// para que o usuário visualize colunas, limites WIP e exemplos antes de clicar em "Usar Modelo".
    /// </summary>
    public partial class TemplatePreviewView : UserControl
    {
        private readonly ProjectService _projectService = new();
        private int _currentTemplateId = 1;

        public event Action? BackToHomeRequested;
        public event Action<int>? UseTemplateRequested;

        public TemplatePreviewView()
        {
            InitializeComponent();
        }

        public void LoadTemplateSample(int templateId)
        {
            _currentTemplateId = templateId;

            var templates = _projectService.GetTemplates();
            var template = templates.Find(t => t.Id == templateId) ?? templates[0];

            TxtTemplateTitle.Text = template.Name;
            TxtTemplateSubtitle.Text = template.Subtitle;

            try
            {
                string dotHex = ThemeService.IsNeonTheme ? ThemeService.CurrentTheme.NeonAccentHex : template.CardBackground;
                BrdTemplateColorDot.Background = (Brush)new BrushConverter().ConvertFromString(dotHex)!;
            }
            catch
            {
                BrdTemplateColorDot.Background = new SolidColorBrush(Color.FromRgb(91, 186, 111));
            }

            // Create an in-memory sample project (never saved to disk or recent projects)
            var sampleProject = _projectService.CreateProjectFromTemplate(template.Id, template.Name, populateSampleTasks: true);
            RenderSampleBoard(sampleProject);
        }

        private void RenderSampleBoard(KanbanProject sampleProject)
        {
            GridPreviewColumns.Children.Clear();
            GridPreviewColumns.ColumnDefinitions.Clear();

            int colIndex = 0;
            int totalCols = sampleProject.Columns.Count;

            foreach (var col in sampleProject.Columns)
            {
                GridPreviewColumns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var colBorder = new Border
                {
                    BorderThickness = new Thickness(0, 0, colIndex < totalCols - 1 ? 1 : 0, 0),
                    Background = Brushes.Transparent
                };
                colBorder.SetResourceReference(Border.BorderBrushProperty, "BorderCardBrush");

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

                // Column Tasks Scroll Area (read-only)
                var scrollViewer = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    Padding = new Thickness(10, 12, 10, 12)
                };

                var tasksStack = new StackPanel();
                foreach (var task in col.Tasks)
                {
                    tasksStack.Children.Add(CreateSampleTaskCard(task));
                }

                scrollViewer.Content = tasksStack;
                Grid.SetRow(scrollViewer, 1);
                colGrid.Children.Add(scrollViewer);

                colBorder.Child = colGrid;
                Grid.SetColumn(colBorder, colIndex);
                GridPreviewColumns.Children.Add(colBorder);

                colIndex++;
            }
        }

        private FrameworkElement CreateSampleTaskCard(KanbanTask task)
        {
            bool isNeon = ThemeService.IsNeonTheme;
            var theme = ThemeService.CurrentTheme;
            var cardBorder = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonCardBgHex : task.CardColor)),
                BorderBrush = isNeon ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(theme.NeonBorderHex)) : Brushes.Transparent,
                BorderThickness = new Thickness(isNeon ? 1 : 0),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 10)
            };

            cardBorder.Effect = new DropShadowEffect
            {
                BlurRadius = isNeon ? 10 : 8,
                ShadowDepth = isNeon ? 0 : 1.5,
                Direction = 270,
                Opacity = isNeon ? 0.22 : 0.15,
                Color = isNeon ? (Color)ColorConverter.ConvertFromString(theme.NeonAccentHex) : Colors.Black
            };

            var contentGrid = new Grid();
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contentGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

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

            // Blocked Badge
            if (task.IsBlocked)
            {
                var blockedBadge = new Border
                {
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(isNeon ? theme.NeonAccentHex : "#DC2626")),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(6, 2, 6, 2),
                    Margin = new Thickness(0, 0, 6, 4),
                    ToolTip = "Tarefa bloqueada por impedimento ou dependência externa."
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

            // Completed Date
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

            // Status Tag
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

        private void BtnBackToHome_Click(object sender, RoutedEventArgs e)
        {
            BackToHomeRequested?.Invoke();
        }

        private void BtnUseThisTemplate_Click(object sender, RoutedEventArgs e)
        {
            UseTemplateRequested?.Invoke(_currentTemplateId);
        }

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
    }
}
