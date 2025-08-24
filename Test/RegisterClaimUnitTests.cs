using CarInsurance.Api.Data;
using CarInsurance.Api.Dtos;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarInsurance.Api.Test
{
    public class RegisterClaimUnitTests
    {
        private readonly AppDbContext _context;
        private readonly CarService _carService;

        public RegisterClaimUnitTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _context = new AppDbContext(options);
            _carService = new CarService(_context);
        }

        private void SeedTestData()
        {
            _context.Database.EnsureDeleted();
            _context.Database.EnsureCreated();

            var car = new Car { Id = 1, Vin = "123ABC" };
            var policy = new InsurancePolicy { Id = 1, CarId = 1, StartDate = new DateOnly(2024, 1, 1), EndDate = new DateOnly(2024, 12, 31) };

            _context.Cars.Add(car);
            _context.Policies.Add(policy);
            _context.SaveChanges();
        }

        [Fact]
        public async Task RegisterCarClaimAsync_ThrowsException_WhenClaimDateOutsidePolicy()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var claimDto = new ClaimDto(0, carId, new DateOnly(2023, 12, 25), "Test description", 500);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _carService.RegisterCarClaimAsync(carId, claimDto));
            Assert.Equal("Cannot register claim. No valid insurance policy found for car 1 on date 2023-12-25. ", exception.Message);
        }

        [Fact]
        public async Task RegisterCarClaimAsync_ThrowsException_WhenClaimAmountIsZeroOrLess()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var claimDto = new ClaimDto(0, carId, new DateOnly(2024, 6, 1), "Test description", 0);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _carService.RegisterCarClaimAsync(carId, claimDto));
            Assert.Equal("Claim amount must be greater than 0.", exception.Message);
        }
          
        [Fact]
        public async Task RegisterCarClaimAsync_ThrowsException_WhenClaimDescriptionIsNullOrEmpty()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var claimDto = new ClaimDto(0, carId, new DateOnly(2024, 6, 1), "", 500);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() => _carService.RegisterCarClaimAsync(carId, claimDto));
            Assert.Equal("Claim description cannot be null or empty.", exception.Message);
        }

        [Fact]
        public async Task RegisterCarClaimAsync_ThrowsException_WhenClaimWithSameDateExists()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var existingClaim = new Claim
            {
                Id = 1,
                CarId = carId,
                ClaimDate = new DateOnly(2024, 6, 1),
                Description = "Existing claim",
                Amount = 100
            };
            _context.Claims.Add(existingClaim);
            await _context.SaveChangesAsync();

            var newClaimDto = new ClaimDto(0, carId, new DateOnly(2024, 6, 1), "New claim", 500);

            // Act & Assert
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _carService.RegisterCarClaimAsync(carId, newClaimDto));
            Assert.Equal("A claim for car 1 on date 2024-06-01 already exists. Check the claim date or the car ID.", exception.Message);
        }

        [Fact]
        public async Task RegisterCarClaimAsync_Succeeds_WhenClaimDateIsOnPolicyStartDate()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var claimDto = new ClaimDto(0, carId, new DateOnly(2024, 1, 1), "Test description", 500);

            // Act
            var result = await _carService.RegisterCarClaimAsync(carId, claimDto);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(carId, result.Id);
            Assert.Equal(claimDto.ClaimDate, result.ClaimDate);
        }
    }
}
