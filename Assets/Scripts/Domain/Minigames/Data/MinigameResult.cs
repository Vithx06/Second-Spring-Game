namespace SecondSpring.Domain.Minigames
{
    // Chụp kết quả một lần để giao diện có thể vẽ lại mà không phát thưởng lần nữa.
    public sealed class MinigameResult
    {
        public MinigameType Type { get; }
        public MinigameStatus Status { get; }
        public int Score { get; }
        public int Goal { get; }
        public bool IsWon => Status == MinigameStatus.Won;
        public MinigameReward? RewardItem { get; }
        public int RewardQuantity { get; }

        internal MinigameResult(Minigame game, MinigameReward? reward, int quantity = 0)
        {
            Type = game.Type;
            Status = game.Status;
            Score = game.Score;
            Goal = game.Goal;
            RewardItem = reward;
            RewardQuantity = quantity;
        }
    }
}
