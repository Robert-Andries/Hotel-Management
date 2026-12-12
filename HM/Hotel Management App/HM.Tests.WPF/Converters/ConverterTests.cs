using System.Globalization;
using System.Windows;
using FluentAssertions;
using HM.Domain.Rooms.Value_Objects;
using HM.Presentation.WPF.Converters;

namespace HM.Tests.WPF.Converters;

public class ConverterTests
{
    [Fact]
    public void ListFeatureConverter_Should_JoinFeaturesWithComma()
    {
        // Arrange
        var converter = new ListFeautreConverter();
        var features = new List<Feature> { Feature.WiFi, Feature.Parking, Feature.Tv };

        // Act
        var result = converter.Convert(features, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("WiFi, Parking, Tv");
    }

    [Fact]
    public void ListFeatureConverter_Should_ReturnEmptyString_When_ListIsEmpty()
    {
        var result = new ListFeautreConverter()
            .Convert(new List<Feature>(), typeof(string), null, CultureInfo.InvariantCulture);

        result.Should().Be(string.Empty);
    }

    [Fact]
    public void ListFeatureConverter_Should_Throw_When_ValueIsNotAFeatureList()
    {
        var act = () => new ListFeautreConverter()
            .Convert("not a list", typeof(string), null, CultureInfo.InvariantCulture);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("error", Visibility.Visible)]
    [InlineData("", Visibility.Collapsed)]
    [InlineData(null, Visibility.Collapsed)]
    public void StringToVisibilityConverter_Should_ShowOnlyNonEmptyStrings(string? value, Visibility expected)
    {
        var result = new StringToVisibilityConverter()
            .Convert(value!, typeof(Visibility), null!, CultureInfo.InvariantCulture);

        result.Should().Be(expected);
    }

    [Fact]
    public void ConvertBack_Should_NotBeSupported()
    {
        var listBack = () => new ListFeautreConverter()
            .ConvertBack("x", typeof(List<Feature>), null, CultureInfo.InvariantCulture);
        var visibilityBack = () => new StringToVisibilityConverter()
            .ConvertBack(Visibility.Visible, typeof(string), null!, CultureInfo.InvariantCulture);

        listBack.Should().Throw<NotImplementedException>();
        visibilityBack.Should().Throw<NotImplementedException>();
    }
}
