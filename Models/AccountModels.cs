using System.ComponentModel.DataAnnotations;

namespace Task5Users.Models;

// NOTE: data of the registration form
public class RegisterModel
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, MaxLength(255), Display(Name = "E-mail")]
    public string Email { get; set; } = "";

    // IMPORTANT: any non-empty password is allowed, even one character or a space
    [Required(AllowEmptyStrings = true), MinLength(1, ErrorMessage = "The Password field is required.")]
    [DisplayFormat(ConvertEmptyStringToNull = false), DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

// NOTE: data of the login form
public class LoginModel
{
    [Required, EmailAddress, Display(Name = "E-mail")]
    public string Email { get; set; } = "";

    [Required(AllowEmptyStrings = true), MinLength(1, ErrorMessage = "The Password field is required.")]
    [DisplayFormat(ConvertEmptyStringToNull = false), DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
