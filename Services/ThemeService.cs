using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;

namespace MeuKanbanSprint.Services
{
    /// <summary>
    /// Descreve um tema modular registrado no sistema, incluindo o caminho do
    /// <see cref="ResourceDictionary"/> XAML e a paleta auxiliar usada por elementos
    /// construídos dinamicamente em code-behind nos temas neon (Matrix e Tron).
    /// </summary>
    public class ThemeDefinition
    {
        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string ResourceUri { get; set; } = string.Empty;
        public bool IsDark { get; set; } = false;
        public bool IsNeonMonochrome { get; set; } = false;
        public bool UseUnixPromptStyle { get; set; } = false;
        public string NeonAccentHex { get; set; } = "#00FF41";
        public string NeonSoftBgHex { get; set; } = "#062106";
        public string NeonCardBgHex { get; set; } = "#071607";
        public string NeonHeaderBgHex { get; set; } = "#061A06";
        public string NeonBorderHex { get; set; } = "#00B82E";
        public string NeonMutedHex { get; set; } = "#00B82E";
        public string NeonPrioBgHex { get; set; } = "#003B00";
        public string NeonStatusBgHex { get; set; } = "#041A04";
        public string NeonStatusFgHex { get; set; } = "#39FF6E";
        public string NeonInvertedFgHex { get; set; } = "#000000";
    }

    /// <summary>
    /// Estrutura serializada em <c>%AppData%\MeuKanbanSprint\settings.json</c>
    /// para persistir o tema escolhido e o fator de escala de fonte entre sessões.
    /// </summary>
    internal class AppSettings
    {
        public string ThemeKey { get; set; } = "Light";
        public double? UiScale { get; set; }
    }

    /// <summary>
    /// Motor modular de temas e escala global da interface.
    /// Troca dinamicamente o <see cref="ResourceDictionary"/> de cores/fontes em tempo real,
    /// aplica modo escuro na barra de título nativa do Windows (DWM) e controla os níveis seguros de zoom (95%..115%).
    /// Para adicionar um novo tema basta criar um <c>Themes/*.xaml</c> com as mesmas chaves e registrá-lo em <see cref="AvailableThemes"/>.
    /// </summary>
    public static class ThemeService
    {
        private static readonly string SettingsFile = Path.Combine(
            ProjectService.AppDataFolder,
            "settings.json"
        );

        // Modular registry of available themes — add new themes here with 1 entry!
        public static readonly List<ThemeDefinition> AvailableThemes = new()
        {
            new ThemeDefinition
            {
                Key = "Light",
                DisplayName = "☀️ Claro",
                ResourceUri = "Themes/LightTheme.xaml",
                IsDark = false
            },
            new ThemeDefinition
            {
                Key = "Dark",
                DisplayName = "🌙 Modo Escuro",
                ResourceUri = "Themes/DarkTheme.xaml",
                IsDark = true
            },
            new ThemeDefinition
            {
                Key = "Matrix",
                DisplayName = "Matrix (Unix)",
                ResourceUri = "Themes/MatrixTheme.xaml",
                IsDark = true,
                IsNeonMonochrome = true,
                UseUnixPromptStyle = true,
                NeonAccentHex = "#00FF41",
                NeonSoftBgHex = "#062106",
                NeonCardBgHex = "#071607",
                NeonHeaderBgHex = "#061A06",
                NeonBorderHex = "#00B82E",
                NeonMutedHex = "#00B82E",
                NeonPrioBgHex = "#003B00",
                NeonStatusBgHex = "#041A04",
                NeonStatusFgHex = "#39FF6E",
                NeonInvertedFgHex = "#000000"
            },
            new ThemeDefinition
            {
                Key = "TronBlue",
                DisplayName = "Tron Azul",
                ResourceUri = "Themes/TronBlueTheme.xaml",
                IsDark = true,
                IsNeonMonochrome = true,
                UseUnixPromptStyle = false,
                NeonAccentHex = "#00E5FF",
                NeonSoftBgHex = "#062333",
                NeonCardBgHex = "#061421",
                NeonHeaderBgHex = "#061C2E",
                NeonBorderHex = "#00A8C6",
                NeonMutedHex = "#4DD0E1",
                NeonPrioBgHex = "#07344A",
                NeonStatusBgHex = "#051929",
                NeonStatusFgHex = "#80F3FF",
                NeonInvertedFgHex = "#020810"
            },
            new ThemeDefinition
            {
                Key = "TronOrange",
                DisplayName = "Tron Laranja",
                ResourceUri = "Themes/TronOrangeTheme.xaml",
                IsDark = true,
                IsNeonMonochrome = true,
                UseUnixPromptStyle = false,
                NeonAccentHex = "#FF7A00",
                NeonSoftBgHex = "#2E1504",
                NeonCardBgHex = "#170B03",
                NeonHeaderBgHex = "#210F04",
                NeonBorderHex = "#CC6200",
                NeonMutedHex = "#FFA24C",
                NeonPrioBgHex = "#3D1D05",
                NeonStatusBgHex = "#1C0D03",
                NeonStatusFgHex = "#FFB870",
                NeonInvertedFgHex = "#0D0602"
            },
            new ThemeDefinition
            {
                Key = "TronWhite",
                DisplayName = "Tron Branco",
                ResourceUri = "Themes/TronWhiteTheme.xaml",
                IsDark = true,
                IsNeonMonochrome = true,
                UseUnixPromptStyle = false,
                NeonAccentHex = "#F8FAFC",
                NeonSoftBgHex = "#1A202C",
                NeonCardBgHex = "#0D1118",
                NeonHeaderBgHex = "#131924",
                NeonBorderHex = "#94A3B8",
                NeonMutedHex = "#CBD5E1",
                NeonPrioBgHex = "#1E2634",
                NeonStatusBgHex = "#10151F",
                NeonStatusFgHex = "#E2E8F0",
                NeonInvertedFgHex = "#05070B"
            }
        };

        public static readonly double[] ScaleSteps = new[] { 0.95, 1.00, 1.05, 1.10, 1.15 };
        public static double MinScale => ScaleSteps[0];
        public static double MaxScale => ScaleSteps[^1];
        public static double CurrentScale { get; private set; } = 1.05;
        public static int CurrentScalePercent => (int)Math.Round(CurrentScale * 100);
        public static bool CanDecreaseScale => CurrentScale > MinScale + 0.001;
        public static bool CanIncreaseScale => CurrentScale < MaxScale - 0.001;

        public static string CurrentThemeKey { get; private set; } = "Light";
        public static ThemeDefinition CurrentTheme =>
            AvailableThemes.FirstOrDefault(t => t.Key.Equals(CurrentThemeKey, StringComparison.OrdinalIgnoreCase))
            ?? AvailableThemes[0];

        public static bool IsDarkMode => CurrentTheme.IsDark;
        public static bool IsNeonTheme => CurrentTheme.IsNeonMonochrome;
        public static bool IsMatrixMode => CurrentThemeKey.Equals("Matrix", StringComparison.OrdinalIgnoreCase);

        public static event Action<string>? ThemeChanged;
        public static event Action<double>? ScaleChanged;

        /// <summary>Carrega e aplica o tema e a escala salvos em <c>settings.json</c> na abertura do app.</summary>
        public static void Initialize()
        {
            var settings = LoadSavedSettings();
            ApplyTheme(settings.ThemeKey, persist: false);
            ApplyScale(settings.UiScale ?? 1.05, persist: false);
        }

        /// <summary>
        /// Aplica um fator de escala ajustando-o para o degrau seguro mais próximo (<see cref="ScaleSteps"/>)
        /// para garantir que a interface nunca vaze os limites da janela.
        /// </summary>
        public static void ApplyScale(double scale, bool persist = true)
        {
            // Ajusta para o degrau permitido mais próximo dentro do intervalo seguro (95%..115%)
            double clamped = Math.Clamp(scale, MinScale, MaxScale);
            double snapped = ScaleSteps.OrderBy(s => Math.Abs(s - clamped)).First();
            CurrentScale = snapped;

            if (persist)
            {
                SaveSettings();
            }

            ScaleChanged?.Invoke(CurrentScale);
        }

        /// <summary>Avança para o próximo degrau de escala (até 115%).</summary>
        public static void IncreaseScale()
        {
            var next = ScaleSteps.FirstOrDefault(s => s > CurrentScale + 0.001);
            if (next > 0)
            {
                ApplyScale(next, persist: true);
            }
        }

        /// <summary>Recua para o degrau anterior de escala (até 95%).</summary>
        public static void DecreaseScale()
        {
            var prev = ScaleSteps.LastOrDefault(s => s < CurrentScale - 0.001);
            if (prev > 0)
            {
                ApplyScale(prev, persist: true);
            }
        }

        /// <summary>Restaura a escala padrão de 100%.</summary>
        public static void ResetScale()
        {
            ApplyScale(1.00, persist: true);
        }

        /// <summary>
        /// Substitui dinamicamente o <see cref="ResourceDictionary"/> de tema em <c>Application.Resources</c>,
        /// atualiza a barra de título DWM de todas as janelas abertas e notifica assinantes via <see cref="ThemeChanged"/>.
        /// </summary>
        public static void ApplyTheme(string themeKey, bool persist = true)
        {
            var theme = AvailableThemes.FirstOrDefault(t =>
                t.Key.Equals(themeKey, StringComparison.OrdinalIgnoreCase)) ?? AvailableThemes[0];

            CurrentThemeKey = theme.Key;

            var app = Application.Current;
            if (app != null)
            {
                var merged = app.Resources.MergedDictionaries;
                var existingThemeDict = merged.FirstOrDefault(d =>
                    d.Source != null && d.Source.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase));

                var newDict = new ResourceDictionary
                {
                    Source = new Uri(theme.ResourceUri, UriKind.Relative)
                };

                if (existingThemeDict != null)
                {
                    int idx = merged.IndexOf(existingThemeDict);
                    merged[idx] = newDict;
                }
                else
                {
                    merged.Insert(0, newDict);
                }

                // Update native Windows title bar for all open windows
                foreach (Window win in app.Windows)
                {
                    ApplyWindowTitleBarTheme(win, theme.IsDark);
                }
            }

            if (persist)
            {
                SaveSettings();
            }

            ThemeChanged?.Invoke(theme.Key);
        }

        /// <summary>
        /// Invoca a API nativa do Windows (<c>dwmapi.dll</c> — <c>DWMWA_USE_IMMERSIVE_DARK_MODE</c>)
        /// para pintar a barra de título do sistema operacional em modo escuro ou claro.
        /// </summary>
        public static void ApplyWindowTitleBarTheme(Window window, bool? forceDark = null)
        {
            if (window == null) return;
            bool useDark = forceDark ?? IsDarkMode;

            void ApplyNative()
            {
                try
                {
                    var handle = new WindowInteropHelper(window).Handle;
                    if (handle == IntPtr.Zero) return;
                    int darkFlag = useDark ? 1 : 0;
                    // DWMWA_USE_IMMERSIVE_DARK_MODE = 20 (Windows 10 20H1+ & Windows 11)
                    DwmSetWindowAttribute(handle, 20, ref darkFlag, sizeof(int));
                }
                catch
                {
                    // Ignore on older OS versions
                }
            }

            if (window.IsLoaded)
            {
                ApplyNative();
            }
            else
            {
                window.SourceInitialized += (_, _) => ApplyNative();
            }
        }

        private static AppSettings LoadSavedSettings()
        {
            try
            {
                if (File.Exists(SettingsFile))
                {
                    var json = File.ReadAllText(SettingsFile);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        if (string.IsNullOrWhiteSpace(settings.ThemeKey))
                            settings.ThemeKey = "Light";
                        return settings;
                    }
                }
            }
            catch
            {
                // Default settings
            }
            return new AppSettings { ThemeKey = "Light", UiScale = 1.05 };
        }

        private static void SaveSettings()
        {
            try
            {
                if (!Directory.Exists(ProjectService.AppDataFolder))
                {
                    Directory.CreateDirectory(ProjectService.AppDataFolder);
                }

                var settings = new AppSettings
                {
                    ThemeKey = CurrentThemeKey,
                    UiScale = CurrentScale
                };
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFile, json);
            }
            catch
            {
                // Ignore restricted environments
            }
        }

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }
}
