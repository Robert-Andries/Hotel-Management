using FluentAssertions;
using HM.Application.Users.GetUsers;
using HM.Application.Users.Shared;
using HM.Domain.Abstractions;
using HM.Domain.Users;
using HM.Presentation.WPF.Services;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels.Clients;
using HM.Presentation.WPF.ViewModels.Clients.Dialogs;
using HM.Tests.WPF.Helpers;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HM.Tests.WPF.ViewModels.Clients;

public class ClientViewModelTests
{
    private readonly ClientDetailsDialogViewModel _detailsDialog;
    private readonly Mock<IDialogService> _dialogServiceMock = new();
    private readonly Mock<IMediator> _mediatorMock = new();
    private readonly ClientViewModel _viewModel;

    public ClientViewModelTests()
    {
        var navigationStore = Mock.Of<INavigationStore>();
        var createBookingDialog = new CreateBookingDialogViewModel(navigationStore, _mediatorMock.Object,
            NullLogger<CreateBookingDialogViewModel>.Instance);
        _detailsDialog = new ClientDetailsDialogViewModel(navigationStore, _dialogServiceMock.Object,
            createBookingDialog);
        _viewModel = new ClientViewModel(navigationStore, NullLogger<ClientViewModel>.Instance,
            _dialogServiceMock.Object, _mediatorMock.Object, _detailsDialog);
    }

    private void SetupUsers(int count)
    {
        IReadOnlyList<UserResponse> users = Enumerable.Range(0, count).Select(i => TestData.User($"User{i}")).ToList();
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetUsersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(users));
    }

    [Fact]
    public async Task RefreshCommand_Should_LoadFirstPage_WithSearchTerm()
    {
        // Arrange
        SetupUsers(3);
        _viewModel.SearchTerm = "doe";

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Users.Should().HaveCount(3);
        _viewModel.Page.Should().Be(1);
        _mediatorMock.Verify(x => x.Send(
            It.Is<GetUsersQuery>(q => q.Filter!.SearchTerm == "doe" && q.Filter.Page == 1 && q.Filter.PageSize == 10),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshCommand_Should_KeepCurrentList_When_QueryFails()
    {
        // Arrange
        var existing = TestData.User();
        _viewModel.Users.Add(existing);
        _mediatorMock.Setup(x => x.Send(It.IsAny<GetUsersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<IReadOnlyList<UserResponse>>(UserErrors.NotFound));

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.Users.Should().ContainSingle().Which.Should().Be(existing);
    }

    [Fact]
    public async Task NextAndPreviousPage_Should_ChangePage_And_Reload()
    {
        // Arrange - a full page means there may be a next one
        _viewModel.PageSize = 2;
        SetupUsers(2);
        await _viewModel.RefreshCommand.RunAsync();

        // Act & Assert
        _viewModel.PreviousPageCommand.CanExecute(null).Should().BeFalse();
        _viewModel.NextPageCommand.CanExecute(null).Should().BeTrue();

        await _viewModel.NextPageCommand.RunAsync();
        _viewModel.Page.Should().Be(2);
        _viewModel.PreviousPageCommand.CanExecute(null).Should().BeTrue();

        await _viewModel.PreviousPageCommand.RunAsync();
        _viewModel.Page.Should().Be(1);

        _mediatorMock.Verify(x => x.Send(It.Is<GetUsersQuery>(q => q.Filter!.Page == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NextPageCommand_Should_BeDisabled_When_PageIsNotFull()
    {
        // Arrange
        SetupUsers(3);

        // Act
        await _viewModel.RefreshCommand.RunAsync();

        // Assert
        _viewModel.NextPageCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void ShowDetailsCommand_Should_OpenDetailsForSelectedUser()
    {
        // Arrange
        var user = TestData.User();

        // Act & Assert
        _viewModel.ShowDetailsCommand.CanExecute(null).Should().BeFalse();

        _viewModel.SelectedUser = user;
        _viewModel.ShowDetailsCommand.CanExecute(null).Should().BeTrue();
        _viewModel.ShowDetailsCommand.Execute(null);

        _detailsDialog.User.Should().Be(user);
        _dialogServiceMock.Verify(x => x.ShowDialog(_detailsDialog), Times.Once);
    }

    [Fact]
    public void ShowDetailsCommand_Should_DoNothing_When_NoUserIsSelected()
    {
        // Act
        _viewModel.ShowDetailsCommand.Execute(null);

        // Assert
        _dialogServiceMock.Verify(x => x.ShowDialog(It.IsAny<ClientDetailsDialogViewModel>()), Times.Never);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(null, 0)]
    public async Task AddClientCommand_Should_RefreshOnlyWhenClientWasAdded(bool? dialogResult, int expectedLoads)
    {
        // Arrange
        SetupUsers(1);
        _dialogServiceMock.Setup(x => x.ShowDialog(It.IsAny<AddClientDialogViewModel?>())).Returns(dialogResult);

        // Act
        await _viewModel.AddClientCommand.RunAsync();

        // Assert
        _mediatorMock.Verify(x => x.Send(It.IsAny<GetUsersQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(expectedLoads));
    }

    [Fact]
    public void Properties_Should_RaisePropertyChanged_OnlyWhenValueChanges()
    {
        // Arrange
        var changes = new List<string?>();
        _viewModel.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        var user = TestData.User();

        // Act
        _viewModel.SelectedUser = user;
        _viewModel.SelectedUser = user;
        _viewModel.SearchTerm = "x";
        _viewModel.SearchTerm = "x";
        _viewModel.PageSize = 20;
        _viewModel.PageSize = 20;

        // Assert
        changes.Should().Equal(nameof(ClientViewModel.SelectedUser), nameof(ClientViewModel.SearchTerm),
            nameof(ClientViewModel.PageSize));
    }
}
