using Xunit;

namespace Octet.Tests;

public class StorageTextTests
{
    [Theory]
    [InlineData(0, "0 o")]
    [InlineData(999, "999 o")]
    [InlineData(1000, "1 Ko")]
    [InlineData(1500, "1,5 Ko")]
    [InlineData(9_994, "9,99 Ko")]
    [InlineData(12_345, "12,3 Ko")]
    [InlineData(999_949, "999,9 Ko")]
    [InlineData(999_950, "1 Mo")]
    [InlineData(999_999_999, "1 Go")]
    [InlineData(1_000_000_000, "1 Go")]
    [InlineData(1_234_567_890_123, "1,23 To")]
    [InlineData(long.MaxValue, "9,22 Eo")]
    public void Bytes_use_decimal_units_and_never_show_1000(long bytes, string expected) =>
        Assert.Equal(expected, StorageText.Bytes(bytes));

    [Theory]
    [InlineData(0, "fichier")]
    [InlineData(1, "fichier")]
    [InlineData(2, "fichiers")]
    public void File_count_agrees_in_number(int count, string word) =>
        Assert.Equal($"{count} {word}", StorageText.FileCount(count));

    [Fact]
    public void Counts_use_the_french_thousands_separator() =>
        Assert.Equal(1234.ToString("N0", StorageText.French) + " fichiers", StorageText.FileCount(1234));

    [Theory]
    [InlineData(0, "0 %")]
    [InlineData(0.05, "< 0,1 %")]
    [InlineData(0.1, "0,1 %")]
    [InlineData(12.34, "12,3 %")]
    [InlineData(100, "100 %")]
    public void Percent_marks_tiny_shares(double share, string expected) =>
        Assert.Equal(expected, StorageText.Percent(share));
}
