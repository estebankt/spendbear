using Budgets.Domain.Events;
using Notifications.Application.Services;
using Notifications.Domain.Enums;
using Notifications.Application.Abstractions;
using Notifications.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Notifications.Application.Features.EventHandlers;

public sealed class BudgetWarningEventHandler : BudgetAlertHandler, IEventHandler<BudgetWarningEvent>
{
    public BudgetWarningEventHandler(
        INotificationRepository notificationRepository,
        IAlertPreferencesRepository preferences,
        IEmailService emailService,
        INotificationsUnitOfWork unitOfWork)
        : base(notificationRepository, preferences, emailService, unitOfWork)
    {
    }

    public Task Handle(BudgetWarningEvent @event, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, string>
        {
            { "BudgetId", @event.BudgetId.ToString() },
            { "BudgetName", @event.BudgetName },
            { "BudgetAmount", @event.BudgetAmount.ToString("F2") },
            { "CurrentSpent", @event.CurrentSpent.ToString("F2") },
            { "PercentageUsed", @event.PercentageUsed.ToString("F2") },
            { "ThresholdPercentage", @event.ThresholdPercentage.ToString("F2") }
        };

        // Rounded down like in the app, so 99.9% doesn't read as 100%
        var percentage = (int)@event.PercentageUsed;
        var title = $"Budget Warning: {percentage}% of {@event.BudgetName}";
        var message = $"You have spent ${@event.CurrentSpent:F2} of your ${@event.BudgetAmount:F2} budget for {@event.BudgetName}. " +
                     $"You are at {percentage}% of your budget limit.";

        return NotifyAsync(
            @event.EventId,
            @event.UserId,
            NotificationType.BudgetWarning,
            title,
            message,
            metadata,
            email => email.SendBudgetWarningEmailAsync(
                @event.UserId,
                @event.BudgetName,
                @event.BudgetAmount,
                @event.CurrentSpent,
                @event.PercentageUsed,
                cancellationToken),
            cancellationToken);
    }
}
