    public record CounterType
    {
        public string Name { get; init; }
        public int Amount { get; init; }
        public CounterType(string name, int amount)
        {
            this.Name = name;
            this.Amount = amount;
        }
    }