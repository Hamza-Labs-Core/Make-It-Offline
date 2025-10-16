using System.Globalization;
using Avalonia.Media;
using FluentAssertions;
using MakeItOffline.Avalonia.Converters;
using MakeItOffline.Avalonia.ViewModels;
using Xunit;

namespace MakeItOffline.Tests.Converters;

public class TranslationStatusToColorConverterTests
{
    private readonly TranslationStatusToColorConverter _converter = new();

    [Fact]
    public void Convert_Pending_ShouldReturnGray()
    {
        // Act
        var result = _converter.Convert(TranslationStatus.Pending, typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Color.Parse("#757575"));
    }

    [Fact]
    public void Convert_InProgress_ShouldReturnBlue()
    {
        // Act
        var result = _converter.Convert(TranslationStatus.InProgress, typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Color.Parse("#2196F3"));
    }

    [Fact]
    public void Convert_Completed_ShouldReturnGreen()
    {
        // Act
        var result = _converter.Convert(TranslationStatus.Completed, typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Color.Parse("#4CAF50"));
    }

    [Fact]
    public void Convert_Failed_ShouldReturnRed()
    {
        // Act
        var result = _converter.Convert(TranslationStatus.Failed, typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Color.Parse("#F44336"));
    }

    [Fact]
    public void Convert_Cancelled_ShouldReturnOrange()
    {
        // Act
        var result = _converter.Convert(TranslationStatus.Cancelled, typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Color.Parse("#FF9800"));
    }

    [Fact]
    public void Convert_InvalidValue_ShouldReturnGray()
    {
        // Act
        var result = _converter.Convert("invalid", typeof(IBrush), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().BeOfType<SolidColorBrush>();
        var brush = (SolidColorBrush)result!;
        brush.Color.Should().Be(Colors.Gray);
    }

    [Fact]
    public void ConvertBack_ShouldThrowNotImplementedException()
    {
        // Act & Assert
        Assert.Throws<System.NotImplementedException>(() =>
            _converter.ConvertBack(null, typeof(TranslationStatus), null, CultureInfo.InvariantCulture));
    }
}

public class CostConverterTests
{
    private readonly CostConverter _converter = new();

    [Fact]
    public void Convert_Zero_ShouldReturnFormattedZero()
    {
        // Act
        var result = _converter.Convert(0m, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("$0.00");
    }

    [Fact]
    public void Convert_SmallAmount_ShouldReturnFormattedString()
    {
        // Act
        var result = _converter.Convert(0.05m, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("$0.05");
    }

    [Fact]
    public void Convert_LargeAmount_ShouldReturnFormattedString()
    {
        // Act
        var result = _converter.Convert(123.45m, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("$123.45");
    }

    [Fact]
    public void Convert_InvalidValue_ShouldReturnZero()
    {
        // Act
        var result = _converter.Convert("invalid", typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("$0.00");
    }

    [Fact]
    public void ConvertBack_ValidString_ShouldReturnDecimal()
    {
        // Act
        var result = _converter.ConvertBack("$12.34", typeof(decimal), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be(12.34m);
    }

    [Fact]
    public void ConvertBack_WithoutDollarSign_ShouldReturnDecimal()
    {
        // Act
        var result = _converter.ConvertBack("56.78", typeof(decimal), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be(56.78m);
    }

    [Fact]
    public void ConvertBack_InvalidString_ShouldReturnZero()
    {
        // Act
        var result = _converter.ConvertBack("invalid", typeof(decimal), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be(0m);
    }
}

public class LanguageCodeToNameConverterTests
{
    private readonly LanguageCodeToNameConverter _converter = new();

    [Theory]
    [InlineData("en", "English")]
    [InlineData("es", "Spanish")]
    [InlineData("fr", "French")]
    [InlineData("de", "German")]
    [InlineData("it", "Italian")]
    [InlineData("pt", "Portuguese")]
    [InlineData("ru", "Russian")]
    [InlineData("ja", "Japanese")]
    [InlineData("ko", "Korean")]
    [InlineData("zh", "Chinese")]
    public void Convert_KnownLanguageCode_ShouldReturnLanguageName(string code, string expectedName)
    {
        // Act
        var result = _converter.Convert(code, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be(expectedName);
    }

    [Fact]
    public void Convert_UnknownLanguageCode_ShouldReturnUpperCaseCode()
    {
        // Act
        var result = _converter.Convert("xyz", typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("XYZ");
    }

    [Fact]
    public void Convert_CaseInsensitive_ShouldReturnLanguageName()
    {
        // Act
        var result1 = _converter.Convert("EN", typeof(string), null, CultureInfo.InvariantCulture);
        var result2 = _converter.Convert("En", typeof(string), null, CultureInfo.InvariantCulture);
        var result3 = _converter.Convert("en", typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result1.Should().Be("English");
        result2.Should().Be("English");
        result3.Should().Be("English");
    }

    [Fact]
    public void Convert_InvalidValue_ShouldReturnUnknown()
    {
        // Act
        var result = _converter.Convert(123, typeof(string), null, CultureInfo.InvariantCulture);

        // Assert
        result.Should().Be("Unknown");
    }

    [Fact]
    public void ConvertBack_ShouldThrowNotImplementedException()
    {
        // Act & Assert
        Assert.Throws<System.NotImplementedException>(() =>
            _converter.ConvertBack("English", typeof(string), null, CultureInfo.InvariantCulture));
    }
}
