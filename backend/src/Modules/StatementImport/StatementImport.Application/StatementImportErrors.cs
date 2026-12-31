using SpendBear.SharedKernel;

namespace StatementImport.Application;

public static class StatementImportErrors
{
    public static readonly Error UploadNotFound = new("StatementImport.NotFound", "Statement upload not found.");
    public static readonly Error NotAuthorized = new("StatementImport.NotAuthorized", "You are not authorized to access this import.");
    public static readonly Error InvalidStatus = new("StatementImport.InvalidStatus", "This operation is not allowed for the current import status.");
    public static readonly Error PdfExtractionFailed = new("StatementImport.PdfExtractionFailed", "This PDF could not be read. It may be damaged or protected with a password.");
    public static readonly Error PdfHasNoText = new("StatementImport.PdfHasNoText", "This PDF has no text to read. It may be a scan or a photo. Download the statement from your bank's website instead.");
    public static readonly Error AiParsingFailed = new("StatementImport.AiParsingFailed", "The statement could not be processed right now. Try again in a few minutes.");
    public static readonly Error ImportUnavailable = new("StatementImport.Unavailable", "Statement import isn't working right now. Try again later.");
    public static readonly Error StatementTooLong = new("StatementImport.TooLong", "This statement is too long to read in one go. Upload one month at a time.");
    public static readonly Error NoTransactionsParsed = new("StatementImport.NoTransactions", "No transactions were found in the statement.");
}
