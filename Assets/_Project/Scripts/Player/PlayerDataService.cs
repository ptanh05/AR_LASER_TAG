using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ARLaserTag.Player
{
    /// <summary>Hồ sơ, tùy chọn, thống kê và điểm cao của người chơi trên máy này.</summary>
    public sealed class PlayerDataService
    {
        public const string DefaultName = "Người chơi";
        public const int MaxNameLength = 16;
        public const int RecordsPerMode = 10;

        // Phông chữ chỉ có sẵn các chữ này; chữ khác sẽ hiện thành ô vuông.
        private const string k_NameLetters =
            "abcdefghijklmnopqrstuvwxyz0123456789 .-_" +
            "àáảãạăằắẳẵặâầấẩẫậđèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵ";

        private readonly SaveStore _store;
        private PlayerData _data;
        private bool _dirty;

        public PlayerDataService(SaveStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _data = store.Load(out LoadStatus status);
            LoadStatus = status;
            Repair(_data);
        }

        public LoadStatus LoadStatus { get; }

        public string Name => _data.name;
        public int Avatar => _data.avatar;

        /// <summary>
        /// Lần đầu mở game thì cần chào và hỏi tên. File lưu không đọc được thì đó là người chơi cũ,
        /// và cũng không lưu được tên mới.
        /// </summary>
        public bool NeedsWelcome => !_data.welcomeDone && LoadStatus != LoadStatus.Unreadable;

        /// <summary>Lưu tên và ảnh đã chọn ở màn hình chào, để lần sau không hỏi lại.</summary>
        public void FinishWelcome(string name, int avatar)
        {
            _data.welcomeDone = true;
            _data.name = CleanName(name);
            _data.avatar = Mathf.Max(avatar, 0);
            SaveAndNotify();
        }

        /// <summary>Người chơi đã xem qua màn hướng dẫn ít nhất một lần.</summary>
        public bool TutorialDone => _data.tutorialDone;

        /// <summary>Đánh dấu đã (hoặc chưa) xem hướng dẫn rồi lưu ngay.</summary>
        public void SetTutorialDone(bool done)
        {
            _data.tutorialDone = done;
            SaveAndNotify();
        }
        public string PrimaryWeapon => _data.primaryWeapon;
        public string SecondaryWeapon => _data.secondaryWeapon;
        public string LastMode => _data.lastMode;
        public PlayerOptions Options => _data.options;
        public PlayerStats Stats => _data.stats;

        /// <summary>Dữ liệu vừa đổi.</summary>
        public event Action Changed;

        /// <summary>Vừa thử lưu mà không được.</summary>
        public event Action SaveFailed;

        /// <summary>Bỏ các ký tự không dùng được; tên trống thì về tên mặc định.</summary>
        public static string CleanName(string name)
        {
            var clean = new StringBuilder(MaxNameLength);
            foreach (char c in (name ?? "").Normalize(NormalizationForm.FormC))
            {
                if (k_NameLetters.IndexOf(char.ToLowerInvariant(c)) < 0) continue;
                if (c == ' ' && (clean.Length == 0 || clean[clean.Length - 1] == ' ')) continue;
                if (clean.Length == MaxNameLength) break;
                clean.Append(c);
            }
            string result = clean.ToString().TrimEnd();
            return result.Length == 0 ? DefaultName : result;
        }

        public void SetName(string name)
        {
            _data.name = CleanName(name);
            SaveAndNotify();
        }

        public void SetAvatar(int avatar)
        {
            _data.avatar = Mathf.Max(avatar, 0);
            SaveAndNotify();
        }

        public void SetLastMode(string modeId)
        {
            _data.lastMode = modeId;
            SaveAndNotify();
        }

        /// <summary>Chọn súng cho một ô. Súng đang nằm ở ô kia thì hai ô đổi chỗ cho nhau.</summary>
        public void Equip(string weaponId, bool primary)
        {
            string other = primary ? _data.secondaryWeapon : _data.primaryWeapon;
            string replaced = primary ? _data.primaryWeapon : _data.secondaryWeapon;
            if (other == weaponId) other = replaced;
            _data.primaryWeapon = primary ? weaponId : other;
            _data.secondaryWeapon = primary ? other : weaponId;
            SaveAndNotify();
        }

        /// <summary>Đổi tùy chọn. Chưa ghi ra file cho tới <see cref="Flush"/>, vì thanh trượt đổi liên tục.</summary>
        public void EditOptions(Action<PlayerOptions> edit)
        {
            edit(_data.options);
            RepairOptions(_data.options);
            _dirty = true;
            Changed?.Invoke();
        }

        /// <summary>Cộng thống kê và ghi điểm của một ván tính giờ đã chơi hết.</summary>
        /// <returns>Hạng 1–10 của ván này trong chế độ chơi; 0 nếu không vào bảng.</returns>
        public int RecordMatch(MatchRecord match, float seconds)
        {
            PlayerStats stats = _data.stats;
            stats.matches++;
            stats.kills += match.kills;
            stats.shots += match.shots;
            stats.hits += match.hits;
            stats.playSeconds += seconds;

            int rank = 0;
            if (match.score > 0)
            {
                List<MatchRecord> same = Records(match.mode);
                int better = 0;
                while (better < same.Count && same[better].score >= match.score) better++;
                if (better < RecordsPerMode)
                {
                    rank = better + 1;
                    if (same.Count == RecordsPerMode) _data.records.Remove(same[RecordsPerMode - 1]);
                    _data.records.Add(match);
                }
            }
            SaveAndNotify();
            return rank;
        }

        /// <summary>Ghi một trận nhiều người đã chơi hết. Chỉ để người chơi tự xem, không dùng để trao thưởng.</summary>
        public void RecordVersus(bool won, float seconds)
        {
            PlayerStats stats = _data.stats;
            stats.versusMatches++;
            if (won) stats.versusWins++;
            stats.playSeconds += Mathf.Max(0f, seconds);
            SaveAndNotify();
        }

        /// <summary>Ghi một trận Sinh Tồn đã chơi hết. Chỉ để người chơi tự xem, không dùng để trao thưởng.</summary>
        public void RecordSurvival(int wavesCleared, bool gold, float seconds)
        {
            PlayerStats stats = _data.stats;
            stats.survivalMatches++;
            stats.survivalBestWave = Mathf.Max(stats.survivalBestWave, wavesCleared);
            if (gold) stats.survivalGold++;
            stats.playSeconds += Mathf.Max(0f, seconds);
            SaveAndNotify();
        }

        /// <summary>Điểm cao của một chế độ, cao nhất đứng đầu; bằng điểm thì ván cũ đứng trước.</summary>
        public List<MatchRecord> Records(string modeId)
        {
            List<MatchRecord> found = _data.records.FindAll(r => r.mode == modeId);
            found.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.utcTicks.CompareTo(b.utcTicks));
            return found;
        }

        public int BestScore(string modeId)
        {
            List<MatchRecord> records = Records(modeId);
            return records.Count > 0 ? records[0].score : 0;
        }

        /// <summary>Kỷ lục đợt cao nhất trong chế độ Sinh Tồn một mình. 0 nếu chưa chơi.</summary>
        public int SoloSurvivalBestWave => _data.stats.soloSurvivalBestWave;

        /// <summary>Ghi một ván Sinh Tồn một mình đã kết thúc. Chỉ để người chơi tự xem, không dùng để trao thưởng.</summary>
        public void RecordSoloSurvival(int wavesCleared, int kills, int shots, int hits, float seconds)
        {
            PlayerStats s = _data.stats;
            s.matches++;
            s.soloSurvivalBestWave = Mathf.Max(s.soloSurvivalBestWave, wavesCleared);
            s.kills += kills;
            s.shots += shots;
            s.hits += hits;
            s.playSeconds += Mathf.Max(0f, seconds);
            SaveAndNotify();
        }

        internal PlayerProgressData Progress => _data.progress;
        internal void SaveProgress() => SaveAndNotify();

        /// <summary>Xóa hồ sơ, cấp độ, thống kê, điểm cao và đưa tùy chọn về mặc định.</summary>
        public void ResetAll()
        {
            _data = new PlayerData();
            _store.DeleteCorruptCopy();
            SaveAndNotify();
        }

        /// <summary>Ghi ra file nếu còn thay đổi chưa lưu.</summary>
        public void Flush()
        {
            if (!_dirty) return;
            _dirty = false;
            if (!_store.Save(_data)) SaveFailed?.Invoke();
        }

        private void SaveAndNotify()
        {
            _dirty = true;
            Flush();
            Changed?.Invoke();
        }

        // File lưu nằm trên máy người chơi nên có thể thiếu trường hoặc có giá trị vô lý.
        private static void Repair(PlayerData data)
        {
            data.name = CleanName(data.name);
            data.avatar = Mathf.Max(data.avatar, 0);
            data.options ??= new PlayerOptions();
            RepairOptions(data.options);
            data.stats ??= new PlayerStats();
            data.records ??= new List<MatchRecord>();
            data.records.RemoveAll(r => r == null || r.score <= 0 || r.utcTicks < 0 || r.utcTicks > DateTime.MaxValue.Ticks);

            PlayerProgressData progress = data.progress ??= new PlayerProgressData();
            progress.xp = Mathf.Max(progress.xp, 0);
            progress.matchXpToday = Mathf.Max(progress.matchXpToday, 0);
            // Nhiệm vụ bị lặp trong file lưu sẽ được trả thưởng hai lần.
            progress.quests = (progress.quests ?? new List<QuestProgress>())
                .Where(q => q != null && q.amount >= 0f).GroupBy(q => q.id).Select(same => same.First()).ToList();
            // Người chơi cũ có matches>0 nhưng chưa có tutorialDone thì coi như đã xem.
            if (!data.tutorialDone && data.stats.matches > 0) data.tutorialDone = true;
            // Bản trước chưa có màn hình chào; ai đã chơi hoặc đã đặt tên thì không hỏi lại.
            if (data.tutorialDone || data.name != DefaultName ||
                data.stats.versusMatches > 0 || data.stats.survivalMatches > 0) data.welcomeDone = true;
        }

        private static void RepairOptions(PlayerOptions options)
        {
            options.musicVolume = Volume(options.musicVolume);
            options.soundVolume = Volume(options.soundVolume);
        }

        private static float Volume(float value) => float.IsNaN(value) ? 1f : Mathf.Clamp01(value);
    }
}
