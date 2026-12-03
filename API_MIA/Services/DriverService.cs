using AutoMapper;
using ЛР3_МіА._АПІшка.models;
using ЛР3_МіА._АПІшка.Services.MapMarkers;

public interface IDriverService
{
    Task<List<DriverDto>> GetAllDriversAsync();
    Task<DriverDto?> GetDriverByIdAsync(string id);
    Task<DriverMapResponseDto> GetDriverMapMarkersAsync(bool onlineOnly = false);
    Task CreateAsync(DriverCreateDto createDto);
    Task UpdateAsync(string id, DriverUpdateDto updateDto);
    Task DeleteAsync(string id);
}

public class DriverService : IDriverService
{
    private readonly IDriverRepository _driverRepository;
    private readonly IMapper _mapper;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IDriverMarkerStyleFactory _markerStyleFactory;

    public DriverService(
        IDriverRepository driverRepository,
        IMapper mapper,
        IPasswordHasher passwordHasher,
        IDriverMarkerStyleFactory? markerStyleFactory = null)
    {
        _driverRepository = driverRepository;
        _mapper = mapper;
        _passwordHasher = passwordHasher;
        _markerStyleFactory = markerStyleFactory ?? new DriverMarkerStyleFactory();
    }

    public async Task<DriverMapResponseDto> GetDriverMapMarkersAsync(bool onlineOnly = false)
    {
        var drivers = await _driverRepository.GetAllAsync();
        if (onlineOnly)
            drivers = drivers.Where(d => d.Status == DriverStatus.Online).ToList();

        var markers = drivers
            .Select(d =>
            {
                var style = _markerStyleFactory.GetStyle(d.Class, d.Status);
                var context = new DriverMapContext(
                    d.Id,
                    d.FullName,
                    d.CarPlate,
                    d.CurrentLatitude,
                    d.CurrentLongitude,
                    style);
                return context.ToMapMarkerDto();
            })
            .ToList();

        return new DriverMapResponseDto(markers.Count, _markerStyleFactory.CachedStylesCount, markers);
    }

    public async Task<List<DriverDto>> GetAllDriversAsync()
    {
        var drivers = await _driverRepository.GetAllAsync();
        return _mapper.Map<List<DriverDto>>(drivers);
    }

    public async Task<DriverDto?> GetDriverByIdAsync(string id)
    {
        var driver = await _driverRepository.GetByIdAsync(id);
        if (driver == null)
            throw new Exception($"Водій з ідентифікатором {id} не знайдений.");
            
        return _mapper.Map<DriverDto>(driver);
    }

    public async Task CreateAsync(DriverCreateDto createDto)
    {
        var driver = _mapper.Map<Driver>(createDto);
        driver.PasswordHash = _passwordHasher.HashPassword(createDto.Password);
        driver.Role = Roles.Driver;
        driver.Status = DriverStatus.Offline;

        await _driverRepository.CreateAsync(driver);
    }

    public async Task UpdateAsync(string id, DriverUpdateDto updateDto)
    {
        var driver = await _driverRepository.GetByIdAsync(id);
        if (driver == null)
            throw new Exception($"Водій з ідентифікатором {id} не знайдений.");

        _mapper.Map(updateDto, driver); 
        await _driverRepository.UpdateAsync(driver);
    }

    public async Task DeleteAsync(string id)
    {
        var driver = await _driverRepository.GetByIdAsync(id);
        if (driver == null)
            throw new Exception($"Водій з ідентифікатором {id} не знайдений.");

        await _driverRepository.DeleteAsync(driver.Id);
    }
}