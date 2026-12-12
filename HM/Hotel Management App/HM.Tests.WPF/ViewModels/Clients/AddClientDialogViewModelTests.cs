using FluentAssertions;
using HM.Application.Users.AddUser;
using HM.Domain.Abstractions;
using HM.Domain.Users;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Clients.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Clients;

public class AddClientDialogViewModelTests
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly AddClientDialogViewModel _viewModel;
    private bool? _closedWith;

    public AddClientDialogViewModelTests()
    {
        _viewModel = new AddClientDialogViewModel(Mock.Of<INavigationStore>(), _mediatorMock.Object,
            NullLogger<AddClientDialogViewModel>.Instance);
        _viewModel.RequestClose += result => _closedWith = result;
    }

    private void FillValidClient()
    {
        _viewModel.FirstName = "Ana";
        _viewModel.LastName = "Pop";
        _viewModel.Email = "ana.pop@test.com";
        _viewModel.PhoneNumber = "712345678";
        _viewModel.CountryCode = "+40";
        _viewModel.DateOfBirth = new DateTime(1990, 5, 1);
    }

    [Fact]
    public void ConfirmCommand_Should_BeEnabled_OnlyWhenAllRequiredFieldsAreFilled()
    {
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeFalse();

        FillValidClient();
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeTrue();

        _viewModel.Email = " ";
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmCommand_Should_AddUser_And_Close()
    {
        // Arrange
        FillValidClient();
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddUserCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(Guid.NewGuid()));

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(
            new AddUserCommand("Ana", "Pop", "712345678", "+40", "ana.pop@test.com", new DateOnly(1990, 5, 1)),
            It.IsAny<CancellationToken>()), Times.Once);
        _closedWith.Should().BeTrue();
        _viewModel.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task ConfirmCommand_Should_ShowError_And_StayOpen_When_AddFails()
    {
        // Arrange
        FillValidClient();
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddUserCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<Guid>(UserErrors.NotFound));

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be(UserErrors.NotFound.Name);
        _closedWith.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmCommand_Should_ShowGenericError_When_AnExceptionIsThrown()
    {
        // Arrange
        FillValidClient();
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddUserCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be("An unexpected error occurred.");
        _closedWith.Should().BeNull();
    }

    [Fact]
    public void CancelCommand_Should_CloseWithFalse()
    {
        _viewModel.CancelCommand.Execute(null);

        _closedWith.Should().BeFalse();
    }

    [Fact]
    public void Properties_Should_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        FillValidClient();
        var changes = 0;
        _viewModel.PropertyChanged += (_, _) => changes++;

        // Act - same values again
        FillValidClient();
        _viewModel.ErrorMessage = string.Empty;

        // Assert
        changes.Should().Be(0);
    }
}
