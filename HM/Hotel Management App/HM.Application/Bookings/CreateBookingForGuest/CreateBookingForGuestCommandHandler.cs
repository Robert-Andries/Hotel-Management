using HM.Application.Abstractions.Messaging;
using HM.Application.Bookings.Shared;
using HM.Application.Users.Services;
using HM.Domain.Abstractions;
using HM.Domain.Bookings;
using HM.Domain.Bookings.Abstractions;
using HM.Domain.Bookings.Entities;
using HM.Domain.Bookings.Services;
using HM.Domain.Bookings.Value_Objects;
using HM.Domain.Rooms.Abstractions;
using HM.Domain.Users.Abstractions;

namespace HM.Application.Bookings.CreateBookingForGuest;

internal sealed class CreateBookingForGuestCommandHandler : ICommandHandler<CreateBookingForGuestCommand, Result<Guid>>
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IPricingService _pricingService;
    private readonly IRoomRepository _roomRepository;
    private readonly ITime _time;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserCreationService _userCreationService;
    private readonly IUserRepository _userRepository;

    public CreateBookingForGuestCommandHandler(
        IUserRepository userRepository,
        IRoomRepository roomRepository,
        IBookingRepository bookingRepository,
        IPricingService pricingService,
        IUnitOfWork unitOfWork,
        ITime time,
        IUserCreationService userCreationService)
    {
        _userRepository = userRepository;
        _roomRepository = roomRepository;
        _bookingRepository = bookingRepository;
        _pricingService = pricingService;
        _unitOfWork = unitOfWork;
        _time = time;
        _userCreationService = userCreationService;
    }

    public async Task<Result<Guid>> Handle(CreateBookingForGuestCommand request, CancellationToken cancellationToken)
    {
        // Validate Date Range
        var dateRangeResult = DateRange.Create(request.StartDate, request.EndDate);
        if (dateRangeResult.IsFailure) return Result.Failure<Guid>(dateRangeResult.Error);

        var dateRange = dateRangeResult.Value;

        // Gets user id 
        Guid userId;
        var existingUserResult = await _userCreationService.GetUserByEmailAsync(request.Email, cancellationToken);
        if (existingUserResult.IsSuccess)
        {
            userId = existingUserResult.Value.Id;
        }
        else
        {
            var userResult = _userCreationService.CreateUser(
                request.FirstName,
                request.LastName,
                request.Email,
                request.PhoneNumber,
                request.CountryCode,
                request.DateOfBirth);

            if (userResult.IsFailure) return Result.Failure<Guid>(userResult.Error);

            var user = userResult.Value;
            _userRepository.Add(user);
            userId = user.Id;
        }

        // Load Room
        var roomResult = await _roomRepository.GetByIdAsync(request.RoomId, cancellationToken);
        if (roomResult.IsFailure) return Result.Failure<Guid>(roomResult.Error);
        var room = roomResult.Value;

        // Check Overlap
        var isOverlappingResult = await _bookingRepository.IsOverlappingAsync(room, dateRange, cancellationToken);
        if (isOverlappingResult.IsFailure || isOverlappingResult.Value)
            return Result.Failure<Guid>(BookingErrors.Overlapping);

        // Calculate Price
        var priceDetails = _pricingService.CalculatePrice(room, dateRange);

        // Reserve Booking - rejects stays that start in the past
        var bookingResult = Booking.Reserve(
            room.Id,
            userId,
            dateRange,
            _time.NowUtc,
            priceDetails.TotalPrice);
        if (bookingResult.IsFailure) return Result.Failure<Guid>(bookingResult.Error);

        var booking = bookingResult.Value;

        await _bookingRepository.AddAsync(booking, cancellationToken);

        var saveResult = await NewBookingSaver.SaveAsync(
            room, dateRange, _time.NowUtc, _bookingRepository, _unitOfWork, cancellationToken);
        if (saveResult.IsFailure)
            return Result.Failure<Guid>(saveResult.Error);

        return Result.Success(booking.Id);
    }
}