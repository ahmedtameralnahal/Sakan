using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.DAL.Repositories.Implementaion
{
    internal class ListingRepository : IListingRepository
    {
        private readonly ApplicationDbContext _db;

        public ListingRepository(ApplicationDbContext db)
        {
            _db = db;
        }

        public (bool Success, string Message, Listing? Data) GetById(int id)
        {
            try
            {
                var listing = _db.Set<Listing>().AsNoTracking().FirstOrDefault(l => l.Id == id);
                if (listing == null)
                    return (false, "Listing not found.", null);

                return (true, "", listing);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }
        public (bool Success, string Message, string? Data) GetHostId(int listingId)
        {
            try
            {
                var hostId = _db.Set<Listing>()
                    .AsNoTracking()
                    .Where(l => l.Id == listingId)
                    .Select(l => l.RentalUnit.Property.HostId)
                    .FirstOrDefault();

                if (hostId == null)
                    return (false, "Listing not found.", null);

                return (true, "", hostId);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, Listing? Data) GetDetails(int id)
        {
            try
            {
                var listing = _db.Set<Listing>()
                    .AsNoTracking()
                    .Include(l => l.RentalUnit)
                        .ThenInclude(u => u.Property)
                            .ThenInclude(p => p.PropertyAddress)
                    .Include(l => l.RentalUnit)
                        .ThenInclude(u => u.Property)
                            .ThenInclude(p => p.Host)
                    .Include(l => l.Prices)
                    .Include(l => l.Images.OrderBy(i => i.DisplayOrder))
                    .Include(l => l.CancellationPolicy)
                    .FirstOrDefault(l => l.Id == id);

                if (listing == null)
                    return (false, "Listing not found.", null);

                return (true, "", listing);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, null);
            }
        }

        public (bool Success, string Message, List<Listing> Data, int TotalCount) Search(
            ListingStatus? status, string? term, int page, int pageSize)
        {
            try
            {
                var query = _db.Set<Listing>()
                    .AsNoTracking()
                    .Include(l => l.RentalUnit)
                    .AsQueryable();

                if (status.HasValue)
                    query = query.Where(l => l.Status == status.Value);

                if (!string.IsNullOrWhiteSpace(term))
                {
                    var t = term.Trim();
                    query = query.Where(l => l.Title.Contains(t));
                }

                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 10;
                if (pageSize > 100) pageSize = 100;

                var total = query.Count();
                var list = query
                    .OrderByDescending(l => l.CreatedAt).ThenBy(l => l.Id)
                    .Skip((page - 1) * pageSize).Take(pageSize)
                    .ToList();

                return (true, "", list, total);
            }
            catch (Exception ex)
            {
                return (false, "Database error: " + ex.Message, new List<Listing>(), 0);
            }
        }

        public (bool Success, string Message) UpdateStatus(int id, ListingStatus status)
        {
            try
            {
                var existing = _db.Set<Listing>().Find(id);
                if (existing == null)
                    return (false, "Listing not found.");

                existing.Status = status;
                existing.UpdatedAt = DateTime.UtcNow;
                _db.SaveChanges();
                _db.ChangeTracker.Clear();
                return (true, "Listing status updated.");
            }
            catch (Exception ex)
            {
                _db.ChangeTracker.Clear();
                return (false, "Database error: " + ex.Message);
            }
        }
    }
}