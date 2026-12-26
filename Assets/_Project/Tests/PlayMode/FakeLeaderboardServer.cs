using System;
using System.Collections.Generic;
using System.Linq;
using ARLaserTag.Online;
using UnityEngine;

namespace ARLaserTag.Tests.PlayMode
{
    /// <summary>Máy chủ bảng xếp hạng chạy ngay trong bài kiểm thử, theo cùng quy ước với Backend/src/app.ts.</summary>
    internal sealed class FakeLeaderboardServer : IHttpTransport
    {
        public const string PlayerName = "Trinh Sát 4242";

        private readonly string _token = new string('T', 43);
        private readonly Queue<Action> _held = new Queue<Action>();

        /// <summary>Điểm của những người chơi khác ở mọi chế độ.</summary>
        public List<int> Rivals { get; } = new List<int>();

        public Dictionary<string, int> MyScores { get; } = new Dictionary<string, int>();
        public List<HttpCall> Calls { get; } = new List<HttpCall>();
        public bool HasPlayer { get; private set; }

        /// <summary>Khác 0 thì mọi yêu cầu đều nhận mã này; -1 là không có mạng.</summary>
        public int Failure { get; set; }

        /// <summary>Giữ câu trả lời lại, như khi mạng chậm.</summary>
        public bool Slow { get; set; }

        public void Send(HttpCall call, Action<HttpReply> done)
        {
            Calls.Add(call);
            HttpReply reply = Failure != 0 ? new HttpReply(Mathf.Max(Failure, 0)) : Answer(call);
            if (Slow) _held.Enqueue(() => done(reply));
            else done(reply);
        }

        public void Release()
        {
            Slow = false;
            while (_held.Count > 0) _held.Dequeue()();
        }

        private HttpReply Answer(HttpCall call)
        {
            if (call.Method == "GET") return Board(call.Path.Substring("/leaderboard/".Length), Known(call));
            if (call.Path == "/players")
            {
                HasPlayer = true;
                return new HttpReply(201, $"{{\"token\":\"{_token}\",\"name\":\"{PlayerName}\",\"avatar\":0}}");
            }
            if (!Known(call)) return new HttpReply(401);
            if (call.Method == "DELETE")
            {
                HasPlayer = false;
                MyScores.Clear();
                return new HttpReply(204);
            }
            var body = JsonUtility.FromJson<ScoreBody>(call.Json);
            MyScores.TryGetValue(body.mode, out int best);
            MyScores[body.mode] = Mathf.Max(best, body.score);
            return new HttpReply(200, "{}");
        }

        private bool Known(HttpCall call) => HasPlayer && call.Token == _token;

        private HttpReply Board(string mode, bool known)
        {
            var entries = Rivals.Select((score, i) => (name: $"Sao Băng {i:0000}", avatar: i % 8, score)).ToList();
            MyScores.TryGetValue(mode, out int mine);
            if (mine > 0) entries.Add((PlayerName, 0, mine));
            string top = string.Join(",", entries.OrderByDescending(e => e.score).Take(50)
                .Select(e => $"{{\"name\":\"{e.name}\",\"avatar\":{e.avatar},\"score\":{e.score}}}"));
            string me = known && mine > 0 ? $"{{\"rank\":{Rivals.Count(r => r > mine) + 1},\"score\":{mine}}}" : "null";
            return new HttpReply(200, $"{{\"mode\":\"{mode}\",\"top\":[{top}],\"me\":{me}}}");
        }

        [Serializable]
        private sealed class ScoreBody
        {
            public string mode;
            public int score;
        }
    }
}
