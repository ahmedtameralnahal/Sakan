
using Sakan.BLL.ModelVM;
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class HostPropertyService : IHostPropertyService
    {
        private const int PageSize = 10;
        private readonly IHostPropertyRepository _repo;
        private readonly IAmenityRepository _amenities;

        public HostPropertyService(IHostPropertyRepository repo, IAmenityRepository amenities)
        {
            _repo = repo;
            _amenities = amenities;
        }

        
        public (bool Success, string Message, HostPropertyListVM? Data) GetList(string hostId, int page)
        {
            try
            {
                if (page < 1) page = 1;

                var (items, total) = _repo.GetPagedByHost(hostId, page, PageSize);

                var vm = new HostPropertyListVM
                {
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Items = items.Select(p => new HostPropertyListItemVM
                    {
                        Id = p.Id,
                        Title = p.Title,
                        PropertyType = p.PropertyType.ToString(),
                        RentalMode = p.RentalMode.ToString(),
                        GenderPreference = p.GenderPreference?.ToString(),
                        City = p.PropertyAddress?.City,
                        Governorate = p.PropertyAddress?.Governorate,
                        UnitsCount = p.RentalUnits.Count,
                        IsActive = p.IsActive
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, HostPropertyDetailsVM? Data) GetDetails(int id, string hostId)
        {
            try
            {
                var p = _repo.GetOwnedDetails(id, hostId);
                if (p == null)
                    return (false, "Property not found.", null);

                var vm = new HostPropertyDetailsVM
                {
                    Id = p.Id,
                    Title = p.Title,
                    Description = p.Description,
                    PropertyType = p.PropertyType.ToString(),
                    RentalMode = p.RentalMode.ToString(),
                    GenderPreference = p.GenderPreference?.ToString(),
                    IsActive = p.IsActive,
                    HasActiveBookings = _repo.HasActiveBookings(p.Id),
                    CanAddUnit = p.RentalMode == RentalMode.SeparateRooms || !p.RentalUnits.Any(),

                    // the host sees the exact address of his own property
                    Address = p.PropertyAddress == null ? null : new ExactAddressVM
                    {
                        PropertyId = p.Id,
                        Country = p.PropertyAddress.Country,
                        City = p.PropertyAddress.City,
                        Governorate = p.PropertyAddress.Governorate,
                        District = p.PropertyAddress.District,
                        Street = p.PropertyAddress.Street,
                        BuildingNumber = p.PropertyAddress.BuildingNumber,
                        PostalCode = p.PropertyAddress.PostalCode,
                        ApartmentNumber = p.PropertyAddress.ApartmentNumber,
                        FloorNumber = p.PropertyAddress.FloorNumber,
                        Latitude = p.PropertyAddress.Latitude,
                        Longitude = p.PropertyAddress.Longitude,
                        AdditionalDetails = p.PropertyAddress.AdditionalDetails
                    },

                    Units = p.RentalUnits.Select(u => new HostUnitRowVM
                    {
                        Id = u.Id,
                        Name = u.Name,
                        UnitType = u.UnitType.ToString(),
                        MaxGuests = u.MaxGuests,
                        Bedrooms = u.Bedrooms,
                        Bathrooms = u.Bathrooms,
                        FurnishingStatus = u.FurnishingStatus.ToString(),
                        IsActive = u.IsActive,
                        Amenities = u.UnitAmenities.Select(ua => ua.Amenity.Name).ToList()
                    }).ToList(),

                    SharedSpaces = p.SharedSpaces.Select(s => new HostSpaceVM
                    {
                        Name = s.Name,
                        SpaceType = s.SpaceType.ToString(),
                        Description = s.Description
                    }).ToList(),

                    Amenities = p.PropertyAmenities.Select(pa => new AmenityChoiceVM
                    {
                        Id = pa.Amenity.Id,
                        Name = pa.Amenity.Name,
                        Category = pa.Amenity.Category,
                        Icon = pa.Amenity.Icon
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, HostPropertyFormVM? Data) GetForCreate()
        {
            try
            {
                var vm = new HostPropertyFormVM();
                FillLists(vm);
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, HostPropertyFormVM? Data) GetForEdit(int id, string hostId)
        {
            try
            {
                var p = _repo.GetOwned(id, hostId);
                if (p == null)
                    return (false, "Property not found.", null);

                var a = p.PropertyAddress;

                var vm = new HostPropertyFormVM
                {
                    Id = p.Id,
                    Title = p.Title,
                    Description = p.Description,
                    PropertyType = p.PropertyType.ToString(),
                    RentalMode = p.RentalMode.ToString(),
                    GenderPreference = p.GenderPreference?.ToString(),
                    Country = a?.Country ?? "Egypt",
                    Governorate = a?.Governorate,
                    City = a?.City ?? string.Empty,
                    District = a?.District,
                    Street = a?.Street,
                    BuildingNumber = a?.BuildingNumber,
                    PostalCode = a?.PostalCode,
                    ApartmentNumber = a?.ApartmentNumber,
                    FloorNumber = a?.FloorNumber,
                    Latitude = a?.Latitude ?? 0m,
                    Longitude = a?.Longitude ?? 0m,
                    AdditionalDetails = a?.AdditionalDetails,
                    AmenityIds = p.PropertyAmenities.Select(pa => pa.AmenityId).ToList(),
                    CanChangeRentalMode = !p.RentalUnits.Any(),
                    CanChangeGender = !_repo.HasActiveBookings(p.Id)
                };

                FillLists(vm);
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public void FillOptions(HostPropertyFormVM model, string hostId)
        {
            FillLists(model);

            if (model.Id > 0)
            {
                var p = _repo.GetOwned(model.Id, hostId);
                if (p != null)
                {
                    model.CanChangeRentalMode = !p.RentalUnits.Any();
                    model.CanChangeGender = !_repo.HasActiveBookings(p.Id);
                }
            }
        }

        
        public (bool Success, string Message, int Data) Create(HostPropertyFormVM model, string hostId)
        {
            var error = Validate(model, out var type, out var mode, out var gender);
            if (error != null)
                return (false, error, 0);

            var now = DateTime.UtcNow;

            var property = new Property
            {
                HostId = hostId,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                PropertyType = type,
                RentalMode = mode,
                GenderPreference = gender,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now,
                PropertyAddress = new PropertyAddress(),
                PropertyAmenities = ValidAmenityIds(model.AmenityIds)
                    .Select(id => new PropertyAmenity { AmenityId = id })
                    .ToList()
            };

            ApplyAddress(property.PropertyAddress, model);

            var result = _repo.CreateProperty(property);
            if (result.HasError)
                return (false, result.Error ?? "Could not save the property.", 0);

            return (true, "Property created. Now add its unit or units.", property.Id);
        }

        public (bool Success, string Message) Update(HostPropertyFormVM model, string hostId)
        {
            var property = _repo.GetOwned(model.Id, hostId);
            if (property == null)
                return (false, "Property not found.");

            var error = Validate(model, out var type, out var mode, out var gender);
            if (error != null)
                return (false, error);

            
            if (mode != property.RentalMode && property.RentalUnits.Any())
                return (false, "The rental mode can only change while the property has no units.");

            
            if (gender != property.GenderPreference && _repo.HasActiveBookings(property.Id))
                return (false, "The gender preference cannot change while there are pending, confirmed or checked-in bookings.");

            property.Title = model.Title.Trim();
            property.Description = model.Description.Trim();
            property.PropertyType = type;
            property.RentalMode = mode;
            property.GenderPreference = gender;
            property.UpdatedAt = DateTime.UtcNow;

            property.PropertyAddress ??= new PropertyAddress { PropertyId = property.Id };
            ApplyAddress(property.PropertyAddress, model);

            var result = _repo.SaveProperty(property, ValidAmenityIds(model.AmenityIds));
            if (result.HasError)
                return (false, result.Error ?? "Could not save the property.");

            return (true, "Property updated.");
        }

        public (bool Success, string Message) SetActive(int id, bool isActive, string hostId)
        {
            var property = _repo.GetOwnedBasic(id, hostId);
            if (property == null)
                return (false, "Property not found.");

            if (!isActive && _repo.HasActiveBookings(id))
                return (false, "You cannot deactivate a property that has pending, confirmed or checked-in bookings.");

            var result = _repo.SetPropertyActive(id, hostId, isActive);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the property status.");

            return (true, isActive ? "Property activated." : "Property deactivated.");
        }

        
        private static string? Validate(HostPropertyFormVM m, out PropertyType type, out RentalMode mode, out GenderPreference? gender)
        {
            type = default;
            mode = default;
            gender = null;

            if (!Enum.TryParse(m.PropertyType, true, out type) || !Enum.IsDefined(type))
                return "Choose a valid property type.";

            if (!Enum.TryParse(m.RentalMode, true, out mode) || !Enum.IsDefined(mode))
                return "Choose a valid rental mode.";

            if (!string.IsNullOrWhiteSpace(m.GenderPreference))
            {
                if (!Enum.TryParse<GenderPreference>(m.GenderPreference, true, out var g) || !Enum.IsDefined(g))
                    return "Choose a valid gender preference.";
                gender = g;
            }

            if (type == PropertyType.Hotel && mode != RentalMode.SeparateRooms)
                return "A hotel must be rented as separate rooms.";

            if (string.Equals(m.Country?.Trim(), "Egypt", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(m.Governorate))
                return "The governorate is required for properties in Egypt.";

            return null;
        }

        private static void ApplyAddress(PropertyAddress a, HostPropertyFormVM m)
        {
            a.Country = m.Country.Trim();
            a.City = m.City.Trim();
            a.Governorate = Clean(m.Governorate);
            a.District = Clean(m.District);
            a.Street = Clean(m.Street);
            a.BuildingNumber = Clean(m.BuildingNumber);
            a.PostalCode = Clean(m.PostalCode);
            a.ApartmentNumber = Clean(m.ApartmentNumber);
            a.FloorNumber = m.FloorNumber;
            a.Latitude = m.Latitude;
            a.Longitude = m.Longitude;
            a.AdditionalDetails = Clean(m.AdditionalDetails);
        }

        private static string? Clean(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private List<int> ValidAmenityIds(List<int>? ids)
        {
            var active = _amenities.GetPaged(null, true, 1, 500).Items.Select(a => a.Id).ToList();
            return (ids ?? new List<int>()).Distinct().Where(id => active.Contains(id)).ToList();
        }

        private void FillLists(HostPropertyFormVM model)
        {
            model.PropertyTypes = Enum.GetNames<PropertyType>().ToList();
            model.RentalModes = Enum.GetNames<RentalMode>().ToList();
            model.Genders = Enum.GetNames<GenderPreference>().ToList();
            model.Amenities = _amenities.GetPaged(null, true, 1, 500).Items
                .Select(a => new AmenityChoiceVM
                {
                    Id = a.Id,
                    Name = a.Name,
                    Category = a.Category,
                    Icon = a.Icon
                }).ToList();
        }
    }
}

