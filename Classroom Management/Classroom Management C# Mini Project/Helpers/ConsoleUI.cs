using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class ConsoleUI
    {
        private static int _columnsStartTop = -1;
        private static int _columnsBottomRow = -1;
        private static int _lastCursorTop = -1;
        private static int _columnPatternStep = 0;

        // Automatically enable UTF-8 on first access to ConsoleUI so symbols like ❖ and ◈ render properly
        static ConsoleUI()
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
                Console.InputEncoding = Encoding.UTF8;
            }
            catch { }
        }

        // Completely clears both the visible viewport and the terminal scrollback buffer
        public static void ClearScreen()
        {
            try
            {
                Console.Clear();
                Console.Write("\x1b[2J\x1b[3J\x1b[H");
                Console.SetCursorPosition(0, 0);
            }
            catch
            {
                Console.Clear();
            }

            _columnsStartTop = -1;
            _columnsBottomRow = -1;
            _lastCursorTop = -1;
            _columnPatternStep = 0;
        }

        // 1. Renders a centered header rule with an optional ESC cancellation hint
        public static void WriteHeader(string title, bool showCancelHint = false)
        {
            AnsiConsole.Write(new Rule($"[bold cyan]{title}[/]").RuleStyle("grey").Centered());
            if (showCancelHint)
            {
                WriteLine("[grey](Press ESC at any time to return to menu)[/]");
            }
            Console.WriteLine();
        }

        // 2. Renders a table or panel centered on screen with decorative side patterns (❖ and ◈)
        public static void WriteWidget(IRenderable renderable)
        {
            var grid = BuildDecoratedGrid(renderable);
            WriteWidgetInPlace(grid);
            ExtendSideColumnsIfNeeded();
        }

        // 3. Renders centered markup text without overwriting outer side columns
        public static void WriteLine(string markupText = "")
        {
            if (string.IsNullOrEmpty(markupText))
            {
                Console.WriteLine();
                return;
            }

            WriteWidgetInPlace(new Markup(markupText));
        }

        // 4. Displays a centered input prompt, extends side columns smoothly on scroll, and supports ESC cancellation
        public static string Ask(string promptMarkup, bool allowCancel = true)
        {
            ExtendSideColumnsIfNeeded();

            string plainText = RemoveMarkupTags(promptMarkup);
            int totalEstimatedWidth = plainText.Length + 6;
            int windowWidth = GetSafeWindowWidth();
            int leftPadding = Math.Max(12, (windowWidth - totalEstimatedWidth) / 2);

            Console.SetCursorPosition(leftPadding, Console.CursorTop);
            AnsiConsole.Markup(promptMarkup);

            var input = new StringBuilder();
            while (true)
            {
                var keyInfo = Console.ReadKey(intercept: true);

                // Master ESC key — instant return to menu
                if (allowCancel && keyInfo.Key == ConsoleKey.Escape)
                {
                    Console.WriteLine();
                    Console.WriteLine();
                    WriteLine("[yellow]Operation cancelled. Returning to menu...[/]");
                    throw new OperationCancelledException();
                }

                // Confirm input (Enter)
                if (keyInfo.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    ExtendSideColumnsIfNeeded();
                    return input.ToString().Trim();
                }

                // Delete character (Backspace)
                if (keyInfo.Key == ConsoleKey.Backspace)
                {
                    if (input.Length > 0)
                    {
                        input.Remove(input.Length - 1, 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                // Standard printable character
                if (!char.IsControl(keyInfo.KeyChar))
                {
                    input.Append(keyInfo.KeyChar);
                    Console.Write(keyInfo.KeyChar);
                }
            }
        }

        // 5. Displays a centered pause prompt and clears the screen + scrollback on key press
        public static void Pause(string message = "[grey]Press any key to continue...[/]")
        {
            ExtendSideColumnsIfNeeded();
            WriteLine(message);
            Console.ReadKey(true);
            ClearScreen();
        }

        // 6. Displays a centered green success message
        public static void WriteSuccess(string message) => WriteLine($"[green]{Markup.Escape(message)}[/]");

        // 7. Displays a centered red error message
        public static void WriteError(string message) => WriteLine($"[red]{Markup.Escape(message)}[/]");

        // 8. Interactive table menu supporting Up/Down arrow navigation, Enter, multi-digit number keys, and optional ESC cancel
        public static T SelectFromTable<T>(List<(T Value, string Key, string Description)> items, bool allowCancel = false) where T : notnull
        {
            int selectedIndex = 0;
            int tableTop = Console.CursorTop;
            var keyBuffer = new StringBuilder();
            DateTime lastKeyTime = DateTime.MinValue;

            Console.CursorVisible = false;
            try
            {
                // Draw outer side columns if not yet present, otherwise extend existing ones downward
                if (_columnsStartTop < 0)
                {
                    _columnsBottomRow = -1;
                    _lastCursorTop = -1;
                    _columnPatternStep = 0;
                    DrawSideColumns();
                }
                else
                {
                    ExtendSideColumnsIfNeeded();
                }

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
                                $"[black on cyan] > {item.Key,2} [/]",
                                $"[bold cyan]{item.Description}[/]"
                            );
                        }
                        else
                        {
                            menuTable.AddRow(
                                $"[{keyColor}]   {item.Key,2} [/]",
                                $"[{descColor}]{item.Description}[/]"
                            );
                        }
                    }

                    var grid = BuildDecoratedGrid(menuTable);
                    WriteWidgetInPlace(grid);
                    Console.WriteLine();
                    WriteWidgetInPlace(new Markup("[grey]Use ↑/↓ arrows to navigate and press Enter (or number key)[/]"));
                    ExtendSideColumnsIfNeeded();

                    // If a prefix like "1" is waiting for a second digit (e.g., "10", "11"), wait briefly before auto-confirming "1"
                    if (keyBuffer.Length > 0)
                    {
                        int waitMs = 800;
                        bool secondKeyPressed = false;
                        var deadline = DateTime.UtcNow.AddMilliseconds(waitMs);

                        while (DateTime.UtcNow < deadline)
                        {
                            if (Console.KeyAvailable)
                            {
                                secondKeyPressed = true;
                                break;
                            }
                            System.Threading.Thread.Sleep(15);
                        }

                        if (!secondKeyPressed)
                        {
                            string bufferedKey = keyBuffer.ToString();
                            keyBuffer.Clear();
                            int exactIndex = items.FindIndex(x => x.Key.Equals(bufferedKey, StringComparison.OrdinalIgnoreCase));
                            if (exactIndex != -1)
                            {
                                Console.WriteLine();
                                return items[exactIndex].Value;
                            }
                        }
                    }

                    var keyInfo = Console.ReadKey(intercept: true);

                    if (allowCancel && keyInfo.Key == ConsoleKey.Escape)
                    {
                        keyBuffer.Clear();
                        Console.WriteLine();
                        Console.WriteLine();
                        WriteLine("[yellow]Operation cancelled. Returning to menu...[/]");
                        throw new OperationCancelledException();
                    }
                    else if (keyInfo.Key == ConsoleKey.UpArrow)
                    {
                        keyBuffer.Clear();
                        selectedIndex = (selectedIndex - 1 + items.Count) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.DownArrow)
                    {
                        keyBuffer.Clear();
                        selectedIndex = (selectedIndex + 1) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.Enter)
                    {
                        keyBuffer.Clear();
                        Console.WriteLine();
                        return items[selectedIndex].Value;
                    }
                    else if (!char.IsControl(keyInfo.KeyChar))
                    {
                        if ((DateTime.UtcNow - lastKeyTime).TotalMilliseconds > 600)
                        {
                            keyBuffer.Clear();
                        }

                        keyBuffer.Append(keyInfo.KeyChar);
                        lastKeyTime = DateTime.UtcNow;

                        string currentInput = keyBuffer.ToString();
                        int exactMatchIndex = items.FindIndex(x => x.Key.Equals(currentInput, StringComparison.OrdinalIgnoreCase));
                        bool hasLongerPrefixMatch = items.Exists(x =>
                            x.Key.Length > currentInput.Length &&
                            x.Key.StartsWith(currentInput, StringComparison.OrdinalIgnoreCase));

                        if (exactMatchIndex != -1)
                        {
                            selectedIndex = exactMatchIndex;

                            // Trigger immediately if no longer item keys start with this prefix (e.g., "2", "10", "11", or "1" in a 9-item menu)
                            if (!hasLongerPrefixMatch)
                            {
                                keyBuffer.Clear();
                                Console.WriteLine();
                                return items[exactMatchIndex].Value;
                            }
                        }
                        else if (!hasLongerPrefixMatch)
                        {
                            keyBuffer.Clear();
                        }
                    }
                }
            }
            finally
            {
                Console.CursorVisible = true;
            }
        }

        // Wraps a renderable widget inside a 3-column Grid with decorative side borders
        private static Grid BuildDecoratedGrid(IRenderable renderable)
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

            return grid;
        }

        // Renders a widget centered in place without overwriting outer screen margins
        private static void WriteWidgetInPlace(IRenderable renderable)
        {
            int windowWidth = GetSafeWindowWidth();
            var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var lines = renderable.Render(options, Math.Max(20, windowWidth - 28));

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

            int leftPadding = Math.Max(12, Math.Min(windowWidth - 1, (windowWidth - widgetWidth) / 2));

            Console.SetCursorPosition(leftPadding, Console.CursorTop);
            foreach (var segment in lines)
            {
                if (segment.IsLineBreak)
                {
                    Console.WriteLine();
                    Console.SetCursorPosition(leftPadding, Console.CursorTop);
                }
                else
                {
                    AnsiConsole.Write(new Text(segment.Text, segment.Style));
                }
            }
            Console.WriteLine();
        }

        // Draws mirrored decorative columns once along the left and right edges of the console window
        private static void DrawSideColumns()
        {
            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();

            if (width < 75 || height < 14) return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            int startTop = 2;
            int totalHeight = height - 4;
            if (totalHeight < 8) return;

            var columnLines = new List<string>
            {
                "[grey]╔══════╗[/]",
                "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
                "[grey]╠══════╣[/]"
            };

            int middleHeight = totalHeight - 6;
            for (int i = 0; i < middleHeight; i++)
            {
                columnLines.Add(GetColumnMiddleSegment(_columnPatternStep++));
            }

            columnLines.Add("[grey]╠══════╣[/]");
            columnLines.Add("[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]");
            columnLines.Add("[grey]╚══════╝[/]");

            int leftMargin = 3;
            int rightMargin = width - 11;

            for (int i = 0; i < columnLines.Count; i++)
            {
                int targetRow = startTop + i;
                if (targetRow >= Console.BufferHeight) break;

                Console.SetCursorPosition(leftMargin, targetRow);
                AnsiConsole.Markup(columnLines[i]);

                Console.SetCursorPosition(rightMargin, targetRow);
                AnsiConsole.Markup(columnLines[i]);
            }

            _columnsStartTop = startTop;
            _columnsBottomRow = startTop + columnLines.Count - 1;

            Console.SetCursorPosition(savedLeft, savedTop);
        }

        // Seamlessly extends the existing side columns downward with continuous pattern alternation on scroll
        private static void ExtendSideColumnsIfNeeded()
        {
            if (_columnsStartTop < 0 || _columnsBottomRow < 0) return;

            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();
            if (width < 75 || height < 14) return;

            int windowTop = 0;
            try { windowTop = Console.WindowTop; } catch { }

            int viewportBottomCapRow = Math.Min(Console.BufferHeight - 1, windowTop + height - 2);
            int currentCursorTop = Console.CursorTop;

            bool scrolledAtBottom = (currentCursorTop >= Console.BufferHeight - 2 && _lastCursorTop >= Console.BufferHeight - 2);
            _lastCursorTop = currentCursorTop;

            if (!scrolledAtBottom && viewportBottomCapRow <= _columnsBottomRow)
                return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            int leftMargin = 3;
            int rightMargin = width - 11;

            // Only replace the 3 rows that previously held the bottom cap so earlier rows keep their pattern
            int newMiddleEndRow = viewportBottomCapRow - 3;
            int rewriteFromRow = newMiddleEndRow - 2;

            for (int row = rewriteFromRow; row <= newMiddleEndRow; row++)
            {
                if (row < _columnsStartTop + 3) continue;

                string segment = GetColumnMiddleSegment(_columnPatternStep++);

                Console.SetCursorPosition(leftMargin, row);
                AnsiConsole.Markup(segment);

                Console.SetCursorPosition(rightMargin, row);
                AnsiConsole.Markup(segment);
            }

            string[] bottomCap =
            {
                "[grey]╠══════╣[/]",
                "[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]",
                "[grey]╚══════╝[/]"
            };

            for (int i = 0; i < bottomCap.Length; i++)
            {
                int row = newMiddleEndRow + 1 + i;
                if (row >= Console.BufferHeight) break;

                Console.SetCursorPosition(leftMargin, row);
                AnsiConsole.Markup(bottomCap[i]);

                Console.SetCursorPosition(rightMargin, row);
                AnsiConsole.Markup(bottomCap[i]);
            }

            _columnsBottomRow = viewportBottomCapRow;
            Console.SetCursorPosition(savedLeft, savedTop);
        }

        // Returns a repeating middle pattern line for the decorative side columns
        private static string GetColumnMiddleSegment(int index)
        {
            if (index % 8 == 4)
                return "[grey]║[/] [yellow]❖  ❖[/] [grey]║[/]";
            if (index % 4 == 1)
                return "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]";
            return "[grey]║[/]  [yellow]║║[/]  [grey]║[/]";
        }

        // Estimates the rendered line height of a Spectre.Console widget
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

        // Strips Spectre.Console markup tags to measure plain text length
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

        // Safely retrieves the current console window width with a fallback default
        private static int GetSafeWindowWidth()
        {
            try { return Console.WindowWidth > 0 ? Console.WindowWidth : 80; }
            catch { return 80; }
        }

        // Safely retrieves the current console window height with a fallback default
        private static int GetSafeWindowHeight()
        {
            try { return Console.WindowHeight > 0 ? Console.WindowHeight : 25; }
            catch { return 25; }
        }

        // Custom exception thrown when the user presses ESC to abort an input operation
        public class OperationCancelledException : Exception { }
    }
}