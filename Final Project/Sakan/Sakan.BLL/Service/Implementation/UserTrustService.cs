using Microsoft.EntityFrameworkCore;
using Sakan.BLL.ModelVM.Trust;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Booking;
using Sakan.DAL.Enums.Dispute;

namespace Sakan.BLL.Service.Implementation
{
    internal class UserTrustService : IUserTrustService
    {
        private readonly ApplicationDbContext _db;
        private readonly IFileStorageService _files;
        public UserTrustService(ApplicationDbContext db, IFileStorageService files)
        {
            _db = db; _files = files;
        }

        public (bool Success, string Message, List<UserDisputeVM> Data) GetMine(string userId)
        {
            var disputes = _db.Disputes.AsNoTracking()
                .Include(d => d.Evidences)
                .Include(d => d.Booking).ThenInclude(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .Where(d => d.ReportedById == userId
                    || d.Booking.GuestId == userId
                    || d.Booking.Listing.RentalUnit.Property.HostId == userId)
                .OrderByDescending(d => d.CreatedAt)
                .Select(d => ToVM(d)).ToList();
            return (true, "", disputes);
        }

        public (bool Success, string Message, UserDisputeVM? Data) GetDetails(string userId, int disputeId)
        {
            var dispute = _db.Disputes.AsNoTracking()
                .Include(d => d.Evidences)
                .Include(d => d.Booking).ThenInclude(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(d => d.Id == disputeId
                    && (d.ReportedById == userId
                        || d.Booking.GuestId == userId
                        || d.Booking.Listing.RentalUnit.Property.HostId == userId));
            return dispute == null
                ? (false, "Dispute not found.", null)
                : (true, "", ToVM(dispute));
        }

        public (bool Success, string Message) CreateIssue(string userId, NewIssueVM vm)
        {
            var now = DateTime.UtcNow;
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit)
                .FirstOrDefault(b => b.Id == vm.BookingId && b.GuestId == userId);
            if (booking == null) return (false, "Booking not found.");
            if (booking.Status != BookingStatus.CheckedIn && booking.Status != BookingStatus.Completed)
                return (false, "A check-in issue requires a CheckedIn or Completed booking.");
            var issueWindowEndsAt = booking.IssueWindowEndsAt ?? booking.CheckIn.AddHours(24);
            if (now > issueWindowEndsAt)
                return (false, "The 24-hour issue window has ended.");
            if (vm.Category is DisputeCategory.Damage)
                return (false, "Select a valid check-in issue category.");

            if (_db.Disputes.Any(d => d.BookingId == vm.BookingId
                && d.DisputeType == DisputeType.CheckInIssue))
                return (false, "A check-in issue has already been reported for this booking.");

            var dispute = new Dispute
            {
                BookingId = vm.BookingId,
                DisputeType = DisputeType.CheckInIssue,
                ReportedById = userId,
                Category = vm.Category,
                Description = vm.Description.Trim(),
                Status = DisputeStatus.Open,
                CreatedAt = now,
                ReviewDueAt = now.AddHours(24)
            };
            _db.Disputes.Add(dispute);
            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                _db.Entry(dispute).State = EntityState.Detached;
                if (_db.Disputes.Any(d => d.BookingId == vm.BookingId
                    && d.DisputeType == DisputeType.CheckInIssue))
                    return (false, "A check-in issue has already been reported for this booking.");

                throw;
            }

            return (true, "Check-in issue reported.");
        }

        public (bool Success, string Message) CreateDamageClaim(string userId, NewDamageClaimVM vm)
        {
            var now = DateTime.UtcNow;
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .Include(b => b.SecurityDeposit)
                .FirstOrDefault(b => b.Id == vm.BookingId && b.Listing.RentalUnit.Property.HostId == userId);
            if (booking == null) return (false, "Booking not found.");
            if (booking.Status != BookingStatus.Completed)
                return (false, "A damage claim requires a Completed booking.");
            var damageWindowEndsAt = booking.DamageWindowEndsAt ?? booking.CheckOut.AddHours(48);
            if (now > damageWindowEndsAt)
                return (false, "The 48-hour damage claim window has ended.");
            if (_db.Disputes.Any(d => d.BookingId == vm.BookingId && d.DisputeType == DisputeType.DamageClaim))
                return (false, "A damage claim already exists for this booking.");

            var deposit = booking.SecurityDeposit?.Amount ?? booking.SecurityDepositAmount;
            if (vm.ClaimedAmount <= 0 || vm.ClaimedAmount > deposit)
                return (false, "Claimed amount must be within the security deposit.");

            var dispute = new Dispute
            {
                BookingId = vm.BookingId,
                DisputeType = DisputeType.DamageClaim,
                ReportedById = userId,
                Category = DisputeCategory.Damage,
                Description = vm.Description.Trim(),
                ClaimedAmount = vm.ClaimedAmount,
                Status = DisputeStatus.Open,
                CreatedAt = now,
                ReviewDueAt = now.AddHours(48)
            };
            _db.Disputes.Add(dispute);
            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                _db.Entry(dispute).State = EntityState.Detached;
                if (_db.Disputes.Any(d => d.BookingId == vm.BookingId
                    && d.DisputeType == DisputeType.DamageClaim))
                    return (false, "A damage claim already exists for this booking.");

                throw;
            }

            return (true, "Damage claim submitted.");
        }

        public (bool Success, string Message) Respond(string userId, int disputeId, string response)
        {
            var dispute = _db.Disputes.FirstOrDefault(d => d.Id == disputeId);
            if (dispute == null) return (false, "Dispute not found.");

            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == dispute.BookingId);
            if (booking == null || (booking.GuestId != userId && booking.Listing.RentalUnit.Property.HostId != userId))
                return (false, "You are not a party to this dispute.");
            if (dispute.Status == DisputeStatus.Resolved || dispute.Status == DisputeStatus.Rejected)
                return (false, "This dispute is already closed.");
            if (string.IsNullOrWhiteSpace(response)) return (false, "Response is required.");

            dispute.CounterpartyResponse = response.Trim();
            dispute.RespondedAt = DateTime.UtcNow;
            dispute.Status = DisputeStatus.UnderReview;
            _db.SaveChanges();
            return (true, "Response added.");
        }

        public (bool Success, string Message) AddEvidence(string userId, int disputeId, Stream content, string fileName, long length)
        {
            var dispute = _db.Disputes.FirstOrDefault(d => d.Id == disputeId);
            if (dispute == null) return (false, "Dispute not found.");
            var booking = _db.Bookings.Include(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(b => b.Id == dispute.BookingId);
            if (booking == null || (booking.GuestId != userId && booking.Listing.RentalUnit.Property.HostId != userId))
                return (false, "You are not a party to this dispute.");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".mp4", ".pdf" }.Contains(extension))
                return (false, "Only JPG, PNG, MP4 and PDF evidence is allowed.");
            if (length <= 0 || length > 20 * 1024 * 1024)
                return (false, "Evidence must be between 1 byte and 20 MB.");

            var saved = _files.Save(content, fileName, "evidence");
            if (!saved.Success) return (false, saved.Message);

            _db.DisputeEvidences.Add(new DisputeEvidence
            {
                DisputeId = disputeId,
                UploadedById = userId,
                StorageKey = saved.StorageKey,
                FileName = fileName,
                ContentType = extension == ".png" ? "image/png" : extension == ".jpg" || extension == ".jpeg" ? "image/jpeg" : extension == ".pdf" ? "application/pdf" : "video/mp4",
                FileSizeBytes = length,
                UploadedAt = DateTime.UtcNow
            });
            _db.SaveChanges();
            return (true, "Evidence added.");
        }

        public (bool Success, string Message, Stream? Data, string ContentType, string FileName) OpenEvidence(string userId, int evidenceId)
        {
            var evidence = _db.DisputeEvidences.Include(e => e.Dispute).ThenInclude(d => d.Booking)
                .ThenInclude(b => b.Listing).ThenInclude(l => l.RentalUnit).ThenInclude(u => u.Property)
                .FirstOrDefault(e => e.Id == evidenceId);
            if (evidence == null) return (false, "Evidence not found.", null, "", "");

            var booking = evidence.Dispute.Booking;
            if (booking.GuestId != userId && booking.Listing.RentalUnit.Property.HostId != userId)
                return (false, "You are not a party to this dispute.", null, "", "");

            var opened = _files.Open(evidence.StorageKey);
            return opened.Success && opened.Data != null
                ? (true, "", opened.Data, evidence.ContentType, evidence.FileName)
                : (false, opened.Message, null, "", "");
        }

        private static UserDisputeVM ToVM(Dispute d) => new()
        {
            Id = d.Id, BookingId = d.BookingId, Type = d.DisputeType, Category = d.Category,
            Status = d.Status, Description = d.Description, ClaimedAmount = d.ClaimedAmount,
            CreatedAt = d.CreatedAt,
            Evidences = d.Evidences.Select(e => new UserEvidenceVM
            {
                Id = e.Id, FileName = e.FileName, ContentType = e.ContentType
            }).ToList()
        };
    }
}
