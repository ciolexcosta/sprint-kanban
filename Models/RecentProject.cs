using System;

namespace MeuKanbanSprint.Models
{
    /// <summary>
    /// Metadados resumidos de um projeto salvo recentemente, persistidos em
    /// <c>%AppData%\MeuKanbanSprint\recent_projects.json</c> para exibição rápida na tela inicial.
    /// </summary>
    public class RecentProject
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = string.Empty;
        public int TemplateId { get; set; } = 1;
        public string ModelBadge { get; set; } = "Modelo 1: Foco Individual";
        public DateTime LastModified { get; set; } = DateTime.Now;
        public string FilePath { get; set; } = string.Empty;

        /// <summary>Data e hora da última alteração em formato brasileiro (dd/MM/yyyy HH:mm).</summary>
        public string FormattedLastModified => LastModified.ToString("dd/MM/yyyy HH:mm");

        /// <summary>Texto formatado em duas linhas para exibição nos cartões da tela inicial.</summary>
        public string FormattedLastModifiedMultiline => $"Último modificado:\n{FormattedLastModified}";
    }
}
