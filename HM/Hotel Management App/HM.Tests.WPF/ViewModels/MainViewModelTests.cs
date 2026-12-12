using FluentAssertions;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels;
using HM.Presentation.WPF.ViewModels.Bookings;
using HM.Presentation.WPF.ViewModels.Clients;
using HM.Presentation.WPF.ViewModels.Rooms;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels;

public class MainViewModelTests
{
    private readonly Mock<INavigationStore> _navigationStoreMock = new();

    [Fact]
    public void Constructor_Should_NavigateToBookings_When_NothingIsShown()
    {
        // Arrange
        _navigationStoreMock.Setup(x => x.CurrentViewModel).Returns((BaseViewModel?)null);

        // Act
        _ = new MainViewModel(_navigationStoreMock.Object, NullLogger<MainViewModel>.Instance);

        // Assert
        _navigationStoreMock.Verify(x => x.NavigateTo<BookingViewModel>(), Times.Once);
    }

    [Fact]
    public void Constructor_Should_NotNavigate_When_AViewIsAlreadyShown()
    {
        // Arrange
        _navigationStoreMock.Setup(x => x.CurrentViewModel)
            .Returns(new BaseViewModel(_navigationStoreMock.Object));

        // Act
        _ = new MainViewModel(_navigationStoreMock.Object, NullLogger<MainViewModel>.Instance);

        // Assert
        _navigationStoreMock.Verify(x => x.NavigateTo<BookingViewModel>(), Times.Never);
    }

    [Fact]
    public void Commands_Should_NavigateToTheirViews()
    {
        // Arrange
        _navigationStoreMock.Setup(x => x.CurrentViewModel)
            .Returns(new BaseViewModel(_navigationStoreMock.Object));
        var viewModel = new MainViewModel(_navigationStoreMock.Object, NullLogger<MainViewModel>.Instance);

        // Act
        viewModel.BookingsCommand.Execute(null);
        viewModel.RoomsCommand.Execute(null);
        viewModel.ClientsCommand.Execute(null);

        // Assert
        _navigationStoreMock.Verify(x => x.NavigateTo<BookingViewModel>(), Times.Once);
        _navigationStoreMock.Verify(x => x.NavigateTo<RoomViewModel>(), Times.Once);
        _navigationStoreMock.Verify(x => x.NavigateTo<ClientViewModel>(), Times.Once);
    }
}
