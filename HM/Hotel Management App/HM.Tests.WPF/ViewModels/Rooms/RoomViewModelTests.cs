using FluentAssertions;
using HM.Application.Rooms.GetAllRooms;
using HM.Application.Rooms.Shared;
using HM.Domain.Abstractions;
using HM.Domain.Rooms;
using HM.Presentation.WPF.Services;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Rooms;
using HM.Presentation.WPF.ViewModels.Rooms.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Rooms;

public class RoomViewModelTests
{
    private readonly Mock<IDialogService> _dialogServiceMock = new();
    private readonly EditRoomDialogViewModel _editDialog;
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly RoomViewModel _viewModel;

    public RoomViewModelTests()
    {
        var navigationStore = Mock.Of<INavigationStore>();
        _editDialog = new EditRoomDialogViewModel(navigationStore, _mediatorMock.Object,
            NullLogger<EditRoomDialogViewModel>.Instance);
        _viewModel = new RoomViewModel(navigationStore, _mediatorMock.Object, _dialogServiceMock.Object, _editDialog,
            NullLogger<RoomViewModel>.Instance);
    }

    private void SetupRooms(params RoomResponse[] rooms)
    {
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(rooms.ToList()));
    }

    [Fact]
    public async Task RefreshCommand_Should_LoadRooms()
    {
        // Arrange
        var rooms = new[] { TestData.Room(101), TestData.Room(102) };
        SetupRooms(rooms);

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Rooms.Should().Equal(rooms);
    }

    [Fact]
    public async Task RefreshCommand_Should_KeepCurrentList_When_QueryFails()
    {
        // Arrange
        var existing = TestData.Room();
        _viewModel.Rooms.Add(existing);
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<List<RoomResponse>>(RoomErrors.NotFound));

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Rooms.Should().ContainSingle().Which.Should().Be(existing);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task AddCommand_Should_RefreshOnlyWhenRoomWasAdded(bool dialogResult, int expectedRefreshes)
    {
        // Arrange
        SetupRooms();
        _dialogServiceMock.Setup(x => x.ShowDialog(It.IsAny<AddRoomDialogViewModel?>())).Returns(dialogResult);

        // Act
        await _viewModel.AddCommand.RunAsync();

        // Assert
        _dialogServiceMock.Verify(x => x.ShowDialog(It.IsAny<AddRoomDialogViewModel?>()), Times.Once);
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetAllRoomsQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(expectedRefreshes));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task EditRoomCommand_Should_OpenDialogForSelectedRoom(bool dialogResult, int expectedRefreshes)
    {
        // Arrange
        var room = TestData.Room();
        SetupRooms(room);
        _viewModel.Room = room;
        _dialogServiceMock.Setup(x => x.ShowDialog(_editDialog)).Returns(dialogResult);

        // Act
        await _viewModel.EditRoomCommand.RunAsync();

        // Assert
        _editDialog.Room.Should().Be(room);
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetAllRoomsQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(expectedRefreshes));
    }

    [Fact]
    public void Room_Should_IgnoreNull_And_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        var room = TestData.Room();
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        _viewModel.Room = room;
        _viewModel.Room = room;
        _viewModel.Room = null;

        // Assert
        _viewModel.Room.Should().Be(room);
        changes.Should().Equal(nameof(RoomViewModel.Room));
    }
}
