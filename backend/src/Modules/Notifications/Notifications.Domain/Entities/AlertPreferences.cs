using Notifications.Domain.Enums;
using SpendBear.SharedKernel;

namespace Notifications.Domain.Entities;

/// <summary>Which budget alerts a customer wants. Everything is on until they change it.</summary>
public sealed class AlertPreferences
{
    public Guid UserId { get; private set; }
    public bool NearLimit { get; private set; } = true;
    public bool OverLimit { get; private set; } = true;

    /// <summary>Suggested for new budgets.</summary>
    public decimal DefaultWarningPercent { get; private set; } = 80;

    private AlertPreferences() { }

    public static AlertPreferences Default(Guid userId) => new() { UserId = userId };

    public static Result<AlertPreferences> Create(Guid userId, bool nearLimit, bool overLimit, decimal defaultWarningPercent)
        => defaultWarningPercent is < 1 or > 100
            ? Result.Failure<AlertPreferences>(new Error("AlertPreferences.InvalidPercent", "Choose a percentage from 1 to 100."))
            : Result.Success(new AlertPreferences
            {
                UserId = userId,
                NearLimit = nearLimit,
                OverLimit = overLimit,
                DefaultWarningPercent = defaultWarningPercent
            });

    public bool Wants(NotificationType type) => type switch
    {
        NotificationType.BudgetWarning => NearLimit,
        NotificationType.BudgetExceeded => OverLimit,
        _ => true
    };
}
