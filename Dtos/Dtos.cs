namespace CarInsurance.Api.Dtos;

public record CarDto(long Id, string Vin, string? Make, string? Model, int Year, long OwnerId, string OwnerName, string? OwnerEmail);
public record InsuranceValidityResponse(long CarId, string Date, bool Valid);
public record ClaimDto(long Id, long CardId, DateOnly ClaimDate, string Description, decimal Amount);
public record CarHistoryDto(string Type, DateOnly Date, long Id, string? Description, decimal? Amount, DateOnly? EndDate, string? Provider);