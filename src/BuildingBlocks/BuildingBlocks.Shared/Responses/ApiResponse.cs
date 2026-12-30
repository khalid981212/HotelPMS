namespace BuildingBlocks.Shared.Responses
{
    // الغلاف الموحّد لكل رد JSON - apiClient.js يفكّه تلقائياً (unwrapSuccessEnvelope / unwrapErrorEnvelope)
    public class ApiResponse
    {
        public object? Data { get; set; }
        public object? Errors { get; set; }
        public string? Message { get; set; }
        public string StatusCode { get; set; } = "200";
    }
}
