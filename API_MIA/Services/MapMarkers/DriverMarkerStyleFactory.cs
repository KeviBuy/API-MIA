using System.Collections.Concurrent;
using ЛР3_МіА._АПІшка.models;

namespace ЛР3_МіА._АПІшка.Services.MapMarkers
{
    // FlyweightFactory — керує кешем створених стилів маркерів та забезпечує їх повторне використання.
    public interface IDriverMarkerStyleFactory
    {
        DriverMarkerStyle GetStyle(CarClass carClass, DriverStatus status);
        int CachedStylesCount { get; }
    }

    public sealed class DriverMarkerStyleFactory : IDriverMarkerStyleFactory
    {
        private readonly ConcurrentDictionary<(CarClass, DriverStatus), DriverMarkerStyle> _styles = new();

        public int CachedStylesCount => _styles.Count;

        public DriverMarkerStyle GetStyle(CarClass carClass, DriverStatus status)
        {
            return _styles.GetOrAdd((carClass, status), key => CreateStyle(key.Item1, key.Item2));
        }

        private static DriverMarkerStyle CreateStyle(CarClass carClass, DriverStatus status)
        {
            var iconPath = carClass switch
            {
                CarClass.Standard => "icons/cars/standard.png",
                CarClass.Comfort => "icons/cars/comfort.png",
                CarClass.Business => "icons/cars/business.png",
                _ => "icons/cars/default.png"
            };

            var color = status switch
            {
                DriverStatus.Online => "green",
                DriverStatus.Busy => "orange",
                DriverStatus.Offline => "gray",
                _ => "black"
            };

            var badgeLabel = $"{carClass} ({status})";
            return new DriverMarkerStyle(carClass, status, iconPath, color, badgeLabel);
        }
    }
}
