using FluentAssertions;
using HM.Application.Bookings.GetAllBookings;
using HM.Application.Bookings.Shared;
using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Presentation.WPF.Services;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Bookings;
using HM.Presentation.WPF.ViewModels.Bookings.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Bookings;

public class BookingViewModelTests
{
    private readonly Mock<IDialogService> _dialogServiceMock = new();
    private readonly EditBookingDialogViewModel _editDialog;
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly BookingViewModel _viewModel;

    public BookingViewModelTests()
    {
        var navigationStore = Mock.Of<INavigationStore>();
        _editDialog = new EditBookingDialogViewModel(navigationStore,
            NullLogger<EditBookingDialogViewModel>.Instance, _mediatorMock.Object);
        _viewModel = new BookingViewModel(navigationStore, NullLogger<BookingViewModel>.Instance,
            _dialogServiceMock.Object, _mediatorMock.Object, _editDialog);
    }

    [Fact]
    public async Task RefreshCommand_Should_LoadBookings()
    {
        // Arrange
        var bookings = new List<BookingResponse> { TestData.Booking(), TestData.Booking() };
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(bookings));

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Bookings.Should().Equal(bookings);
    }

    [Fact]
    public async Task RefreshCommand_Should_AskForCompletedBookings_When_Selected()
    {
        // Arrange
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new List<BookingResponse>()));
        _viewModel.SeeCompletedBookings = true;

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(It.Is<GetAllBookingsQuery>(q => q.SeeCompletedBookings),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshCommand_Should_KeepCurrentList_When_QueryFails()
    {
        // Arrange
        var existing = TestData.Booking();
        _viewModel.Bookings.Add(existing);
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<List<BookingResponse>>(BookingErrors.NotFound));

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Bookings.Should().ContainSingle().Which.Should().Be(existing);
    }

    [Fact]
    public async Task EditBookingsCommand_Should_OpenDialogAndRefresh_When_Saved()
    {
        // Arrange
        var booking = TestData.Booking();
        _viewModel.Booking = booking;
        _dialogServiceMock.Setup(x => x.ShowDialog(_editDialog)).Returns(true);
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(new List<BookingResponse> { booking }));

        // Act
        await _viewModel.EditBookingsCommand.RunAsync();

        // Assert
        _editDialog.Booking.Should().Be(booking);
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EditBookingsCommand_Should_NotRefresh_When_Cancelled()
    {
        // Arrange
        _viewModel.Booking = TestData.Booking();
        _dialogServiceMock.Setup(x => x.ShowDialog(_editDialog)).Returns(false);

        // Act
        await _viewModel.EditBookingsCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetAllBookingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EditBookingsCommand_Should_NotThrow_When_NoBookingIsSelected()
    {
        // Act - the exception is handled by the command
        var act = () => _viewModel.EditBookingsCommand.RunAsync();

        // Assert
        await act.Should().NotThrowAsync();
        _dialogServiceMock.Verify(x => x.ShowDialog(It.IsAny<EditBookingDialogViewModel>()), Times.Never);
    }

    [Fact]
    public void Properties_Should_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        var booking = TestData.Booking();

        // Act
        _viewModel.Booking = booking;
        _viewModel.Booking = booking;
        _viewModel.SeeCompletedBookings = true;
        _viewModel.SeeCompletedBookings = true;

        // Assert
        changes.Should().Equal(nameof(BookingViewModel.Booking), nameof(BookingViewModel.SeeCompletedBookings));
    }
}
