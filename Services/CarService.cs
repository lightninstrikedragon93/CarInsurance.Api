using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using CarInsurance.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarInsurance.Api.Services;

public class CarService(AppDbContext db)
{
    private readonly AppDbContext _db = db;

    public async Task<List<CarDto>> ListCarsAsync()
    {
        return await _db.Cars.Include(c => c.Owner)
            .Select(c => new CarDto(c.Id, c.Vin, c.Make, c.Model, c.YearOfManufacture,
                                    c.OwnerId, c.Owner.Name, c.Owner.Email))
            .ToListAsync();
    }

    public async Task<bool> IsInsuranceValidAsync(long carId, DateOnly date)
    {
        var carExists = await _db.Cars.AnyAsync(c => c.Id == carId);
        if (!carExists) throw new KeyNotFoundException($"Car {carId} not found");

        return await _db.Policies.AnyAsync(p =>
            p.CarId == carId &&
            p.StartDate <= date &&
            p.EndDate >= date
        );
    }

    public async Task<ClaimDto> RegisterCarClaimAsync(long carId, ClaimDto claimDto)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) throw new KeyNotFoundException($"Car {carId} not found");

        // The claim date should be between the start and end date of the policy
        var hasActivePolicy = await _db.Policies.AnyAsync(p =>
            p.CarId == carId &&
            p.StartDate <= claimDto.ClaimDate &&
            p.EndDate >= claimDto.ClaimDate
        );

        if (claimDto.Amount <= 0)
        {
            throw new ArgumentException("Claim amount must be greater than 0.");
        }

        if (string.IsNullOrWhiteSpace(claimDto.Description))
        {
            throw new ArgumentException("Claim description cannot be null or empty.");
        }

        if (!hasActivePolicy)
        {
            throw new InvalidOperationException($"Cannot register claim. No valid insurance policy found for car {carId} on date {claimDto.ClaimDate.ToString("yyyy-MM-dd")}. ");
        }

        var existingClaim = await _db.Claims.AnyAsync(c =>
            c.CarId == carId &&
            c.ClaimDate == claimDto.ClaimDate
        );

        if (existingClaim)
        {
            throw new InvalidOperationException($"A claim for car {carId} on date {claimDto.ClaimDate.ToString("yyyy-MM-dd")} already exists. Check the claim date or the car ID.");
        }

        var newClaim = new Claim
        {
            CarId = carId,
            ClaimDate = claimDto.ClaimDate,
            Description = claimDto.Description,
            Amount = claimDto.Amount,
        };

        _db.Claims.Add(newClaim);
        await _db.SaveChangesAsync();

        return new ClaimDto(
            newClaim.Id, 
            newClaim.CarId, 
            newClaim.ClaimDate, 
            newClaim.Description,
            newClaim.Amount
        );
    }

    public async Task<IEnumerable<object>> GetCarHistoryAsync(long carId) 
    {
        var car = await _db.Cars.Include(c => c.Policies)
                                .Include(c => c.Claims)
                                .FirstOrDefaultAsync(c => c.Id == carId);

        if (car == null) throw new KeyNotFoundException($"Car {carId} not found");

        var history = new List<CarHistoryDto>();

        foreach(var policy in car.Policies)
            history.Add(new CarHistoryDto(
                "Policy",
                policy.StartDate,
                policy.Id,
                null, null,
                policy.EndDate,
                policy.Provider));

        foreach(var claim in car.Claims)
            history.Add(new CarHistoryDto(
                "Claim",
                claim.ClaimDate, 
                claim.Id, 
                claim.Description, 
                claim.Amount, 
                null, null
                ));

        return history.OrderBy(item => item.Date);
    }
}
