using System.Collections.Generic;

namespace MeuKanbanSprint.Models
{
    /// <summary>
    /// Define a estrutura padrão de uma coluna pertencente a um modelo Kanban
    /// (título, limite WIP opcional e cor de cabeçalho).
    /// </summary>
    public class KanbanColumnDefinition
    {
        public string Title { get; set; } = string.Empty;
        /// <summary>Limite máximo de cartões simultâneos na coluna (null = sem limite).</summary>
        public int? WipLimit { get; set; }
        public string HeaderColor { get; set; } = "#4A5568";

        public KanbanColumnDefinition() { }

        public KanbanColumnDefinition(string title, int? wipLimit, string headerColor)
        {
            Title = title;
            WipLimit = wipLimit;
            HeaderColor = headerColor;
        }
    }

    /// <summary>
    /// Representa um modelo (template) pré-configurado de fluxo Kanban
    /// (Modelos 1 a 4), incluindo sua paleta visual e lista de colunas.
    /// </summary>
    public class KanbanTemplate
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ShortName { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string ButtonText { get; set; } = string.Empty;
        public string CardBackground { get; set; } = "#FFFFFF";
        public string CardTitleColor { get; set; } = "#172B4D";
        public string CardSubtitleColor { get; set; } = "#5E6C84";
        public string ButtonBackground { get; set; } = "#10B981";
        public string ButtonHoverBackground { get; set; } = "#059669";
        public string ButtonForeground { get; set; } = "#FFFFFF";
        public string BadgeBackground { get; set; } = "#E2E8F0";
        public string BadgeForeground { get; set; } = "#334155";
        public List<KanbanColumnDefinition> Columns { get; set; } = new();

        /// <summary>
        /// Retorna os 4 modelos oficiais suportados pelo aplicativo:
        /// 1 (Foco Individual), 2 (Individual com Validação), 3 (Geral/Multitarefa) e 4 (Tech/Scrumban).
        /// </summary>
        public static List<KanbanTemplate> GetPredefinedTemplates()
        {
            return new List<KanbanTemplate>
            {
                new KanbanTemplate
                {
                    Id = 1,
                    Name = "Modelo 1: Foco Individual Direto",
                    ShortName = "Modelo 1: Foco Individual",
                    Subtitle = "4 colunas • WIP: 1 • Ideal para uso pessoal e foco total",
                    ButtonText = "Usar Modelo 1",
                    CardBackground = "#5BBA6F",
                    CardTitleColor = "#0D3820",
                    CardSubtitleColor = "#144827",
                    ButtonBackground = "#248240",
                    ButtonHoverBackground = "#1E6C35",
                    ButtonForeground = "#FFFFFF",
                    BadgeBackground = "#D1FADF",
                    BadgeForeground = "#085D3A",
                    Columns = new List<KanbanColumnDefinition>
                    {
                        new("Ideias / Reserva", null, "#84CC16"),
                        new("A Fazer (Sprint)", null, "#F97316"),
                        new("Fazendo", 1, "#FACC15"),
                        new("Feito", null, "#10B981")
                    }
                },
                new KanbanTemplate
                {
                    Id = 2,
                    Name = "Modelo 2: Individual com Validação",
                    ShortName = "Modelo 2: Individual com Validação",
                    Subtitle = "5 colunas • WIP: 1 • Ideal para freelancers e aprovações",
                    ButtonText = "Usar Modelo 2",
                    CardBackground = "#85B7FB",
                    CardTitleColor = "#122C5C",
                    CardSubtitleColor = "#173772",
                    ButtonBackground = "#326FD2",
                    ButtonHoverBackground = "#2557AA",
                    ButtonForeground = "#FFFFFF",
                    BadgeBackground = "#D1E9FF",
                    BadgeForeground = "#175CD3",
                    Columns = new List<KanbanColumnDefinition>
                    {
                        new("Ideias / Reserva", null, "#84CC16"),
                        new("A Fazer (Sprint)", null, "#F97316"),
                        new("Fazendo", 1, "#FACC15"),
                        new("Em Revisão", 1, "#38BDF8"),
                        new("Feito", null, "#10B981")
                    }
                },
                new KanbanTemplate
                {
                    Id = 3,
                    Name = "Modelo 3: Geral / Multitarefa",
                    ShortName = "Modelo 3: Geral",
                    Subtitle = "5 colunas • WIP: 3 • Ideal para pequenas equipes diversas",
                    ButtonText = "Usar Modelo 3",
                    CardBackground = "#FCA742",
                    CardTitleColor = "#502004",
                    CardSubtitleColor = "#632907",
                    ButtonBackground = "#DA6405",
                    ButtonHoverBackground = "#B65304",
                    ButtonForeground = "#FFFFFF",
                    BadgeBackground = "#FEF0C7",
                    BadgeForeground = "#B54708",
                    Columns = new List<KanbanColumnDefinition>
                    {
                        new("Ideias / Reserva", null, "#84CC16"),
                        new("A Fazer (Sprint)", null, "#F97316"),
                        new("Fazendo", 3, "#FACC15"),
                        new("Em Revisão", 2, "#38BDF8"),
                        new("Feito", null, "#10B981")
                    }
                },
                new KanbanTemplate
                {
                    Id = 4,
                    Name = "Modelo 4: Desenvolvimento / Tech",
                    ShortName = "Modelo 4: Tech/Scrumban",
                    Subtitle = "5 colunas • Backlog + QA • Ideal para times de software",
                    ButtonText = "Usar Modelo 4",
                    CardBackground = "#284255",
                    CardTitleColor = "#FFFFFF",
                    CardSubtitleColor = "#CBD5E1",
                    ButtonBackground = "#192A37",
                    ButtonHoverBackground = "#0F1A22",
                    ButtonForeground = "#FFFFFF",
                    BadgeBackground = "#E2E8F0",
                    BadgeForeground = "#334155",
                    Columns = new List<KanbanColumnDefinition>
                    {
                        new("Backlog", null, "#64748B"),
                        new("Sprint Atual (A Fazer)", null, "#F97316"),
                        new("Em Andamento", 3, "#FACC15"),
                        new("Revisão / QA", 2, "#A855F7"),
                        new("Concluído", null, "#10B981")
                    }
                }
            };
        }
    }
}
