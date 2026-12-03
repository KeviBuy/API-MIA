using ЛР3_МіА._АПІшка.models;

namespace ЛР3_МіА._АПІшка.Services.MapMarkers
{
    public record DriverMapMarkerDto(
        string DriverId,
        string FullName,
        string CarPlate,
        double Latitude,
        double Longitude,
        CarClass CarClass,
        DriverStatus Status,
        string IconPath,
        string Color,
        string BadgeLabel
    );

    public record DriverMapResponseDto(
        int TotalDrivers,
        int UniqueStylesInCache,
        List<DriverMapMarkerDto> Markers
    );

    // Flyweight (Легковаговик) — зберігає спільний незмінний (внутрішній) стан маркера водія на карті.
    public sealed class DriverMarkerStyle
    {
        public CarClass CarClass { get; }
        public DriverStatus Status { get; }
        public string IconPath { get; }
        public string Color { get; }
        public string BadgeLabel { get; }

        public DriverMarkerStyle(CarClass carClass, DriverStatus status, string iconPath, string color, string badgeLabel)
        {
            CarClass = carClass;
            Status = status;
            IconPath = iconPath;
            Color = color;
            BadgeLabel = badgeLabel;
        }

        // Операція над легковаговиком: приймає унікальний (зовнішній) стан конкретного водія
        // та формує маркер для відображення на карті.
        public DriverMapMarkerDto CreateMarker(
            string driverId,
            string fullName,
            string carPlate,
            double latitude,
            double longitude)
        {
            return new DriverMapMarkerDto(
                driverId,
                fullName,
                carPlate,
                latitude,
                longitude,
                CarClass,
                Status,
                IconPath,
                Color,
                BadgeLabel
            );
        }
    }

    // Context — зберігає унікальний зовнішній стан водія та посилання на спільний Flyweight.
    public sealed class DriverMapContext
    {
        private readonly string _driverId;
        private readonly string _fullName;
        private readonly string _carPlate;
        private readonly double _latitude;
        private readonly double _longitude;
        private readonly DriverMarkerStyle _style;

        public DriverMapContext(
            string driverId,
            string fullName,
            string carPlate,
            double latitude,
            double longitude,
            DriverMarkerStyle style)
        {
            _driverId = driverId;
            _fullName = fullName;
            _carPlate = carPlate;
            _latitude = latitude;
            _longitude = longitude;
            _style = style;
        }

        public DriverMapMarkerDto ToMapMarkerDto() =>
            _style.CreateMarker(_driverId, _fullName, _carPlate, _latitude, _longitude);
    }
}
