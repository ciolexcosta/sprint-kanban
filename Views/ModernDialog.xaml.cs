using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MeuKanbanSprint.Views
{
    /// <summary>
    /// Variantes visuais e semânticas suportadas pelo diálogo modal customizado <see cref="ModernDialog"/>.
    /// </summary>
    public enum ModernDialogType
    {
        Success,
        Info,
        Warning,
        Error,
        ConfirmDanger
    }

    /// <summary>
    /// Diálogo modal moderno e 100% tematizado que substitui o <c>MessageBox</c> nativo do Windows.
    /// Aplica fundo escurecido sobre a janela principal, acompanha o tema e a escala de fonte atuais
    /// e suporta confirmação rápida via teclado (<c>Enter</c> / <c>Esc</c>).
    /// </summary>
    public partial class ModernDialog : Window
    {
        private readonly ModernDialogType _dialogType;
        public bool IsConfirmed { get; private set; } = false;

        public ModernDialog(
            string title,
            string message,
            ModernDialogType type = ModernDialogType.Info,
            string? confirmText = null,
            string? cancelText = null)
        {
            InitializeComponent();
            _dialogType = type;

            TxtDialogTitle.Text = title;
            TxtDialogMessage.Text = message;

            ApplyVisualStyle(type, confirmText, cancelText);
            double scale = Services.ThemeService.CurrentScale;
            CardDialog.LayoutTransform = new ScaleTransform(scale, scale);
            AttachToOwnerBounds();
        }

        private void AttachToOwnerBounds()
        {
            var mainWin = Application.Current?.MainWindow;
            if (mainWin != null && mainWin != this && mainWin.IsVisible)
            {
                Owner = mainWin;
                WindowStartupLocation = WindowStartupLocation.Manual;

                if (mainWin.WindowState == WindowState.Maximized)
                {
                    WindowState = WindowState.Maximized;
                }
                else
                {
                    Left = mainWin.Left;
                    Top = mainWin.Top;
                    Width = mainWin.ActualWidth > 0 ? mainWin.ActualWidth : mainWin.Width;
                    Height = mainWin.ActualHeight > 0 ? mainWin.ActualHeight : mainWin.Height;
                }
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Width = 520;
                Height = 320;
                GridBackdrop.Background = Brushes.Transparent;
            }
        }

        private void ApplyVisualStyle(ModernDialogType type, string? confirmText, string? cancelText)
        {
            switch (type)
            {
                case ModernDialogType.Success:
                    BrdAccentStrip.Background = BrushFromHex("#10B981");
                    BrdIconBadge.Background = BrushFromHex("#D1FADF");
                    PathIcon.Stroke = BrushFromHex("#059669");
                    PathIcon.Data = Geometry.Parse("M4,12.5 L9.5,18 L20,6.5");
                    BtnConfirm.Style = (Style)FindResource("PrimaryGreenButton");
                    BtnConfirm.Content = confirmText ?? "Entendi";
                    BtnCancel.Visibility = Visibility.Collapsed;
                    break;

                case ModernDialogType.Info:
                    BrdAccentStrip.Background = BrushFromHex("#3B82F6");
                    BrdIconBadge.Background = BrushFromHex("#DBEAFE");
                    PathIcon.Stroke = BrushFromHex("#2563EB");
                    PathIcon.Data = Geometry.Parse("M12,16 V11 M12,7.5 V7.6 M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12");
                    BtnConfirm.Style = (Style)FindResource("PrimaryGreenButton");
                    BtnConfirm.Content = confirmText ?? "Entendi";
                    BtnCancel.Visibility = Visibility.Collapsed;
                    break;

                case ModernDialogType.Warning:
                    BrdAccentStrip.Background = BrushFromHex("#F59E0B");
                    BrdIconBadge.Background = BrushFromHex("#FEF3C7");
                    PathIcon.Stroke = BrushFromHex("#D97706");
                    PathIcon.Data = Geometry.Parse("M12,9 V13.5 M12,17 V17.1 M10.3,3.9 L2.2,18 A1.8,1.8 0 0 0 3.8,20.7 H20.2 A1.8,1.8 0 0 0 21.8,18 L13.7,3.9 A1.9,1.9 0 0 0 10.3,3.9 Z");
                    BtnConfirm.Style = (Style)FindResource("PrimaryGreenButton");
                    BtnConfirm.Content = confirmText ?? "Entendi";
                    BtnCancel.Visibility = Visibility.Collapsed;
                    break;

                case ModernDialogType.Error:
                    BrdAccentStrip.Background = BrushFromHex("#EF4444");
                    BrdIconBadge.Background = BrushFromHex("#FEE2E2");
                    PathIcon.Stroke = BrushFromHex("#DC2626");
                    PathIcon.Data = Geometry.Parse("M15,9 L9,15 M9,9 L15,15 M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12");
                    BtnConfirm.Style = (Style)FindResource("DangerRedButton");
                    BtnConfirm.Content = confirmText ?? "Fechar";
                    BtnCancel.Visibility = Visibility.Collapsed;
                    break;

                case ModernDialogType.ConfirmDanger:
                    BrdAccentStrip.Background = BrushFromHex("#EF4444");
                    BrdIconBadge.Background = BrushFromHex("#FEE2E2");
                    PathIcon.Stroke = BrushFromHex("#DC2626");
                    PathIcon.Data = Geometry.Parse("M3,6 H21 M8,6 V4 A1.5,1.5 0 0 1 9.5,2.5 H14.5 A1.5,1.5 0 0 1 16,4 V6 M19,6 V19.5 A2,2 0 0 1 17,21.5 H7 A2,2 0 0 1 5,19.5 V6 M10,11 V16.5 M14,11 V16.5");
                    BtnConfirm.Style = (Style)FindResource("DangerRedButton");
                    BtnConfirm.Content = confirmText ?? "Excluir";
                    BtnCancel.Content = cancelText ?? "Cancelar";
                    BtnCancel.Visibility = Visibility.Visible;
                    break;
            }
            if (Services.ThemeService.IsNeonTheme)
            {
                var theme = Services.ThemeService.CurrentTheme;
                BrdAccentStrip.Background = BrushFromHex(theme.NeonAccentHex);
                BrdIconBadge.Background = BrushFromHex(theme.NeonSoftBgHex);
                PathIcon.Stroke = BrushFromHex(theme.NeonAccentHex);
            }
        }

        private static Brush BrushFromHex(string hex) =>
            new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));

        private void BtnConfirm_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = true;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }

        private void GridBackdrop_MouseDown(object sender, MouseButtonEventArgs e)
        {
            IsConfirmed = false;
            DialogResult = false;
            Close();
        }

        private void CardDialog_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                BtnCancel_Click(this, new RoutedEventArgs());
            }
            else if (e.Key == Key.Enter && (_dialogType != ModernDialogType.ConfirmDanger || BtnConfirm.IsFocused))
            {
                e.Handled = true;
                BtnConfirm_Click(this, new RoutedEventArgs());
            }
        }

        // Static convenience helpers
        public static void ShowSuccess(string title, string message, string confirmText = "Entendi")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.Success, confirmText);
            dlg.ShowDialog();
        }

        public static void ShowInfo(string title, string message, string confirmText = "Entendi")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.Info, confirmText);
            dlg.ShowDialog();
        }

        public static void ShowWarning(string title, string message, string confirmText = "Entendi")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.Warning, confirmText);
            dlg.ShowDialog();
        }

        public static void ShowError(string title, string message, string confirmText = "Fechar")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.Error, confirmText);
            dlg.ShowDialog();
        }

        public static bool ConfirmSuccess(string title, string message, string confirmText = "Abrir", string cancelText = "Fechar")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.Success, confirmText, cancelText);
            dlg.BtnCancel.Content = cancelText;
            dlg.BtnCancel.Visibility = Visibility.Visible;
            return dlg.ShowDialog() == true && dlg.IsConfirmed;
        }

        public static bool ConfirmDanger(string title, string message, string confirmText = "Excluir", string cancelText = "Cancelar")
        {
            var dlg = new ModernDialog(title, message, ModernDialogType.ConfirmDanger, confirmText, cancelText);
            return dlg.ShowDialog() == true && dlg.IsConfirmed;
        }
    }
}
