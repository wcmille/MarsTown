using MarsTown.Cli;
using MarsTown.Store;

return MarsTownCommand.Run(args, Console.In, Console.Out, Environment.CurrentDirectory, new SystemClock());
