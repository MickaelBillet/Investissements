using System.Net;
using Google;
using Google.Apis.Requests;
using InvestissementsDashboard.GoogleSheets;
using Xunit;

namespace InvestissementsDashboard.Api.Tests.GoogleSheets;

public class GoogleSheetsClientTests
{
    private static GoogleApiException ApiError(HttpStatusCode status, string message) => new("sheets", message)
    {
        HttpStatusCode = status,
        Error          = new RequestError { Code = (int)status, Message = message }
    };

    [Fact]
    public void IsMissingSheet_UnparseableRange_ReturnsTrue()
        => Assert.True(GoogleSheetsClient.IsMissingSheet(
            ApiError(HttpStatusCode.BadRequest, "Unable to parse range: StockEvaluations!A:Z")));

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "Invalid value at 'data'")]
    [InlineData(HttpStatusCode.Forbidden, "The caller does not have permission")]
    [InlineData(HttpStatusCode.TooManyRequests, "Quota exceeded")]
    public void IsMissingSheet_OtherFailure_ReturnsFalse(HttpStatusCode status, string message)
        => Assert.False(GoogleSheetsClient.IsMissingSheet(ApiError(status, message)));

    [Fact]
    public void IsMissingSheet_WithoutErrorBody_ReadsTheExceptionMessage()
        => Assert.True(GoogleSheetsClient.IsMissingSheet(
            new GoogleApiException("sheets", "Unable to parse range: X!A:Z") { HttpStatusCode = HttpStatusCode.BadRequest }));
}
