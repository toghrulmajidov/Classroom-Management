using System;
using System.Text.RegularExpressions;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class InputValidator
    {
        // Letters (Latin/Cyrillic) and single spaces between words (for RoomName, Teacher)
        private static readonly Regex AlphaSpaceRegex = new(
            @"^\p{L}+(?: \p{L}+)*$",
            RegexOptions.Compiled);

        // Group code: letters optionally followed by a hyphen and digits (e.g., PA-103, Frontend)
        private static readonly Regex GroupNameRegex = new(
            @"^\p{L}+(?:-[0-9]+)?$",
            RegexOptions.Compiled);

        // Group search query: letters, digits, spaces, and hyphens
        private static readonly Regex GroupSearchRegex = new(
            @"^[\p{L}0-9 -]+$",
            RegexOptions.Compiled);

        private static readonly Regex MultiSpaceRegex = new(
            @"\s+",
            RegexOptions.Compiled);

        public static string NormalizeSpaces(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return MultiSpaceRegex.Replace(value.Trim(), " ");
        }

        public static bool IsValidAlphaName(string? value)
        {
            string normalized = NormalizeSpaces(value);
            return normalized.Length > 0 && AlphaSpaceRegex.IsMatch(normalized);
        }

        public static bool IsValidGroupName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            return GroupNameRegex.IsMatch(value.Trim());
        }

        public static bool IsValidGroupSearch(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            return GroupSearchRegex.IsMatch(value.Trim());
        }

        /// Generic input loop with validation (replaces goto labels).

        public static T PromptUntilValid<T>(string promptMarkup, Func<string, (bool IsValid, T Value, string ErrorMessage)> parser)
        {
            while (true)
            {
                string rawInput = ConsoleUI.Ask(promptMarkup);
                var (isValid, value, errorMessage) = parser(rawInput);

                if (isValid)
                    return value;

                ConsoleUI.WriteError(errorMessage);
            }
        }

        public static int PromptInt(string promptMarkup, int min, int max, string errorMessage)
        {
            return PromptUntilValid(promptMarkup, input =>
            {
                if (!string.IsNullOrWhiteSpace(input) &&
                    int.TryParse(input.Trim(), out int number) &&
                    number >= min && number <= max)
                {
                    return (true, number, string.Empty);
                }

                return (false, 0, errorMessage);
            });
        }

        public static int? PromptOptionalInt(string promptMarkup, int min, int max, string errorMessage)
        {
            return PromptUntilValid(promptMarkup, input =>
            {
                if (string.IsNullOrWhiteSpace(input))
                    return (true, (int?)null, string.Empty);

                if (int.TryParse(input.Trim(), out int number) && number >= min && number <= max)
                    return (true, (int?)number, string.Empty);

                return (false, null, errorMessage);
            });
        }

        public static bool PromptYesNo(string promptMarkup)
        {
            return PromptUntilValid(promptMarkup, input =>
            {
                string normalized = input.Trim();
                if (normalized.Equals("y", StringComparison.OrdinalIgnoreCase) ||
                    normalized.Equals("yes", StringComparison.OrdinalIgnoreCase))
                {
                    return (true, true, string.Empty);
                }

                if (normalized.Equals("n", StringComparison.OrdinalIgnoreCase) ||
                    normalized.Equals("no", StringComparison.OrdinalIgnoreCase))
                {
                    return (true, false, string.Empty);
                }

                return (false, false, "Please enter 'y' for yes or 'n' for no.");
            });
        }
    }
}