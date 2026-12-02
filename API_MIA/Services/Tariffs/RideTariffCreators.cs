using ЛР3_МіА._АПІшка.models;

namespace ЛР3_МіА._АПІшка.Services.Tariffs
{
    public record RidePriceEstimate(
        CarClass CarClass,
        double DistanceKm,
        double SurgeMultiplier,
        double BasePrice,
        double FinalPrice,
        double SearchRadiusKm,
        double FreeWaitingMinutes,
        double WaitingFeePerMinute,
        double CancellationFee
    ); // дуже класний рекорд, який тупо заміняє клас, але без конструктора і методов

    public abstract class RideTariffCreator
    {
        // Фабричний метод, який перевизначається у підкласах.
        public abstract IRideTariffHandler CreateTariffHandler();

        public RidePriceEstimate EstimateRide(double distanceKm, double surgeMultiplier)
        {
            var handler = CreateTariffHandler();
            var basePrice = handler.CalculateBasePrice(distanceKm);
            var finalPrice = handler.CalculateFinalPrice(basePrice, surgeMultiplier);

            return new RidePriceEstimate(
                handler.CarClass,
                distanceKm,
                surgeMultiplier,
                basePrice,
                finalPrice,
                handler.SearchRadiusKm,
                handler.FreeWaitingMinutes,
                handler.WaitingFeePerMinute,
                handler.CancellationFee
            );
        }
    }

    public sealed class StandardTariffCreator : RideTariffCreator
    {
        public override IRideTariffHandler CreateTariffHandler() => new StandardTariffHandler();
    }

    public sealed class ComfortTariffCreator : RideTariffCreator
    {
        public override IRideTariffHandler CreateTariffHandler() => new ComfortTariffHandler();
    }

    public sealed class BusinessTariffCreator : RideTariffCreator
    {
        public override IRideTariffHandler CreateTariffHandler() => new BusinessTariffHandler();
    }
    
    public interface IRideTariffCreatorProvider
    {
        RideTariffCreator GetCreator(CarClass carClass);
    }

    public sealed class RideTariffCreatorProvider : IRideTariffCreatorProvider
    {
        private readonly IReadOnlyDictionary<CarClass, RideTariffCreator> _creators =
            new Dictionary<CarClass, RideTariffCreator>
            {
                [CarClass.Standard] = new StandardTariffCreator(),
                [CarClass.Comfort] = new ComfortTariffCreator(),
                [CarClass.Business] = new BusinessTariffCreator()
            };

        public RideTariffCreator GetCreator(CarClass carClass)
        {
            if (_creators.TryGetValue(carClass, out var creator))
                return creator;

            throw new ArgumentOutOfRangeException(nameof(carClass), $"Непідтримуваний клас авто: {carClass}");
        }
    }
}
