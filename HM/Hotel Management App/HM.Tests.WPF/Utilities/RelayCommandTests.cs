using FluentAssertions;
using HM.Presentation.WPF.Utilities;

namespace HM.Tests.WPF.Utilities;

public class RelayCommandTests
{
    [Fact]
    public void Execute_Should_InvokeAction_WithParameter()
    {
        // Arrange
        object? received = null;
        var command = new RelayCommand(p => received = p);

        // Act
        command.Execute("value");

        // Assert
        received.Should().Be("value");
    }

    [Fact]
    public void Execute_Should_InvokeParameterlessAction()
    {
        // Arrange
        var calls = 0;
        var command = new RelayCommand(() => calls++);

        // Act
        command.Execute(null);

        // Assert
        calls.Should().Be(1);
    }

    [Fact]
    public void CanExecute_Should_ReturnTrue_When_NoPredicateIsGiven()
    {
        new RelayCommand(() => { }).CanExecute(null).Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CanExecute_Should_ReturnPredicateResult(bool canExecute)
    {
        new RelayCommand(() => { }, () => canExecute).CanExecute(null).Should().Be(canExecute);
    }

    [Fact]
    public void RaiseCanExecuteChanged_Should_RaiseEvent()
    {
        // Arrange
        var command = new RelayCommand(() => { });
        var raised = false;
        command.CanExecuteChanged += (_, _) => raised = true;

        // Act
        command.RaiseCanExecuteChanged();

        // Assert
        raised.Should().BeTrue();
    }

    [Fact]
    public void Constructor_Should_Throw_When_ActionIsNull()
    {
        var withParameter = () => new RelayCommand((Action<object?>)null!);
        var withoutParameter = () => new RelayCommand((Action)null!);

        withParameter.Should().Throw<ArgumentNullException>();
        withoutParameter.Should().Throw<ArgumentNullException>();
    }
}
