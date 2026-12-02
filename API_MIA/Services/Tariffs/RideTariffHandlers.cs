using ЛР3_МіА._АПІшка.models;

namespace ЛР3_МіА._АПІшка.Services.Tariffs
{
    public interface IRideTariffHandler
    {
        CarClass CarClass { get; }
        double SearchRadiusKm { get; }
        double FreeWaitingMinutes { get; }
        double WaitingFeePerMinute { get; }
        double CancellationFee { get; }

        double CalculateBasePrice(double distanceKm);
        double CalculateFinalPrice(double basePrice, double surgeMultiplier);
        double CalculateWaitingFee(double waitingMinutes);
    }

    public abstract class RideTariffHandlerBase : IRideTariffHandler
    {
        protected abstract double BaseFare { get; }
        protected abstract double PricePerKm { get; }

        public abstract CarClass CarClass { get; }
        public abstract double SearchRadiusKm { get; }
        public abstract double FreeWaitingMinutes { get; }
        public abstract double WaitingFeePerMinute { get; }
        public abstract double CancellationFee { get; }

        public double CalculateBasePrice(double distanceKm)
        {
            if (distanceKm < 0)
                throw new ArgumentOutOfRangeException(nameof(distanceKm), "Дистанція не може бути від'ємною.");

            return Math.Round(BaseFare + (distanceKm * PricePerKm), 2);
        }

        public double CalculateFinalPrice(double basePrice, double surgeMultiplier)
        {
            if (surgeMultiplier <= 0)
                throw new ArgumentOutOfRangeException(nameof(surgeMultiplier), "Множник попиту має бути більшим за 0.");

            return Math.Round(basePrice * surgeMultiplier, 2);
        }

        public double CalculateWaitingFee(double waitingMinutes)
        {
            if (waitingMinutes <= FreeWaitingMinutes)
                return 0.0;

            return Math.Ceiling(waitingMinutes - FreeWaitingMinutes) * WaitingFeePerMinute;
        }
    }

    public sealed class StandardTariffHandler : RideTariffHandlerBase
    {
        public override CarClass CarClass => CarClass.Standard;
        protected override double BaseFare => 40.0;
        protected override double PricePerKm => 12.0;
        public override double SearchRadiusKm => 3.0;
        public override double FreeWaitingMinutes => 3.0;
        public override double WaitingFeePerMinute => 3.0;
        public override double CancellationFee => 40.0;
    }

    public sealed class ComfortTariffHandler : RideTariffHandlerBase
    {
        public override CarClass CarClass => CarClass.Comfort;
        protected override double BaseFare => 60.0;
        protected override double PricePerKm => 16.0;
        public override double SearchRadiusKm => 5.0;
        public override double FreeWaitingMinutes => 5.0;
        public override double WaitingFeePerMinute => 4.0;
        public override double CancellationFee => 60.0;
    }

    public sealed class BusinessTariffHandler : RideTariffHandlerBase
    {
        public override CarClass CarClass => CarClass.Business;
        protected override double BaseFare => 100.0;
        protected override double PricePerKm => 24.0;
        public override double SearchRadiusKm => 8.0;
        public override double FreeWaitingMinutes => 7.0;
        public override double WaitingFeePerMinute => 6.0;
        public override double CancellationFee => 100.0;
    }
}
