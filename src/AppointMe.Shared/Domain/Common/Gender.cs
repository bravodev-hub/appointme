using System.Text.Json.Serialization;

namespace AppointMe.Shared.Domain.Common;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Gender
{
    Male,
    Female,
    Other,
}

public static class GenderFactory
{
    extension(Gender)
    {
        public static Gender? ParseOrNull(string? gender)
        {
            return gender is null ? null : Gender.Parse(gender);
        }

        public static Gender Parse(string gender)
        {
            // Checked by name, because Enum.Parse also accepts numbers and lists.
            var names = Enum.GetNames<Gender>();
            if (!names.Contains(gender, StringComparer.OrdinalIgnoreCase))
            {
                throw new ValidationException(
                    $"Invalid gender value: '{gender}'. Valid values are: {string.Join(", ", names)}."
                );
            }

            return Enum.Parse<Gender>(gender, ignoreCase: true);
        }
    }
}
