using CarInsurance.Api.Data;
using CarInsurance.Api.Models;
using CarInsurance.Api.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarInsurance.Api.Test
{
    public class CarServiceUnitTests
    {
        private readonly AppDbContext _context;
        private readonly CarService _carService;

        public CarServiceUnitTests()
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

            var car = new Car { Id = 1, Vin = "123ABCD" };
            var policy = new InsurancePolicy { Id = 1, CarId = 1, StartDate = new DateOnly(2024, 1, 1), EndDate = new DateOnly(2024, 12, 31) };

            _context.Cars.Add(car);
            _context.Policies.Add(policy);
            _context.SaveChanges();
        }

        [Fact]
        public async Task IsInsuranceValidAsync_ReturnsTrue_WhenDateIsOnStartDate()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var date = new DateOnly(2024, 1, 1);

            // Act
            var result = await _carService.IsInsuranceValidAsync(carId, date);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_ReturnsTrue_WhenDateIsOnEndDate()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var date = new DateOnly(2024, 12, 31);

            // Act
            var result = await _carService.IsInsuranceValidAsync(carId, date);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_ReturnsFalse_WhenDateIsBeforeStartDate()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var date = new DateOnly(2023, 12, 30);

            // Act
            var result = await _carService.IsInsuranceValidAsync(carId, date);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_ReturnsFalse_WhenDateIsAfterEndDate()
        {
            // Arrange
            SeedTestData();
            long carId = 1;
            var date = new DateOnly(2025, 1, 1);

            // Act
            var result = await _carService.IsInsuranceValidAsync(carId, date);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task IsInsuranceValidAsync_ThrowsException_WhenCarDoesNotExist()
        {
            // Arrange
            long nonExistentCarId = 10;
            var date = new DateOnly(2024, 6, 1);

            // Act & Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(() => _carService.IsInsuranceValidAsync(nonExistentCarId, date));
        }

    }
}
