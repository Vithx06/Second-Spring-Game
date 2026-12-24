using SecondSpring.Domain;
using UnityEngine;

namespace SecondSpring.Infrastructure.Configuration
{
    [CreateAssetMenu(menuName = "Second Spring/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Ví và mục tiêu")]
        [SerializeField, Min(0), Tooltip("Số tiền khi bắt đầu ván mới ($).")]
        private int _startingMoney;
        [SerializeField, Min(1), Tooltip("Số dư để thắng ván, phải lớn hơn vốn ban đầu ($).")]
        private int _moneyGoal;

        [Header("Thời gian")]
        [SerializeField, Min(1), Tooltip("Ngày cuối cùng còn được chơi.")]
        private int _lastPlayableDay;
        [SerializeField, Min(1), Tooltip("Số giây thực cho 24 giờ trong game ở tốc độ ×1.")]
        private double _realSecondsPerDay;
        [SerializeField, Range(0, 23), Tooltip("Giờ bắt đầu ngày đầu tiên.")]
        private int _startHour;

        public GameSettings CreateSettings() =>
            new GameSettings(_startingMoney, _moneyGoal, _lastPlayableDay, _realSecondsPerDay, _startHour);
    }
}
