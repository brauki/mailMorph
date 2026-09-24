namespace mailMorph.Models;

public class ConversionResult
{
    public bool Success { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;

    public static ConversionResult Ok() => new() { Success = true };
    public static ConversionResult Fail(string error) => new() { Success = false, ErrorMessage = error };
}
