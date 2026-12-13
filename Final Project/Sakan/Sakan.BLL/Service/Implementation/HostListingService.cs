using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.ListingPrice;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class HostListingService : IHostListingService
    {
        private const string ListingCurrency = "EGP";
        private const string StorageFolder = "listings";
        private const long MaxImageBytes = 5 * 1024 * 1024;
        private const int MaxImages = 20;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };

        private readonly IHostListingRepository _repo;
        private readonly ICancellationPolicyRepository _policies;
        private readonly IFileStorageService _storage;

        public HostListingService(
            IHostListingRepository repo,
            ICancellationPolicyRepository policies,
            IFileStorageService storage)
        {
            _repo = repo;
            _policies = policies;
            _storage = storage;
        }

        
        public (bool Success, string Message, HostListingFormVM? Data) GetForEdit(int rentalUnitId, string hostId)
        {
            try
            {
                var unit = _repo.GetOwnedUnit(rentalUnitId, hostId);
                if (unit == null)
                    return (false, "Unit not found.", null);

                var vm = new HostListingFormVM { ActiveTab = "Basics" };
                FillPolicies(vm);

                if (unit.Listing == null)
                {
                    vm.RentalUnitId = unit.Id;
                    vm.UnitName = unit.Name;
                    vm.PropertyTitle = unit.Property.Title;
                    vm.Status = ListingStatus.Draft.ToString();
                    vm.Title = Truncate($"{unit.Property.Title} - {unit.Name}", 200);
                    vm.Description = unit.Description;
                    if (vm.Policies.Any()) vm.CancellationPolicyId = vm.Policies[0].Id;
                    return (true, string.Empty, vm);
                }

                var listing = _repo.GetOwnedListing(unit.Listing.Id, hostId);
                if (listing == null)
                    return (false, "Listing not found.", null);

                ApplyPage(vm, listing, "Basics");
                vm.Title = listing.Title;
                vm.Description = listing.Description;
                vm.CancellationPolicyId = listing.CancellationPolicyId;
                vm.SecurityDepositAmount = listing.SecurityDepositAmount;
                vm.MinStayDays = listing.MinStayDays;
                vm.MaxStayDays = listing.MaxStayDays;
                vm.CheckInTime = listing.CheckInTime.ToString("HH:mm");
                vm.CheckOutTime = listing.CheckOutTime.ToString("HH:mm");
                vm.RequiresHostApproval = listing.RequiresHostApproval;

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public void FillOptions(HostListingFormVM model, string hostId)
        {
            FillPolicies(model);
            model.ActiveTab = "Basics";

            if (model.ListingId > 0)
            {
                var listing = _repo.GetOwnedListing(model.ListingId, hostId);
                if (listing != null)
                {
                    var keepTitle = model.Title;
                    ApplyPage(model, listing, "Basics");
                    model.Title = keepTitle;
                }
            }
            else
            {
                var unit = _repo.GetOwnedUnit(model.RentalUnitId, hostId);
                if (unit != null)
                {
                    model.UnitName = unit.Name;
                    model.PropertyTitle = unit.Property.Title;
                    model.Status = ListingStatus.Draft.ToString();
                }
            }
        }

        public (bool Success, string Message, int Data) Save(HostListingFormVM model, string hostId)
        {
            var error = ValidateBasics(model, out var checkIn, out var checkOut);
            if (error != null)
                return (false, error, 0);

            var now = DateTime.UtcNow;

            // create
            if (model.ListingId == 0)
            {
                var unit = _repo.GetOwnedUnit(model.RentalUnitId, hostId);
                if (unit == null)
                    return (false, "Unit not found.", 0);

                if (unit.Listing != null)
                    return (false, "This unit already has a listing.", 0);

                var listing = new Listing
                {
                    RentalUnitId = unit.Id,
                    CancellationPolicyId = model.CancellationPolicyId,
                    Title = model.Title.Trim(),
                    Description = model.Description.Trim(),
                    Currency = ListingCurrency,
                    SecurityDepositAmount = model.SecurityDepositAmount,
                    MinStayDays = model.MinStayDays,
                    MaxStayDays = model.MaxStayDays,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    RequiresHostApproval = model.RequiresHostApproval,
                    Status = ListingStatus.Draft,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                var created = _repo.CreateListing(listing);
                if (created.HasError)
                    return (false, created.Error ?? "Could not save the listing.", 0);

                return (true, "Listing saved as draft. Now add its prices.", listing.Id);
            }

            // update
            var existing = _repo.GetOwnedListing(model.ListingId, hostId);
            if (existing == null)
                return (false, "Listing not found.", 0);

            existing.CancellationPolicyId = model.CancellationPolicyId;
            existing.Title = model.Title.Trim();
            existing.Description = model.Description.Trim();
            existing.SecurityDepositAmount = model.SecurityDepositAmount;
            existing.MinStayDays = model.MinStayDays;
            existing.MaxStayDays = model.MaxStayDays;
            existing.CheckInTime = checkIn;
            existing.CheckOutTime = checkOut;
            existing.RequiresHostApproval = model.RequiresHostApproval;
            existing.UpdatedAt = now;

            var saved = _repo.Save();
            if (saved.HasError)
                return (false, saved.Error ?? "Could not save the listing.", 0);

            return (true, "Listing updated. Bookings already made keep their old terms.", existing.Id);
        }

        // PRICING
        public (bool Success, string Message, HostListingPricesVM? Data) GetPrices(int listingId, string hostId)
        {
            try
            {
                var listing = _repo.GetOwnedListing(listingId, hostId);
                if (listing == null)
                    return (false, "Listing not found.", null);

                var vm = new HostListingPricesVM
                {
                    Periods = Enum.GetNames<PricingPeriod>().ToList(),
                    Items = listing.Prices
                        .OrderBy(p => (int)p.PricingPeriod)
                        .Select(p => new PriceRowVM
                        {
                            Id = p.Id,
                            Period = p.PricingPeriod.ToString(),
                            Amount = p.Price
                        })
                        .ToList()
                };

                ApplyPage(vm, listing, "Pricing");
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message) SavePrice(int listingId, string period, decimal price, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            if (!Enum.TryParse<PricingPeriod>(period, true, out var parsed) || !Enum.IsDefined(parsed))
                return (false, "Choose a valid pricing period.");

            if (price <= 0)
                return (false, "Enter a price greater than zero.");

            var existing = listing.Prices.FirstOrDefault(p => p.PricingPeriod == parsed);
            if (existing != null)
                existing.Price = price;
            else
                listing.Prices.Add(new ListingPrice { PricingPeriod = parsed, Price = price });

            listing.UpdatedAt = DateTime.UtcNow;

            var saved = _repo.Save();
            if (saved.HasError)
                return (false, saved.Error ?? "Could not save the price.");

            return (true, existing != null ? "Price updated." : "Price added.");
        }

        public (bool Success, string Message) DeletePrice(int listingId, int priceId, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            var price = listing.Prices.FirstOrDefault(p => p.Id == priceId);
            if (price == null)
                return (false, "Price not found.");

            if (listing.Status == ListingStatus.Published && listing.Prices.Count <= 1)
                return (false, "A published listing needs at least one price. Unpublish it first.");

            var removed = _repo.RemovePrice(price);
            if (removed.HasError)
                return (false, removed.Error ?? "Could not delete the price.");

            return (true, "Price deleted.");
        }

        
        public (bool Success, string Message, HostListingImagesVM? Data) GetImages(int listingId, string hostId)
        {
            try
            {
                var listing = _repo.GetOwnedListing(listingId, hostId);
                if (listing == null)
                    return (false, "Listing not found.", null);

                var vm = new HostListingImagesVM
                {
                    Items = listing.Images
                        .OrderByDescending(i => i.IsPrimary)
                        .ThenBy(i => i.DisplayOrder)
                        .Select(i => new ImageRowVM
                        {
                            Id = i.Id,
                            DisplayOrder = i.DisplayOrder,
                            IsPrimary = i.IsPrimary
                        })
                        .ToList()
                };

                ApplyPage(vm, listing, "Photos");
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message) AddImages(int listingId, List<UploadFileVM> files, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            if (files == null || files.Count == 0)
                return (false, "Choose at least one photo.");

            if (listing.Images.Count + files.Count > MaxImages)
                return (false, $"A listing can have up to {MaxImages} photos.");

            var hasPrimary = listing.Images.Any(i => i.IsPrimary);
            var nextOrder = listing.Images.Any() ? listing.Images.Max(i => i.DisplayOrder) + 1 : 1;
            var added = 0;
            var problems = new List<string>();

            foreach (var file in files)
            {
                var name = Path.GetFileName(file.FileName);
                var extension = Path.GetExtension(name).ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    problems.Add($"{name}: only JPG and PNG are allowed.");
                    continue;
                }

                if (file.Length <= 0 || file.Length > MaxImageBytes)
                {
                    problems.Add($"{name}: the file must be 5 MB or smaller.");
                    continue;
                }

                if (!LooksLikeImage(file.Content, extension))
                {
                    problems.Add($"{name}: the file is not valid image.");
                    continue;
                }

                var saved = _storage.Save(file.Content, name, StorageFolder);
                if (!saved.Success)
                {
                    problems.Add($"{name}: {saved.Message}");
                    continue;
                }

                var image = new ListingImage
                {
                    ListingId = listing.Id,
                    StorageKey = saved.StorageKey,
                    DisplayOrder = nextOrder++,
                    IsPrimary = !hasPrimary
                };

                var result = _repo.AddImage(image);
                if (result.HasError)
                {
                    _storage.Delete(saved.StorageKey);
                    problems.Add($"{name}: {result.Error}");
                    continue;
                }

                hasPrimary = true;
                added++;
            }

            if (added == 0)
                return (false, string.Join(" ", problems));

            var message = $"{added} photo(s) uploaded.";
            if (problems.Any()) message += " " + string.Join(" ", problems);
            return (true, message);
        }

        public (bool Success, string Message) SetPrimary(int listingId, int imageId, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            if (!listing.Images.Any(i => i.Id == imageId))
                return (false, "Photo not found.");

            var result = _repo.SetPrimaryImage(listingId, imageId);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the main photo.");

            return (true, "Main photo changed.");
        }

        public (bool Success, string Message) MoveImage(int listingId, int imageId, bool up, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            var ordered = listing.Images.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id).ToList();
            var index = ordered.FindIndex(i => i.Id == imageId);
            if (index < 0)
                return (false, "Photo not found.");

            var swapWith = up ? index - 1 : index + 1;
            if (swapWith < 0 || swapWith >= ordered.Count)
                return (true, string.Empty); 

            (ordered[index].DisplayOrder, ordered[swapWith].DisplayOrder) =
                (ordered[swapWith].DisplayOrder, ordered[index].DisplayOrder);

            var saved = _repo.Save();
            if (saved.HasError)
                return (false, saved.Error ?? "Could not change the order.");

            return (true, "Order changed.");
        }

        public (bool Success, string Message) DeleteImage(int listingId, int imageId, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            var image = listing.Images.FirstOrDefault(i => i.Id == imageId);
            if (image == null)
                return (false, "Photo not found.");

            if (listing.Status == ListingStatus.Published && listing.Images.Count <= 1)
                return (false, "A published listing needs a photo. Unpublish it first.");

            var wasPrimary = image.IsPrimary;
            var storageKey = image.StorageKey;

            var removed = _repo.RemoveImage(image);
            if (removed.HasError)
                return (false, removed.Error ?? "Could not delete the photo.");

            
            if (wasPrimary)
            {
                var next = listing.Images
                    .Where(i => i.Id != imageId)
                    .OrderBy(i => i.DisplayOrder)
                    .FirstOrDefault();
                if (next != null)
                    _repo.SetPrimaryImage(listing.Id, next.Id);
            }

            
            if (!storageKey.StartsWith("seed/", StringComparison.OrdinalIgnoreCase))
                _storage.Delete(storageKey);

            return (true, "Photo deleted.");
        }

        
        public (bool Success, string Message, HostListingReviewVM? Data) GetReview(int listingId, string hostId)
        {
            try
            {
                var listing = _repo.GetOwnedListing(listingId, hostId);
                if (listing == null)
                    return (false, "Listing not found.", null);

                var vm = new HostListingReviewVM { CanUnpublish = listing.Status == ListingStatus.Published };
                ApplyPage(vm, listing, "Review");
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message) Publish(int listingId, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            if (listing.Status == ListingStatus.Suspended)
                return (false, "This listing was suspended by the administration.");

            if (listing.Status == ListingStatus.Published)
                return (false, "This listing is already published.");

            if (!BuildChecklist(listing).CanPublish)
                return (false, "Finish every item of the checklist first.");

            var now = DateTime.UtcNow;
            listing.Status = ListingStatus.Published;
            listing.PublishedAt = now;
            listing.UpdatedAt = now;

            var saved = _repo.Save();
            if (saved.HasError)
                return (false, saved.Error ?? "Could not publish the listing.");

            return (true, "Your listing is now published.");
        }

        public (bool Success, string Message) Unpublish(int listingId, string hostId)
        {
            var listing = _repo.GetOwnedListing(listingId, hostId);
            if (listing == null)
                return (false, "Listing not found.");

            if (listing.Status != ListingStatus.Published)
                return (false, "Only a published listing can be unpublished.");

            listing.Status = ListingStatus.Unpublished;
            listing.UpdatedAt = DateTime.UtcNow;

            var saved = _repo.Save();
            if (saved.HasError)
                return (false, saved.Error ?? "Could not unpublish the listing.");

            return (true, "Your listing is hidden from search. Existing bookings are not affected.");
        }

        
        private static void ApplyPage(HostListingPageVM page, Listing listing, string tab)
        {
            page.ListingId = listing.Id;
            page.RentalUnitId = listing.RentalUnitId;
            page.UnitName = listing.RentalUnit.Name;
            page.PropertyTitle = listing.RentalUnit.Property.Title;
            page.Status = listing.Status.ToString();
            page.ActiveTab = tab;
            page.Checklist = BuildChecklist(listing);
        }

        private static ListingChecklistVM BuildChecklist(Listing l)
        {
            var stayOk = (!l.MinStayDays.HasValue || l.MinStayDays.Value >= 1)
                && (!l.MaxStayDays.HasValue || l.MaxStayDays.Value >= 1)
                && (!l.MinStayDays.HasValue || !l.MaxStayDays.HasValue || l.MaxStayDays.Value >= l.MinStayDays.Value);

            var items = new List<ChecklistItemVM>
            {
                new() { Text = "The unit and the property are active", Done = l.RentalUnit.IsActive && l.RentalUnit.Property.IsActive },
                new() { Text = "At least one price", Done = l.Prices.Any() },
                new() { Text = "A main photo", Done = l.Images.Any(i => i.IsPrimary) },
                new() { Text = "Valid minimum and maximum stay", Done = stayOk },
                new() { Text = "An active cancellation policy", Done = l.CancellationPolicy.IsActive }
            };

            var suspended = l.Status == ListingStatus.Suspended;
            return new ListingChecklistVM
            {
                Items = items,
                IsSuspended = suspended,
                CanPublish = !suspended && items.All(i => i.Done)
            };
        }

        private string? ValidateBasics(HostListingFormVM m, out TimeOnly checkIn, out TimeOnly checkOut)
        {
            checkIn = default;
            checkOut = default;

            if (!TimeOnly.TryParseExact(m.CheckInTime, "HH:mm", out checkIn))
                return "Enter a valid check-in time.";

            if (!TimeOnly.TryParseExact(m.CheckOutTime, "HH:mm", out checkOut))
                return "Enter a valid check-out time.";

            if (m.MinStayDays.HasValue && m.MaxStayDays.HasValue && m.MaxStayDays.Value < m.MinStayDays.Value)
                return "The maximum stay cannot be shorter than the minimum stay.";

            var policy = _policies.GetByIdWithRules(m.CancellationPolicyId);
            if (policy == null || !policy.IsActive)
                return "Choose an active cancellation policy.";

            return null;
        }

        private void FillPolicies(HostListingFormVM model)
        {
            model.Policies = _policies.GetPaged(true, 1, 100).Items
                .Select(p => new PolicyOptionVM { Id = p.Id, Name = p.Name, Description = p.Description })
                .ToList();
        }

        private static bool LooksLikeImage(Stream stream, string extension)
        {
            var header = new byte[8];
            var read = stream.Read(header, 0, header.Length);
            stream.Position = 0;
            if (read < 4) return false;

            var isJpg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

            return extension == ".png" ? isPng : isJpg;
        }

        private static string Truncate(string value, int max)
        {
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
