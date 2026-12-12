using System.ComponentModel.DataAnnotations;
using HM.Domain.Rooms.Value_Objects;

namespace HM.Presentation.WebUI.ViewModels;

public class SearchRoomViewModel
{
    // Nullable + [Required]: a field missing from the POST fails validation instead of binding a default value
    [Required] public DateOnly? StartDate { get; set; }
    [Required] public DateOnly? EndDate { get; set; }
    [Required] public RoomType? RoomType { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "+40";
    public string PhoneNumber { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-18));
    public List<Feature> SelectedFeatures { get; set; } = new();
}