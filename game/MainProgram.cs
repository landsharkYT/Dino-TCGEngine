public class MainProgram
{
    public static int Main(string[] args)
    {
        if (args.Length > 0 && args[0].Equals("deck", StringComparison.OrdinalIgnoreCase))
        {
            DeckCli deckCli = new DeckCli();
            string[] deckArguments = args.Skip(1).ToArray();
            return deckCli.Run(deckArguments);
        }
        if (args.Length > 0 && args[0].Equals("match", StringComparison.OrdinalIgnoreCase))
        {
            MatchCli matchCli = new MatchCli();
            string[] matchArguments = args.Skip(1).ToArray();
            return matchCli.Run(matchArguments);
        }
        GameEngine engine = new GameEngine();
        engine.RunInteractive(args);
        return 0;
    }
}
