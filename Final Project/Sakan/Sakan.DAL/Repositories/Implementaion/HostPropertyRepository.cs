
using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementation
{
    public class HostPropertyRepository : IHostPropertyRepository
    {
        private static readonly BookingStatus[] ActiveStatuses =
        {
            BookingStatus.Pending, BookingStatus.Confirmed, BookingStatus.CheckedIn
        };

        private readonly ApplicationDbContext Db;

        public HostPropertyRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        
        public (List<Property> Items, int TotalCount) GetPagedByHost(string hostId, int page, int pageSize)
        {
            var query = Db.Properties
                .AsNoTracking()
                .Include(p => p.PropertyAddress)
                .Include(p => p.RentalUnits)
                .Where(p => p.HostId == hostId);

            var total = query.Count();
            var items = query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return (items, total);
        }

        public Property? GetOwned(int propertyId, string hostId)
        {
            return Db.Properties
                .Include(p => p.PropertyAddress)          
                .Include(p => p.PropertyAmenities)
                .Include(p => p.RentalUnits)
                .FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId);
        }

        public Property? GetOwnedBasic(int propertyId, string hostId)
        {
            return Db.Properties
                .FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId); 
        }

        public Property? GetOwnedDetails(int propertyId, string hostId)
        {
            return Db.Properties
                .AsNoTracking()
                .AsSplitQuery()
                .Include(p => p.PropertyAddress)
                .Include(p => p.SharedSpaces)
                .Include(p => p.PropertyAmenities).ThenInclude(pa => pa.Amenity)
                .Include(p => p.RentalUnits).ThenInclude(u => u.UnitAmenities).ThenInclude(ua => ua.Amenity)
                .FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId); 
        }

        public bool HasActiveBookings(int propertyId)
        {
            return (from b in Db.Bookings
                    join l in Db.Listings on b.ListingId equals l.Id
                    join u in Db.RentalUnits on l.RentalUnitId equals u.Id
                    where u.PropertyId == propertyId && ActiveStatuses.Contains(b.Status) 
                    select b.Id).Any();
        }

        public (bool HasError, string? Error) CreateProperty(Property property)
        {
            try
            {
                
                Db.Properties.Add(property);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SaveProperty(Property property, List<int> amenityIds)
        {
            try
            {
                var toRemove = property.PropertyAmenities
                    .Where(pa => !amenityIds.Contains(pa.AmenityId))
                    .ToList();
                Db.PropertyAmenities.RemoveRange(toRemove);

                var existing = property.PropertyAmenities.Select(pa => pa.AmenityId).ToList();
                foreach (var id in amenityIds.Except(existing))
                    property.PropertyAmenities.Add(new PropertyAmenity { AmenityId = id });

                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SetPropertyActive(int propertyId, string hostId, bool isActive)
        {
            try
            {
                var property = Db.Properties.FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId);
                if (property == null)
                    return (true, "Property not found.");

                property.IsActive = isActive;
                property.UpdatedAt = DateTime.UtcNow;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        
        public RentalUnit? GetOwnedUnit(int unitId, string hostId)
        {
            return Db.RentalUnits
                .Include(u => u.UnitAmenities) 
                .Include(u => u.Property)
                .FirstOrDefault(u => u.Id == unitId && u.Property.HostId == hostId);
        }

        public int CountUnits(int propertyId)
        {
            return Db.RentalUnits.Count(u => u.PropertyId == propertyId);
        }

        public bool UnitNameExists(int propertyId, string name, int? excludeUnitId)
        {
            return Db.RentalUnits.Any(u =>
                u.PropertyId == propertyId
                && u.Name == name
                && (excludeUnitId == null || u.Id != excludeUnitId));
        }

        public bool UnitHasActiveBookings(int unitId)
        {
            return (from b in Db.Bookings
                    join l in Db.Listings on b.ListingId equals l.Id
                    where l.RentalUnitId == unitId && ActiveStatuses.Contains(b.Status)
                    select b.Id).Any();
        }

        public (bool HasError, string? Error) CreateUnit(RentalUnit unit)
        {
            try
            {
                Db.RentalUnits.Add(unit); 
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SaveUnit(RentalUnit unit, List<int> amenityIds)
        {
            try
            {
                var toRemove = unit.UnitAmenities
                    .Where(ua => !amenityIds.Contains(ua.AmenityId))
                    .ToList();
                Db.UnitAmenities.RemoveRange(toRemove);

                var existing = unit.UnitAmenities.Select(ua => ua.AmenityId).ToList();
                foreach (var id in amenityIds.Except(existing))
                    unit.UnitAmenities.Add(new UnitAmenity { AmenityId = id });

                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SetUnitActive(int unitId, string hostId, bool isActive)
        {
            try
            {
                var unit = Db.RentalUnits.FirstOrDefault(u => u.Id == unitId && u.Property.HostId == hostId);
                if (unit == null)
                    return (true, "Unit not found.");

                unit.IsActive = isActive;
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}

