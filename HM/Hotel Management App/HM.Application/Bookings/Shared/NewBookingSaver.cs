using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Abstractions;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Rooms;
using HM.Domain.Rooms.Entities;
using Microsoft.EntityFrameworkCore;

namespace HM.Application.Bookings.Shared;

/// <summary>
///     Saves a new booking so that two concurrent bookings can never overlap.
///     <para>
///         The overlap check alone is not enough: two requests can both pass it before either one saves.
///         <see cref="Room.RegisterBooking" /> changes the room's concurrency token, so when two bookings for the
///         same room are saved at the same time, the second save fails with a <see cref="DbUpdateConcurrencyException" />
///         and its insert is rolled back.
///     </para>
///     <para>
///         The token guards the whole room, not specific dates, so the losing request is not necessarily overlapping.
///         On a conflict the room is reloaded and the overlap check is repeated once: if the dates really overlap the
///         request fails with <see cref="BookingErrors.Overlapping" />, otherwise the save is retried.
///     </para>
/// </summary>
internal static class NewBookingSaver
{
    private const int MaxAttempts = 2;

    /// <summary>
    ///     Saves the unit of work containing a booking already added for <paramref name="room" />.
    ///     The room must be the tracked instance loaded before the overlap check.
    /// </summary>
    public static async Task<Result> SaveAsync(
        Room room,
        DateRange dateRange,
        DateTime utcNow,
        IBookingRepository bookingRepository,
        IUnitOfWork unitOfWork,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1;; attempt++)
        {
            room.RegisterBooking(utcNow);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return Result.Success();
            }
            catch (DbUpdateConcurrencyException) when (attempt >= MaxAttempts)
            {
                return Result.Failure(BookingErrors.Overlapping);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Another booking for this room was saved in the meantime: take its version and check again.
                foreach (var entry in ex.Entries) await entry.ReloadAsync(cancellationToken);

                if (ex.Entries.Any(e => e.State == EntityState.Detached))
                    return Result.Failure(RoomErrors.NotFound);

                var isOverlapping = await bookingRepository.IsOverlappingAsync(room, dateRange, cancellationToken);
                if (isOverlapping.IsFailure || isOverlapping.Value)
                    return Result.Failure(BookingErrors.Overlapping);
            }
        }
    }
}
