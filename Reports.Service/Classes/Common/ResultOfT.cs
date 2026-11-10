namespace Reports.Service.Classes.Common;

public class Result<T> : Result
{
    public T? Data { get; }

    private Result(bool isSuccess, T? data, IReadOnlyList<Error> errors) : base(isSuccess, errors)
    {
        Data = data;
    }

    public static Result<T> Success(T data) => new Result<T>(true, data, Array.Empty<Error>());

    public new static Result<T> Failure(params Error[] errors) => new Result<T>(false, default, errors);
}
