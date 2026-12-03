using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MeuKanbanSprint.Models
{
    /// <summary>
    /// Níveis de prioridade atribuíveis a cada cartão Kanban.
    /// </summary>
    public enum TaskPriority
    {
        Baixa,
        Media,
        Alta,
        Critica
    }

    /// <summary>
    /// Entidade que representa uma tarefa (cartão) dentro de uma coluna do quadro Kanban.
    /// Armazena anotações, prioridade, vínculo de sprint, bloqueio e timestamps reais de execução.
    /// </summary>
    public class KanbanTask : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString();
        private string _title = string.Empty;
        private string _description = string.Empty;
        private string _columnId = string.Empty;
        private TaskPriority _priority = TaskPriority.Media;
        private string _sprintId = string.Empty;
        private bool _isBlocked = false;
        private string _avatarName = string.Empty;
        private string _statusTag = string.Empty;
        private string _completedDateText = string.Empty;
        private string _cardColor = "#FFFFFF";
        private DateTime? _startTime;
        private DateTime? _endTime;
        private DateTime _createdAt = DateTime.Now;

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        public string ColumnId
        {
            get => _columnId;
            set { _columnId = value; OnPropertyChanged(); }
        }

        public TaskPriority Priority
        {
            get => _priority;
            set 
            { 
                _priority = value; 
                OnPropertyChanged();
                OnPropertyChanged(nameof(PriorityText));
                OnPropertyChanged(nameof(PriorityBadgeBackground));
                OnPropertyChanged(nameof(PriorityBadgeForeground));
            }
        }

        public string SprintId
        {
            get => _sprintId;
            set { _sprintId = value; OnPropertyChanged(); }
        }

        public bool IsBlocked
        {
            get => _isBlocked;
            set { _isBlocked = value; OnPropertyChanged(); }
        }

        public string AvatarName
        {
            get => _avatarName;
            set { _avatarName = value; OnPropertyChanged(); }
        }

        public string StatusTag
        {
            get => _statusTag;
            set { _statusTag = value; OnPropertyChanged(); }
        }

        public string CompletedDateText
        {
            get => _completedDateText;
            set { _completedDateText = value; OnPropertyChanged(); }
        }

        public string CardColor
        {
            get => _cardColor;
            set { _cardColor = value; OnPropertyChanged(); }
        }

        public DateTime? StartTime
        {
            get => _startTime;
            set { _startTime = value; OnPropertyChanged(); }
        }

        public DateTime? EndTime
        {
            get => _endTime;
            set { _endTime = value; OnPropertyChanged(); }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set { _createdAt = value; OnPropertyChanged(); }
        }

        public string PriorityText => Priority switch
        {
            TaskPriority.Alta => "Prio: Alta",
            TaskPriority.Media => "Prio: Média",
            TaskPriority.Baixa => "Prio: Baixa",
            TaskPriority.Critica => "Prio: Crítica",
            _ => "Prio: Média"
        };

        public string PriorityBadgeBackground => Services.ThemeService.IsNeonTheme
            ? Services.ThemeService.CurrentTheme.NeonPrioBgHex
            : Priority switch
            {
                TaskPriority.Alta => "#EF4444",
                TaskPriority.Media => "#EAB308",
                TaskPriority.Baixa => "#10B981",
                TaskPriority.Critica => "#8B5CF6",
                _ => "#EAB308"
            };

        public string PriorityBadgeForeground => Services.ThemeService.IsNeonTheme
            ? Services.ThemeService.CurrentTheme.NeonAccentHex
            : Priority switch
            {
                TaskPriority.Alta => "#FFFFFF",
                TaskPriority.Media => "#1F2937",
                TaskPriority.Baixa => "#FFFFFF",
                TaskPriority.Critica => "#FFFFFF",
                _ => "#1F2937"
            };

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
    }

    /// <summary>
    /// Representa uma coluna do quadro Kanban (ex.: Ideias/Reserva, A Fazer, Fazendo, Feito),
    /// contendo sua lista observável de tarefas e o limite opcional de trabalho em andamento (WIP).
    /// </summary>
    public class KanbanColumn : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString();
        private string _title = string.Empty;
        private int? _wipLimit;
        private string _headerColor = "#4A5568";
        private ObservableCollection<KanbanTask> _tasks = new();

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public int? WipLimit
        {
            get => _wipLimit;
            set 
            { 
                _wipLimit = value; 
                OnPropertyChanged();
                OnPropertyChanged(nameof(WipDisplay));
                OnPropertyChanged(nameof(IsWipExceeded));
            }
        }

        public string HeaderColor
        {
            get => _headerColor;
            set { _headerColor = value; OnPropertyChanged(); }
        }

        public ObservableCollection<KanbanTask> Tasks
        {
            get => _tasks;
            set 
            { 
                _tasks = value; 
                OnPropertyChanged();
                OnPropertyChanged(nameof(TaskCount));
                OnPropertyChanged(nameof(WipDisplay));
                OnPropertyChanged(nameof(IsWipExceeded));
            }
        }

        public int TaskCount => Tasks.Count;

        public string WipDisplay
        {
            get
            {
                if (WipLimit.HasValue)
                {
                    return $"({TaskCount}/{WipLimit.Value})";
                }
                return $"({TaskCount})";
            }
        }

        public string HeaderSubtitle
        {
            get
            {
                if (WipLimit.HasValue)
                {
                    return $"(Limite: {WipLimit.Value})";
                }
                return string.Empty;
            }
        }

        public bool IsWipExceeded => WipLimit.HasValue && TaskCount > WipLimit.Value;
        public bool IsWipAtLimit => WipLimit.HasValue && TaskCount >= WipLimit.Value;

        public void NotifyTasksChanged()
        {
            OnPropertyChanged(nameof(TaskCount));
            OnPropertyChanged(nameof(WipDisplay));
            OnPropertyChanged(nameof(IsWipExceeded));
            OnPropertyChanged(nameof(IsWipAtLimit));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
    }

    /// <summary>
    /// Representa um ciclo de Sprint com período definido e controle estrito de ciclo de vida
    /// (apenas uma sprint pode estar ativa por vez; uma nova só inicia após encerrar a anterior).
    /// </summary>
    public class Sprint : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString();
        private string _name = "Sprint 01";
        private DateTime _startDate = DateTime.Today;
        private DateTime _endDate = DateTime.Today.AddDays(14);
        private bool _isActive = true;
        private bool _isCompleted = false;
        private DateTime? _completedAt;

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); OnPropertyChanged(nameof(DateRangeDisplay)); }
        }

        public DateTime StartDate
        {
            get => _startDate;
            set { _startDate = value; OnPropertyChanged(); OnPropertyChanged(nameof(DateRangeDisplay)); }
        }

        public DateTime EndDate
        {
            get => _endDate;
            set { _endDate = value; OnPropertyChanged(); OnPropertyChanged(nameof(DateRangeDisplay)); }
        }

        public bool IsActive
        {
            get => _isActive;
            set { _isActive = value; OnPropertyChanged(); }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set { _isCompleted = value; OnPropertyChanged(); }
        }

        public DateTime? CompletedAt
        {
            get => _completedAt;
            set { _completedAt = value; OnPropertyChanged(); }
        }

        public string DateRangeDisplay => $"{Name}: {StartDate:dd/MM} a {EndDate:dd/MM}";

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
    }

    /// <summary>
    /// Entidade raiz de um projeto salvo em disco no formato JSON (<c>.kanban</c>).
    /// Agrupa o modelo selecionado, histórico de sprints e todas as colunas com suas tarefas.
    /// </summary>
    public class KanbanProject : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString();
        private string _name = "Novo Projeto Kanban";
        private int _templateId = 1;
        private string _templateName = "Modelo 1: Foco Individual Direto";
        private DateTime _lastModified = DateTime.Now;
        private string _filePath = string.Empty;
        private ObservableCollection<Sprint> _sprints = new();
        private string _currentSprintId = string.Empty;
        private ObservableCollection<KanbanColumn> _columns = new();

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public int TemplateId
        {
            get => _templateId;
            set { _templateId = value; OnPropertyChanged(); }
        }

        public string TemplateName
        {
            get => _templateName;
            set { _templateName = value; OnPropertyChanged(); }
        }

        public DateTime LastModified
        {
            get => _lastModified;
            set { _lastModified = value; OnPropertyChanged(); }
        }

        public string FilePath
        {
            get => _filePath;
            set { _filePath = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Sprint> Sprints
        {
            get => _sprints;
            set { _sprints = value; OnPropertyChanged(); }
        }

        public string CurrentSprintId
        {
            get => _currentSprintId;
            set { _currentSprintId = value; OnPropertyChanged(); }
        }

        public ObservableCollection<KanbanColumn> Columns
        {
            get => _columns;
            set { _columns = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
    }
}
