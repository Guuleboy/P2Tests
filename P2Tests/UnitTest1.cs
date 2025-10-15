using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using Xunit;
using MSO;

namespace MSOTests
{
    public class CharacterTest
    {
        [Fact]
        public void TurnLeft_FromStartPos ()
        {
            var c = new Character ();

            c.TurnLeft ();

            Assert.Equal(c.Facing, Direction.North);


        }

        [Fact]
        public void TurnRight_FromStartPos ()
        {
            var c = new Character ();

            c.TurnRight ();

            Assert.Equal (c.Facing, Direction.South);
        }



        [Fact]
        public void Movement()
        {
            var c = new Character();

            c.Move(1);

            Assert.Equal(1, c.X);
            Assert.Equal(0, c.Y);
            Assert.Equal(Direction.East, c.Facing);
        }

        [Theory]

        [InlineData(Direction.North, 0, 1)]
        [InlineData(Direction.South, 0, -1)]
        [InlineData(Direction.East, 1, 0)]
        [InlineData(Direction.West, -1, 0)]
        public void MoveInAllDirections (Direction direction, int ExpX, int ExpY)
        {
            var c = new Character ();

            while (c.Facing != direction)
            {
                c.TurnLeft ();
            }

            c.Move (1);

            Assert.Equal(ExpX, c.X);
            Assert.Equal(ExpY, c.Y);
        }
    }

    public class CommandTests
    {
        [Fact]
        public void MovementCommand()
        {
            var c = new Character ();
            var cmd = new MoveCommand(1);

            cmd.Execute(c);

            Assert.Equal(1, c.X);
            Assert.Equal(0, c.Y);
        }

        [Fact]
        public void TurnLeftCommand()
        {
            var c = new Character ();
            var cmd = new TurnCommand(true);

            cmd.Execute(c);

            Assert.Equal(c.Facing, Direction.South);
        }

        [Fact]
        public void TurnRightCommand()
        {
            var c = new Character ();
            var cmd = new TurnCommand(false);

            cmd.Execute(c);

            Assert.Equal(c.Facing, Direction.North);
        }

        [Fact]

        public void RepeatCommand ()
        {
            var c = new Character();
            var cmds = new List<ICommand>
            {
                new MoveCommand(1), new TurnCommand (true)
            };

            var cmd = new RepeatCommand(2, cmds);
            cmd.Execute(c);

            Assert.Equal (c.Facing, Direction.West);
            Assert.Equal(c.X, 1);
            Assert.Equal(c.Y, -1);
        }
    }

    public class ProgramEntityTest
    {
        [Fact]
        public void Execute()
        {
            var commands = new List<ICommand>
            {
                new MoveCommand(3),
                new TurnCommand(true),
                new MoveCommand(2),
                new TurnCommand(false)
            };
            
            var program = new ProgramEntity("Test", commands);

            var character = new Character();

            foreach (var cmd in program.Commands)
                cmd.Execute(character);

            Assert.Equal(3, character.X);
            Assert.Equal(-2, character.Y);
            Assert.Equal(Direction.East, character.Facing);
        }
        
        [Fact]
        public void Metrics()
        {
            var commands = new List<ICommand>
            {
                new MoveCommand(3),
                new TurnCommand(true),
                new MoveCommand(2),
            };
            
            var program = new ProgramEntity("MetricsTest", commands);

            
            int totalCommands = program.Commands.Sum(c => c.CountCommands());
            int totalRepeats = program.Commands.Sum(c => c.CountRepeats());
            int maxNesting = program.Commands.Any() ? program.Commands.Max(c => c.GetMaxNestingLevel()) : 0;

            Assert.Equal(3, totalCommands);
            Assert.Equal(0, totalRepeats);
            Assert.Equal(0, maxNesting);
        }

        [Fact]
        public void NestedMetrics()
        {
            var nestedRepeat = new RepeatCommand(2, new List<ICommand> { new MoveCommand(1) });
            var outerRepeat = new RepeatCommand(3, new List<ICommand> { nestedRepeat, new TurnCommand(true) });
            var program = new ProgramEntity("NestedMetrics", new List<ICommand> { outerRepeat });

            int totalCommands = program.Commands.Sum(c => c.CountCommands());
            int totalRepeats = program.Commands.Sum(c => c.CountRepeats());
            int maxNesting = program.Commands.Any() ? program.Commands.Max(c => c.GetMaxNestingLevel()) : 0;

            Assert.Equal(4, totalCommands); // outerRepeat(1) + nestedMove(1) + nestedRepeat(1) + TurnCommand(1)
            Assert.Equal(2, totalRepeats);  // outer + inner repeat
            Assert.Equal(2, maxNesting);
        }
    }

    public class ProgramImporterTest
    {
        [Fact]
        public void ImportValidFile()
        {
            string path = "Program.txt";
            File.WriteAllText(path,
                @"Move 10
                        Turn Right
                        Move 5
                        Turn Left");
            
            var program = ProgramImporter.Import(path);
            
            Assert.Equal("Program", program.Name);
            Assert.Equal(4, program.Commands.Count);
            Assert.IsType<MoveCommand>(program.Commands[0]);
            Assert.IsType<TurnCommand>(program.Commands[1]);
        }

        [Fact]
        public void ImportRepeat()
        {
            string path = "repeatProgram.txt";
            File.WriteAllText(path, 
                @"Repeat 2
                              Move 3
                              Turn Right
                          Move 1");
            
            var program = ProgramImporter.Import(path);
            
            Assert.Equal("repeatProgram", program.Name);
            Assert.Equal(2, program.Commands.Count);

            var repeat = Assert.IsType<RepeatCommand>(program.Commands[0]);
            Assert.Equal(2, repeat.Times);
            Assert.Equal(2, repeat.Commands.Count);
            Assert.IsType<MoveCommand>(repeat.Commands[0]);
            Assert.IsType<TurnCommand>(repeat.Commands[1]);
        }

        [Fact]
        public void ImportNested()
        {
            string path = "nestedProgram.txt";
            File.WriteAllText(path, 
                @"Repeat 2 times
                              Move 1
                              Repeat 3 times
                                  Move 2
                          Turn left");
            
            var program = ProgramImporter.Import(path);
            Assert.Equal("nestedProgram", program.Name);
            Assert.Equal(2, program.Commands.Count);

            var outerRepeat = Assert.IsType<RepeatCommand>(program.Commands[0]);
            Assert.Equal(2, outerRepeat.Times);

            var innerRepeat = Assert.IsType<RepeatCommand>(outerRepeat.Commands[1]);
            Assert.Equal(3, innerRepeat.Times);
            Assert.Single(innerRepeat.Commands);
            Assert.IsType<MoveCommand>(innerRepeat.Commands[0]);
        }
    }
}