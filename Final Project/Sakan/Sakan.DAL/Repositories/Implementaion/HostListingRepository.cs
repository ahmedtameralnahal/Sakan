using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    public class HostListingRepository : IHostListingRepository
    {
        private readonly ApplicationDbContext Db;

        public HostListingRepository(ApplicationDbContext db)
        {
            Db = db;
        }

        public RentalUnit? GetOwnedUnit(int unitId, string hostId)
        {
            return Db.RentalUnits
                .Include(u => u.Property)
                .Include(u => u.Listing)
                .FirstOrDefault(u => u.Id == unitId && u.Property.HostId == hostId);
        }

        public Listing? GetOwnedListing(int listingId, string hostId)
        {
            return Db.Listings
                .Include(l => l.Prices)
                .Include(l => l.Images)
                .Include(l => l.CancellationPolicy)
                .Include(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(l => l.Id == listingId && l.RentalUnit.Property.HostId == hostId);
        }

        public (bool HasError, string? Error) CreateListing(Listing listing)
        {
            try
            {
                Db.Listings.Add(listing);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) Save()
        {
            try
            {
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) RemovePrice(ListingPrice price)
        {
            try
            {
                Db.ListingPrices.Remove(price);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) AddImage(ListingImage image)
        {
            try
            {
                Db.ListingImages.Add(image);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) RemoveImage(ListingImage image)
        {
            try
            {
                Db.ListingImages.Remove(image);
                Db.SaveChanges();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }

        public (bool HasError, string? Error) SetPrimaryImage(int listingId, int imageId)
        {
            try
            {
                using var tx = Db.Database.BeginTransaction();
                var images = Db.ListingImages.Where(i => i.ListingId == listingId).ToList();
                var target = images.FirstOrDefault(i => i.Id == imageId);
                if (target == null)
                    return (true, "Image not found.");

                foreach (var other in images.Where(i => i.IsPrimary && i.Id != imageId))
                    other.IsPrimary = false;

                Db.SaveChanges();

                target.IsPrimary = true;
                Db.SaveChanges();

                tx.Commit();
                return (false, null);
            }
            catch (Exception ex)
            {
                return (true, ex.Message);
            }
        }
    }
}
