
using Sakan.BLL.ModelVM.Hosting;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.RentalUnit;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class HostUnitService : IHostUnitService
    {
        private readonly IHostPropertyRepository _repo;
        private readonly IAmenityRepository _amenities;

        public HostUnitService(IHostPropertyRepository repo, IAmenityRepository amenities)
        {
            _repo = repo;
            _amenities = amenities;
        }

        
        public (bool Success, string Message, HostUnitFormVM? Data) GetForCreate(int propertyId, string hostId)
        {
            try
            {
                var property = _repo.GetOwnedBasic(propertyId, hostId);
                if (property == null)
                    return (false, "Property not found.", null);

                if (property.RentalMode == RentalMode.EntireProperty && _repo.CountUnits(propertyId) > 0)
                    return (false, "An entire-property rental has only one unit, and this property already has it.", null);

                var vm = new HostUnitFormVM
                {
                    PropertyId = property.Id,
                    PropertyTitle = property.Title,
                    RentalMode = property.RentalMode.ToString()
                };

                FillLists(vm, property.RentalMode);
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, HostUnitFormVM? Data) GetForEdit(int unitId, string hostId)
        {
            try
            {
                var unit = _repo.GetOwnedUnit(unitId, hostId);
                if (unit == null)
                    return (false, "Unit not found.", null);

                var vm = new HostUnitFormVM
                {
                    Id = unit.Id,
                    PropertyId = unit.PropertyId,
                    PropertyTitle = unit.Property.Title,
                    RentalMode = unit.Property.RentalMode.ToString(),
                    Name = unit.Name,
                    UnitType = unit.UnitType.ToString(),
                    Description = unit.Description,
                    MaxGuests = unit.MaxGuests,
                    Bedrooms = unit.Bedrooms,
                    Bathrooms = unit.Bathrooms,
                    AreaSqm = unit.AreaSqm,
                    FurnishingStatus = unit.FurnishingStatus.ToString(),
                    AmenityIds = unit.UnitAmenities.Select(ua => ua.AmenityId).ToList()
                };

                FillLists(vm, unit.Property.RentalMode);
                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public void FillOptions(HostUnitFormVM model, string hostId)
        {
            var property = _repo.GetOwnedBasic(model.PropertyId, hostId);
            if (property == null) return;

            model.PropertyTitle = property.Title;
            model.RentalMode = property.RentalMode.ToString();
            FillLists(model, property.RentalMode);
        }

        
        public (bool Success, string Message, int Data) Create(HostUnitFormVM model, string hostId)
        {
            var property = _repo.GetOwnedBasic(model.PropertyId, hostId);
            if (property == null)
                return (false, "Property not found.", 0);

            if (property.RentalMode == RentalMode.EntireProperty && _repo.CountUnits(property.Id) > 0)
                return (false, "An entire-property rental has only one unit, and this property already has it.", 0);

            var error = Validate(model, property.RentalMode, null, out var unitType, out var furnishing);
            if (error != null)
                return (false, error, 0);

            var unit = new RentalUnit
            {
                PropertyId = property.Id,
                Name = model.Name.Trim(),
                UnitType = unitType,
                Description = model.Description.Trim(),
                MaxGuests = model.MaxGuests,
                Bedrooms = model.Bedrooms,
                Bathrooms = model.Bathrooms,
                AreaSqm = model.AreaSqm,
                FurnishingStatus = furnishing,
                IsActive = true,
                UnitAmenities = ValidAmenityIds(model.AmenityIds)
                    .Select(id => new UnitAmenity { AmenityId = id })
                    .ToList()
            };

            var result = _repo.CreateUnit(unit);
            if (result.HasError)
                return (false, result.Error ?? "Could not save the unit.", 0);

            return (true, "Unit created.", unit.Id);
        }

        public (bool Success, string Message) Update(HostUnitFormVM model, string hostId)
        {
            var unit = _repo.GetOwnedUnit(model.Id, hostId);
            if (unit == null)
                return (false, "Unit not found.");

            var error = Validate(model, unit.Property.RentalMode, unit, out var unitType, out var furnishing);
            if (error != null)
                return (false, error);

            unit.Name = model.Name.Trim();
            unit.UnitType = unitType;
            unit.Description = model.Description.Trim();
            unit.MaxGuests = model.MaxGuests;
            unit.Bedrooms = model.Bedrooms;
            unit.Bathrooms = model.Bathrooms;
            unit.AreaSqm = model.AreaSqm;
            unit.FurnishingStatus = furnishing;

            var result = _repo.SaveUnit(unit, ValidAmenityIds(model.AmenityIds));
            if (result.HasError)
                return (false, result.Error ?? "Could not save the unit.");

            return (true, "Unit updated.");
        }

        public (bool Success, string Message) SetActive(int unitId, bool isActive, string hostId)
        {
            var unit = _repo.GetOwnedUnit(unitId, hostId);
            if (unit == null)
                return (false, "Unit not found.");

            if (!isActive && _repo.UnitHasActiveBookings(unitId))
                return (false, "You cannot deactivate a unit that has pending, confirmed, or checked-in bookings.");

            var result = _repo.SetUnitActive(unitId, hostId, isActive);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the unit status.");

            return (true, isActive ? "Unit activated." : "Unit deactivated.");
        }

        
        private string? Validate(HostUnitFormVM m, RentalMode propertyMode, RentalUnit? existing,
            out UnitType unitType, out FurnishingStatus furnishing)
        {
            unitType = default;
            furnishing = default;

            if (!Enum.TryParse(m.UnitType, true, out unitType) || !Enum.IsDefined(unitType))
                return "Choose a valid unit type.";

            if (!Enum.TryParse(m.FurnishingStatus, true, out furnishing) || !Enum.IsDefined(furnishing))
                return "Choose a valid furnishing status.";

            if (propertyMode == RentalMode.EntireProperty && unitType != UnitType.EntireProperty)
                return "The unit of an entire-property rental must be of type EntireProperty.";

            if (propertyMode == RentalMode.SeparateRooms && unitType == UnitType.EntireProperty)
                return "Units of a property rented by rooms must be a private room or a hotel room.";

            if (_repo.UnitNameExists(m.PropertyId, m.Name.Trim(), existing?.Id))
                return "Another unit in this property already has this name.";

            return null;
        }

        private List<int> ValidAmenityIds(List<int>? ids)
        {
            var active = _amenities.GetPaged(null, true, 1, 500).Items.Select(a => a.Id).ToList();
            return (ids ?? new List<int>()).Distinct().Where(id => active.Contains(id)).ToList();
        }

        private void FillLists(HostUnitFormVM model, RentalMode propertyMode)
        {
            model.UnitTypes = propertyMode == RentalMode.EntireProperty
                ? new List<string> { UnitType.EntireProperty.ToString() }
                : new List<string> { UnitType.PrivateRoom.ToString(), UnitType.HotelRoom.ToString() };

            model.FurnishingOptions = Enum.GetNames<FurnishingStatus>().ToList();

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

