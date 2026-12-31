using Notifications.Application.Abstractions;
using Notifications.Application.Services;
using Notifications.Domain.Entities;
using Notifications.Domain.Enums;
using Notifications.Domain.Repositories;

namespace Notifications.Application.Features.EventHandlers;

/// <summary>
/// Shows an alert in the app and emails it, unless the customer turned that kind off. Safe to repeat for the same event.
/// </summary>
public abstract class BudgetAlertHandler
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IAlertPreferencesRepository _preferences;
    private readonly IEmailService _emailService;
    private readonly INotificationsUnitOfWork _unitOfWork;

    protected BudgetAlertHandler(
        INotificationRepository notificationRepository,
        IAlertPreferencesRepository preferences,
        IEmailService emailService,
        INotificationsUnitOfWork unitOfWork)
    {
        _notificationRepository = notificationRepository;
        _preferences = preferences;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
    }

    protected async Task NotifyAsync(
        Guid eventId,
        Guid userId,
        NotificationType type,
        string title,
        string message,
        Dictionary<string, string> metadata,
        Func<IEmailService, Task> sendEmail,
        CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetBySourceEventIdAsync(eventId, cancellationToken);

        if (notification is null)
        {
            if (!(await _preferences.GetAsync(userId, cancellationToken)).Wants(type))
                return;

            var result = Notification.Create(
                userId,
                type,
                _emailService.IsEnabled ? NotificationChannel.Email : NotificationChannel.InApp,
                title,
                message,
                metadata,
                eventId);

            if (result.IsFailure)
                throw new InvalidOperationException(result.Error.Message);

            notification = result.Value;

            // An in-app notification has arrived once it is saved. No email is claimed.
            if (notification.Channel == NotificationChannel.InApp)
                notification.MarkAsSent();

            // Saved before the email goes out, so a repeated event finds it
            await _notificationRepository.AddAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        // Still pending means we stopped before the email was done
        if (notification.Status != NotificationStatus.Pending || !_emailService.IsEnabled)
            return;

        try
        {
            await sendEmail(_emailService);
            notification.MarkAsSent();
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            notification.MarkAsFailed(ex.Message);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
