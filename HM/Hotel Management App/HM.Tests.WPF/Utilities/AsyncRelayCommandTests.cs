using FluentAssertions;
using HM.Presentation.WPF.Utilities;

namespace HM.Tests.WPF.Utilities;

public class AsyncRelayCommandTests
{
    [Fact]
    public async Task ExecuteAsync_Should_RunTheAction()
    {
        // Arrange
        var calls = 0;
        var command = new AsyncRelayCommand(() =>
        {
            calls++;
            return Task.CompletedTask;
        });

        // Act
        await command.ExecuteAsync();

        // Assert
        calls.Should().Be(1);
    }

    [Fact]
    public async Task ExecuteAsync_Should_NotRun_When_CanExecuteIsFalse()
    {
        // Arrange
        var calls = 0;
        var command = new AsyncRelayCommand(() =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => false);

        // Act
        await command.ExecuteAsync();

        // Assert
        command.CanExecute(null).Should().BeFalse();
        calls.Should().Be(0);
    }

    [Fact]
    public async Task ExecuteAsync_Should_PassExceptionToHandler_When_ActionThrows()
    {
        // Arrange
        Exception? handled = null;
        var command = new AsyncRelayCommand(
            () => throw new InvalidOperationException("boom"),
            null,
            ex => handled = ex);

        // Act
        await command.ExecuteAsync();

        // Assert
        handled.Should().BeOfType<InvalidOperationException>().Which.Message.Should().Be("boom");
    }

    [Fact]
    public async Task CanExecute_Should_ReturnFalse_While_Executing()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        var command = new AsyncRelayCommand(() => gate.Task);

        // Act
        var running = command.ExecuteAsync();
        var canExecuteWhileRunning = command.CanExecute(null);
        gate.SetResult();
        await running;

        // Assert
        canExecuteWhileRunning.Should().BeFalse();
        command.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public void Execute_Should_RunTheAction()
    {
        // Arrange
        var calls = 0;
        var command = new AsyncRelayCommand(() =>
        {
            calls++;
            return Task.CompletedTask;
        });

        // Act
        command.Execute(null);

        // Assert - the action completes synchronously, so the async void call has finished
        calls.Should().Be(1);
    }

    [Fact]
    public void CanExecuteChanged_Should_AllowSubscribeAndUnsubscribe()
    {
        // Arrange
        var command = new AsyncRelayCommand(() => Task.CompletedTask);
        EventHandler handler = (_, _) => { };

        // Act
        var act = () =>
        {
            command.CanExecuteChanged += handler;
            command.CanExecuteChanged -= handler;
        };

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Constructor_Should_Throw_When_ActionIsNull()
    {
        var act = () => new AsyncRelayCommand(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
