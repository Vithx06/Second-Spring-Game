using System.Collections.Generic;
using System.Collections.ObjectModel;
using System;
using SecondSpring.Application.Interfaces;
using SecondSpring.Application.Data;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    // Đồng hồ nông trại quyết định giờ mời. Lượt chơi nhận giây thực từ bộ điều khiển.
    public sealed class MinigameManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IMinigameInventory _inventory;
        private readonly Random _random;
        private readonly Dictionary<MinigameReward, int> _pending = new Dictionary<MinigameReward, int>();
        private bool _ended;
        private int _lastDay;
        private int _lastHour;

        public MinigameType? CurrentInvitation { get; private set; }
        public Minigame ActiveMinigame { get; private set; }
        public MinigameResult LastResult { get; private set; }
        public IReadOnlyDictionary<MinigameReward, int> PendingRewards { get; }
        private bool FarmActive => !_ended && !_clock.IsStopped && _clock.Day <= 365;
        public bool CanSave => FarmActive && ActiveMinigame == null;

        public MinigameManager(GameClock clock, IMinigameInventory inventory, Random random = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _random = random ?? new Random();
            PendingRewards = new ReadOnlyDictionary<MinigameReward, int>(_pending);
            _clock.Subscribe(this);
        }

        internal static MinigameType? InvitationAt(int hour) => hour switch
        {
            6 => MinigameType.GrassCutting,
            18 => MinigameType.WhackAMole,
            _ => null
        };

        public void OnHourChanged(int day, int hour)
        {
            // Không mời lại trong cùng giờ sau khi người chơi đã từ chối hoặc dừng lượt.
            if (!FarmActive || day < _lastDay || (day == _lastDay && hour <= _lastHour)) return;
            _lastDay = day;
            _lastHour = hour;

            // Qua giờ kế tiếp, lời mời cũ hết hạn. Bỏ qua giờ mời nếu đang chơi.
            CurrentInvitation = ActiveMinigame == null ? InvitationAt(hour) : null;
        }

        public void OnDayChanged(int day)
        {
            if (day > 365) EndFarm();
        }

        public void OnTimeElapsed(float elapsedGameHours) { }

        public void DeclineInvitation() => CurrentInvitation = null;

        public bool StartSelected(MinigameType type)
        {
            if (!FarmActive || ActiveMinigame != null || CurrentInvitation != type) return false;

            ActiveMinigame = type == MinigameType.GrassCutting
                ? (Minigame)new GrassCuttingMinigame(_random)
                : new WhackAMoleMinigame(_random);
            ActiveMinigame.StartGame();
            LastResult = null;
            CurrentInvitation = null;
            return true;
        }

        public void Tick(float realDeltaSeconds)
        {
            if (!FarmActive) { EndFarm(); return; }
            ActiveMinigame?.Tick(realDeltaSeconds);
            CompleteRound();
        }

        public void HandleInput(MinigameInput input)
        {
            if (!FarmActive) { EndFarm(); return; }
            ActiveMinigame?.HandleInput(input);
            CompleteRound();
        }

        public void Step(double realSeconds, MinigameInput? input = null)
        {
            Tick((float)realSeconds);
            if (input.HasValue) HandleInput(input.Value);
        }

        private void CompleteRound()
        {
            var game = ActiveMinigame;
            if (game == null || game.IsRunning) return;
            // Tách lượt trước khi cộng thưởng để không xử lý kết quả hai lần.
            ActiveMinigame = null;
            if (game.Result != null) ApplyResult(game.Result);
        }

        private void ApplyResult(MinigameResult result)
        {
            LastResult = result;
            if (!result.IsWon || !result.RewardItem.HasValue) return;
            var item = result.RewardItem.Value;
            _pending.TryGetValue(item, out int quantity);
            _pending[item] = checked(quantity + result.RewardQuantity);
        }

        public bool ClaimReward(MinigameReward item) => ClaimQuantity(item) > 0;

        internal int ClaimQuantity(MinigameReward item)
        {
            if (!FarmActive || !_pending.TryGetValue(item, out int pending)) return 0;

            // Chỉ trừ số kho đã nhận. Không xóa phần còn chờ khi kho thiếu chỗ.
            int received = _inventory.ReceiveReward(item, pending);
            if (received <= 0) return 0;
            if (received == pending) _pending.Remove(item);
            else if (received > 0) _pending[item] = pending - received;
            return received;
        }

        public void CancelActiveGame()
        {
            ActiveMinigame?.Cancel();
            ActiveMinigame = null;
            LastResult = null;
        }

        public void EndFarm()
        {
            _ended = true;
            CurrentInvitation = null;
            CancelActiveGame();
        }

        // Chỉ gọi sau khi đã kiểm tra toàn bộ bản lưu và khôi phục đồng hồ.
        // Đánh dấu giờ hiện tại đã xử lý để không mời hoặc phát thưởng trùng.
        internal void Restore(MinigameType? invitation, Dictionary<MinigameReward, int> pending)
        {
            _lastDay = _clock.Day;
            _lastHour = _clock.Hour;
            CurrentInvitation = invitation;
            LastResult = null;
            _pending.Clear();
            foreach (var pair in pending) _pending.Add(pair.Key, pair.Value);
        }

        public MinigameSaveData CaptureState() => MinigameSaveData.Capture(this, _clock);

        public void RestoreState(MinigameSaveData data)
        {
            if (data == null || !data.TryRestore(this, _clock))
                throw new ArgumentException("Trạng thái minigame không hợp lệ.");
        }

        public void Dispose()
        {
            _clock.Unsubscribe(this);
            EndFarm();
        }
    }
}
