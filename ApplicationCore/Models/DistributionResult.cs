namespace ApplicationCore.Models;

public sealed class DistributionResult
{
    public bool Succeeded { get; private init; }
    public string? Error { get; private init; }
    public int UnitsAssigned { get; private init; }
    public int TotalAssigned { get; private init; }
    public string? RequestStatus { get; private init; }

    public static DistributionResult Success(int unitsAssigned, int totalAssigned, string requestStatus) =>
        new()
        {
            Succeeded = true,
            UnitsAssigned = unitsAssigned,
            TotalAssigned = totalAssigned,
            RequestStatus = requestStatus
        };

    public static DistributionResult Failure(string error) =>
        new() { Succeeded = false, Error = error };
}
