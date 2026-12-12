using FluentAssertions;
using HM.Application.Rooms.FinishMaintenance;
using HM.Domain.Abstractions;
using HM.Domain.Rooms;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Rooms.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Rooms;

public class EditRoomDialogViewModelTests
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly EditRoomDialogViewModel _viewModel;
    private bool? _closedWith;

    public EditRoomDialogViewModelTests()
    {
        _viewModel = new EditRoomDialogViewModel(Mock.Of<INavigationStore>(), _mediatorMock.Object,
            NullLogger<EditRoomDialogViewModel>.Instance);
        _viewModel.RequestClose += result => _closedWith = result;
    }

    [Fact]
    public void ClearMaintenanceCommand_Should_BeEnabled_OnlyForRoomsInMaintenance()
    {
        _viewModel.ClearMaintenanceCommand.CanExecute(null).Should().BeFalse();

        _viewModel.InitializeRoom(TestData.Room());
        _viewModel.ClearMaintenanceCommand.CanExecute(null).Should().BeFalse();

        _viewModel.InitializeRoom(TestData.RoomInMaintenance());
        _viewModel.ClearMaintenanceCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task ClearMaintenanceCommand_Should_FinishMaintenance_And_Close()
    {
        // Arrange
        var room = TestData.RoomInMaintenance();
        _viewModel.InitializeRoom(room);
        _mediatorMock.Setup(x => x.Send(It.IsAny<FinishMaintenanceCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        await _viewModel.ClearMaintenanceCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(new FinishMaintenanceCommand(room.Id), It.IsAny<CancellationToken>()),
            Times.Once);
        _closedWith.Should().BeTrue();
    }

    [Fact]
    public async Task ClearMaintenanceCommand_Should_ShowError_And_StayOpen_When_ItFails()
    {
        // Arrange
        _viewModel.InitializeRoom(TestData.RoomInMaintenance());
        _mediatorMock.Setup(x => x.Send(It.IsAny<FinishMaintenanceCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(RoomErrors.NotFound));

        // Act
        await _viewModel.ClearMaintenanceCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be(RoomErrors.NotFound.Name);
        _closedWith.Should().BeNull();
    }

    [Fact]
    public void CancelCommand_Should_CloseWithFalse()
    {
        _viewModel.CancelCommand.Execute(null);

        _closedWith.Should().BeFalse();
    }

    [Fact]
    public void ErrorMessage_Should_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        var changes = 0;
        _viewModel.PropertyChanged += (_, _) => changes++;

        // Act
        _viewModel.ErrorMessage = "error";
        _viewModel.ErrorMessage = "error";

        // Assert
        changes.Should().Be(1);
    }
}
