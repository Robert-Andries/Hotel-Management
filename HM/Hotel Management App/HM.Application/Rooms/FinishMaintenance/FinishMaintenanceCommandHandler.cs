using HM.Application.Abstractions.Messaging;
using HM.Domain.Abstractions;
using HM.Domain.Rooms;
using HM.Domain.Rooms.Abstractions;
using HM.Domain.Rooms.Value_Objects;
using Microsoft.Extensions.Logging;

namespace HM.Application.Rooms.FinishMaintenance;

public class FinishMaintenanceCommandHandler : ICommandHandler<FinishMaintenanceCommand, Result>
{
    private readonly ILogger<FinishMaintenanceCommandHandler> _logger;
    private readonly IRoomRepository _roomRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FinishMaintenanceCommandHandler(ILogger<FinishMaintenanceCommandHandler> logger,
        IRoomRepository roomRepository,
        IUnitOfWork unitOfWork)
    {
        _logger = logger;
        _roomRepository = roomRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(FinishMaintenanceCommand request, CancellationToken cancellationToken)
    {
        var roomResult = await _roomRepository.GetByIdAsync(request.RoomId, cancellationToken);
        if (roomResult.IsFailure)
        {
            _logger.LogError("There was an error trying to get the room with Id: {Id}, Error: {ErrorCode} {ErrorName}",
                request.RoomId, roomResult.Error.Code, roomResult.Error.Name);
            return roomResult;
        }

        var room = roomResult.Value;

        if (room.Status != RoomStatus.Maintanance)
        {
            _logger.LogError(
                "The room with Id: {Id} is not in maintenance (current status: {Status}), Error: {ErrorCode} {ErrorName}",
                room.Id, room.Status, RoomErrors.InvalidStatus.Code, RoomErrors.InvalidStatus.Name);
            return Result.Failure(RoomErrors.InvalidStatus);
        }

        var result = room.ResetStatus();
        if (result.IsFailure)
            return result;

        var updateResult = await _roomRepository.UpdateRoomAsync(room.Id, room, cancellationToken);
        if (updateResult.IsFailure)
            return updateResult;

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}