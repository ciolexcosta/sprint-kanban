using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MeuKanbanSprint.ViewModels
{
    /// <summary>
    /// Classe base abstrata para ViewModels que implementam <see cref="INotifyPropertyChanged"/>,
    /// facilitando a notificação de propriedades para data binding no WPF.
    /// </summary>
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Dispara a notificação de alteração de propriedade para a interface WPF.</summary>
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>Atualiza o campo de apoio apenas se o valor mudou, disparando <see cref="OnPropertyChanged"/>.</summary>
        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
