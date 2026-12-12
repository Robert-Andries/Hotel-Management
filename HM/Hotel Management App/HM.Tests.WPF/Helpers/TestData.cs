using HM.Application.Bookings.Shared;
using HM.Application.Rooms.GetAvailableRooms;
using HM.Application.Rooms.Shared;
using HM.Application.Users.Shared;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Rooms.Entities;
using HM.Domain.Rooms.Value_Objects;
using HM.Domain.Shared;

namespace HM.Tests.WPF.Helpers;

/// <summary>
///     Builders for the response objects the view models receive from MediatR.
/// </summary>
internal static class TestData
{
    public static UserResponse User(string firstName = "John")
    {
        return new UserResponse(Guid.NewGuid(), firstName, "Doe", $"{firstName.ToLowerInvariant()}@test.com",
            "+40 123456789");
    }

    public static BookingResponse Booking(BookingStatus status = BookingStatus.Reserved)
    {
        return new BookingResponse(
            Guid.NewGuid(),
            User(),
            Guid.NewGuid(),
            "Floor : 1, RoomNumber: 101",
            status,
            300,
            "USD",
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(4)),
            DateTime.UtcNow);
    }

    public static RoomResponse Room(int roomNumber = 101)
    {
        var room = Domain.Rooms.Entities.Room.Create(
            RoomType.Single,
            new RoomLocation(1, roomNumber),
            new List<Feature> { Feature.WiFi },
            new Money(100, Currency.Usd)).Value;
        return new RoomResponse(room);
    }

    public static RoomResponse RoomInMaintenance()
    {
        var room = Domain.Rooms.Entities.Room.Create(
            RoomType.Single,
            new RoomLocation(1, 102),
            new List<Feature>(),
            new Money(100, Currency.Usd)).Value;
        room.Occupy();
        room.ReleaseForMaintenance();
        return new RoomResponse(room);
    }

    public static RoomSearchResponse RoomSearch(Guid? roomId = null)
    {
        return new RoomSearchResponse(
            roomId ?? Guid.NewGuid(),
            RoomType.Double,
            new Money(100, Currency.Usd),
            new Money(300, Currency.Usd),
            new List<Feature>(),
            "USD",
            new RoomLocation(2, 201));
    }
}
