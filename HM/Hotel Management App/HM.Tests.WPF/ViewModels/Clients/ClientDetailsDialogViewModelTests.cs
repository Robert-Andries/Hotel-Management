using FluentAssertions;
using HM.Application.Rooms.GetAvailableRooms;
using HM.Domain.Abstractions;
using HM.Presentation.WPF.Services;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Clients.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Clients;

public class ClientDetailsDialogViewModelTests
{
    private readonly CreateBookingDialogViewModel _createBookingDialog;
    private readonly Mock<IDialogService> _dialogServiceMock = new();
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly ClientDetailsDialogViewModel _viewModel;

    public ClientDetailsDialogViewModelTests()
    {
        var navigationStore = Mock.Of<INavigationStore>();
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAvailableRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new List<RoomSearchResponse>()));
        _createBookingDialog = new CreateBookingDialogViewModel(navigationStore, _mediatorMock.Object,
            NullLogger<CreateBookingDialogViewModel>.Instance);
        _viewModel = new ClientDetailsDialogViewModel(navigationStore, _dialogServiceMock.Object,
            _createBookingDialog);
    }

    [Fact]
    public void InitializeUser_Should_SetUser_And_RaisePropertyChanged()
    {
        // Arrange
        var user = TestData.User();
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        _viewModel.InitializeUser(user);
        _viewModel.InitializeUser(user);

        // Assert
        _viewModel.User.Should().Be(user);
        changes.Should().Equal(nameof(ClientDetailsDialogViewModel.User));
    }

    [Fact]
    public void CreateBookingCommand_Should_OpenCreateBookingDialog_ForTheUser()
    {
        // Arrange
        _viewModel.InitializeUser(TestData.User());

        // Act
        _viewModel.CreateBookingCommand.Execute(null);

        // Assert - opening the booking dialog loads the available rooms for that user
        _dialogServiceMock.Verify(x => x.ShowDialog(_createBookingDialog), Times.Once);
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetAvailableRoomsQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void CreateBookingCommand_Should_DoNothing_When_NoUserIsSet()
    {
        // Act
        _viewModel.CreateBookingCommand.Execute(null);

        // Assert
        _dialogServiceMock.Verify(x => x.ShowDialog(It.IsAny<CreateBookingDialogViewModel>()), Times.Never);
    }

    [Fact]
    public void CloseCommand_Should_CloseWithFalse()
    {
        // Arrange
        bool? closedWith = null;
        _viewModel.RequestClose += result => closedWith = result;

        // Act
        _viewModel.CloseCommand.Execute(null);

        // Assert
        closedWith.Should().BeFalse();
    }
}
