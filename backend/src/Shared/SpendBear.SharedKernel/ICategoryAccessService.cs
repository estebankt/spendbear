namespace SpendBear.SharedKernel;

/// <summary>Lets other modules check a category without depending on the Spending module.</summary>
public interface ICategoryAccessService
{
    /// <summary>Whether the category exists and is a system category or the user's own.</summary>
    Task<bool> CanUseAsync(Guid userId, Guid categoryId, CancellationToken cancellationToken = default);
}

public static class CategoryErrors
{
    // The same answer for a missing category and someone else's, so nobody can probe for ids
    public static readonly Error NotAvailable = new("Category.NotAvailable", "Choose one of your categories.");
}
