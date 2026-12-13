
using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Hosting
{
    public class HostUnitFormVM
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }

        
        public string PropertyTitle { get; set; } = string.Empty;
        public string RentalMode { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Choose a unit type.")]
        public string UnitType { get; set; } = string.Empty;

        [Required, StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Range(1, 50)]
        public int MaxGuests { get; set; } = 1;

        [Range(0, 50)]
        public int? Bedrooms { get; set; }

        [Range(0, 50)]
        public int? Bathrooms { get; set; }

        [Range(typeof(decimal), "0.01", "100000")]
        public decimal? AreaSqm { get; set; }

        [Required(ErrorMessage = "Choose a furnishing status.")]
        public string FurnishingStatus { get; set; } = string.Empty;

        public List<int> AmenityIds { get; set; } = new();

        
        public List<string> UnitTypes { get; set; } = new();
        public List<string> FurnishingOptions { get; set; } = new();
        public List<AmenityChoiceVM> Amenities { get; set; } = new();
    }
}

