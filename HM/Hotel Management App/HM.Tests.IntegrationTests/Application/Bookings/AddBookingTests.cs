using FluentAssertions;
using HM.Application.Bookings.AddBooking;
using HM.Application.Rooms.AddRoom;
using HM.Application.Users.AddUser;
using HM.Domain.Bookings;
using HM.Domain.Rooms.Value_Objects;
using HM.Domain.Shared;
using HM.Tests.IntegrationTests.Extensions;
using HM.Tests.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace HM.Tests.IntegrationTests.Application.Bookings;

public class AddBookingTests : BaseIntegrationTest
{
    public AddBookingTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Should_AddBookingAndReserveRoom_WhenUserAndRoomExist()
    {
        // Arrange
        var addRoomCommand = new AddRoomCommand(
            RoomType.Double,
            new RoomLocation(3, 305),
            new List<Feature> { Feature.WiFi },
            new Money(200, Currency.Usd));
        await Sender.Send(addRoomCommand);
        var room = await DbContext.Rooms.FirstAsync();

        var addUserCommand = new AddUserCommand(
            "Alice",
            "Wonderland",
            "123123123",
            "+1",
            "alice@test.com",
            new DateOnly(2000, 1, 1));
        var userResult = await Sender.Send(addUserCommand);
        var userId = userResult.Value;

        // Act
        var bookingCommand = new AddBookingCommand(
            userId,
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
            room.Id);

        var result = await Sender.Send(bookingCommand);

        // Assert
        result.ShouldBeSuccess();

        DbContext.ChangeTracker.Clear();
        var booking = await DbContext.Bookings.FindAsync(result.Value);
        booking.Should().NotBeNull();
        booking.RoomId.Should().Be(room.Id);
        booking.UserId.Should().Be(userId);

        var savedRoom = await DbContext.Rooms.SingleAsync(r => r.Id == room.Id);
        savedRoom.Status.Should().Be(RoomStatus.Reserved);
    }

    [Fact]
    public async Task Should_ReturnFailure_When_StartDateIsInThePast()
    {
        // Arrange
        var addRoomCommand = new AddRoomCommand(
            RoomType.Double,
            new RoomLocation(3, 307),
            new List<Feature> { Feature.WiFi },
            new Money(200, Currency.Usd));
        await Sender.Send(addRoomCommand);
        var room = await DbContext.Rooms.FirstAsync(r => r.Location.RoomNumber == 307);

        var addUserCommand = new AddUserCommand(
            "Carol",
            "Past",
            "456456456",
            "+1",
            "carol@test.com",
            new DateOnly(1990, 1, 1));
        var userResult = await Sender.Send(addUserCommand);
        var userId = userResult.Value;

        // Act
        var bookingCommand = new AddBookingCommand(
            userId,
            DateOnly.FromDateTime(DateTime.Today.AddDays(-1)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            room.Id);

        var result = await Sender.Send(bookingCommand);

        // Assert
        result.ShouldBeFailure(BookingErrors.CanNotBookInThePast);

        var bookings = await DbContext.Bookings.Where(b => b.RoomId == room.Id).ToListAsync();
        bookings.Should().BeEmpty();
    }

    [Fact]
    public async Task Should_ReturnFailure_When_BookingOverlaps()
    {
        // Arrange
        var addRoomCommand = new AddRoomCommand(
            RoomType.Double,
            new RoomLocation(3, 306),
            new List<Feature> { Feature.WiFi },
            new Money(200, Currency.Usd));
        await Sender.Send(addRoomCommand);
        var room = await DbContext.Rooms.OrderByDescending(x => x.Id).FirstAsync();

        var addUserCommand = new AddUserCommand(
            "Bob",
            "Builder",
            "321321321",
            "+1",
            "bob@test.com",
            new DateOnly(1980, 1, 1));
        var userResult = await Sender.Send(addUserCommand);
        var userId = userResult.Value;

        // Existing booking
        var bookingCommand1 = new AddBookingCommand(
            userId,
            DateOnly.FromDateTime(DateTime.Today),
            DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
            room.Id);
        await Sender.Send(bookingCommand1);

        // Overlapping booking
        var bookingCommand2 = new AddBookingCommand(
            userId,
            DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            DateOnly.FromDateTime(DateTime.Today.AddDays(2)),
            room.Id);

        // Act
        var result = await Sender.Send(bookingCommand2);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(BookingErrors.Overlapping);
    }
}