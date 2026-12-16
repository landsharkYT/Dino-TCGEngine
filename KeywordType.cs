    public record KeywordType
    {
        public string name { get; init; }
        public int level { get; init; }
        public KeywordType(string name, int level)
        {
            this.name = name;
            // Make sure level is between 1 - 10
            if (level < 1 || level > 10)
            {
                throw new ArgumentOutOfRangeException("level", "Level must be between 1 and 10");
            }
            this.level = level;
        }
    }