using System;
using ARLaserTag.Multiplayer;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARLaserTag.UI
{
    /// <summary>
    /// Phần giao diện riêng của trận nhiều người: máu, giờ, điểm của mình hoặc của hai đội, đợt robot, tin hạ gục và lúc chờ hồi sinh.
    /// Chỉ hiện số liệu chủ phòng gửi, không tự tính.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VersusHud : MonoBehaviour
    {
        [Header("Thanh trên")]
        [SerializeField] private GameObject _bar;
        [Tooltip("Giờ còn lại; khi chơi Sinh Tồn thì là số đợt.")]
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _timeCaption;
        [SerializeField] private Color _timeColor = Color.white;
        [SerializeField] private Color _lastSecondsColor = new Color(1f, 0.54f, 0f);
        [SerializeField, Min(0)] private int _lastSeconds = 10;
        [Tooltip("Điểm của mình hoặc của đội; khi chơi Sinh Tồn thì là số robot còn lại.")]
        [SerializeField] private TMP_Text _killsText;
        [SerializeField] private TMP_Text _killsCaption;
        [Tooltip("Thứ hạng; khi đấu theo đội thì là điểm đội kia, khi chơi Sinh Tồn thì là số người còn đứng.")]
        [SerializeField] private TMP_Text _rankText;
        [SerializeField] private TMP_Text _rankCaption;
        [SerializeField] private TMP_Text _pingText;
        [SerializeField, Min(0.1f)] private float _pingSeconds = 1f;

        [Header("Máu")]
        [SerializeField] private RectTransform _healthFill;
        [SerializeField] private Graphic _healthGraphic;
        [SerializeField] private TMP_Text _healthText;
        [SerializeField] private Color _healthColor = Color.cyan;
        [SerializeField] private Color _lowHealthColor = new Color(1f, 0.3f, 0.25f);
        [SerializeField, Range(0f, 1f)] private float _lowHealthRatio = 0.35f;
        [Tooltip("Hiện khi vừa hồi sinh và chưa thể bị thương.")]
        [SerializeField] private GameObject _protectedLabel;

        [Header("Giữa màn hình")]
        [SerializeField] private TMP_Text _countdownText;
        [SerializeField] private GameObject _banner;
        [SerializeField] private TMP_Text _bannerTitle;
        [SerializeField] private TMP_Text _bannerDetail;
        [SerializeField] private DamageOverlay _damage;

        [Header("Mũi tên")]
        [SerializeField] private RectTransform _arrow;
        [Tooltip("Khoảng cách từ giữa màn hình, theo tỉ lệ nửa chiều rộng và nửa chiều cao.")]
        [SerializeField] private Vector2 _arrowRatio = new Vector2(0.55f, 0.5f);

        [Header("Tin hạ gục")]
        [SerializeField] private TMP_Text[] _feed;
        [SerializeField, Min(0.5f)] private float _feedSeconds = 5f;

        private TextCatalog _texts;
        private IMatchSession _session;
        private double[] _feedUntil;
        private string _killedBy;
        private float _nextPing;
        private int _shownTime;
        private Color _killsColor;
        private Color _rankColor;
        private int _shownKills;
        private int _shownRank;
        private int _shownRankOf;
        private int _shownHealth;
        private int _shownCountdown;
        private int _shownWait;
        private BannerKind _shownBanner;

        private enum BannerKind { None, TeamBriefing, SurvivalBriefing, WaveBreak, Dead, Fallen, Reconnecting }

        public bool IsShown => gameObject.activeSelf;
        public string BannerTitle => _banner.activeSelf ? _bannerTitle.text : null;

        /// <summary>Số đếm ngược vừa đổi; 0 nghĩa là trận bắt đầu.</summary>
        public event Action<int> CountdownChanged;

        public void Setup(TextCatalog texts)
        {
            _texts = texts ?? throw new ArgumentNullException(nameof(texts));
            _feedUntil = new double[_feed.Length];
            _killsColor = _killsText.color;
            _rankColor = _rankText.color;
            Hide();
        }

        /// <summary>Số đếm ngược trước khi chơi tiếp ván đã tạm dừng; 0 là không đếm.</summary>
        public int HoldNumber { get; set; }

        /// <summary>Không hiện thanh trên, băng rôn và tin nhắn, để dành chỗ cho lời hướng dẫn. Đặt trước <see cref="Show"/>.</summary>
        public bool Plain { get; set; }

        /// <summary>Tạm che HUD khi ván đang dừng.</summary>
        public bool Covered { set => gameObject.SetActive(!value && _session != null); }

        public void Show(IMatchSession session)
        {
            _session = session;
            _killedBy = null;
            _shownTime = _shownKills = _shownRank = _shownRankOf = _shownHealth = _shownCountdown = _shownWait = -1;
            _shownBanner = BannerKind.None;
            _bar.SetActive(!Plain);
            _banner.SetActive(false);
            _countdownText.gameObject.SetActive(false);
            _protectedLabel.SetActive(false);
            _pingText.text = "";
            ShowCaptions();
            _nextPing = 0f;
            foreach (TMP_Text line in _feed) line.gameObject.SetActive(false);
            _damage.Clear();
            HideArrow();
            gameObject.SetActive(true);
            Update();
        }

        public void Hide()
        {
            _session = null;
            HoldNumber = 0;
            _damage.Clear();
            gameObject.SetActive(false);
        }

        /// <param name="source">Chỗ kẻ bắn trong tọa độ thế giới; null khi không biết.</param>
        public void ShowHurt(float damage, Vector3? source) => _damage.Show(damage / _session.Settings.Health, source);

        /// <summary>Ghi một lần hạ gục; người chơi trên máy này bị hạ thì nhớ tên để báo khi chờ hồi sinh.</summary>
        public void ShowKill(string shooter, string victim, bool victimIsMe)
        {
            if (victimIsMe) _killedBy = shooter;
            AddLine(_texts.Format("versus.kill", shooter, victim));
        }

        /// <summary>Một người trong đội vừa bị robot hạ.</summary>
        public void ShowFallen(string victim) => AddLine(_texts.Format("versus.fallen_line", victim));

        /// <summary>Hiện một dòng gợi ý ngắn qua kênh tin; chỉ gọi một lần để tránh gây ồn.</summary>
        public void ShowHint(string textKey) => AddLine(_texts.Get(textKey));

        /// <summary>Chỉ về mối nguy ngoài màn hình.</summary>
        public void ShowArrow(Vector2 direction)
        {
            if (!_arrow.gameObject.activeSelf) _arrow.gameObject.SetActive(true);
            ScreenEdge.Place(_arrow, direction, _arrowRatio);
        }

        public void HideArrow()
        {
            if (_arrow.gameObject.activeSelf) _arrow.gameObject.SetActive(false);
        }

        private void AddLine(string line)
        {
            if (Plain) return;
            // Dòng mới nhất nằm trên cùng.
            for (int i = _feed.Length - 1; i > 0; i--)
            {
                _feed[i].text = _feed[i - 1].text;
                _feedUntil[i] = _feedUntil[i - 1];
                _feed[i].gameObject.SetActive(_feed[i - 1].gameObject.activeSelf);
            }
            _feed[0].text = line;
            _feedUntil[0] = _session.Now + _feedSeconds;
            _feed[0].gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (_damage != null) _damage.Clear();
        }

        private void Update()
        {
            RoomState state = _session != null ? _session.Client?.State : null;
            if (state == null) return;
            double now = _session.Now;
            for (int i = 0; i < _feed.Length; i++)
                if (_feed[i].gameObject.activeSelf && now >= _feedUntil[i]) _feed[i].gameObject.SetActive(false);

            RoomPlayer me = _session.Client.Me;
            if (_session.Status != SessionStatus.Online || me == null)
            {
                ShowBanner(BannerKind.Reconnecting, 0);
                return;
            }

            double hostTime = _session.Client.HostTime(now);
            int left = Mathf.Max(0, Mathf.CeilToInt((float)(state.PhaseEndsAt - hostTime)));
            bool counting = state.Phase == RoomPhase.Countdown;
            RefreshCountdown(counting ? Mathf.Max(1, left) : HoldNumber);
            RefreshHealth(me, hostTime);
            RefreshPing();
            if (state.Rules.Mode == RoomMode.Survival)
            {
                RefreshSurvival(state, me);
                ShowSurvivalBanner(state, me, hostTime);
                return;
            }
            RefreshTime(counting ? state.Rules.DurationSeconds : state.Phase == RoomPhase.Playing ? left : 0);
            RefreshScore(state, me);
            if (counting && state.Rules.Mode == RoomMode.Teams) ShowBanner(BannerKind.TeamBriefing, 0);
            else if (me.IsAlive) ShowBanner(BannerKind.None, 0);
            else ShowBanner(BannerKind.Dead, SecondsUntil(me.RespawnAt, hostTime));
        }

        private static int SecondsUntil(double moment, double hostTime) =>
            Mathf.Max(1, Mathf.CeilToInt((float)(moment - hostTime)));

        private void RefreshSurvival(RoomState state, RoomPlayer me)
        {
            int wave = Mathf.Max(1, state.Wave);
            if (wave != _shownTime) ShowCount(_timeText, _shownTime = wave, state.Rules.Waves);
            if (state.EnemiesLeft != _shownKills) _killsText.SetText("{0}", _shownKills = state.EnemiesLeft);
            if (state.Rules.IsEndless)
            {
                if (me.Kills != _shownRank) _rankText.SetText("{0}", _shownRank = me.Kills);
                return;
            }
            int standing = state.StandingCount, present = state.PresentCount;
            if (standing == _shownRank && present == _shownRankOf) return;
            _shownRank = standing;
            _shownRankOf = present;
            _rankText.SetText("{0}/{1}", standing, present);
        }

        private void ShowSurvivalBanner(RoomState state, RoomPlayer me, double hostTime)
        {
            if (state.Phase == RoomPhase.Countdown) ShowBanner(BannerKind.SurvivalBriefing, 0);
            else if (!me.IsAlive) ShowBanner(BannerKind.Fallen, 0);
            else if (state.Phase == RoomPhase.Playing && state.NextWaveAt > 0 && state.WavesCleared > 0)
                ShowBanner(BannerKind.WaveBreak, SecondsUntil(state.NextWaveAt, hostTime));
            else ShowBanner(BannerKind.None, 0);
        }

        // Chỉ ghi lại chữ khi giá trị đổi, vì mỗi lần ghi là một lần dựng lại lưới chữ.
        private void RefreshTime(int seconds)
        {
            if (seconds == _shownTime) return;
            _shownTime = seconds;
            _timeText.text = TextCatalog.Clock(seconds);
            _timeText.color = seconds <= _lastSeconds ? _lastSecondsColor : _timeColor;
        }

        private void RefreshCountdown(int number)
        {
            if (number == _shownCountdown) return;
            bool wasCounting = _shownCountdown > 0;
            _shownCountdown = number;
            _countdownText.gameObject.SetActive(number > 0);
            if (number > 0) _countdownText.SetText("{0}", number);
            if (number > 0 || wasCounting) CountdownChanged?.Invoke(number);
        }

        // Điểm đội mình luôn nằm bên trái, màu và tên cho biết là đội nào.
        private void ShowCaptions()
        {
            RoomState state = _session.Client.State;
            RoomPlayer me = _session.Client.Me;
            _timeText.color = _timeColor;
            _timeCaption.text = _texts.Get("versus.time");
            if (state.Rules.Mode == RoomMode.Survival)
            {
                _timeCaption.text = _texts.Get("survival.wave");
                _killsCaption.text = _texts.Get("survival.enemies");
                _rankCaption.text = _texts.Get(state.Rules.IsEndless ? "versus.kills" : "survival.standing");
                _killsText.color = _killsColor;
                _rankText.color = _rankColor;
                return;
            }
            bool teams = state.Rules.Mode == RoomMode.Teams && me != null;
            _killsCaption.text = teams
                ? _texts.Format("versus.my_team", RoomTexts.TeamName(_texts, me.Team)) : _texts.Get("versus.kills");
            _rankCaption.text = teams ? RoomTexts.TeamName(_texts, 1 - me.Team) : _texts.Get("versus.rank");
            _killsText.color = teams ? _session.Settings.TeamColors[me.Team] : _killsColor;
            _rankText.color = teams ? _session.Settings.TeamColors[1 - me.Team] : _rankColor;
        }

        private void RefreshTeamScores(RoomState state, RoomPlayer me)
        {
            int mine = state.TeamScore(me.Team), theirs = state.TeamScore(1 - me.Team);
            if (mine != _shownKills) ShowCount(_killsText, _shownKills = mine, state.Rules.KillLimit);
            if (theirs != _shownRank) ShowCount(_rankText, _shownRank = theirs, state.Rules.KillLimit);
        }

        private static void ShowCount(TMP_Text text, int count, int limit)
        {
            if (limit > 0) text.SetText("{0}/{1}", count, limit);
            else text.SetText("{0}", count);
        }

        private void RefreshScore(RoomState state, RoomPlayer me)
        {
            if (state.Rules.Mode == RoomMode.Teams)
            {
                RefreshTeamScores(state, me);
                return;
            }
            if (me.Kills != _shownKills) ShowCount(_killsText, _shownKills = me.Kills, state.Rules.KillLimit);
            int rank = state.RankOf(me);
            if (rank == _shownRank && state.Players.Count == _shownRankOf) return;
            _shownRank = rank;
            _shownRankOf = state.Players.Count;
            _rankText.SetText("{0}/{1}", rank, _shownRankOf);
        }

        private void RefreshHealth(RoomPlayer me, double hostTime)
        {
            bool isProtected = me.IsAlive && me.ProtectedUntil > hostTime;
            if (_protectedLabel.activeSelf != isProtected) _protectedLabel.SetActive(isProtected);

            float ratio = Mathf.Clamp01(me.Health / _session.Settings.Health);
            _damage.SetCritical(me.IsAlive && ratio <= _lowHealthRatio);

            // Còn máu dù rất ít thì không được hiện số 0.
            int health = Mathf.CeilToInt(me.Health);
            if (health == _shownHealth) return;
            _shownHealth = health;
            _healthFill.anchorMax = new Vector2(ratio, 1f);
            _healthGraphic.color = ratio <= _lowHealthRatio ? _lowHealthColor : _healthColor;
            _healthText.SetText("{0}", health);
        }

        private void RefreshPing()
        {
            if (_session.IsHost || Time.unscaledTime < _nextPing) return;
            _nextPing = Time.unscaledTime + _pingSeconds;
            _pingText.SetText("{0} ms", _session.PingMilliseconds);
        }

        private void ShowBanner(BannerKind kind, int waitSeconds)
        {
            if (Plain || (kind == _shownBanner && waitSeconds == _shownWait)) return;
            bool changed = kind != _shownBanner;
            _shownBanner = kind;
            _shownWait = waitSeconds;
            if (changed) _banner.SetActive(kind != BannerKind.None);
            switch (kind)
            {
                case BannerKind.TeamBriefing:
                    _bannerTitle.text = _texts.Format("versus.your_team",
                        RoomTexts.TeamNameUpper(_texts, _session.Client.Me.Team));
                    _bannerDetail.text = _texts.Get("versus.team_note");
                    break;
                case BannerKind.SurvivalBriefing:
                    _bannerTitle.text = _texts.Get(
                        _session.Client.State.Rules.IsEndless ? "survival.solo_briefing" : "survival.briefing");
                    _bannerDetail.text = _texts.Get("survival.briefing_detail");
                    break;
                case BannerKind.WaveBreak:
                    ShowWaveBreak(waitSeconds, changed);
                    break;
                case BannerKind.Fallen:
                    _bannerTitle.text = _texts.Get("survival.fallen");
                    _bannerDetail.text = _texts.Get("survival.fallen_detail");
                    break;
                case BannerKind.Dead:
                    if (changed)
                        _bannerTitle.text = _killedBy != null
                            ? _texts.Format("versus.killed_by", _killedBy)
                            : _texts.Get("versus.killed");
                    _bannerDetail.text = _texts.Format("versus.respawn_in", waitSeconds);
                    break;
                case BannerKind.Reconnecting:
                    _bannerTitle.text = _texts.Get("versus.reconnecting");
                    _bannerDetail.text = _texts.Get("versus.reconnecting_detail");
                    break;
            }
        }

        private void ShowWaveBreak(int waitSeconds, bool changed)
        {
            RoomState state = _session.Client.State;
            int next = state.WavesCleared + 1;
            if (changed) _bannerTitle.text = _texts.Format("survival.cleared", state.WavesCleared);
            bool leader = _session.Survival.HasLeader(next, state.Rules.Waves);
            _bannerDetail.text = leader
                ? _texts.Format("survival.next_leader", next, waitSeconds)
                : _texts.Format("survival.next", next, waitSeconds);
        }
    }
}
