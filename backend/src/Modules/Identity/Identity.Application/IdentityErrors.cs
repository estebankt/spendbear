using SpendBear.SharedKernel;

namespace Identity.Application;

public static class IdentityErrors
{
    public static readonly Error UserNotFound = new("User.NotFound", "User not found.");
    public static readonly Error EmailNotVerified = new("User.EmailNotVerified", "Confirm your email address first. Open the link in the email we sent you, then reload this page.");
    public static readonly Error EmailCheckFailed = new("User.EmailCheckFailed", "Your email address could not be checked right now. Try again in a few minutes.");
    public static readonly Error DeletionUnavailable = new("User.DeletionUnavailable", "Accounts can't be deleted right now. Nothing was deleted. Try again later.");
    public static readonly Error LoginNotRemoved = new("User.LoginNotRemoved", "Your data is deleted, but your login could not be removed yet. Try again in a few minutes.");
}
