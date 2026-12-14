using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    public class ListingDetailsRepository : IListingDetailsRepository
    {
        private readonly ApplicationDbContext Db;

        public ListingDetailsRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public Listing? GetPublishedListing(int listingId)
        {
            return Db.Listings
                .AsNoTracking()
                .AsSplitQuery()
                .Include(l => l.Prices)
                .Include(l => l.Images)
                .Include(l => l.CancellationPolicy).ThenInclude(p => p.CancellationPolicyRules)
                .Include(l => l.RentalUnit).ThenInclude(u => u.UnitAmenities).ThenInclude(ua => ua.Amenity)
                .Include(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.PropertyAddress)
                .Include(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.PropertyAmenities).ThenInclude(pa => pa.Amenity)
                .Include(l => l.RentalUnit).ThenInclude(u => u.Property).ThenInclude(p => p.SharedSpaces)
                .FirstOrDefault(l => l.Id == listingId
                    && l.Status == ListingStatus.Published
                    && l.RentalUnit.IsActive
                    && l.RentalUnit.Property.IsActive);
        }

        public List<string> GetCurrentResidentIds(int propertyId, int excludeUnitId, DateTime fromUtc, DateTime toUtc)
        {
            return (from b in Db.Bookings.AsNoTracking()
                    join l in Db.Listings on b.ListingId equals l.Id
                    join u in Db.RentalUnits on l.RentalUnitId equals u.Id
                    where u.PropertyId == propertyId
                        && u.Id != excludeUnitId
                        && (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn)
                        && b.CheckIn < toUtc
                        && b.CheckOut > fromUtc 
                    select b.GuestId)
                .Distinct()
                .ToList();
        }

        public List<ListingReviewRow> GetReviews(int listingId, int take)
        {
            
            return (from r in Db.ListingReviews.AsNoTracking()
                    join b in Db.Bookings on r.BookingId equals b.Id
                    join u in Db.Users on b.GuestId equals u.Id
                    where b.ListingId == listingId
                    orderby r.CreatedAt descending
                    select new ListingReviewRow
                    {
                        Rating = r.Rating,
                        Comment = r.Comment,
                        CreatedAt = r.CreatedAt,
                        ReviewerName = u.DisplayName
                    })
                .Take(take)
                .ToList();
        }
    }
}
