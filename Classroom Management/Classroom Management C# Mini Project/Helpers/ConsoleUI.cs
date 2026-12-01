using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class ConsoleUI
    {
        // Автоматически включаем UTF-8 при первом обращении к ConsoleUI, чтобы работали ❖ и ◈
        static ConsoleUI()
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
                Console.InputEncoding = Encoding.UTF8;
            }
            catch { }
        }

        // ЗЕРКАЛЬНЫЕ КОЛОННЫ ПО КРАЯМ ОКНА
        private static readonly string[] LeftColumnArt =
        {
            "[grey]╔══════╗[/]",
            "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
            "[grey]╠══════╣[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [yellow]❖  ❖[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]╠══════╣[/]",
            "[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]",
            "[grey]╚══════╝[/]"
        };

        private static readonly string[] RightColumnArt =
        {
            "[grey]╔══════╗[/]",
            "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
            "[grey]╠══════╣[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [yellow]❖  ❖[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]",
            "[grey]║[/]  [yellow]║║[/]  [grey]║[/]",
            "[grey]╠══════╣[/]",
            "[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]",
            "[grey]╚══════╝[/]"
        };

        // 1. Заголовок
        public static void WriteHeader(string title, bool showCancelHint = false)
        {
            AnsiConsole.Write(new Rule($"[bold cyan]{title}[/]").RuleStyle("grey").Centered());
            if (showCancelHint)
            {
                WriteLine("[grey](Press ESC at any time to return to menu)[/]");
            }
            Console.WriteLine();
        }

        // 2. Таблица или панель в центре + узор с ❖ и ◈ вплотную по бокам
        public static void WriteWidget(IRenderable renderable)
        {
            int height = EstimateHeight(renderable);
            var leftPattern = new List<string>();
            var rightPattern = new List<string>();

            for (int i = 0; i < height; i++)
            {
                if (i == 0)
                {
                    leftPattern.Add("[grey]╔═╡[/] [yellow]❖[/]");
                    rightPattern.Add("[yellow]❖[/] [grey]╞═╗[/]");
                }
                else if (i == height - 1)
                {
                    leftPattern.Add("[grey]╚═╡[/] [yellow]❖[/]");
                    rightPattern.Add("[yellow]❖[/] [grey]╞═╝[/]");
                }
                else
                {
                    leftPattern.Add("[grey]║ │[/] [cyan]◈[/]");
                    rightPattern.Add("[cyan]◈[/] [grey]│ ║[/]");
                }
            }

            var grid = new Grid()
                .AddColumn(new GridColumn().NoWrap().PadRight(1))
                .AddColumn(new GridColumn().NoWrap())
                .AddColumn(new GridColumn().NoWrap().PadLeft(1));

            grid.AddRow(
                new Markup(string.Join("\n", leftPattern)),
                renderable,
                new Markup(string.Join("\n", rightPattern))
            );

            AnsiConsole.Write(Align.Center(grid));
        }

        // 3. Обычный текст по центру
        public static void WriteLine(string markupText = "")
        {
            if (string.IsNullOrEmpty(markupText))
            {
                Console.WriteLine();
                return;
            }

            AnsiConsole.Write(Align.Center(new Markup(markupText)));
        }

        // 4. Поле ввода по центру + отрисовка зеркальных колонн поверх готового экрана
        public static string Ask(string promptMarkup, bool allowCancel = true)
        {
            string plainText = RemoveMarkupTags(promptMarkup);
            int totalEstimatedWidth = plainText.Length + 6;
            int windowWidth = GetSafeWindowWidth();
            int leftPadding = Math.Max(0, (windowWidth - totalEstimatedWidth) / 2);

            AnsiConsole.Markup($"{new string(' ', leftPadding)}{promptMarkup}");
            DrawSideColumns();

            var input = new StringBuilder();
            while (true)
            {
                var keyInfo = Console.ReadKey(intercept: true);

                // Мастер-клавиша ESC — мгновенный выход в меню
                if (allowCancel && keyInfo.Key == ConsoleKey.Escape)
                {
                    Console.WriteLine();
                    Console.WriteLine();
                    WriteLine("[yellow]Operation cancelled. Returning to menu...[/]");
                    throw new OperationCancelledException();
                }

                // Подтверждение ввода (Enter)
                if (keyInfo.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return input.ToString().Trim();
                }

                // Удаление символа (Backspace)
                if (keyInfo.Key == ConsoleKey.Backspace)
                {
                    if (input.Length > 0)
                    {
                        input.Remove(input.Length - 1, 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                // Обычный печатный символ
                if (!char.IsControl(keyInfo.KeyChar))
                {
                    input.Append(keyInfo.KeyChar);
                    Console.Write(keyInfo.KeyChar);
                }
            }
        }

        // 5. Пауза по центру + отрисовка зеркальных колонн
        public static void Pause(string message = "[grey]Press any key to continue...[/]")
        {
            WriteLine(message);
            DrawSideColumns();
            Console.ReadKey(true);
            Console.Clear();
        }

        public static void WriteSuccess(string message) => WriteLine($"[green]{Markup.Escape(message)}[/]");
        public static void WriteError(string message) => WriteLine($"[red]{Markup.Escape(message)}[/]");

        private static void DrawSideColumns()
        {
            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();

            if (width < 75 || height < 14) return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            // Отступ 2 строки сверху (под заголовком) и 2 строки снизу — колонна растянется почти во весь экран
            int startTop = 2;
            int endBottom = height - 2;
            int totalHeight = endBottom - startTop;

            var columnLines = new List<string>
    {
        "[grey]╔══════╗[/]",
        "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
        "[grey]╠══════╣[/]"
    };

            // Середина генерируется динамически под текущую высоту окна
            int middleHeight = totalHeight - 6; // вычитаем 3 верхние и 3 нижние строки
            for (int i = 0; i < middleHeight; i++)
            {
                if (i == middleHeight / 2)
                {
                    columnLines.Add("[grey]║[/] [yellow]❖  ❖[/] [grey]║[/]");
                }
                else if (i % 4 == 1)
                {
                    columnLines.Add("[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]");
                }
                else
                {
                    columnLines.Add("[grey]║[/]  [yellow]║║[/]  [grey]║[/]");
                }
            }

            columnLines.Add("[grey]╠══════╣[/]");
            columnLines.Add("[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]");
            columnLines.Add("[grey]╚══════╝[/]");

            int leftMargin = 3;
            int rightMargin = width - 11;

            for (int i = 0; i < columnLines.Count; i++)
            {
                Console.SetCursorPosition(leftMargin, startTop + i);
                AnsiConsole.Markup(columnLines[i]);

                Console.SetCursorPosition(rightMargin, startTop + i);
                AnsiConsole.Markup(columnLines[i]);
            }

            Console.SetCursorPosition(savedLeft, savedTop);
        }

        private static int EstimateHeight(IRenderable renderable)
        {
            var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var segments = renderable.Render(options, Math.Max(20, GetSafeWindowWidth() - 30));
            int lines = 1;
            foreach (var segment in segments)
            {
                if (segment.IsLineBreak) lines++;
            }
            return Math.Max(2, lines);
        }

        private static string RemoveMarkupTags(string text)
        {
            var sb = new StringBuilder(text.Length);
            bool insideTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '[')
                {
                    if (i + 1 < text.Length && text[i + 1] == '[') { sb.Append('['); i++; continue; }
                    insideTag = true;
                    continue;
                }
                if (c == ']' && insideTag) { insideTag = false; continue; }
                if (!insideTag) sb.Append(c);
            }
            return sb.ToString();
        }

        private static int GetSafeWindowWidth()
        {
            try { return Console.WindowWidth > 0 ? Console.WindowWidth : 80; }
            catch { return 80; }
        }

        private static int GetSafeWindowHeight()
        {
            try { return Console.WindowHeight > 0 ? Console.WindowHeight : 25; }
            catch { return 25; }
        }
        public static T SelectFromTable<T>(List<(T Value, string Key, string Description)> items) where T : notnull
        {
            int selectedIndex = 0;
            int tableTop = Console.CursorTop;

            Console.CursorVisible = false;
            try
            {
                DrawSideColumns();

                while (true)
                {
                    Console.SetCursorPosition(0, tableTop);

                    var menuTable = new Table()
                        .Border(TableBorder.Rounded)
                        .BorderColor(Color.Grey)
                        .HideHeaders();

                    menuTable.AddColumn("Option");
                    menuTable.AddColumn("Description");

                    for (int i = 0; i < items.Count; i++)
                    {
                        bool isSelected = i == selectedIndex;
                        var item = items[i];

                        string keyColor = item.Key == "0" ? "red" : "yellow";
                        string descColor = item.Key == "0" ? "white" : "cyan";

                        if (isSelected)
                        {
                            menuTable.AddRow(
                                $"[black on cyan] > {item.Key} [/]",
                                $"[bold cyan]{item.Description}[/]"
                            );
                        }
                        else
                        {
                            menuTable.AddRow(
                                $"[{keyColor}]   {item.Key} [/]",
                                $"[{descColor}]{item.Description}[/]"
                            );
                        }
                    }

                    // Собираем тот же Grid с узорами ❖ и ◈, но рисуем его через WriteWidgetInPlace без затирания боков
                    int height = EstimateHeight(menuTable);
                    var leftPattern = new List<string>();
                    var rightPattern = new List<string>();
                    for (int i = 0; i < height; i++)
                    {
                        if (i == 0) { leftPattern.Add("[grey]╔═╡[/] [yellow]❖[/]"); rightPattern.Add("[yellow]❖[/] [grey]╞═╗[/]"); }
                        else if (i == height - 1) { leftPattern.Add("[grey]╚═╡[/] [yellow]❖[/]"); rightPattern.Add("[yellow]❖[/] [grey]╞═╝[/]"); }
                        else { leftPattern.Add("[grey]║ │[/] [cyan]◈[/]"); rightPattern.Add("[cyan]◈[/] [grey]│ ║[/]"); }
                    }

                    var grid = new Grid()
                        .AddColumn(new GridColumn().NoWrap().PadRight(1))
                        .AddColumn(new GridColumn().NoWrap())
                        .AddColumn(new GridColumn().NoWrap().PadLeft(1));

                    grid.AddRow(
                        new Markup(string.Join("\n", leftPattern)),
                        menuTable,
                        new Markup(string.Join("\n", rightPattern))
                    );

                    WriteWidgetInPlace(grid);
                    Console.WriteLine();
                    WriteWidgetInPlace(new Markup("[grey]Use ↑/↓ arrows to navigate and press Enter (or number key)[/]"));

                    var keyInfo = Console.ReadKey(intercept: true);

                    if (keyInfo.Key == ConsoleKey.UpArrow)
                    {
                        selectedIndex = (selectedIndex - 1 + items.Count) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.DownArrow)
                    {
                        selectedIndex = (selectedIndex + 1) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.Enter)
                    {
                        Console.WriteLine();
                        return items[selectedIndex].Value;
                    }
                    else
                    {
                        string pressedChar = keyInfo.KeyChar.ToString();
                        int directIndex = items.FindIndex(x => x.Key.Equals(pressedChar, StringComparison.OrdinalIgnoreCase));
                        if (directIndex != -1)
                        {
                            Console.WriteLine();
                            return items[directIndex].Value;
                        }
                    }
                }
            }
            finally
            {
                Console.CursorVisible = true;
            }
        }
        private static void WriteWidgetInPlace(IRenderable renderable)
        {
            int windowWidth = GetSafeWindowWidth();
            var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var lines = renderable.Render(options, Math.Max(20, windowWidth - 28));

            // Считаем реальную ширину виджета по первой строке
            int widgetWidth = 0;
            int currentLineWidth = 0;
            foreach (var segment in lines)
            {
                if (segment.IsLineBreak)
                {
                    if (currentLineWidth > widgetWidth) widgetWidth = currentLineWidth;
                    currentLineWidth = 0;
                }
                else
                {
                    currentLineWidth += segment.CellCount();
                }
            }
            if (currentLineWidth > widgetWidth) widgetWidth = currentLineWidth;

            int leftPadding = Math.Max(12, (windowWidth - widgetWidth) / 2);
            int startTop = Console.CursorTop;
            int lineIndex = 0;

            Console.SetCursorPosition(leftPadding, startTop);
            foreach (var segment in lines)
            {
                if (segment.IsLineBreak)
                {
                    lineIndex++;
                    Console.SetCursorPosition(leftPadding, startTop + lineIndex);
                }
                else
{
                    AnsiConsole.Write(new Text(segment.Text, segment.Style));
                }
            }
            Console.WriteLine();
        }
        public class OperationCancelledException : Exception { }
    }
}