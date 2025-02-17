namespace Njord
{
    public enum ButtonStatus
    {
        Enabled,
        Invisible,
        Disabled
    }
    public static class ValidationUtils
    {
        public static ButtonStatus GetButtonStatus(ValidationResult result)
        {
            switch (result)
            {
                case ValidationResult.Success:
                    return ButtonStatus.Enabled;
                case ValidationResult.OutOfActions:
                case ValidationResult.InsufficientFunds:
                case ValidationResult.InvalidTarget:
                case ValidationResult.OnCooldown:
                    return ButtonStatus.Disabled;
                case ValidationResult.Inactive:
                case ValidationResult.MissingSource:
                case ValidationResult.Other:
                    return ButtonStatus.Invisible;
            }
            return ButtonStatus.Disabled;
        }
    }
}
