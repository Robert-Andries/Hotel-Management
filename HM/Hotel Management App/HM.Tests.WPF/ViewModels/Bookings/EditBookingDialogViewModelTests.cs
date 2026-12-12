using FluentAssertions;
using HM.Application.Bookings.CheckInGuest;
using HM.Application.Bookings.CheckOutGuest;
using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Value_Objects;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Bookings.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Bookings;

public class EditBookingDialogViewModelTests
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly EditBookingDialogViewModel _viewModel;
    private bool? _closedWith;

    public EditBookingDialogViewModelTests()
    {
        _viewModel = new EditBookingDialogViewModel(Mock.Of<INavigationStore>(),
            NullLogger<EditBookingDialogViewModel>.Instance, _mediatorMock.Object);
        _viewModel.RequestClose += result => _closedWith = result;
    }

    [Theory]
    [InlineData(BookingStatus.Reserved, "Check In", true)]
    [InlineData(BookingStatus.CheckedIn, "Check Out", true)]
    [InlineData(BookingStatus.Completed, "", false)]
    [InlineData(BookingStatus.Cancelled, "", false)]
    public void InitializeBooking_Should_SetActionButton_ForStatus(BookingStatus status, string text, bool visible)
    {
        // Act
        _viewModel.InitializeBooking(TestData.Booking(status));

        // Assert
        _viewModel.ActionButtonText.Should().Be(text);
        _viewModel.IsActionButtonVisible.Should().Be(visible);
        _viewModel.ExecuteActionCommand.CanExecute(null).Should().Be(visible);
    }

    [Fact]
    public async Task ExecuteActionCommand_Should_CheckIn_And_Close_When_Reserved()
    {
        // Arrange
        var booking = TestData.Booking(BookingStatus.Reserved);
        _viewModel.InitializeBooking(booking);
        _mediatorMock.Setup(x => x.Send(It.IsAny<CheckInGuestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        await _viewModel.ExecuteActionCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(new CheckInGuestCommand(booking.Id), It.IsAny<CancellationToken>()),
            Times.Once);
        _closedWith.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteActionCommand_Should_CheckOut_And_Close_When_CheckedIn()
    {
        // Arrange
        var booking = TestData.Booking(BookingStatus.CheckedIn);
        _viewModel.InitializeBooking(booking);
        _mediatorMock.Setup(x => x.Send(It.IsAny<CheckOutGuestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        await _viewModel.ExecuteActionCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(new CheckOutGuestCommand(booking.Id), It.IsAny<CancellationToken>()),
            Times.Once);
        _closedWith.Should().BeTrue();
    }

    [Fact]
    public async Task ExecuteActionCommand_Should_ShowError_And_StayOpen_When_ActionFails()
    {
        // Arrange
        _viewModel.InitializeBooking(TestData.Booking(BookingStatus.Reserved));
        _mediatorMock.Setup(x => x.Send(It.IsAny<CheckInGuestCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(BookingErrors.NotReserved));

        // Act
        await _viewModel.ExecuteActionCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be(BookingErrors.NotReserved.Name);
        _closedWith.Should().BeNull();
    }

    [Fact]
    public async Task ExecuteActionCommand_Should_NotRun_When_NoBookingIsSet()
    {
        // Act
        await _viewModel.ExecuteActionCommand.RunAsync();

        // Assert
        _viewModel.ExecuteActionCommand.CanExecute(null).Should().BeFalse();
        _mediatorMock.VerifyNoOtherCalls();
    }

    [Fact]
    public void CancelCommand_Should_CloseWithFalse()
    {
        // Act
        _viewModel.CancelCommand.Execute(null);

        // Assert
        _closedWith.Should().BeFalse();
    }

    [Fact]
    public void Properties_Should_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        _viewModel.ErrorMessage = "error";
        _viewModel.ErrorMessage = "error";
        _viewModel.ActionButtonText = "text";
        _viewModel.ActionButtonText = "text";

        // Assert
        changes.Should().Equal(nameof(EditBookingDialogViewModel.ErrorMessage),
            nameof(EditBookingDialogViewModel.ActionButtonText));
    }
}
