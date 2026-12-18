    public record KeywordType
    {
        public string Name { get; init; }
        public int Level { get; init; }
        public KeywordType(string name, int level)
        {
            this.Name = name;
            // Make sure level is between 1 - 10
            if (level < 1 || level > 10)
            {
                throw new ArgumentOutOfRangeException("level", "level must be between 1 and 10");
            }
            this.Level = level;
        }
    }