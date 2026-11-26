using System.ComponentModel.DataAnnotations;

namespace EDU.Validations;

public class ValidPasswordAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string password)
            return false;

        if (password.Length < 8)
        {
            ErrorMessage = "Password is too short, it must be at least 8 characters long";
            return false;
        }

        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            ErrorMessage = "Password must contain letters and digits";
            return false;
        }

        return true;
    }
}