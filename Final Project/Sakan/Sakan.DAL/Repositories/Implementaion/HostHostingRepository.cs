using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class HostHostingRepository : IHostHostingRepository
    {
        private readonly ApplicationDbContext _db;
        public HostHostingRepository(ApplicationDbContext db) => _db = db;

        public List<Property> GetProperties(string hostId) => _db.Properties.AsNoTracking()
            .Include(p => p.PropertyAddress).Include(p => p.RentalUnits)
            .Where(p => p.HostId == hostId).OrderByDescending(p => p.UpdatedAt).ToList();

        public Property? GetProperty(string hostId, int propertyId) => _db.Properties.AsNoTracking()
            .Include(p => p.PropertyAddress).Include(p => p.RentalUnits)
            .FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId);

        public (bool Success, string Message) AddProperty(Property property)
        {
            try { _db.Properties.Add(property); _db.SaveChanges(); return (true, "Property created."); }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateProperty(Property property)
        {
            try
            {
                var existing = _db.Properties.Include(p => p.PropertyAddress).FirstOrDefault(p => p.Id == property.Id && p.HostId == property.HostId);
                if (existing == null) return (false, "Property not found.");

                var activeBooking = _db.Bookings.Any(b => b.Listing.RentalUnit.PropertyId == existing.Id
                    && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));

                if (activeBooking && existing.RentalMode != property.RentalMode)
                    return (false, "Rental mode cannot change while active bookings exist.");

                if (activeBooking && existing.GenderPreference != property.GenderPreference)
                    return (false, "Gender preference cannot change while active bookings exist.");

                existing.Title = property.Title;
                existing.Description = property.Description;
                existing.PropertyType = property.PropertyType;
                existing.RentalMode = property.RentalMode;
                existing.GenderPreference = property.GenderPreference;
                existing.UpdatedAt = DateTime.UtcNow;

                if (existing.PropertyAddress == null)
                    existing.PropertyAddress = property.PropertyAddress;
                else
                {
                    existing.PropertyAddress.Country = property.PropertyAddress.Country;
                    existing.PropertyAddress.Governorate = property.PropertyAddress.Governorate;
                    existing.PropertyAddress.City = property.PropertyAddress.City;
                    existing.PropertyAddress.District = property.PropertyAddress.District;
                    existing.PropertyAddress.Street = property.PropertyAddress.Street;
                    existing.PropertyAddress.BuildingNumber = property.PropertyAddress.BuildingNumber;
                    existing.PropertyAddress.ApartmentNumber = property.PropertyAddress.ApartmentNumber;
                    existing.PropertyAddress.Latitude = property.PropertyAddress.Latitude;
                    existing.PropertyAddress.Longitude = property.PropertyAddress.Longitude;
                }

                _db.SaveChanges();
                return (true, "Property updated.");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) DeactivateProperty(string hostId, int propertyId)
        {
            var property = _db.Properties.FirstOrDefault(p => p.Id == propertyId && p.HostId == hostId);
            if (property == null) return (false, "Property not found.");

            var active = _db.Bookings.Any(b => b.Listing.RentalUnit.PropertyId == propertyId
                && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));
            if (active) return (false, "A property with active bookings cannot be deactivated.");

            property.IsActive = false;
            foreach (var unit in _db.RentalUnits.Where(u => u.PropertyId == propertyId)) unit.IsActive = false;
            _db.SaveChanges();
            return (true, "Property deactivated.");
        }

        public RentalUnit? GetUnit(string hostId, int unitId) => _db.RentalUnits.AsNoTracking()
            .Include(u => u.Property).FirstOrDefault(u => u.Id == unitId && u.Property.HostId == hostId);

        public (bool Success, string Message) AddUnit(RentalUnit unit)
        {
            try
            {
                var property = _db.Properties.Include(p => p.RentalUnits).FirstOrDefault(p => p.Id == unit.PropertyId && p.HostId == unit.Property.HostId);
                if (property == null) return (false, "Property not found.");

                if (property.RentalMode == Sakan.DAL.Enums.Property.RentalMode.EntireProperty && property.RentalUnits.Any())
                    return (false, "An entire-property listing can have only one unit.");

                if (unit.UnitType == Sakan.DAL.Enums.RentalUnit.UnitType.EntireProperty && property.RentalUnits.Any())
                    return (false, "An entire-property listing can have only one unit.");

                if (_db.RentalUnits.Any(u => u.PropertyId == unit.PropertyId && u.Name == unit.Name))
                    return (false, "Unit name must be unique inside the property.");

                _db.RentalUnits.Add(unit); _db.SaveChanges();
                var listing = new Listing
                {
                    RentalUnitId = unit.Id,
                    CancellationPolicyId = _db.CancellationPolicies.Where(p => p.IsActive).Select(p => p.Id).FirstOrDefault(),
                    Title = unit.Name,
                    Description = unit.Description,
                    Currency = "EGP",
                    SecurityDepositAmount = 0,
                    MinStayDays = 1,
                    MaxStayDays = 90,
                    CheckInTime = new TimeOnly(14, 0),
                    CheckOutTime = new TimeOnly(12, 0),
                    RequiresHostApproval = true,
                    Status = ListingStatus.Draft,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.Listings.Add(listing); _db.SaveChanges();
                return (true, "Unit created.");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) UpdateUnit(RentalUnit unit)
        {
            try
            {
                var existing = _db.RentalUnits.Include(u => u.Property).FirstOrDefault(u => u.Id == unit.Id && u.Property.HostId == unit.Property.HostId);
                if (existing == null) return (false, "Unit not found.");
                if (_db.RentalUnits.Any(u => u.PropertyId == existing.PropertyId && u.Id != existing.Id && u.Name == unit.Name))
                    return (false, "Unit name must be unique inside the property.");

                existing.Name = unit.Name; existing.UnitType = unit.UnitType; existing.Description = unit.Description;
                existing.MaxGuests = unit.MaxGuests; existing.Bedrooms = unit.Bedrooms; existing.Bathrooms = unit.Bathrooms;
                existing.AreaSqm = unit.AreaSqm; existing.FurnishingStatus = unit.FurnishingStatus;
                _db.SaveChanges(); return (true, "Unit updated.");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) DeactivateUnit(string hostId, int unitId)
        {
            var unit = _db.RentalUnits.Include(u => u.Property).FirstOrDefault(u => u.Id == unitId && u.Property.HostId == hostId);
            if (unit == null) return (false, "Unit not found.");
            var active = _db.Bookings.Any(b => b.Listing.RentalUnitId == unitId
                && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));
            if (active) return (false, "A unit with active bookings cannot be deactivated.");
            unit.IsActive = false;
            var listing = _db.Listings.FirstOrDefault(l => l.RentalUnitId == unitId);
            if (listing != null) listing.Status = ListingStatus.Unpublished;
            _db.SaveChanges(); return (true, "Unit deactivated.");
        }

        public Listing? GetListing(string hostId, int listingId) => _db.Listings.AsNoTracking()
            .Include(l => l.RentalUnit).ThenInclude(u => u.Property)
            .Include(l => l.Prices).Include(l => l.Images)
            .Include(l => l.CancellationPolicy)
            .FirstOrDefault(l => l.Id == listingId && l.RentalUnit.Property.HostId == hostId);

        public Listing? GetListingByUnit(string hostId, int unitId) => _db.Listings.AsNoTracking()
            .Include(l => l.RentalUnit).ThenInclude(u => u.Property)
            .Include(l => l.Prices).Include(l => l.Images).Include(l => l.CancellationPolicy)
            .FirstOrDefault(l => l.RentalUnitId == unitId && l.RentalUnit.Property.HostId == hostId);

        public (bool Success, string Message) UpdateListing(Listing listing)
        {
            var existing = _db.Listings.Include(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(l => l.Id == listing.Id);
            if (existing == null || existing.RentalUnit.Property.HostId != listing.RentalUnit.Property.HostId)
                return (false, "Listing not found.");
            existing.Title = listing.Title;
existing.Description = listing.Description;
            existing.SecurityDepositAmount = listing.SecurityDepositAmount; existing.MinStayDays = listing.MinStayDays;
            existing.MaxStayDays = listing.MaxStayDays; existing.RequiresHostApproval = listing.RequiresHostApproval;
            existing.UpdatedAt = DateTime.UtcNow; _db.SaveChanges(); return (true, "Listing updated.");
        }

        public (bool Success, string Message) AddPrice(ListingPrice price)
        {
            try
            {
                var existing = _db.ListingPrices.FirstOrDefault(p => p.ListingId == price.ListingId && p.PricingPeriod == price.PricingPeriod);
                if (existing != null) { existing.Price = price.Price; }
                else _db.ListingPrices.Add(price);
                _db.SaveChanges(); return (true, "Price saved.");
            }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) AddImage(ListingImage image)
        {
            try { _db.ListingImages.Add(image); _db.SaveChanges(); return (true, "Image added."); }
            catch (Exception ex) { return (false, ex.Message); }
        }

        public (bool Success, string Message) SetPrimaryImage(string hostId, int listingId, int imageId)
        {
            var listing = GetListing(hostId, listingId);
            if (listing == null) return (false, "Listing not found.");
            var images = _db.ListingImages.Where(i => i.ListingId == listingId).ToList();
            var image = images.FirstOrDefault(i => i.Id == imageId);
            if (image == null) return (false, "Image not found.");
            foreach (var item in images) item.IsPrimary = item.Id == imageId;
            _db.SaveChanges(); return (true, "Primary image updated.");
        }

        public (bool Success, string Message) DeleteImage(string hostId, int listingId, int imageId)
        {
            var listing = GetListing(hostId, listingId);
            if (listing == null) return (false, "Listing not found.");
            var image = _db.ListingImages.FirstOrDefault(i => i.Id == imageId && i.ListingId == listingId);
            if (image == null) return (false, "Image not found.");
            _db.ListingImages.Remove(image); _db.SaveChanges(); return (true, "Image deleted.");
        }

        public (bool Success, string Message) SetListingStatus(string hostId, int listingId, ListingStatus status)
        {
            var listing = _db.Listings.Include(l => l.RentalUnit).ThenInclude(u => u.Property).Include(l => l.Prices).Include(l => l.Images)
                .FirstOrDefault(l => l.Id == listingId && l.RentalUnit.Property.HostId == hostId);
            if (listing == null) return (false, "Listing not found.");

            if (status == ListingStatus.Published)
            {
                if (!listing.RentalUnit.Property.IsActive || !listing.RentalUnit.IsActive) return (false, "Property and unit must be active.");
                if (!listing.Prices.Any()) return (false, "Add at least one price.");
                if (!listing.Images.Any(i => i.IsPrimary)) return (false, "Select a primary image.");
                if (!listing.MinStayDays.HasValue || listing.MinStayDays < 1) return (false, "Minimum stay must be at least 1 night.");
                if (!listing.MaxStayDays.HasValue || listing.MaxStayDays < listing.MinStayDays) return (false, "Maximum stay must be at least the minimum stay.");
                if (!_db.CancellationPolicies.Any(p => p.Id == listing.CancellationPolicyId && p.IsActive)) return (false, "An active cancellation policy is required.");
                listing.PublishedAt = DateTime.UtcNow;
            }

            listing.Status = status; listing.UpdatedAt = DateTime.UtcNow; _db.SaveChanges(); return (true, status == ListingStatus.Published ? "Listing published." : "Listing unpublished.");
        }
    }
}
