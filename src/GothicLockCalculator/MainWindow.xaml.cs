using GothicLockCalculator.Core;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GothicLockCalculator;

public partial class MainWindow : Window
{
    private const int LinkedBoxCount = 4;
    private const int MinHole = 1;
    private const int MaxHole = 7;
    private const int TargetHole = 4;
    private const int MaxPlateCount = 7;

    private readonly List<TextBox> _positionBoxes = [];
    private readonly List<MoveRow> _moveRows = [];

    public MainWindow()
    {
        InitializeComponent();
        BuildDynamicInputs(5);
        if (!TryLoadProgress(silent: true))
        {
            LoadExample();
        }
    }

    private void ApplyPlateCount_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var plateCount = ReadPlateCount();
            BuildDynamicInputs(plateCount);
            SetStatus($"Создано зон: {plateCount}.", false);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private void Example_Click(object sender, RoutedEventArgs e)
    {
        LoadExample();
    }

    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var puzzle = ReadPuzzle();
            SaveProgress(showStatus: false);
            var solution = LockSolver.Solve(puzzle);
            if (solution is null)
            {
                ResultText.Text = "";
                TraceText.Text = "";
                SetStatus("Решение не найдено. Проверь связи и начальные позиции.", true);
                return;
            }

            ResultText.Text = FormatGroupedMovesColumns(solution);
            TraceText.Text = FormatTraceColumns(solution);
            SetStatus($"Готово. Ходов: {solution.Moves.Count}, групп: {solution.GroupedMoves.Count}.", false);
        }
        catch (Exception ex)
        {
            ResultText.Text = "";
            TraceText.Text = "";
            SetStatus(ex.Message, true);
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        PlateCountBox.Text = "5";
        BuildDynamicInputs(5);
        ResultText.Text = "";
        TraceText.Text = "";
        SetStatus("Поля очищены.", false);
    }

    private void SaveProgress_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SaveProgress(showStatus: true);
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private void LoadProgress_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryLoadProgress(silent: false))
            {
                SetStatus("Сохранённый прогресс не найден.", true);
            }
        }
        catch (Exception ex)
        {
            SetStatus(ex.Message, true);
        }
    }

    private void LoadExample()
    {
        PlateCountBox.Text = "5";
        BuildDynamicInputs(5);
        SetPositions([6, 3, 2, 1, 7]);

        SetMove("1", "D", "4D");
        SetMove("2", "D", "5D");
        SetMove("3", "D", "5A");
        SetMove("4", "D", "5A");
        SetMove("5", "D");

        ResultText.Text = "";
        TraceText.Text = "";
        SetStatus("Загружен пример. Цель фиксирована: все штифты в позиции 4.", false);
    }

    private LockPuzzle ReadPuzzle()
    {
        var plateCount = ReadPlateCount();
        if (_moveRows.Count != plateCount || _positionBoxes.Count != plateCount)
        {
            BuildDynamicInputs(plateCount);
        }

        var positions = _positionBoxes.Select((box, index) =>
        {
            if (!int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                throw new InvalidOperationException($"Позиция штифта {index + 1}: нужно число от {MinHole} до {MaxHole}.");
            }

            return value;
        }).ToArray();

        var effects = new Dictionary<LockMove, string>();
        foreach (var row in _moveRows)
        {
            var move = new LockMove(row.Plate, GetSelectedDirection(row.DirectionBox));
            var linkedTokens = row.LinkedTextBoxes
                .Select(textBox => textBox.Text.Trim().ToUpperInvariant())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .ToArray();

            if (linkedTokens.Length == 0 && move.Direction == 'D')
            {
                continue;
            }

            if (effects.ContainsKey(move))
            {
                throw new InvalidOperationException($"Ход {move} указан больше одного раза.");
            }

            effects[move] = string.Join(", ", linkedTokens);
        }

        return new LockPuzzle(plateCount, MinHole, MaxHole, TargetHole, positions, effects);
    }

    private void BuildDynamicInputs(int plateCount)
    {
        BuildPositionBoxes(plateCount);
        BuildMoveRows(plateCount);
    }

    private void BuildPositionBoxes(int plateCount)
    {
        InitialPositionsGrid.Children.Clear();
        InitialPositionsGrid.Columns = plateCount;
        _positionBoxes.Clear();

        for (var plate = 1; plate <= plateCount; plate++)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            panel.Children.Add(new TextBlock
            {
                Text = plate.ToString(CultureInfo.InvariantCulture),
                Foreground = new SolidColorBrush(Color.FromRgb(207, 199, 189)),
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
            });

            var box = new TextBox
            {
                Text = TargetHole.ToString(CultureInfo.InvariantCulture),
                FontFamily = new FontFamily("Consolas"),
                HorizontalContentAlignment = HorizontalAlignment.Center,
            };
            panel.Children.Add(box);
            InitialPositionsGrid.Children.Add(panel);
            _positionBoxes.Add(box);
        }
    }

    private void BuildMoveRows(int plateCount)
    {
        EffectsGrid.Children.Clear();
        EffectsGrid.RowDefinitions.Clear();
        _moveRows.Clear();

        AddGridHeader();
        for (var plate = 1; plate <= plateCount; plate++)
        {
            AddMoveRow(plate);
        }
    }

    private void AddMoveRow(int plate)
    {
        EffectsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var plateText = new TextBlock
        {
            Text = plate.ToString(CultureInfo.InvariantCulture),
            Foreground = Brushes.WhiteSmoke,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        Grid.SetRow(plateText, plate);
        Grid.SetColumn(plateText, 0);
        EffectsGrid.Children.Add(plateText);

        var directionBox = new ComboBox
        {
            ItemsSource = new[] { "D", "A" },
            SelectedIndex = 0,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        Grid.SetRow(directionBox, plate);
        Grid.SetColumn(directionBox, 1);
        EffectsGrid.Children.Add(directionBox);

        var linkedBoxes = new List<TextBox>();
        for (var column = 2; column < 2 + LinkedBoxCount; column++)
        {
            var linkedBox = new TextBox
            {
                FontFamily = new FontFamily("Consolas"),
                HorizontalContentAlignment = HorizontalAlignment.Center,
            };
            Grid.SetRow(linkedBox, plate);
            Grid.SetColumn(linkedBox, column);
            EffectsGrid.Children.Add(linkedBox);
            linkedBoxes.Add(linkedBox);
        }

        _moveRows.Add(new MoveRow(plate, directionBox, linkedBoxes));
    }

    private void AddGridHeader()
    {
        EffectsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        AddHeaderText("Зона", 0);
        AddHeaderText("Ход", 1);
        AddHeaderText("Вместе 1", 2);
        AddHeaderText("Вместе 2", 3);
        AddHeaderText("Вместе 3", 4);
        AddHeaderText("Вместе 4", 5);
    }

    private void AddHeaderText(string text, int column)
    {
        var header = new TextBlock
        {
            Text = text,
            Foreground = new SolidColorBrush(Color.FromRgb(207, 199, 189)),
            FontWeight = FontWeights.SemiBold,
            FontSize = 12,
            Margin = new Thickness(0, 0, 6, 3),
            TextAlignment = TextAlignment.Center,
        };
        Grid.SetRow(header, 0);
        Grid.SetColumn(header, column);
        EffectsGrid.Children.Add(header);
    }

    private void SetPositions(IReadOnlyList<int> positions)
    {
        for (var index = 0; index < _positionBoxes.Count; index++)
        {
            _positionBoxes[index].Text = index < positions.Count
                ? positions[index].ToString(CultureInfo.InvariantCulture)
                : TargetHole.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void SetMove(string plateText, string direction, params string[] linkedMoves)
    {
        if (!int.TryParse(plateText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var plate))
        {
            return;
        }

        var row = _moveRows.FirstOrDefault(candidate => candidate.Plate == plate);
        if (row is null)
        {
            return;
        }

        row.DirectionBox.SelectedItem = direction;
        for (var index = 0; index < row.LinkedTextBoxes.Count; index++)
        {
            row.LinkedTextBoxes[index].Text = index < linkedMoves.Length ? linkedMoves[index] : "";
        }
    }

    private void SaveProgress(bool showStatus)
    {
        var plateCount = ReadPlateCount();
        var progress = new SavedProgress(
            Version: 1,
            PlateCount: plateCount,
            Positions: _positionBoxes.Select(box => box.Text.Trim()).ToArray(),
            Moves: _moveRows.Select(row => new SavedMoveRow(
                Plate: row.Plate,
                Direction: GetSelectedDirection(row.DirectionBox).ToString(),
                Linked: row.LinkedTextBoxes.Select(box => box.Text.Trim()).ToArray())).ToArray());

        var directory = Path.GetDirectoryName(ProgressPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(progress, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ProgressPath, json, Encoding.UTF8);

        if (showStatus)
        {
            SetStatus($"Прогресс сохранён: {ProgressPath}", false);
        }
    }

    private bool TryLoadProgress(bool silent)
    {
        if (!File.Exists(ProgressPath))
        {
            return false;
        }

        var json = File.ReadAllText(ProgressPath, Encoding.UTF8);
        var progress = JsonSerializer.Deserialize<SavedProgress>(json);
        if (progress is null)
        {
            return false;
        }

        if (progress.PlateCount is < 1 or > MaxPlateCount)
        {
            throw new InvalidOperationException($"В сохранении указано неверное количество пластин: {progress.PlateCount}.");
        }

        PlateCountBox.Text = progress.PlateCount.ToString(CultureInfo.InvariantCulture);
        BuildDynamicInputs(progress.PlateCount);

        for (var index = 0; index < _positionBoxes.Count; index++)
        {
            _positionBoxes[index].Text = index < progress.Positions.Length
                ? progress.Positions[index]
                : TargetHole.ToString(CultureInfo.InvariantCulture);
        }

        foreach (var savedMove in progress.Moves)
        {
            var row = _moveRows.FirstOrDefault(candidate => candidate.Plate == savedMove.Plate);
            if (row is null)
            {
                continue;
            }

            row.DirectionBox.SelectedItem = string.Equals(savedMove.Direction, "A", StringComparison.OrdinalIgnoreCase)
                ? "A"
                : "D";

            for (var index = 0; index < row.LinkedTextBoxes.Count; index++)
            {
                row.LinkedTextBoxes[index].Text = index < savedMove.Linked.Length
                    ? savedMove.Linked[index]
                    : "";
            }
        }

        ResultText.Text = "";
        TraceText.Text = "";
        if (!silent)
        {
            SetStatus($"Прогресс загружен: {ProgressPath}", false);
        }

        return true;
    }

    private int ReadPlateCount()
    {
        var plateCount = ReadInt(PlateCountBox, "Количество пластин");
        if (plateCount is < 1 or > MaxPlateCount)
        {
            throw new InvalidOperationException($"Количество пластин должно быть от 1 до {MaxPlateCount}.");
        }

        return plateCount;
    }

    private static char GetSelectedDirection(ComboBox directionBox)
    {
        var text = (directionBox.SelectedItem as string ?? "D").Trim().ToUpperInvariant();
        return text == "A" ? 'A' : 'D';
    }

    private static int ReadInt(TextBox textBox, string fieldName)
    {
        if (!int.TryParse(textBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            throw new InvalidOperationException($"{fieldName}: нужно целое число.");
        }

        return value;
    }

    private static string FormatTraceColumns(LockSolution solution)
    {
        var lines = new List<string>
        {
            $"00. старт : {solution.Trace[0]}",
        };

        for (var index = 0; index < solution.Moves.Count; index++)
        {
            lines.Add($"{index + 1:00}. {solution.Moves[index],-5}: {solution.Trace[index + 1]}");
        }

        return FormatColumns(lines, rowsPerColumn: 18, columnWidth: 25);
    }

    private static string FormatGroupedMovesColumns(LockSolution solution)
    {
        if (solution.GroupedMoves.Count == 0)
        {
            return "Замок уже в целевом положении.";
        }

        var lines = new List<string>();
        for (var index = 0; index < solution.GroupedMoves.Count; index++)
        {
            var group = solution.GroupedMoves[index];
            var token = group.Count > 1
                ? $"{group.Move} x {group.Count}"
                : group.Move.ToString();
            lines.Add($"{index + 1:00}. {token}");
        }

        return FormatColumns(lines, rowsPerColumn: 10, columnWidth: 16);
    }

    private static string FormatColumns(IReadOnlyList<string> lines, int rowsPerColumn, int columnWidth)
    {
        if (lines.Count == 0)
        {
            return "";
        }

        var columnCount = (int)Math.Ceiling(lines.Count / (double)rowsPerColumn);
        var builder = new StringBuilder();
        for (var row = 0; row < rowsPerColumn; row++)
        {
            var hasAny = false;
            for (var column = 0; column < columnCount; column++)
            {
                var index = column * rowsPerColumn + row;
                if (index >= lines.Count)
                {
                    continue;
                }

                if (hasAny)
                {
                    builder.Append("  ");
                }

                builder.Append(lines[index].PadRight(columnWidth));
                hasAny = true;
            }

            if (hasAny)
            {
                builder.AppendLine();
            }
        }

        return builder.ToString().TrimEnd();
    }

    private void SetStatus(string message, bool isError)
    {
        StatusText.Text = message;
        StatusText.Foreground = isError
            ? new SolidColorBrush(Color.FromRgb(239, 126, 104))
            : new SolidColorBrush(Color.FromRgb(216, 179, 106));
    }

    private static string ProgressPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "GothicLockCalculator",
        "progress.json");

    private sealed record MoveRow(int Plate, ComboBox DirectionBox, IReadOnlyList<TextBox> LinkedTextBoxes);

    private sealed record SavedProgress(int Version, int PlateCount, string[] Positions, SavedMoveRow[] Moves);

    private sealed record SavedMoveRow(int Plate, string Direction, string[] Linked);
}
