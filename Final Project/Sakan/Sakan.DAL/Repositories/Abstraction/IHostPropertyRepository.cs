
using Sakan.DAL.Entities;

namespace Sakan.DAL.Repositories.Abstraction
{

    public interface IHostPropertyRepository
    {
        
        (List<Property> Items, int TotalCount) GetPagedByHost(string hostId, int page, int pageSize);
        Property? GetOwned(int propertyId, string hostId);        
        Property? GetOwnedBasic(int propertyId, string hostId);   
        Property? GetOwnedDetails(int propertyId, string hostId); 
        bool HasActiveBookings(int propertyId);                   

        (bool HasError, string? Error) CreateProperty(Property property);
        (bool HasError, string? Error) SaveProperty(Property property, List<int> amenityIds);
        (bool HasError, string? Error) SetPropertyActive(int propertyId, string hostId, bool isActive);

        
        RentalUnit? GetOwnedUnit(int unitId, string hostId);      
        int CountUnits(int propertyId);
        bool UnitNameExists(int propertyId, string name, int? excludeUnitId);
        bool UnitHasActiveBookings(int unitId);

        (bool HasError, string? Error) CreateUnit(RentalUnit unit);
        (bool HasError, string? Error) SaveUnit(RentalUnit unit, List<int> amenityIds);
        (bool HasError, string? Error) SetUnitActive(int unitId, string hostId, bool isActive);
    }
}

