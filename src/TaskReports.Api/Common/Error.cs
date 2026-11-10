namespace TaskReports.Api.Common;

public record Error(string Code, string Description, ErrorType Type);
