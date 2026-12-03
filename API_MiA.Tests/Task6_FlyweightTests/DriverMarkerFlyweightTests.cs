using System.Collections.Generic;
using System.Threading.Tasks;
using AutoMapper;
using FluentAssertions;
using Moq;
using Xunit;
using ЛР3_МіА._АПІшка.models;
using ЛР3_МіА._АПІшка.Services.MapMarkers;

namespace ЛР3_МіА._АПІшка.Tests.Task6_FlyweightTests;

public class DriverMarkerFlyweightTests
{
    [Fact]
    public void GetStyle_WhenCalledRepeatedlyWithSameParameters_ReturnsSameInstanceFromCache()
    {
        // Arrange
        var factory = new DriverMarkerStyleFactory();

        // Act
        var style1 = factory.GetStyle(CarClass.Comfort, DriverStatus.Online);
        var style2 = factory.GetStyle(CarClass.Comfort, DriverStatus.Online);
        var style3 = factory.GetStyle(CarClass.Business, DriverStatus.Busy);

        // Assert
        style1.Should().BeSameAs(style2);
        style1.Should().NotBeSameAs(style3);
        factory.CachedStylesCount.Should().Be(2);
    }

    [Fact]
    public void DriverMapContext_ReusesSharedFlyweightsAcrossManyDrivers()
    {
        // Arrange
        var factory = new DriverMarkerStyleFactory();
        var contexts = new List<DriverMapContext>();
        var classes = new[] { CarClass.Standard, CarClass.Comfort, CarClass.Business };
        var statuses = new[] { DriverStatus.Online, DriverStatus.Busy };

        // Act: 1000 водіїв, але лише 3 * 2 = 6 унікальних стилів
        for (int i = 0; i < 1000; i++)
        {
            var carClass = classes[i % classes.Length];
            var status = statuses[i % statuses.Length];
            var sharedStyle = factory.GetStyle(carClass, status);

            contexts.Add(new DriverMapContext(
                $"drv-{i}",
                $"Водій {i}",
                $"AA{1000 + i}BB",
                50.45 + (i * 0.0001),
                30.52 + (i * 0.0001),
                sharedStyle));
        }

        // Assert
        contexts.Should().HaveCount(1000);
        factory.CachedStylesCount.Should().Be(6);

        var firstMarker = contexts[0].ToMapMarkerDto();
        firstMarker.DriverId.Should().Be("drv-0");
        firstMarker.CarClass.Should().Be(CarClass.Standard);
        firstMarker.Status.Should().Be(DriverStatus.Online);
        firstMarker.Color.Should().Be("green");
    }

    [Fact]
    public async Task GetDriverMapMarkersAsync_UsesFlyweightFactoryAndFiltersOnlineOnly()
    {
        // Arrange
        var driverRepo = new Mock<IDriverRepository>();
        var mapper = new Mock<IMapper>();
        var hasher = new Mock<IPasswordHasher>();
        var factory = new DriverMarkerStyleFactory();

        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Driver>
        {
            new() { Id = "1", FullName = "Іван", CarPlate = "AA1111AA", Class = CarClass.Standard, Status = DriverStatus.Online, CurrentLatitude = 50.45, CurrentLongitude = 30.52 },
            new() { Id = "2", FullName = "Петро", CarPlate = "AA2222AA", Class = CarClass.Standard, Status = DriverStatus.Online, CurrentLatitude = 50.46, CurrentLongitude = 30.53 },
            new() { Id = "3", FullName = "Олег", CarPlate = "AA3333AA", Class = CarClass.Business, Status = DriverStatus.Offline, CurrentLatitude = 50.47, CurrentLongitude = 30.54 }
        });

        var service = new DriverService(driverRepo.Object, mapper.Object, hasher.Object, factory);

        // Act
        var result = await service.GetDriverMapMarkersAsync(onlineOnly: true);

        // Assert
        result.TotalDrivers.Should().Be(2);
        result.UniqueStylesInCache.Should().Be(1); // Лише один спільний стиль Standard + Online
        result.Markers.Should().HaveCount(2);
        result.Markers.Should().OnlyContain(m => m.IconPath == "icons/cars/standard.png" && m.Color == "green");
    }
}
