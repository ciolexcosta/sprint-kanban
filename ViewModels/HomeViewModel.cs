using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using MeuKanbanSprint.Models;
using MeuKanbanSprint.Services;

namespace MeuKanbanSprint.ViewModels
{
    /// <summary>
    /// ViewModel da tela inicial, expondo projetos recentes, modelos disponíveis e comandos de navegação.
    /// </summary>
    public class HomeViewModel : ViewModelBase
    {
        private readonly ProjectService _projectService;

        public ObservableCollection<RecentProject> RecentProjects { get; }
        public ObservableCollection<KanbanTemplate> Templates { get; }

        public ICommand CreateNewProjectCommand { get; }
        public ICommand OpenExistingProjectCommand { get; }
        public ICommand OpenRecentProjectCommand { get; }
        public ICommand UseTemplateCommand { get; }

        public event Action? RequestCreateNewProject;
        public event Action? RequestOpenExistingProject;
        public event Action<RecentProject>? RequestOpenProject;
        public event Action<KanbanTemplate>? RequestUseTemplate;

        public HomeViewModel(ProjectService? projectService = null)
        {
            _projectService = projectService ?? new ProjectService();

            RecentProjects = new ObservableCollection<RecentProject>(_projectService.GetRecentProjects());
            Templates = new ObservableCollection<KanbanTemplate>(_projectService.GetTemplates());

            CreateNewProjectCommand = new RelayCommand(() => RequestCreateNewProject?.Invoke());
            OpenExistingProjectCommand = new RelayCommand(() => RequestOpenExistingProject?.Invoke());
            OpenRecentProjectCommand = new RelayCommand(param =>
            {
                if (param is RecentProject project)
                {
                    RequestOpenProject?.Invoke(project);
                }
            });
            UseTemplateCommand = new RelayCommand(param =>
            {
                if (param is KanbanTemplate template)
                {
                    RequestUseTemplate?.Invoke(template);
                }
                else if (param is int templateId)
                {
                    var found = _projectService.GetTemplates().Find(t => t.Id == templateId);
                    if (found != null)
                    {
                        RequestUseTemplate?.Invoke(found);
                    }
                }
            });
        }

        public void RefreshRecentProjects()
        {
            RecentProjects.Clear();
            foreach (var p in _projectService.GetRecentProjects())
            {
                RecentProjects.Add(p);
            }
        }
    }
}
