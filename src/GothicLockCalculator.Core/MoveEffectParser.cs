using System.Text.RegularExpressions;

namespace GothicLockCalculator.Core;

public static partial class MoveEffectParser
{
    public static IReadOnlyList<LockEffect> Parse(string? text, int plateCount)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var effects = new List<LockEffect>();
        var tokens = text.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            var match = EffectTokenRegex().Match(token);
            if (!match.Success)
            {
                throw new FormatException($"Некорректный эффект '{token}'. Используй формат 1D или 4A.");
            }

            var plate = int.Parse(match.Groups[1].Value);
            if (plate < 1 || plate > plateCount)
            {
                throw new FormatException($"Пластина {plate} вне диапазона 1..{plateCount}.");
            }

            var direction = char.ToUpperInvariant(match.Groups[2].Value[0]);
            effects.Add(new LockEffect(plate, direction == 'D' ? -1 : 1));
        }

        return effects;
    }

    public static string Format(IReadOnlyList<LockEffect> effects)
    {
        return string.Join(", ", effects.Select(effect => $"{effect.Plate}{(effect.Delta < 0 ? "D" : "A")}"));
    }

    [GeneratedRegex(@"^(\d+)([AaDd])$")]
    private static partial Regex EffectTokenRegex();
}
