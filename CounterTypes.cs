    public record CounterType
    {
        public string name { get; init; }
        public int amount { get; init; }
        public CounterType(string name, int amount)
        {
            this.name = name;
            this.amount = amount;
        }
    }