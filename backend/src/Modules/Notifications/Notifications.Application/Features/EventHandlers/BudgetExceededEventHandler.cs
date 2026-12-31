using Budgets.Domain.Events;
using Notifications.Application.Services;
using Notifications.Domain.Enums;
using Notifications.Application.Abstractions;
using Notifications.Domain.Repositories;
using SpendBear.SharedKernel;

namespace Notifications.Application.Features.EventHandlers;

public sealed class BudgetExceededEventHandler : BudgetAlertHandler, IEventHandler<BudgetExceededEvent>
{
    public BudgetExceededEventHandler(
        INotificationRepository notificationRepository,
        IAlertPreferencesRepository preferences,
        IEmailService emailService,
        INotificationsUnitOfWork unitOfWork)
        : base(notificationRepository, preferences, emailService, unitOfWork)
    {
    }

    public Task Handle(BudgetExceededEvent @event, CancellationToken cancellationToken = default)
    {
        var metadata = new Dictionary<string, string>
        {
            { "BudgetId", @event.BudgetId.ToString() },
            { "BudgetName", @event.BudgetName },
            { "BudgetAmount", @event.BudgetAmount.ToString("F2") },
            { "CurrentSpent", @event.CurrentSpent.ToString("F2") },
            { "ExceededBy", @event.ExceededBy.ToString("F2") }
        };

        var title = $"Budget Exceeded: {@event.BudgetName}";
        var message = $"You have exceeded your budget for {@event.BudgetName}! " +
                     $"Budget: ${@event.BudgetAmount:F2}, Spent: ${@event.CurrentSpent:F2}, " +
                     $"Exceeded by: ${@event.ExceededBy:F2}.";

        return NotifyAsync(
            @event.EventId,
            @event.UserId,
            NotificationType.BudgetExceeded,
            title,
            message,
            metadata,
            email => email.SendBudgetExceededEmailAsync(
                @event.UserId,
                @event.BudgetName,
                @event.BudgetAmount,
                @event.CurrentSpent,
                @event.ExceededBy,
                cancellationToken),
            cancellationToken);
    }
}
