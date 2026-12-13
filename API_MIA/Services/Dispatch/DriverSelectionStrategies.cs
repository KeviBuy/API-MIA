using ЛР3_МіА._АПІшка.models;

namespace ЛР3_МіА._АПІшка.Services.Dispatch
{
    // Strategy — інтерфейс алгоритму вибору та сортування водіїв для замовлення.
    public interface IDriverSelectionStrategy
    {
        string StrategyName { get; }
        List<Driver> SelectDrivers(
            IEnumerable<Driver> candidates,
            RideOrder order,
            Func<double, double, double, double, double> distanceCalculator);
    }

    // ConcreteStrategy 1: вибір найближчих водіїв за відстанню до точки подачі.
    public sealed class NearestDriverSelectionStrategy : IDriverSelectionStrategy
    {
        public string StrategyName => "nearest";

        public List<Driver> SelectDrivers(
            IEnumerable<Driver> candidates,
            RideOrder order,
            Func<double, double, double, double, double> distanceCalculator)
        {
            return candidates
                .OrderBy(d => distanceCalculator(
                    order.PickupLatitude,
                    order.PickupLongitude,
                    d.CurrentLatitude,
                    d.CurrentLongitude))
                .ToList();
        }
    }
    
    // ConcreteStrategy 2: пріоритет водіїв з вищим класом авто, а далі — за відстанню.
    public sealed class PremiumFirstDriverSelectionStrategy : IDriverSelectionStrategy
    {
        public string StrategyName => "premium-first";

        public List<Driver> SelectDrivers(
            IEnumerable<Driver> candidates,
            RideOrder order,
            Func<double, double, double, double, double> distanceCalculator)
        {
            return candidates
                .OrderByDescending(d => d.Class)
                .ThenBy(d => distanceCalculator(
                    order.PickupLatitude,
                    order.PickupLongitude,
                    d.CurrentLatitude,
                    d.CurrentLongitude))
                .ToList();
        }
    }

    // Context — зберігає поточну стратегію та дозволяє змінювати її під час виконання.  
    public interface IDriverDispatchContext
    {
        string CurrentStrategyName { get; }
        void SetStrategy(IDriverSelectionStrategy strategy);
        List<Driver> ExecuteSelection(
            IEnumerable<Driver> candidates,
            RideOrder order,
            Func<double, double, double, double, double> distanceCalculator);
    }

    public sealed class DriverDispatchContext : IDriverDispatchContext
    {
        private IDriverSelectionStrategy _strategy;

        public DriverDispatchContext(IDriverSelectionStrategy? initialStrategy = null)
        {
            _strategy = initialStrategy ?? new NearestDriverSelectionStrategy();
        }

        public string CurrentStrategyName => _strategy.StrategyName;

        public void SetStrategy(IDriverSelectionStrategy strategy)
        {
            _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
        }

        public List<Driver> ExecuteSelection(
            IEnumerable<Driver> candidates,
            RideOrder order,
            Func<double, double, double, double, double> distanceCalculator)
        {
            return _strategy.SelectDrivers(candidates, order, distanceCalculator);
        }
    }
}
