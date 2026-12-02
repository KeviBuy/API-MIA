using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;
using ЛР3_МіА._АПІшка.models;
using ЛР3_МіА._АПІшка.Services.Tariffs;

namespace ЛР3_МіА._АПІшка.Tests.Task5_FactoryMethodTests;

public class RideTariffFactoryMethodTests
{
    [Theory]
    [InlineData(CarClass.Standard, typeof(StandardTariffCreator), typeof(StandardTariffHandler))]
    [InlineData(CarClass.Comfort, typeof(ComfortTariffCreator), typeof(ComfortTariffHandler))]
    [InlineData(CarClass.Business, typeof(BusinessTariffCreator), typeof(BusinessTariffHandler))]
    public void GetCreator_AndCreateTariffHandler_ReturnsExpectedTypes(
        CarClass carClass,
        Type expectedCreatorType,
        Type expectedHandlerType)
    {
        // Arrange
        var provider = new RideTariffCreatorProvider();

        // Act
        var creator = provider.GetCreator(carClass);
        var handler = creator.CreateTariffHandler();

        // Assert
        creator.Should().BeOfType(expectedCreatorType);
        handler.Should().BeOfType(expectedHandlerType);
        handler.CarClass.Should().Be(carClass);
    }

    [Fact]
    public void GetCreator_WhenUnsupportedCarClass_ThrowsArgumentOutOfRangeException()
    {
        var provider = new RideTariffCreatorProvider();

        Action act = () => provider.GetCreator((CarClass)999);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(CarClass.Standard, 10.0, 1.0, 160.0, 160.0)]
    [InlineData(CarClass.Comfort, 10.0, 1.5, 220.0, 330.0)]
    [InlineData(CarClass.Business, 10.0, 1.2, 340.0, 408.0)]
    public void EstimateRide_CalculatesPricesAccordingToTariffHandler(
        CarClass carClass,
        double distanceKm,
        double surgeMultiplier,
        double expectedBasePrice,
        double expectedFinalPrice)
    {
        var provider = new RideTariffCreatorProvider();
        var creator = provider.GetCreator(carClass);

        var estimate = creator.EstimateRide(distanceKm, surgeMultiplier);

        estimate.CarClass.Should().Be(carClass);
        estimate.BasePrice.Should().Be(expectedBasePrice);
        estimate.FinalPrice.Should().Be(expectedFinalPrice);
    }

    [Theory]
    [InlineData(CarClass.Standard, 2.5, 0.0)]
    [InlineData(CarClass.Standard, 4.2, 6.0)]
    [InlineData(CarClass.Comfort, 5.0, 0.0)]
    [InlineData(CarClass.Comfort, 6.1, 8.0)]
    [InlineData(CarClass.Business, 7.0, 0.0)]
    [InlineData(CarClass.Business, 8.5, 12.0)]
    public void CalculateWaitingFee_AppliesClassSpecificFreeMinutesAndRate(
        CarClass carClass,
        double waitingMinutes,
        double expectedFee)
    {
        var handler = new RideTariffCreatorProvider().GetCreator(carClass).CreateTariffHandler();

        var fee = handler.CalculateWaitingFee(waitingMinutes);

        fee.Should().Be(expectedFee);
    }

    [Fact]
    public async Task CreateAsync_UsesFactoryMethodForRequestedCarClass()
    {
        // Arrange
        var rideRepo = new Mock<IRideOrderRepository>();
        var driverRepo = new Mock<IDriverRepository>();
        var passengerRepo = new Mock<IPassengerRepository>();

        passengerRepo.Setup(r => r.GetByIdAsync("p1"))
            .ReturnsAsync(new Passenger { Id = "p1", HasUnpaidDebts = false });
        rideRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<RideOrder>());
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Driver>
        {
            // ~4.45 km away: outside Standard (3 km), inside Business (8 km)
            new()
            {
                Id = "d-business",
                Status = DriverStatus.Online,
                Class = CarClass.Business,
                CurrentLatitude = 50.49,
                CurrentLongitude = 30.52
            }
        });

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);
        var order = new RideOrder
        {
            PassengerId = "p1",
            PickupLatitude = 50.45,
            PickupLongitude = 30.52,
            DistanceKm = 5.0,
            SurgeMultiplier = 1.5,
            RequestedClass = CarClass.Business
        };

        // Act
        var result = await service.CreateAsync(order);

        // Assert
        // Business: Base = 100 + 5 * 24 = 220; Final = 220 * 1.5 = 330
        order.BasePrice.Should().Be(220.0);
        order.FinalPrice.Should().Be(330.0);
        rideRepo.Verify(r => r.CreateAsync(order), Times.Once);
        result.Should().NotBeNull();
    }
}
