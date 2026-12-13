using Sakan.BLL.Helper;
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Listing;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    internal class HostHostingService : IHostHostingService
    {
        private readonly IHostHostingRepository _repo;
        private readonly IFileStorageService _files;

        public HostHostingService(IHostHostingRepository repo, IFileStorageService files)
        {
            _repo = repo;
            _files = files;
        }

        public (bool Success, string Message, List<HostPropertyVM> Data) GetProperties(string hostId)
        {
            var items = _repo.GetProperties(hostId).Select(p => new HostPropertyVM
            {
                Id = p.Id, Title = p.Title, Description = p.Description,
                PropertyType = p.PropertyType, RentalMode = p.RentalMode, GenderPreference = p.GenderPreference,
                IsActive = p.IsActive, Governorate = p.PropertyAddress?.Governorate ?? "",
                City = p.PropertyAddress?.City ?? "", District = p.PropertyAddress?.District,
                Street = p.PropertyAddress?.Street, BuildingNumber = p.PropertyAddress?.BuildingNumber,
                ApartmentNumber = p.PropertyAddress?.ApartmentNumber,
                Latitude = p.PropertyAddress?.Latitude ?? 0, Longitude = p.PropertyAddress?.Longitude ?? 0,
                UnitsCount = p.RentalUnits.Count
            }).ToList();
            return (true, "", items);
        }

        public (bool Success, string Message, HostPropertyVM? Data) GetProperty(string hostId, int propertyId)
        {
            var p = _repo.GetProperty(hostId, propertyId);
            if (p == null) return (false, "Property not found.", null);
            return (true, "", new HostPropertyVM
            {
                Id = p.Id, Title = p.Title, Description = p.Description, PropertyType = p.PropertyType,
                RentalMode = p.RentalMode, GenderPreference = p.GenderPreference, IsActive = p.IsActive,
                Country = p.PropertyAddress?.Country ?? "Egypt", Governorate = p.PropertyAddress?.Governorate ?? "",
                City = p.PropertyAddress?.City ?? "", District = p.PropertyAddress?.District,
                Street = p.PropertyAddress?.Street, BuildingNumber = p.PropertyAddress?.BuildingNumber,
                ApartmentNumber = p.PropertyAddress?.ApartmentNumber,
                Latitude = p.PropertyAddress?.Latitude ?? 0, Longitude = p.PropertyAddress?.Longitude ?? 0,
                UnitsCount = p.RentalUnits.Count
            });
        }

        public (bool Success, string Message) SaveProperty(string hostId, HostPropertyVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Title) || string.IsNullOrWhiteSpace(vm.Governorate) || string.IsNullOrWhiteSpace(vm.City))
                return (false, "Title, governorate and city are required.");
            if (vm.PropertyType == PropertyType.Hotel && vm.RentalMode != RentalMode.SeparateRooms)
                return (false, "A hotel must use SeparateRooms.");

            var property = new Property
            {
                Id = vm.Id,
                HostId = hostId,
                Title = vm.Title.Trim(),
                Description = vm.Description.Trim(),
                PropertyType = vm.PropertyType,
                RentalMode = vm.RentalMode,
                GenderPreference = vm.GenderPreference,
                IsActive = vm.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                PropertyAddress = new PropertyAddress
                {
                    Country = "Egypt", Governorate = vm.Governorate.Trim(), City = vm.City.Trim(),
                    District = vm.District?.Trim(), Street = vm.Street?.Trim(),
                    BuildingNumber = vm.BuildingNumber?.Trim(), ApartmentNumber = vm.ApartmentNumber?.Trim(),
                    Latitude = vm.Latitude, Longitude = vm.Longitude
                }
            };

            return vm.Id > 0 ? _repo.UpdateProperty(property) : _repo.AddProperty(property);
        }

        public (bool Success, string Message) DeactivateProperty(string hostId, int propertyId)
            => _repo.DeactivateProperty(hostId, propertyId);

        public (bool Success, string Message, List<HostUnitVM> Data) GetUnits(string hostId, int propertyId)
        {
            var p = _repo.GetProperty(hostId, propertyId);
            if (p == null) return (false, "Property not found.", new List<HostUnitVM>());
            var units = p.RentalUnits.Select(u => new HostUnitVM
            {
                Id = u.Id, PropertyId = u.PropertyId, Name = u.Name, UnitType = u.UnitType,
                Description = u.Description, MaxGuests = u.MaxGuests, Bedrooms = u.Bedrooms,
                Bathrooms = u.Bathrooms, AreaSqm = u.AreaSqm, FurnishingStatus = u.FurnishingStatus,
                IsActive = u.IsActive
            }).ToList();
            return (true, "", units);
        }

        public (bool Success, string Message, HostUnitVM? Data) GetUnit(string hostId, int unitId)
        {
            var u = _repo.GetUnit(hostId, unitId);
            if (u == null) return (false, "Unit not found.", null);
            return (true, "", new HostUnitVM
            {
                Id = u.Id, PropertyId = u.PropertyId, Name = u.Name, UnitType = u.UnitType,
                Description = u.Description, MaxGuests = u.MaxGuests, Bedrooms = u.Bedrooms,
                Bathrooms = u.Bathrooms, AreaSqm = u.AreaSqm, FurnishingStatus = u.FurnishingStatus,
                IsActive = u.IsActive
            });
        }

        public (bool Success, string Message) SaveUnit(string hostId, HostUnitVM vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Name)) return (false, "Unit name is required.");
            if (vm.MaxGuests < 1) return (false, "Max guests must be at least 1.");

            var property = _repo.GetProperty(hostId, vm.PropertyId);
            if (property == null) return (false, "Property not found.");

            if (property.PropertyType == PropertyType.Hotel && vm.UnitType == Sakan.DAL.Enums.RentalUnit.UnitType.EntireProperty)
                return (false, "Hotel units must be private or hotel rooms.");

            var unit = new RentalUnit
            {
                Id = vm.Id, PropertyId = vm.PropertyId, Name = vm.Name.Trim(), UnitType = vm.UnitType,
                Description = vm.Description.Trim(), MaxGuests = vm.MaxGuests, Bedrooms = vm.Bedrooms,
                Bathrooms = vm.Bathrooms, AreaSqm = vm.AreaSqm, FurnishingStatus = vm.FurnishingStatus,
                IsActive = vm.IsActive,
                Property = property
            };

            return vm.Id > 0 ? _repo.UpdateUnit(unit) : _repo.AddUnit(unit);
        }

        public (bool Success, string Message) DeactivateUnit(string hostId, int unitId)
            => _repo.DeactivateUnit(hostId, unitId);

        public (bool Success, string Message, HostListingVM? Data) GetListing(string hostId, int listingId)
        {
            var l = _repo.GetListing(hostId, listingId);
            if (l == null) return (false, "Listing not found.", null);
            var vm = new HostListingVM
            {
                Id = l.Id, RentalUnitId = l.RentalUnitId, PropertyTitle = l.RentalUnit.Property.Title,
                UnitName = l.RentalUnit.Name, Title = l.Title, Description = l.Description,
                SecurityDepositAmount = l.SecurityDepositAmount, MinStayDays = l.MinStayDays,
                MaxStayDays = l.MaxStayDays, RequiresHostApproval = l.RequiresHostApproval,
                Status = l.Status.ToString(), HasPrimaryImage = l.Images.Any(i => i.IsPrimary),
                PropertyActive = l.RentalUnit.Property.IsActive, UnitActive = l.RentalUnit.IsActive,
                HasCancellationPolicy = l.CancellationPolicy != null && l.CancellationPolicy.IsActive,
                Prices = l.Prices.Select(p => new HostListingPriceVM { Id = p.Id, Period = p.PricingPeriod, Price = p.Price }).ToList(),
                Images = l.Images.Select(i => new HostListingImageVM { Id = i.Id, StorageKey = i.StorageKey, DisplayOrder = i.DisplayOrder, IsPrimary = i.IsPrimary }).ToList()
            };
            return (true, "", vm);
        }

        public (bool Success, string Message, int? ListingId) GetListingIdByUnit(string hostId, int unitId)
        {
            var listing = _repo.GetListingByUnit(hostId, unitId);
            return listing == null
                ? (false, "Listing not found.", (int?)null)
                : (true, "", (int?)listing.Id);
        }

        public (bool Success, string Message) SaveListing(string hostId, HostListingVM vm)
        {
            var listing = _repo.GetListing(hostId, vm.Id);
            if (listing == null) return (false, "Listing not found.");
            if (string.IsNullOrWhiteSpace(vm.Title)) return (false, "Title is required.");
            if (vm.MinStayDays.HasValue && vm.MinStayDays < 1) return (false, "Minimum stay must be at least 1.");
            if (vm.MinStayDays.HasValue && vm.MaxStayDays.HasValue && vm.MaxStayDays < vm.MinStayDays)
                return (false, "Maximum stay must be at least the minimum stay.");

            listing.Title = vm.Title.Trim(); listing.Description = vm.Description.Trim();
            listing.SecurityDepositAmount = vm.SecurityDepositAmount; listing.MinStayDays = vm.MinStayDays;
            listing.MaxStayDays = vm.MaxStayDays; listing.RequiresHostApproval = vm.RequiresHostApproval;
            return _repo.UpdateListing(listing);
        }

        public (bool Success, string Message) SavePrice(string hostId, int listingId, HostListingPriceVM vm)
        {
            if (_repo.GetListing(hostId, listingId) == null)
                return (false, "Listing not found.");
            if (vm.Price <= 0)
                return (false, "Price must be greater than zero.");
            return _repo.AddPrice(new ListingPrice { ListingId = listingId, PricingPeriod = vm.Period, Price = vm.Price });
        }

        public (bool Success, string Message) SetPrimaryImage(string hostId, int listingId, int imageId)
            => _repo.SetPrimaryImage(hostId, listingId, imageId);

        public (bool Success, string Message) DeleteImage(string hostId, int listingId, int imageId)
        {
            var listing = _repo.GetListing(hostId, listingId);
            var image = listing?.Images.FirstOrDefault(i => i.Id == imageId);
            if (listing == null || image == null) return (false, "Image not found.");
            var deleted = _repo.DeleteImage(hostId, listingId, imageId);
            if (deleted.Success) _files.Delete(image.StorageKey);
            return deleted;
        }

        public (bool Success, string Message) Publish(string hostId, int listingId)
            => _repo.SetListingStatus(hostId, listingId, ListingStatus.Published);

        public (bool Success, string Message) Unpublish(string hostId, int listingId)
            => _repo.SetListingStatus(hostId, listingId, ListingStatus.Unpublished);

        public (bool Success, string Message) AddImage(string hostId, int listingId, Stream content, string fileName, long length)
        {
            var problem = UploadRules.CheckImage(fileName, length);
            if (problem != null) return (false, problem);
            var listing = _repo.GetListing(hostId, listingId);
            if (listing == null) return (false, "Listing not found.");

            var saved = _files.Save(content, fileName, "listings");
            if (!saved.Success) return (false, saved.Message);
            var result = _repo.AddImage(new ListingImage
            {
                ListingId = listingId,
                StorageKey = saved.StorageKey,
                DisplayOrder = listing.Images.Any() ? listing.Images.Max(i => i.DisplayOrder) + 1 : 1,
                IsPrimary = !listing.Images.Any()
            });
            if (!result.Success) _files.Delete(saved.StorageKey);
            return result;
        }
    }
}
