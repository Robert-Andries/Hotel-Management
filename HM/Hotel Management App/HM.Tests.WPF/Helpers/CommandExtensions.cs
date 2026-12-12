using System.Windows.Input;
using HM.Presentation.WPF.Utilities;

namespace HM.Tests.WPF.Helpers;

internal static class CommandExtensions
{
    /// <summary>
    ///     Runs a view model command and waits for it to finish, whether it is synchronous or asynchronous.
    ///     <see cref="ICommand.Execute" /> on an <see cref="AsyncRelayCommand" /> is async void, so it cannot be awaited.
    /// </summary>
    public static Task RunAsync(this ICommand command)
    {
        if (command is AsyncRelayCommand asyncCommand) return asyncCommand.ExecuteAsync();

        command.Execute(null);
        return Task.CompletedTask;
    }
}
