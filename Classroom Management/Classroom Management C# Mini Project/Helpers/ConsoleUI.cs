using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class ConsoleUI
    {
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
            AnsiConsole.Write(Align.Center(grid));
        }

        // 3. Renders centered markup text or an empty line
        public static void WriteLine(string markupText = "")
        {
            if (string.IsNullOrEmpty(markupText))
            {
                Console.WriteLine();
                return;
            }

            AnsiConsole.Write(Align.Center(new Markup(markupText)));
        }

        // 4. Displays a centered input prompt, draws side columns, and supports ESC cancellation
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

        // 5. Displays a centered pause prompt with side columns and clears the screen on key press
        public static void Pause(string message = "[grey]Press any key to continue...[/]")
        {
            WriteLine(message);
            DrawSideColumns();
            Console.ReadKey(true);
            Console.Clear();
        }

        // 6. Displays a centered green success message
        public static void WriteSuccess(string message) => WriteLine($"[green]{Markup.Escape(message)}[/]");

        // 7. Displays a centered red error message
        public static void WriteError(string message) => WriteLine($"[red]{Markup.Escape(message)}[/]");

        // 8. Interactive table menu supporting Up/Down arrow navigation, Enter, and direct number keys
        public static T SelectFromTable<T>(List<(T Value, string Key, string Description)> items) where T : notnull
        {
            int selectedIndex = 0;
            int tableTop = Console.CursorTop;

            Console.CursorVisible = false;
            try
            {
                // Draw outer side columns once before the loop to prevent flickering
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

                    var grid = BuildDecoratedGrid(menuTable);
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

            // Calculate the actual maximum width of the rendered widget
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

        // Draws mirrored decorative columns along the left and right edges of the console window
        private static void DrawSideColumns()
        {
            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();

            if (width < 75 || height < 14) return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            // 2-row margin from top (below header) and bottom so columns span nearly the full screen
            int startTop = 2;
            int endBottom = height - 2;
            int totalHeight = endBottom - startTop;

            var columnLines = new List<string>
            {
                "[grey]╔══════╗[/]",
                "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
                "[grey]╠══════╣[/]"
            };

            // Dynamically generate the middle section based on current window height
            int middleHeight = totalHeight - 6; // Subtract 3 top and 3 bottom rows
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