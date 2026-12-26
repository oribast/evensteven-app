namespace EvenSteven.Shared.Errors;

public sealed record ValidationError(
    string Field,
    string Code,
    string Message
);
