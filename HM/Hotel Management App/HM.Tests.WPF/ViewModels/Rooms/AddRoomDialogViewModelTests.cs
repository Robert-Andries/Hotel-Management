using FluentAssertions;
using HM.Application.Rooms.AddRoom;
using HM.Domain.Abstractions;
using HM.Domain.Rooms;
using HM.Domain.Rooms.Value_Objects;
using HM.Domain.Shared;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Rooms.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Rooms;

public class AddRoomDialogViewModelTests
{
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly AddRoomDialogViewModel _viewModel;
    private bool? _closedWith;

    public AddRoomDialogViewModelTests()
    {
        _viewModel = new AddRoomDialogViewModel(Mock.Of<INavigationStore>(), _mediatorMock.Object,
            NullLogger<AddRoomDialogViewModel>.Instance);
        _viewModel.RequestClose += result => _closedWith = result;
    }

    private void FillValidRoom()
    {
        _viewModel.Floor = 2;
        _viewModel.RoomNumber = 201;
        _viewModel.PriceAmount = 150;
        _viewModel.SelectedCurrency = Currency.Eur;
        _viewModel.SelectedRoomType = RoomType.Double;
    }

    [Fact]
    public void Constructor_Should_OfferAllOptions_WithNoFeatureSelected()
    {
        _viewModel.FeatureList.Select(f => f.Value).Should().BeEquivalentTo(Enum.GetValues<Feature>());
        _viewModel.FeatureList.Should().OnlyContain(f => !f.IsSelected);
        _viewModel.RoomTypes.Should().BeEquivalentTo(Enum.GetValues<RoomType>());
        _viewModel.CurrencyOptions.Should().BeEquivalentTo(Currency.All);
    }

    [Fact]
    public void SaveCommand_Should_BeEnabled_OnlyWhenFormIsValid()
    {
        // Initially invalid: no room number, price or currency
        _viewModel.SaveCommand.CanExecute(null).Should().BeFalse();

        FillValidRoom();
        _viewModel.SaveCommand.CanExecute(null).Should().BeTrue();

        _viewModel.Floor = -1;
        _viewModel.SaveCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public async Task SaveCommand_Should_SendRoomWithSelectedFeatures_And_Close()
    {
        // Arrange
        FillValidRoom();
        _viewModel.FeatureList.Single(f => f.Value == Feature.WiFi).IsSelected = true;
        _viewModel.FeatureList.Single(f => f.Value == Feature.Balcony).IsSelected = true;
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddRoomCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        // Act
        await _viewModel.SaveCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(It.Is<AddRoomCommand>(c =>
                c.Type == RoomType.Double &&
                c.Location == new RoomLocation(2, 201) &&
                c.Price.Amount == 150 && c.Price.Currency == Currency.Eur &&
                c.Feautres.Count == 2 && c.Feautres.Contains(Feature.WiFi) && c.Feautres.Contains(Feature.Balcony)),
            It.IsAny<CancellationToken>()), Times.Once);
        _closedWith.Should().BeTrue();
    }

    [Fact]
    public async Task SaveCommand_Should_ShowError_And_StayOpen_When_SaveFails()
    {
        // Arrange
        FillValidRoom();
        _mediatorMock.Setup(x => x.Send(It.IsAny<AddRoomCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(RoomErrors.InvalidPrice));

        // Act
        await _viewModel.SaveCommand.RunAsync();

        // Assert
        _viewModel.ErrorMessage.Should().Be(RoomErrors.InvalidPrice.Name);
        _closedWith.Should().BeNull();
    }

    [Fact]
    public void CancelCommand_Should_CloseWithFalse()
    {
        _viewModel.CancelCommand.Execute(null);

        _closedWith.Should().BeFalse();
    }
}
