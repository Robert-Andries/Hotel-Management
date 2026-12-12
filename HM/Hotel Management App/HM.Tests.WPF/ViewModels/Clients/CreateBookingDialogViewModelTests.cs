using FluentAssertions;
using HM.Application.Bookings.AddBooking;
using HM.Application.Rooms.GetAvailableRooms;
using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Domain.Rooms;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Clients.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Clients;

public class CreateBookingDialogViewModelTests
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly CreateBookingDialogViewModel _viewModel;
    private bool? _closedWith;

    public CreateBookingDialogViewModelTests()
    {
        _viewModel = new CreateBookingDialogViewModel(Mock.Of<INavigationStore>(), _mediatorMock.Object,
            NullLogger<CreateBookingDialogViewModel>.Instance);
        _viewModel.RequestClose += result => _closedWith = result;
    }

    private void SetupAvailableRooms(params RoomSearchResponse[] rooms)
    {
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAvailableRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(rooms.ToList()));
    }

    [Fact]
    public void InitializeUser_Should_LoadAvailableRooms_ForSelectedDates()
    {
        // Arrange
        var rooms = new[] { TestData.RoomSearch(), TestData.RoomSearch() };
        SetupAvailableRooms(rooms);

        // Act
        _viewModel.InitializeUser(Guid.NewGuid());

        // Assert
        _viewModel.Rooms.Should().Equal(rooms);
        _mediatorMock.Verify(x => x.Send(It.Is<GetAvailableRoomsQuery>(q =>
                q.StartDate == DateOnly.FromDateTime(DateTime.Today) &&
                q.EndDate == DateOnly.FromDateTime(DateTime.Today.AddDays(1))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void ChangingDates_Should_ReloadRooms_And_ClearSelection_When_RoomIsNoLongerAvailable()
    {
        // Arrange
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);
        _viewModel.InitializeUser(Guid.NewGuid());
        _viewModel.SelectedRoom = room;

        SetupAvailableRooms(TestData.RoomSearch());

        // Act
        _viewModel.EndDate = DateTime.Today.AddDays(5);

        // Assert
        _viewModel.SelectedRoom.Should().BeNull();
        _viewModel.Rooms.Should().ContainSingle().Which.RoomId.Should().NotBe(room.RoomId);
    }

    [Fact]
    public void ChangingDates_Should_KeepSelection_When_RoomIsStillAvailable()
    {
        // Arrange
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);
        _viewModel.InitializeUser(Guid.NewGuid());
        _viewModel.SelectedRoom = room;

        // Act
        _viewModel.StartDate = DateTime.Today.AddDays(1);
        _viewModel.EndDate = DateTime.Today.AddDays(3);

        // Assert
        _viewModel.SelectedRoom.Should().Be(room);
    }

    [Fact]
    public void LoadingRooms_Should_KeepList_When_QueryFails()
    {
        // Arrange
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAvailableRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<List<RoomSearchResponse>>(RoomErrors.NotFound));

        // Act
        _viewModel.InitializeUser(Guid.NewGuid());

        // Assert
        _viewModel.Rooms.Should().BeEmpty();
        _viewModel.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public void LoadingRooms_Should_ShowError_When_AnExceptionIsThrown()
    {
        // Arrange
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAvailableRoomsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        // Act
        _viewModel.RefreshRoomsCommand.Execute(null);

        // Assert
        _viewModel.ErrorMessage.Should().Be("Failed to load rooms due to an unexpected error.");
    }

    [Fact]
    public void ConfirmCommand_Should_RequireRoom_And_ValidDates()
    {
        // Arrange
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);

        // Act & Assert
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeFalse();

        _viewModel.SelectedRoom = room;
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeTrue();

        _viewModel.EndDate = _viewModel.StartDate;
        _viewModel.ConfirmCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmCommand_Should_AddBooking_And_Close()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);
        _viewModel.InitializeUser(userId);
        _viewModel.SelectedRoom = room;
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddBookingCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(Guid.NewGuid()));

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(new AddBookingCommand(userId,
                DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(1)), room.RoomId),
            It.IsAny<CancellationToken>()), Times.Once);
        _closedWith.Should().BeTrue();
    }

    [Fact]
    public async Task ConfirmCommand_Should_ShowError_And_StayOpen_When_BookingFails()
    {
        // Arrange
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);
        _viewModel.InitializeUser(Guid.NewGuid());
        _viewModel.SelectedRoom = room;
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddBookingCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<Guid>(BookingErrors.Overlapping));

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be(BookingErrors.Overlapping.Name);
        _closedWith.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmCommand_Should_ShowGenericError_When_AnExceptionIsThrown()
    {
        // Arrange
        var room = TestData.RoomSearch();
        SetupAvailableRooms(room);
        _viewModel.SelectedRoom = room;
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddBookingCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        // Act
        await _viewModel.ConfirmCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be("An unexpected error occurred.");
    }

    [Fact]
    public void CancelCommand_Should_CloseWithFalse()
    {
        _viewModel.CancelCommand.Execute(null);

        _closedWith.Should().BeFalse();
    }
}
