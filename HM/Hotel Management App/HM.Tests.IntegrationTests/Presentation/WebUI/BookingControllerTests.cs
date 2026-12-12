using System.Net;
using FluentAssertions;
using HM.Application.Rooms.AddRoom;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Rooms;
using HM.Domain.Rooms.Value_Objects;
using HM.Domain.Shared;
using Microsoft.EntityFrameworkCore;

namespace HM.Tests.IntegrationTests.Presentation.WebUI;

/// <summary>
///     The web booking flow: search (Index → Search → Confirm) and confirm (Create → Success / Error).
///     All tests of this class share one database, so each test uses its own room type or room.
/// </summary>
public class BookingControllerTests : BaseWebUiTest
{
    public BookingControllerTests(WebUiTestWebAppFactory factory) : base(factory)
    {
    }

    private static DateOnly DaysFromToday(int days)
    {
        return DateOnly.FromDateTime(DateTime.Today.AddDays(days));
    }

    private async Task<Guid> CreateRoomAsync(RoomType type, int roomNumber, decimal price = 100)
    {
        await Sender.Send(new AddRoomCommand(
            type,
            new RoomLocation(9, roomNumber),
            new List<Feature> { Feature.WiFi },
            new Money(price, Currency.Usd)));

        var room = await DbContext.Rooms.AsNoTracking().FirstAsync(r => r.Location.RoomNumber == roomNumber);
        return room.Id;
    }

    private static Dictionary<string, string> GuestForm(string email, DateOnly start, DateOnly end)
    {
        return new Dictionary<string, string>
        {
            ["FirstName"] = "Web",
            ["LastName"] = "Guest",
            ["Email"] = email,
            ["CountryCode"] = "+40",
            ["PhoneNumber"] = "712345678",
            ["DateOfBirth"] = "1990-01-01",
            ["StartDate"] = Date(start),
            ["EndDate"] = Date(end)
        };
    }

    private static Dictionary<string, string> SearchForm(RoomType type, DateOnly start, DateOnly end)
    {
        var form = GuestForm("search@test.com", start, end);
        form["RoomType"] = type.ToString();
        return form;
    }

    private static Dictionary<string, string> CreateForm(Guid roomId, string email, DateOnly start, DateOnly end)
    {
        var form = GuestForm(email, start, end);
        form["RoomId"] = roomId.ToString();
        return form;
    }

    [Fact]
    public async Task Index_Should_RenderSearchForm_WithTodayAndTomorrow()
    {
        // Act
        var (status, html) = await GetAsync("/Booking");

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("action=\"/Booking/Search\"");
        html.Should().Contain(Date(DaysFromToday(0)));
        html.Should().Contain(Date(DaysFromToday(1)));
    }

    [Fact]
    public async Task Index_Should_LabelEveryFormControl()
    {
        // Act
        var (_, html) = await GetAsync("/Booking");

        // Assert - the country code input has its own (visually hidden) label
        html.Should().Contain("<label class=\"visually-hidden\" for=\"CountryCode\">Country code</label>");
        html.Should().Contain("id=\"CountryCode\"");

        // The feature checkboxes are grouped under a legend instead of an unattached label
        html.Should().Contain("<legend class=\"form-label text-muted mb-3 fs-6\">Desired Features</legend>");
    }

    [Fact]
    public async Task Search_Should_ShowConfirmPage_WithBestRoomAndPrice()
    {
        // Arrange - the cheapest Suite should be offered
        await CreateRoomAsync(RoomType.Suite, 901, 500);
        var cheapestId = await CreateRoomAsync(RoomType.Suite, 902, 250);

        // Act - 2 nights
        var (status, html) = await PostFormAsync("/Booking/Search",
            SearchForm(RoomType.Suite, DaysFromToday(10), DaysFromToday(12)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Confirm Your Stay");
        html.Should().Contain(cheapestId.ToString());
        html.Should().Contain("search@test.com");
    }

    [Fact]
    public async Task Search_Should_ShowError_When_NoRoomOfThatTypeIsAvailable()
    {
        // Act - no Twin room exists in this database
        var (status, html) = await PostFormAsync("/Booking/Search",
            SearchForm(RoomType.Twin, DaysFromToday(10), DaysFromToday(12)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain(RoomErrors.NoneAvailable.Name);
        html.Should().NotContain("Confirm Your Stay");
    }

    [Fact]
    public async Task Search_Should_ShowError_When_EndDateIsBeforeStartDate()
    {
        // Act
        var (status, html) = await PostFormAsync("/Booking/Search",
            SearchForm(RoomType.Single, DaysFromToday(12), DaysFromToday(10)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain(DateRangeErrors.InvalidDate.Name);
    }

    [Fact]
    public async Task Search_Should_StayOnSearchPage_When_StartDateIsNotPosted()
    {
        // Arrange - under-posting: the field is missing, it must not bind to DateOnly's default (0001-01-01)
        var form = SearchForm(RoomType.Suite, DaysFromToday(10), DaysFromToday(12));
        form.Remove("StartDate");

        // Act
        var (status, html) = await PostFormAsync("/Booking/Search", form);

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("action=\"/Booking/Search\"");
        html.Should().NotContain("Confirm Your Stay");
    }

    [Fact]
    public async Task Create_Should_NotBook_When_RoomIdIsNotPosted()
    {
        // Arrange - under-posting: the field is missing, it must not bind to Guid.Empty
        var form = CreateForm(Guid.NewGuid(), "underposting@test.com", DaysFromToday(10), DaysFromToday(12));
        form.Remove("RoomId");

        // Act
        var (status, html) = await PostFormAsync("/Booking/Create", form);

        // Assert - the confirm page is shown again and nothing is saved, not even the guest
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Confirm Your Stay");
        html.Should().NotContain("Booking Confirmed");
        (await DbContext.Users.AsNoTracking().ToListAsync())
            .Should().NotContain(u => u.Contact.Email.Value == "underposting");
    }

    [Fact]
    public async Task Create_Should_SaveBooking_And_ShowSuccessPage()
    {
        // Arrange
        var roomId = await CreateRoomAsync(RoomType.Double, 903);

        // Act
        var (status, html) = await PostFormAsync("/Booking/Create",
            CreateForm(roomId, "create@test.com", DaysFromToday(10), DaysFromToday(13)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Booking Confirmed");

        var booking = await DbContext.Bookings.AsNoTracking().SingleAsync(b => b.RoomId == roomId);
        booking.Duration.Start.Should().Be(DaysFromToday(10));
        booking.Duration.End.Should().Be(DaysFromToday(13));
    }

    [Fact]
    public async Task Create_Should_ShowErrorPage_When_StartDateIsInThePast()
    {
        // Arrange
        var roomId = await CreateRoomAsync(RoomType.Single, 904);

        // Act
        var (status, html) = await PostFormAsync("/Booking/Create",
            CreateForm(roomId, "past@test.com", DaysFromToday(-1), DaysFromToday(2)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Processing Error");
        html.Should().Contain(BookingErrors.CanNotBookInThePast.Name);
        (await DbContext.Bookings.AsNoTracking().AnyAsync(b => b.RoomId == roomId)).Should().BeFalse();
    }

    [Fact]
    public async Task Create_Should_ShowErrorPage_When_RoomIsAlreadyBooked()
    {
        // Arrange
        var roomId = await CreateRoomAsync(RoomType.Single, 905);
        await PostFormAsync("/Booking/Create",
            CreateForm(roomId, "first@test.com", DaysFromToday(20), DaysFromToday(23)));

        // Act
        var (status, html) = await PostFormAsync("/Booking/Create",
            CreateForm(roomId, "second@test.com", DaysFromToday(21), DaysFromToday(22)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain("Processing Error");
        html.Should().Contain(BookingErrors.Overlapping.Name);
        (await DbContext.Bookings.AsNoTracking().CountAsync(b => b.RoomId == roomId)).Should().Be(1);
    }

    [Fact]
    public async Task Create_Should_ShowErrorPage_When_RoomDoesNotExist()
    {
        // Act
        var (status, html) = await PostFormAsync("/Booking/Create",
            CreateForm(Guid.NewGuid(), "noroom@test.com", DaysFromToday(10), DaysFromToday(12)));

        // Assert
        status.Should().Be(HttpStatusCode.OK);
        html.Should().Contain(RoomErrors.NotFound.Name);
    }
}
