using System.ComponentModel.DataAnnotations;
using HM.Domain.Rooms.Value_Objects;

namespace HM.Presentation.WebUI.ViewModels;

public class ConfirmBookingViewModel
{
    // Posted back by the confirm form (hidden fields).
    // Nullable + [Required]: a field missing from the POST fails validation instead of binding a default value
    [Required] public Guid? RoomId { get; set; }
    [Required] public DateOnly? StartDate { get; set; }
    [Required] public DateOnly? EndDate { get; set; }

    // Display only: not needed to create the booking (RoomType is posted back only to redisplay the page)
    public RoomType? RoomType { get; set; }
    public decimal? PricePerNightAmount { get; set; }
    public decimal? TotalPriceAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public List<Feature> Features { get; set; } = new();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    [Required] public DateOnly? DateOfBirth { get; set; }
}