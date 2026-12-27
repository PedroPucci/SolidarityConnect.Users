using SolidarityConnect.Users.Domain.Common;
using Xunit;

namespace SolidarityConnect.Users.Tests.Common
{
    public class ResultTests
    {
        [Fact]
        public void Ok_ShouldReturnSuccessWithData()
        {
            // Arrange
            var data = 123;

            // Act
            var result = Result<int>.Ok(data);

            // Assert
            Assert.True(result.Success);
            Assert.Equal(data, result.Data);
            Assert.Empty(result.Message);
            Assert.Empty(result.Errors);
        }
    }
}