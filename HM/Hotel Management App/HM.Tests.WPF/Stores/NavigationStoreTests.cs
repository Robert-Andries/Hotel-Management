using FluentAssertions;
using HM.Presentation.WPF.Stores;
using HM.Presentation.WPF.ViewModels;
using Moq;

namespace HM.Tests.WPF.Stores;

public class NavigationStoreTests
{
    private sealed class FirstViewModel(INavigationStore store) : BaseViewModel(store);

    private sealed class SecondViewModel(INavigationStore store) : BaseViewModel(store);

    [Fact]
    public void NavigateTo_Should_SetCurrentViewModel_FromFactory()
    {
        // Arrange
        var requested = new List<Type>();
        NavigationStore? store = null;
        store = new NavigationStore(type =>
        {
            requested.Add(type);
            return type == typeof(FirstViewModel) ? new FirstViewModel(store!) : new SecondViewModel(store!);
        });

        // Act
        store.NavigateTo<FirstViewModel>();

        // Assert
        store.CurrentViewModel.Should().BeOfType<FirstViewModel>();
        requested.Should().ContainSingle().Which.Should().Be(typeof(FirstViewModel));
    }

    [Fact]
    public void NavigateTo_Should_RaisePropertyChanged_When_ViewModelChanges()
    {
        // Arrange
        var navigationStore = Mock.Of<INavigationStore>();
        var store = new NavigationStore(type =>
            type == typeof(FirstViewModel) ? new FirstViewModel(navigationStore) : new SecondViewModel(navigationStore));
        var changes = new List<string?>();
        store.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        // Act
        store.NavigateTo<FirstViewModel>();
        store.NavigateTo<SecondViewModel>();

        // Assert
        store.CurrentViewModel.Should().BeOfType<SecondViewModel>();
        changes.Should().Equal(nameof(NavigationStore.CurrentViewModel), nameof(NavigationStore.CurrentViewModel));
    }

    [Fact]
    public void NavigateTo_Should_NotRaisePropertyChanged_When_SameInstanceIsReturned()
    {
        // Arrange
        var viewModel = new FirstViewModel(Mock.Of<INavigationStore>());
        var store = new NavigationStore(_ => viewModel);
        store.NavigateTo<FirstViewModel>();
        var raised = false;
        store.PropertyChanged += (_, _) => raised = true;

        // Act
        store.NavigateTo<FirstViewModel>();

        // Assert
        raised.Should().BeFalse();
    }
}
