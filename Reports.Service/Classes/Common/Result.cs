namespace Reports.Service.Classes.Common;

public class Result
{
    public bool IsSuccess { get; }
    public IReadOnlyList<Error> Errors { get; }

    protected Result(bool isSuccess, IReadOnlyList<Error> errors)
    {
        if (!isSuccess && errors.Count == 0)
        {
            throw new ArgumentException("A failed result must contain at least one error.", nameof(errors));
        }

        IsSuccess = isSuccess;
        Errors = errors.ToArray();
    }

    public static Result Success() => new Result(true, Array.Empty<Error>());

    public static Result Failure(params Error[] errors) => new Result(false, errors);
}
