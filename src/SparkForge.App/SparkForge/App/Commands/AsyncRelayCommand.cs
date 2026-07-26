using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace SparkForge.App.Commands;

public sealed class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> execute;

    private readonly Predicate<object?>? canExecute;

    private bool isRunning;

    public event EventHandler? CanExecuteChanged;

    public AsyncRelayCommand(Func<object?, Task> execute, Predicate<object?>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException("execute");
        this.canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        if (!isRunning)
        {
            return canExecute?.Invoke(parameter) ?? true;
        }
        return false;
    }

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return;
        }
        isRunning = true;
        NotifyCanExecuteChanged();
        try
        {
            await execute(parameter);
        }
        finally
        {
            isRunning = false;
            NotifyCanExecuteChanged();
        }
    }

    public void NotifyCanExecuteChanged()
    {
        this.CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
