using FluentAssertions;
using HM.Presentation.WPF.Utilities;

namespace HM.Tests.WPF.Utilities;

public class ObservableObjectTests
{
    [Fact]
    public void OnPropertyChanged_Should_RaisePropertyChanged_WithPropertyName()
    {
        // Arrange
        var observable = new ObservableObject();
        string? changed = null;
        observable.PropertyChanged += (_, e) => changed = e.PropertyName;

        // Act
        observable.OnPropertyChanged("Name");

        // Assert
        changed.Should().Be("Name");
    }
}
