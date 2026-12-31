using Notifications.Application.Abstractions;
using Notifications.Domain.Repositories;

namespace Notifications.Application.Features.Commands.MarkAllNotificationsAsRead;

public sealed class MarkAllNotificationsAsReadHandler
{
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationsUnitOfWork _unitOfWork;

    public MarkAllNotificationsAsReadHandler(
        INotificationRepository notificationRepository,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task Handle(Guid userId, CancellationToken cancellationToken = default)
    {
        foreach (var notification in await _notificationRepository.GetUnreadByUserIdAsync(userId, cancellationToken))
            notification.MarkAsRead();

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
