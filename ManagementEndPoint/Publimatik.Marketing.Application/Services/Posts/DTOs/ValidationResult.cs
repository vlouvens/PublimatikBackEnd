namespace Publimatik.Marketing.Application.Services.Posts.DTOs
{
    /// <summary>
    /// Résultat de validation dans les services Posts
    /// </summary>
    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
    
        public string ErrorMessage
        {
            get => string.Join(", ", Errors);
            set => Errors = string.IsNullOrEmpty(value) ? new List<string>() : new List<string> { value };
        }

        public ValidationResult() { }
    
        public ValidationResult(bool isValid, List<string> errors)
        {
            IsValid = isValid;
            Errors = errors ?? new List<string>();
        }

        public static ValidationResult Success() => new(true, new List<string>());
        public static ValidationResult Failure(params string[] errors) => new(false, errors.ToList());
        public static ValidationResult Failure(List<string> errors) => new(false, errors);
    }
}
