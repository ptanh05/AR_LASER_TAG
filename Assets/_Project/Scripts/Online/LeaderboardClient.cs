using System;
using System.Collections.Generic;
using ARLaserTag.Core;
using UnityEngine;

namespace ARLaserTag.Online
{
    /// <summary>
    /// Nói chuyện với API bảng xếp hạng. Mỗi lúc chỉ có một yêu cầu làm đổi dữ liệu, theo thứ tự:
    /// xóa nếu người chơi đã yêu cầu, tạo người chơi nếu chưa có, rồi gửi các điểm đang chờ.
    /// </summary>
    public sealed class LeaderboardClient : ILeaderboardService, IDisposable
    {
        private readonly OnlineSettings _settings;
        private readonly IHttpTransport _http;
        private readonly OnlineStore _store;
        private readonly Func<int> _avatar;
        private readonly OnlineState _state;
        private readonly Dictionary<string, (OnlineBoard board, float expires)> _boards =
            new Dictionary<string, (OnlineBoard, float)>();

        private bool _enabled;
        private bool _busy;
        private bool _disposed;
        private bool _unreachable;
        private float _clock;
        private float _wait;
        private int _failures;
        private int _boardVersion;

        /// <param name="avatar">Ảnh đại diện sẽ hiện trên bảng, hỏi lúc tạo người chơi.</param>
        public LeaderboardClient(OnlineSettings settings, IHttpTransport http, OnlineStore store, Func<int> avatar)
        {
            _settings = settings != null ? settings : throw new ArgumentNullException(nameof(settings));
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _avatar = avatar ?? throw new ArgumentNullException(nameof(avatar));
            _state = store.Load();
        }

        public event Action Changed;

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                Changed?.Invoke();
            }
        }

        public string PlayerName => _state.deleting ? "" : _state.name;

        public bool IsWaiting(string modeId) => _state.waiting.Exists(s => s.mode == modeId);

        public void Dispose() => _disposed = true;

        /// <summary>Gửi việc tiếp theo nếu đã hết thời gian chờ. Không gọi trong lúc đang bắn.</summary>
        public void Tick(float seconds)
        {
            _clock += seconds;
            _wait = Mathf.Max(0f, _wait - seconds);
            if (_busy || _wait > 0f) return;

            if (_state.deleting)
            {
                if (_state.token.Length > 0) SendDelete();
                else ForgetPlayer();
            }
            else if (_enabled && _state.waiting.Count > 0)
            {
                if (_state.token.Length > 0) SendScore(_state.waiting[0]);
                else SendCreate();
            }
        }

        public void Submit(ScoreReport report)
        {
            if (!_enabled || report.Score <= 0) return;
            // Máy chủ chỉ giữ điểm cao nhất của mỗi chế độ nên không cần chờ gửi điểm thấp hơn.
            WaitingScore same = _state.waiting.Find(s => s.mode == report.Mode);
            if (same != null && same.score >= report.Score) return;
            _state.waiting.Remove(same);
            _state.waiting.Add(new WaitingScore
            {
                matchId = Guid.NewGuid().ToString(),
                mode = report.Mode,
                score = report.Score,
                shots = report.Shots,
                hits = report.Hits,
                kills = report.Kills,
                bossDefeated = report.BossDefeated
            });
            SaveAndNotify(boardChanged: false);
        }

        public void DeletePlayer()
        {
            _state.waiting.Clear();
            // Đang tạo người chơi thì khóa chưa về, nhưng vẫn phải xóa khi nó về.
            _state.deleting |= _busy || _state.token.Length > 0;
            _wait = 0f;
            SaveAndNotify();
        }

        public void LoadBoard(string modeId, Action<OnlineBoard> done)
        {
            if (_boards.TryGetValue(modeId, out (OnlineBoard board, float expires) kept) && _clock < kept.expires) done(kept.board);
            else FetchBoard(modeId, _enabled && !_state.deleting ? _state.token : "", done);
        }

        private void FetchBoard(string modeId, string token, Action<OnlineBoard> done)
        {
            int version = _boardVersion;
            _http.Send(new HttpCall("GET", "/leaderboard/" + Uri.EscapeDataString(modeId), token), reply =>
            {
                if (_disposed) return;
                if (reply.Status == 401 && token.Length > 0)
                {
                    if (_state.token == token && !_state.deleting) ForgetPlayer();
                    FetchBoard(modeId, "", done);
                    return;
                }

                OnlineBoard board = reply.Status == 200 ? ReadBoard(reply.Json) : null;
                if (board == null)
                {
                    Debug.LogWarning($"[ARLT] Không tải được bảng xếp hạng: mã {reply.Status}");
                }
                else
                {
                    if (version == _boardVersion) _boards[modeId] = (board, _clock + _settings.BoardCacheSeconds);
                    // Mạng đã có lại thì gửi luôn các điểm đang chờ.
                    if (_unreachable) _wait = 0f;
                }
                done(board);
            });
        }

        private void SendCreate()
        {
            Send(new HttpCall("POST", "/players", json: JsonUtility.ToJson(new CreateBody { avatar = _avatar() })), reply =>
            {
                CreatedPlayer created = reply.Status == 201 ? Read<CreatedPlayer>(reply.Json) : null;
                if (created == null || !OnlineStore.IsToken(created.token)) return false;
                _state.token = created.token;
                _state.name = created.name ?? "";
                // Người chơi mới chưa có điểm nào nên bảng đã tải vẫn đúng.
                SaveAndNotify(boardChanged: false);
                return true;
            });
        }

        private void SendScore(WaitingScore score)
        {
            Send(new HttpCall("POST", "/scores", _state.token, JsonUtility.ToJson(score)), reply =>
            {
                switch (reply.Status)
                {
                    case 200:
                        break;
                    case 401:
                        // Người chơi không còn trên máy chủ: tạo lại, rồi gửi lại điểm này.
                        if (!_state.deleting) ForgetPlayer();
                        return false;
                    case 400:
                    case 404:
                    case 413:
                    case 422:
                        Debug.LogWarning($"[ARLT] Máy chủ không nhận điểm {score.score} của {score.mode}: mã {reply.Status}");
                        break;
                    default:
                        return false;
                }
                _state.waiting.RemoveAll(s => s.matchId == score.matchId);
                SaveAndNotify();
                return true;
            });
        }

        private void SendDelete()
        {
            Send(new HttpCall("DELETE", "/players/me", _state.token), reply =>
            {
                // 401: máy chủ không còn người chơi này.
                if (reply.Status != 204 && reply.Status != 401) return false;
                ForgetPlayer();
                return true;
            });
        }

        private void Send(HttpCall call, Func<HttpReply, bool> handle)
        {
            _busy = true;
            _http.Send(call, reply =>
            {
                if (_disposed) return;
                _busy = false;
                if (handle(reply))
                {
                    _failures = 0;
                    _unreachable = false;
                    return;
                }
                float backoff = _settings.FirstRetrySeconds * Mathf.Pow(2f, Mathf.Min(_failures++, 16));
                _wait = Mathf.Max(reply.RetryAfterSeconds, Mathf.Min(backoff, _settings.LongestRetrySeconds));
                _unreachable = reply.Status == 0;
                Debug.LogWarning($"[ARLT] Bảng xếp hạng: {call.Method} {call.Path} trả mã {reply.Status}, thử lại sau {_wait:0} giây.");
            });
        }

        private void ForgetPlayer()
        {
            _state.token = "";
            _state.name = "";
            _state.deleting = false;
            SaveAndNotify();
        }

        /// <param name="boardChanged">Bảng đã tải không còn đúng, lần xem sau phải tải lại.</param>
        private void SaveAndNotify(bool boardChanged = true)
        {
            _store.Save(_state);
            if (boardChanged)
            {
                _boards.Clear();
                _boardVersion++;
            }
            Changed?.Invoke();
        }

        private static OnlineBoard ReadBoard(string json)
        {
            BoardBody body = Read<BoardBody>(json);
            if (body?.top == null) return null;
            var top = new List<OnlineEntry>(body.top.Length);
            foreach (EntryBody entry in body.top)
                if (entry != null && entry.score > 0) top.Add(new OnlineEntry(entry.name ?? "", entry.avatar, entry.score));
            bool ranked = body.me != null && body.me.rank > 0;
            return new OnlineBoard(top, ranked ? body.me.rank : 0, ranked ? body.me.score : 0);
        }

        private static T Read<T>(string json) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        // Tên trường trùng với JSON của API trong Backend/src/app.ts.
        [Serializable]
        private sealed class CreateBody
        {
            public int avatar;
        }

        [Serializable]
        private sealed class CreatedPlayer
        {
            public string token;
            public string name;
        }

        [Serializable]
        private sealed class BoardBody
        {
            public EntryBody[] top;
            public RankBody me;
        }

        [Serializable]
        private sealed class EntryBody
        {
            public string name;
            public int avatar;
            public int score;
        }

        [Serializable]
        private sealed class RankBody
        {
            public int rank;
            public int score;
        }
    }
}
