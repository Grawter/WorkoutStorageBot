using FluentAssertions;
using WorkoutStorageBot.BusinessLogic.Extensions;

namespace WorkoutStorageBot.UnitTests.BusinessLogic.Extensions
{
    public class CommonExtensionsTests
    {
        [Fact]
        public void AddBold_ShouldWrapTextWithBoldTags()
        {
            // Arrange
            string input = "Hello";
            string expected = "<b>Hello</b>";

            // Act
            string result = input.AddBold();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void AddBold_ShouldHandleEmptyString()
        {
            // Arrange
            string input = string.Empty;
            string expected = "<b></b>";

            // Act
            string result = input.AddBold();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void AddQuotes_ShouldWrapTextWithDoubleQuotes()
        {
            // Arrange
            string input = "World";
            string expected = "\"World\"";

            // Act
            string result = input.AddQuotes();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void AddQuotes_ShouldHandleEmptyString()
        {
            // Arrange
            string input = string.Empty;
            string expected = "\"\"";

            // Act
            string result = input.AddQuotes();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void AddBoldAndQuotes_ShouldApplyBothFormattingInCorrectOrder()
        {
            // Arrange
            string input = "Test";
            string expected = "\"<b>Test</b>\"";

            // Act
            string result = input.AddBoldAndQuotes();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void AddBoldAndQuotes_ShouldHandleEmptyString()
        {
            // Arrange
            string input = string.Empty;
            string expected = "\"<b></b>\"";

            // Act
            string result = input.AddBoldAndQuotes();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void GetValueWithCensor_WithEmptyString_ShouldReturnFullyCensorString()
        {
            // Arrange
            string input = string.Empty;
            string expected = "******";

            // Act
            string result = input.GetValueWithCensor(3);

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void GetValueWithCensor_ShouldReturnStringWithCensor()
        {
            // Arrange
            string input = "abcdefg";
            string expected = "****efg";

            // Act
            string result = input.GetValueWithCensor(3);

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void RemoveTags_WithEmptyString_ShouldReturnEmptyString()
        {
            // Arrange
            string input = string.Empty;
            string expected = string.Empty;

            // Act
            string result = input.RemoveTags();

            // Assert
            result.Should().Be(expected);
        }

        [Fact]
        public void RemoveTags_ShouldReturnStringWithoutTagText()
        {
            // Arrange
            string input = "a<bc>d<ef>g<>";
            string expected = "adg";

            // Act
            string result = input.RemoveTags();

            // Assert
            result.Should().Be(expected);
        }
    }
}