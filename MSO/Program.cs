namespace MSO
{

    public enum Direction
    {
        North,
        East,
        South,
        West
    }

    public class Character
    {
        public int X { get; private set; }
        public int Y { get; private set; }
        public Direction Facing { get; private set; } = Direction.East;

        public void Move(int steps)
        {
            switch (Facing)
            {
                case Direction.North:
                    Y += steps;
                    break;
                case Direction.South:
                    Y -= steps;
                    break;
                case Direction.East:
                    X += steps;
                    break;
                case Direction.West:
                    X -= steps;
                    break;
            }

            Console.WriteLine($"Move {steps}");
        }

        public void TurnLeft()
        {
            Facing = (Direction)(((int)Facing + 3) % 4);
            Console.WriteLine("Turn left");
        }

        public void TurnRight()
        {
            Facing = (Direction)(((int)Facing + 1) % 4);
            Console.WriteLine("Turn right");
        }

        public override string ToString()
        {
            return $"({X},{Y}) facing {Facing.ToString().ToLower()}";
        }
    }

    public interface ICommand
    {
        void Execute(Character c);
        int CountCommands();
        int CountRepeats();
        int GetMaxNestingLevel();
    }

    public class MoveCommand : ICommand
    {
        public MoveCommand(int steps)
        {
            Steps = steps;
        }

        public int Steps { get; }

        public void Execute(Character c)
        {
            c.Move(Steps);
        }

        public int CountCommands()
        {
            return 1;
        }

        public int CountRepeats()
        {
            return 0;
        }

        public int GetMaxNestingLevel()
        {
            return 0;
        }
    }

    public class TurnCommand : ICommand
    {
        public TurnCommand(bool right)
        {
            Right = right;
        }

        public bool Right { get; }

        public void Execute(Character c)
        {
            if (Right) c.TurnRight();
            else c.TurnLeft();
        }

        public int CountCommands()
        {
            return 1;
        }

        public int CountRepeats()
        {
            return 0;
        }

        public int GetMaxNestingLevel()
        {
            return 0;
        }
    }

    public class RepeatCommand : ICommand
    {
        public RepeatCommand(int times, List<ICommand> commands)
        {
            Times = times;
            Commands = commands ?? new List<ICommand>();
        }

        public int Times { get; }
        public List<ICommand> Commands { get; }

        public void Execute(Character c)
        {
            for (var i = 0; i < Times; i++)
                foreach (var cmd in Commands)
                    cmd.Execute(c);
        }

        public int CountCommands()
        {
            return 1 + Commands.Sum(c => c.CountCommands());
        }

        public int CountRepeats()
        {
            return 1 + Commands.Sum(c => c.CountRepeats());
        }

        public int GetMaxNestingLevel()
        {
            if (Commands == null || Commands.Count == 0)
                return 1;

            return 1 + Commands.Max(c => c.GetMaxNestingLevel());
        }
    }

    public class ProgramEntity
    {
        public ProgramEntity(string name, List<ICommand> commands)
        {
            Name = name;
            Commands = commands;
        }

        public string Name { get; }
        public List<ICommand> Commands { get; }

        public void Execute()
        {
            Console.WriteLine($"\nExecuting program \"{Name}\":\n");
            var c = new Character();
            foreach (var cmd in Commands)
                cmd.Execute(c);
            Console.WriteLine($"\nEnd state {c}");
        }

        public void PrintMetrics()
        {
            var total = Commands.Sum(c => c.CountCommands());
            var repeats = Commands.Sum(c => c.CountRepeats());
            var nesting = 0;

            if (Commands.Any())
                nesting = Commands.Max(c => c.GetMaxNestingLevel());

            Console.WriteLine($"Program \"{Name}\" metrics:");
            Console.WriteLine($" - Commands: {total}");
            Console.WriteLine($" - Repeats: {repeats}");
            Console.WriteLine($" - Max nesting: {nesting}");
        }
    }

    public static class ProgramImporter
    {
        public static ProgramEntity Import(string path)
        {
            var lines = File.ReadAllLines(path)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToList();

            var (commands, _) = ParseCommands(lines, 0, 0);
            return new ProgramEntity(Path.GetFileNameWithoutExtension(path), commands);
        }

        private static (List<ICommand> commands, int nextLine) ParseCommands(List<string> lines, int startIndex,
            int baseIndent)
        {
            List<ICommand> result = new();
            var i = startIndex;

            while (i < lines.Count)
            {
                var line = lines[i];
                var indent = CountIndent(line);

                if (indent < baseIndent)
                    break;

                if (indent > baseIndent && baseIndent == 0)
                {
                    indent = baseIndent;
                }
                else if (indent > baseIndent)
                {
                    i++;
                    continue;
                }

                line = line.Trim();

                if (line.StartsWith("Move"))
                {
                    var steps = int.Parse(line.Split(' ')[1]);
                    result.Add(new MoveCommand(steps));
                    i++;
                }
                else if (line.StartsWith("Turn"))
                {
                    var right = line.EndsWith("right");
                    result.Add(new TurnCommand(right));
                    i++;
                }
                else if (line.StartsWith("Repeat"))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    int times = int.Parse(parts[1]);
                    int nextLineIndex = i + 1;

                    // Find first line that is more indented → that defines the nested block level
                    int nestedIndent = -1;
                    for (int j = nextLineIndex; j < lines.Count; j++)
                    {
                        int nextIndent = CountIndent(lines[j]);
                        if (string.IsNullOrWhiteSpace(lines[j])) continue;
                        if (nextIndent > baseIndent)
                        {
                            nestedIndent = nextIndent;
                            break;
                        }
                        if (nextIndent == baseIndent)
                            break; // No nested block found
                    }

                    if (nestedIndent == -1)
                    {
                        result.Add(new RepeatCommand(times, new List<ICommand>()));
                        i++;
                    }
                    else
                    {
                        var (nested, next) = ParseCommands(lines, nextLineIndex, nestedIndent);
                        result.Add(new RepeatCommand(times, nested));
                        i = next;
                    }
                }
                else
                {
                    throw new Exception($"Invalid command at line {i + 1}: {line}");
                }
            }

            return (result, i);
        }

        private static int CountIndent(string line)
        {
            int count = 0;
            foreach (var c in line)
            {
                if (c == ' ') count++;
                else if (c == '\t') count += 4; // treat tabs as 4 spaces
                else break;
            }
            return count;
        }
    }

    public static class ProgramExamples
    {
        public static ProgramEntity BasicExample()
        {
            return new ProgramEntity("Rectangle1", new List<ICommand>
        {
            new MoveCommand(15),
            new TurnCommand(true),
            new MoveCommand(5),
            new TurnCommand(true),
            new MoveCommand(10),
            new TurnCommand(false),
            new MoveCommand(15),
            new TurnCommand(true)
        });
        }

        public static ProgramEntity AdvancedExample()
        {
            return new ProgramEntity("Rectangle2", new List<ICommand>
        {
            new RepeatCommand(3, new List<ICommand>
            {
                new MoveCommand(10),
                new TurnCommand(true)
            }),
            new MoveCommand(10),
            new TurnCommand(false),
            new MoveCommand(5)
        });
        }

        public static ProgramEntity ExpertExample()
        {
            return new ProgramEntity("Random", new List<ICommand>
        {
            new MoveCommand(5),
            new TurnCommand(false),
            new TurnCommand(false),
            new MoveCommand(3),
            new TurnCommand(true),
            new RepeatCommand(3, new List<ICommand>
            {
                new MoveCommand(1),
                new TurnCommand(true),
                new RepeatCommand(5, new List<ICommand>
                {
                    new MoveCommand(2)
                })
            })
        });
        }
    }

    internal class Program
    {
        private static void Main()
        {
            Console.WriteLine("Choose a program type:");
            Console.WriteLine("1. Basic example");
            Console.WriteLine("2. Advanced example");
            Console.WriteLine("3. Expert example");
            Console.WriteLine("4. Import from file");

            var choice = int.Parse(Console.ReadLine() ?? "1");
            var program = choice switch
            {
                1 => ProgramExamples.BasicExample(),
                2 => ProgramExamples.AdvancedExample(),
                3 => ProgramExamples.ExpertExample(),
                4 => ImportFromFile(),
                _ => ProgramExamples.BasicExample()
            };

            Console.WriteLine("\nDo you want to:");
            Console.WriteLine("1. Execute program");
            Console.WriteLine("2. Show metrics");
            var action = int.Parse(Console.ReadLine() ?? "1");

            if (action == 1) program.Execute();
            else program.PrintMetrics();
        }

        private static ProgramEntity ImportFromFile()
        {
            Console.Write("Enter file path: ");
            var path = Console.ReadLine();
            return ProgramImporter.Import(path);
        }
    }
}