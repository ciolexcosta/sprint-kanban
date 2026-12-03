using System.Windows;

// Configura onde o WPF procura dicionários de recursos específicos de tema e o dicionário genérico do assembly.
[assembly:ThemeInfo(
    ResourceDictionaryLocation.None,            // Dicionários específicos por tema do Windows não são usados (temas são gerenciados pelo ThemeService).
    ResourceDictionaryLocation.SourceAssembly   // Recursos genéricos residem no próprio assembly da aplicação.
)]
