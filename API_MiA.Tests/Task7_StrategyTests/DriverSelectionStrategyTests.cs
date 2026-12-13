using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;
using ЛР3_МіА._АПІшка.Controllers;
using ЛР3_МіА._АПІшка.models;
using ЛР3_МіА._АПІшка.Services.Dispatch;

namespace ЛР3_МіА._АПІшка.Tests.Task7_StrategyTests;

public class DriverSelectionStrategyTests
{
    // Детермінована "відстань" для ізольованої перевірки самих стратегій:
    // не залежить від геометрії Earth, а лише впорядковує водіїв за широтою.
    private static readonly Func<double, double, double, double, double> SimpleDistance =
        (lat1, lon1, lat2, lon2) => Math.Abs(lat2 - lat1);

    private static RideOrder OrderAt(double latitude, double longitude) => new()
    {
        Id = "order-1",
        PassengerId = "passenger-1",
        PickupLatitude = latitude,
        PickupLongitude = longitude
    };

    private static Driver Driver(string id, CarClass carClass, double latitude, DriverStatus status = DriverStatus.Online) => new()
    {
        Id = id,
        FullName = $"Водій {id}",
        CarPlate = $"AA{id}BB",
        Class = carClass,
        Status = status,
        CurrentLatitude = latitude,
        // Та сама довгота, що й у точки подачі, щоб відстань залежала лише від широти
        CurrentLongitude = 30.52
    };

    // ---------- ConcreteStrategy 1: NearestDriverSelectionStrategy ----------

    [Fact]
    public void NearestStrategy_OrdersCandidatesByDistanceAscending()
    {
        // Arrange
        var strategy = new NearestDriverSelectionStrategy();
        var order = OrderAt(0, 0);
        var candidates = new[]
        {
            Driver("far", CarClass.Standard, 0.5),
            Driver("near", CarClass.Standard, 0.1),
            Driver("mid", CarClass.Standard, 0.3)
        };

        // Act
        var result = strategy.SelectDrivers(candidates, order, SimpleDistance);

        // Assert
        strategy.StrategyName.Should().Be("nearest");
        result.Select(d => d.Id).Should().Equal("near", "mid", "far");
    }

    [Fact]
    public void NearestStrategy_WhenCandidatesEmpty_ReturnsEmptyList()
    {
        // Arrange
        var strategy = new NearestDriverSelectionStrategy();

        // Act
        var result = strategy.SelectDrivers(Array.Empty<Driver>(), OrderAt(0, 0), SimpleDistance);

        // Assert
        result.Should().BeEmpty();
    }

    // ---------- ConcreteStrategy 2: PremiumFirstDriverSelectionStrategy ----------

    [Fact]
    public void PremiumFirstStrategy_PrioritizesHigherCarClass_ThenDistance()
    {
        // Arrange
        var strategy = new PremiumFirstDriverSelectionStrategy();
        var order = OrderAt(0, 0);
        var candidates = new[]
        {
            Driver("standard-nearest", CarClass.Standard, 0.01),
            Driver("business-far", CarClass.Business, 0.30),
            Driver("comfort-mid", CarClass.Comfort, 0.20),
            Driver("business-near", CarClass.Business, 0.10)
        };

        // Act
        var result = strategy.SelectDrivers(candidates, order, SimpleDistance);

        // Assert: Business -> Comfort -> Standard, а всередині класу — за відстанню
        strategy.StrategyName.Should().Be("premium-first");
        result.Select(d => d.Id).Should().Equal(
            "business-near",
            "business-far",
            "comfort-mid",
            "standard-nearest");
    }

    [Fact]
    public void PremiumFirstStrategy_WhenAllClassesEqual_OrdersOnlyByDistance()
    {
        // Arrange
        var strategy = new PremiumFirstDriverSelectionStrategy();
        var candidates = new[]
        {
            Driver("b", CarClass.Comfort, 0.3),
            Driver("a", CarClass.Comfort, 0.1),
            Driver("c", CarClass.Comfort, 0.2)
        };

        // Act
        var result = strategy.SelectDrivers(candidates, OrderAt(0, 0), SimpleDistance);

        // Assert
        result.Select(d => d.Id).Should().Equal("a", "c", "b");
    }

    // ---------- Context: DriverDispatchContext ----------

    [Fact]
    public void Context_WhenCreatedWithoutStrategy_DefaultsToNearest()
    {
        // Arrange & Act
        var context = new DriverDispatchContext();

        // Assert
        context.CurrentStrategyName.Should().Be("nearest");
    }

    [Fact]
    public void Context_SetStrategy_SwitchesAlgorithmAtRuntime()
    {
        // Arrange
        var context = new DriverDispatchContext(new NearestDriverSelectionStrategy());
        var order = OrderAt(0, 0);
        var candidates = new[]
        {
            Driver("standard-near", CarClass.Standard, 0.01),
            Driver("business-far", CarClass.Business, 0.30)
        };

        // Act: спочатку найближчий, потім — преміум
        var nearestResult = context.ExecuteSelection(candidates, order, SimpleDistance);
        context.SetStrategy(new PremiumFirstDriverSelectionStrategy());
        var premiumResult = context.ExecuteSelection(candidates, order, SimpleDistance);

        // Assert
        nearestResult.Select(d => d.Id).Should().Equal("standard-near", "business-far");
        premiumResult.Select(d => d.Id).Should().Equal("business-far", "standard-near");
        context.CurrentStrategyName.Should().Be("premium-first");
    }

    [Fact]
    public void Context_SetStrategy_WhenNull_ThrowsArgumentNullException()
    {
        // Arrange
        var context = new DriverDispatchContext();

        // Act
        Action act = () => context.SetStrategy(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("strategy");
    }

    [Fact]
    public void Context_ExecuteSelection_DelegatesToCurrentStrategy()
    {
        // Arrange
        var strategy = new Mock<IDriverSelectionStrategy>();
        var expectedDrivers = new List<Driver> { Driver("d1", CarClass.Standard, 0.1) };
        var candidates = new[] { Driver("d2", CarClass.Standard, 0.2) };
        var order = OrderAt(0, 0);

        strategy.SetupGet(s => s.StrategyName).Returns("fake");
        strategy.Setup(s => s.SelectDrivers(candidates, order, SimpleDistance))
            .Returns(expectedDrivers);

        var context = new DriverDispatchContext(strategy.Object);

        // Act
        var result = context.ExecuteSelection(candidates, order, SimpleDistance);

        // Assert
        result.Should().BeSameAs(expectedDrivers);
        context.CurrentStrategyName.Should().Be("fake");
        strategy.Verify(s => s.SelectDrivers(candidates, order, SimpleDistance), Times.Once);
    }

    // ---------- RideOrderService: вибір стратегії за назвою ----------

    private static (
        Mock<IRideOrderRepository> RideRepo,
        Mock<IDriverRepository> DriverRepo,
        Mock<IPassengerRepository> PassengerRepo) CreateRepositories()
    {
        return (
            new Mock<IRideOrderRepository>(),
            new Mock<IDriverRepository>(),
            new Mock<IPassengerRepository>());
    }

    private static List<Driver> OnlineDrivers() => new()
    {
        // Найближчий, але звичайний клас
        Driver("d-near", CarClass.Standard, 50.4515),
        // Далі за відстанню, але Business
        Driver("d-business-mid", CarClass.Business, 50.47),
        // Найдальший
        Driver("d-far", CarClass.Standard, 50.49),
        // Ще ближчий за всіх, але офлайн — має бути відфільтрований
        Driver("d-offline", CarClass.Business, 50.4501, DriverStatus.Offline)
    };

    [Fact]
    public async Task MatchDriversAsync_WhenOrderDoesNotExist_ThrowsException()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("missing")).ReturnsAsync((RideOrder?)null);

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        Func<Task> act = () => service.MatchDriversAsync("missing");

        // Assert
        await act.Should().ThrowAsync<Exception>().WithMessage("*не знайдено*");
        driverRepo.Verify(r => r.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task MatchDriversAsync_WhenStrategyUnknown_ThrowsArgumentException()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(OnlineDrivers());

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        Func<Task> act = () => service.MatchDriversAsync("order-1", "fastest");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Невідома стратегія*")
            .WithParameterName("strategyName");
    }

    [Fact]
    public async Task MatchDriversAsync_WithNearestStrategy_FiltersOfflineAndOrdersByDistance()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(OnlineDrivers());

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        var result = await service.MatchDriversAsync("order-1", "nearest");

        // Assert
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
        var root = json.RootElement;

        root.GetProperty("Strategy").GetString().Should().Be("nearest");
        root.GetProperty("RideOrderId").GetString().Should().Be("order-1");

        var matchedIds = root.GetProperty("MatchedDrivers")
            .EnumerateArray()
            .Select(e => e.GetProperty("Id").GetString())
            .ToList();

        matchedIds.Should().Equal("d-near", "d-business-mid", "d-far");
        matchedIds.Should().NotContain("d-offline");
    }

    [Fact]
    public async Task MatchDriversAsync_WithPremiumFirstStrategy_PrioritizesHigherCarClass()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(OnlineDrivers());

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        var result = await service.MatchDriversAsync("order-1", "premium-first");

        // Assert
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
        var root = json.RootElement;

        root.GetProperty("Strategy").GetString().Should().Be("premium-first");

        var matchedIds = root.GetProperty("MatchedDrivers")
            .EnumerateArray()
            .Select(e => e.GetProperty("Id").GetString())
            .ToList();

        // Business (d-business-mid) — перший, далі Standard за відстанню
        matchedIds.Should().Equal("d-business-mid", "d-near", "d-far");
    }

    [Theory]
    [InlineData("NEAREST", "nearest")]
    [InlineData("Premium-First", "premium-first")]
    [InlineData("pReMiUm-FiRsT", "premium-first")]
    public async Task MatchDriversAsync_WhenStrategyNameDiffersInCase_ResolvesStrategy(
        string requestedName,
        string expectedName)
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(OnlineDrivers());

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        var result = await service.MatchDriversAsync("order-1", requestedName);

        // Assert
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
        json.RootElement.GetProperty("Strategy").GetString().Should().Be(expectedName);
    }

    [Fact]
    public async Task MatchDriversAsync_WhenNoOnlineDrivers_ReturnsEmptyMatches()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Driver>
        {
            Driver("d-offline-1", CarClass.Standard, 50.45, DriverStatus.Offline),
            Driver("d-busy", CarClass.Business, 50.45, DriverStatus.Busy)
        });

        var service = new RideOrderService(rideRepo.Object, driverRepo.Object, passengerRepo.Object);

        // Act
        var result = await service.MatchDriversAsync("order-1", "nearest");

        // Assert
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
        json.RootElement.GetProperty("MatchedDrivers").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task MatchDriversAsync_UsesInjectedStrategiesAndDispatchContext()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));
        driverRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(OnlineDrivers());

        var customStrategy = new Mock<IDriverSelectionStrategy>();
        customStrategy.SetupGet(s => s.StrategyName).Returns("custom");
        customStrategy
            .Setup(s => s.SelectDrivers(It.IsAny<IEnumerable<Driver>>(), It.IsAny<RideOrder>(), It.IsAny<Func<double, double, double, double, double>>()))
            .Returns(new List<Driver> { Driver("only-this", CarClass.Business, 50.46) });

        var dispatchContext = new Mock<IDriverDispatchContext>();
        dispatchContext.SetupGet(c => c.CurrentStrategyName).Returns("custom");
        dispatchContext
            .Setup(c => c.ExecuteSelection(It.IsAny<IEnumerable<Driver>>(), It.IsAny<RideOrder>(), It.IsAny<Func<double, double, double, double, double>>()))
            .Returns(new List<Driver> { Driver("only-this", CarClass.Business, 50.46) });

        var service = new RideOrderService(
            rideRepo.Object,
            driverRepo.Object,
            passengerRepo.Object,
            dispatchContext: dispatchContext.Object,
            strategies: new[] { customStrategy.Object });

        // Act
        var result = await service.MatchDriversAsync("order-1", "custom");

        // Assert
        dispatchContext.Verify(c => c.SetStrategy(customStrategy.Object), Times.Once);
        dispatchContext.Verify(
            c => c.ExecuteSelection(
                It.IsAny<IEnumerable<Driver>>(),
                It.IsAny<RideOrder>(),
                It.IsAny<Func<double, double, double, double, double>>()),
            Times.Once);

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result));
        json.RootElement.GetProperty("Strategy").GetString().Should().Be("custom");
        json.RootElement.GetProperty("MatchedDrivers")[0].GetProperty("Id").GetString().Should().Be("only-this");
    }

    [Fact]
    public async Task MatchDriversAsync_WhenInjectedStrategyCollectionLacksName_ThrowsArgumentException()
    {
        // Arrange
        var (rideRepo, driverRepo, passengerRepo) = CreateRepositories();
        rideRepo.Setup(r => r.GetByIdAsync("order-1")).ReturnsAsync(OrderAt(50.45, 30.52));

        var onlyCustom = new Mock<IDriverSelectionStrategy>();
        onlyCustom.SetupGet(s => s.StrategyName).Returns("custom");

        var service = new RideOrderService(
            rideRepo.Object,
            driverRepo.Object,
            passengerRepo.Object,
            strategies: new[] { onlyCustom.Object });

        // Act
        Func<Task> act = () => service.MatchDriversAsync("order-1", "nearest");

        // Assert
        await act.Should().ThrowAsync<ArgumentException>();
    }

    // ---------- Controller: інтеграція Strategy в HTTP-шар ----------

    [Fact]
    public async Task Controller_MatchDrivers_WhenServiceSucceeds_ReturnsOkWithResult()
    {
        // Arrange
        var validator = new Mock<IValidator<RideOrder>>();
        var service = new Mock<IRideOrderService>();
        var expected = new { Strategy = "nearest", RideOrderId = "order-1" };
        service.Setup(s => s.MatchDriversAsync("order-1", "premium-first")).ReturnsAsync(expected);

        var controller = new RideOrdersController(validator.Object, service.Object);

        // Act
        var result = await controller.MatchDrivers("order-1", "premium-first");

        // Assert
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        ok.Value.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task Controller_MatchDrivers_WhenServiceThrows_ReturnsBadRequestWithMessage()
    {
        // Arrange
        var validator = new Mock<IValidator<RideOrder>>();
        var service = new Mock<IRideOrderService>();
        service.Setup(s => s.MatchDriversAsync("order-1", "unknown"))
            .ThrowsAsync(new ArgumentException("Невідома стратегія підбору водіїв: unknown"));

        var controller = new RideOrdersController(validator.Object, service.Object);

        // Act
        var result = await controller.MatchDrivers("order-1", "unknown");

        // Assert
        var badRequest = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequest.Value.Should().Be("Невідома стратегія підбору водіїв: unknown");
    }
}
