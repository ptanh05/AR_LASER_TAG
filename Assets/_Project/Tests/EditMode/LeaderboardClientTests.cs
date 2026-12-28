using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ARLaserTag.Core;
using ARLaserTag.Online;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ARLaserTag.Tests.EditMode
{
    /// <summary>Gửi điểm lên bảng xếp hạng khi mạng tốt, mạng chậm, mất mạng và máy chủ từ chối.</summary>
    [TestFixture]
    public class LeaderboardClientTests
    {
        private static readonly string s_Token = new string('a', 43);
        private static readonly string s_Created = $"{{\"token\":\"{new string('a', 43)}\",\"name\":\"Phi Công 0042\",\"avatar\":3}}";
        private const string k_Board =
            "{\"mode\":\"timed_60\",\"top\":[{\"name\":\"Kỵ Sĩ 0001\",\"avatar\":2,\"score\":900},{\"name\":\"Phi Công 0042\",\"avatar\":3,\"score\":500}],\"me\":{\"rank\":2,\"score\":500}}";

        /// <summary>Giữ các yêu cầu lại cho tới khi bài kiểm thử trả lời.</summary>
        private sealed class ManualTransport : IHttpTransport
        {
            private readonly Queue<Action<HttpReply>> _waiting = new Queue<Action<HttpReply>>();

            public List<HttpCall> Calls { get; } = new List<HttpCall>();
            public HttpCall Last => Calls[Calls.Count - 1];

            public void Send(HttpCall call, Action<HttpReply> done)
            {
                Calls.Add(call);
                _waiting.Enqueue(done);
            }

            public void Reply(int status, string json = "", int retryAfter = 0) =>
                _waiting.Dequeue()(new HttpReply(status, json, retryAfter));
        }

        private string _folder;
        private OnlineSettings _settings;
        private ManualTransport _http;
        private LeaderboardClient _client;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Application.temporaryCachePath, "arlt_online_" + Guid.NewGuid().ToString("N"));
            _settings = ScriptableObject.CreateInstance<OnlineSettings>();
            _http = new ManualTransport();
            _client = NewClient();
            _client.Enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            _client.Dispose();
            UnityEngine.Object.DestroyImmediate(_settings);
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        private LeaderboardClient NewClient() => new LeaderboardClient(_settings, _http, new OnlineStore(_folder), () => 3);

        /// <summary>Tắt rồi mở lại game.</summary>
        private void Restart()
        {
            _client.Dispose();
            _http = new ManualTransport();
            _client = NewClient();
            _client.Enabled = true;
        }

        private static ScoreReport Report(int score, string mode = "timed_60") => new ScoreReport(mode, score, 40, 20, 5, true);

        private void CreatePlayer()
        {
            _client.Submit(Report(100));
            _client.Tick(0f);
            _http.Reply(201, s_Created);
            _client.Tick(0f);
            _http.Reply(200, "{}");
            _http.Calls.Clear();
        }

        private static void ExpectWarning() => LogAssert.Expect(LogType.Warning, new Regex(@"^\[ARLT\]"));

        [Test]
        public void FirstScore_CreatesPlayer_ThenSendsScore()
        {
            _client.Submit(Report(500));
            Assert.IsEmpty(_http.Calls, "[ARLT] Chỉ gọi máy chủ khi được Tick.");
            _client.Tick(0f);
            Assert.AreEqual("POST /players", $"{_http.Last.Method} {_http.Last.Path}");
            Assert.AreEqual("{\"avatar\":3}", _http.Last.Json);
            Assert.AreEqual("", _http.Last.Token);
            _client.Tick(1f);
            Assert.AreEqual(1, _http.Calls.Count, "[ARLT] Mỗi lúc chỉ một yêu cầu.");
            _http.Reply(201, s_Created);
            Assert.AreEqual("Phi Công 0042", _client.PlayerName);

            _client.Tick(0f);
            Assert.AreEqual("POST /scores", $"{_http.Last.Method} {_http.Last.Path}");
            Assert.AreEqual(s_Token, _http.Last.Token);
            StringAssert.IsMatch(
                "^{\"matchId\":\"[0-9a-f-]{36}\",\"mode\":\"timed_60\",\"score\":500,\"shots\":40,\"hits\":20,\"kills\":5,\"bossDefeated\":true}$",
                _http.Last.Json);
            Assert.IsTrue(_client.IsWaiting("timed_60"));
            _http.Reply(200, "{\"me\":{\"score\":500,\"rank\":1}}");
            Assert.IsFalse(_client.IsWaiting("timed_60"));
            _client.Tick(1000f);
            Assert.AreEqual(2, _http.Calls.Count);
        }

        [Test]
        public void WhenOff_NothingIsKeptOrSent()
        {
            _client.Enabled = false;
            _client.Submit(Report(500));
            _client.Tick(1000f);
            Assert.IsEmpty(_http.Calls);
            Assert.IsFalse(_client.IsWaiting("timed_60"));
            Assert.IsFalse(File.Exists(Path.Combine(_folder, OnlineStore.FileName)));
        }

        [Test]
        public void WhenOff_BoardIsStillShown_WithoutSayingWhoAsks()
        {
            CreatePlayer();
            _client.Enabled = false;
            OnlineBoard board = null;
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual("GET /leaderboard/timed_60", $"{_http.Last.Method} {_http.Last.Path}");
            Assert.AreEqual("", _http.Last.Token);
            _http.Reply(200, k_Board);
            Assert.AreEqual(2, board.Top.Count);
            _client.Tick(1000f);
            Assert.AreEqual(1, _http.Calls.Count);
        }

        [Test]
        public void KeepsOnlyBestScorePerMode()
        {
            CreatePlayer();
            _client.Submit(Report(300));
            _client.Submit(Report(700));
            _client.Submit(Report(500));
            _client.Submit(Report(200, "timed_120"));
            _client.Submit(Report(0, "timed_180"));
            for (int i = 0; i < 4; i++)
            {
                _client.Tick(0f);
                if (_http.Calls.Count == i + 1) _http.Reply(200, "{}");
            }
            Assert.AreEqual(2, _http.Calls.Count);
            StringAssert.Contains("\"score\":700", _http.Calls[0].Json);
            StringAssert.Contains("\"mode\":\"timed_120\"", _http.Calls[1].Json);
        }

        [Test]
        public void BetterScoreWhileSending_IsNotLost()
        {
            CreatePlayer();
            _client.Submit(Report(300));
            _client.Tick(0f);
            _client.Submit(Report(700));
            _http.Reply(200, "{}");
            Assert.IsTrue(_client.IsWaiting("timed_60"));
            _client.Tick(0f);
            StringAssert.Contains("\"score\":700", _http.Last.Json);
        }

        [Test]
        public void NoNetwork_WaitsLongerEachTime_AndSurvivesRestart()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Tick(0f);
            float wait = _settings.FirstRetrySeconds;
            for (int sent = 1; sent <= 4; sent++)
            {
                ExpectWarning();
                _http.Reply(0);
                _client.Tick(wait - 0.5f);
                Assert.AreEqual(sent, _http.Calls.Count, "[ARLT] Chưa hết thời gian chờ.");
                _client.Tick(0.6f);
                Assert.AreEqual(sent + 1, _http.Calls.Count);
                wait *= 2f;
            }

            string lastSent = _http.Last.Json;
            Restart();
            Assert.AreEqual("Phi Công 0042", _client.PlayerName);
            Assert.IsTrue(_client.IsWaiting("timed_60"));
            _client.Tick(0f);
            Assert.AreEqual(lastSent, _http.Last.Json, "[ARLT] Gửi lại phải giữ mã trận để máy chủ không tính hai lần.");
        }

        [Test]
        public void Backoff_NeverExceedsLongestWait()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            for (int i = 1; i <= 20; i++)
            {
                _client.Tick(_settings.LongestRetrySeconds);
                Assert.AreEqual(i, _http.Calls.Count);
                ExpectWarning();
                _http.Reply(503);
            }
        }

        [Test]
        public void TooSoon_WaitsAsLongAsServerSays()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Tick(0f);
            ExpectWarning();
            _http.Reply(429, "{\"error\":\"too_soon\"}", 50);
            _client.Tick(49f);
            Assert.AreEqual(1, _http.Calls.Count);
            _client.Tick(1.1f);
            Assert.AreEqual(2, _http.Calls.Count);
        }

        [TestCase(400)]
        [TestCase(422)]
        public void RejectedScore_IsDropped_AndNextOneIsSent(int status)
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Submit(Report(600, "timed_120"));
            _client.Tick(0f);
            ExpectWarning();
            _http.Reply(status, "{\"error\":\"implausible\"}");
            Assert.IsFalse(_client.IsWaiting("timed_60"));
            _client.Tick(0f);
            StringAssert.Contains("timed_120", _http.Last.Json);
        }

        [Test]
        public void PlayerGoneFromServer_IsCreatedAgain_AndScoreIsKept()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Tick(0f);
            ExpectWarning();
            _http.Reply(401, "{\"error\":\"unauthorized\"}");
            Assert.AreEqual("", _client.PlayerName);
            _client.Tick(_settings.FirstRetrySeconds);
            Assert.AreEqual("/players", _http.Last.Path);
            _http.Reply(201, s_Created);
            _client.Tick(0f);
            StringAssert.Contains("\"score\":500", _http.Last.Json);
        }

        [TestCase("")]
        [TestCase("<html>")]
        [TestCase("{\"token\":\"ngắn\"}")]
        public void BadPlayerReply_IsTreatedAsFailure(string json)
        {
            _client.Submit(Report(500));
            _client.Tick(0f);
            ExpectWarning();
            _http.Reply(201, json);
            Assert.AreEqual("", _client.PlayerName);
            Assert.IsTrue(_client.IsWaiting("timed_60"));
        }

        [Test]
        public void Delete_IsRetriedAfterRestart_EvenWhenOff()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Enabled = false;
            _client.DeletePlayer();
            Assert.AreEqual("", _client.PlayerName);
            Assert.IsFalse(_client.IsWaiting("timed_60"));
            _client.Tick(0f);
            Assert.AreEqual("DELETE /players/me", $"{_http.Last.Method} {_http.Last.Path}");
            Assert.AreEqual(s_Token, _http.Last.Token);
            ExpectWarning();
            _http.Reply(0);

            Restart();
            _client.Enabled = false;
            _client.Tick(0f);
            Assert.AreEqual("DELETE", _http.Last.Method);
            _http.Reply(204);
            _client.Tick(1000f);
            Assert.AreEqual(1, _http.Calls.Count);
            StringAssert.DoesNotContain(s_Token, File.ReadAllText(Path.Combine(_folder, OnlineStore.FileName)));
        }

        [Test]
        public void DeleteWhileCreating_StillDeletesTheNewPlayer()
        {
            _client.Submit(Report(500));
            _client.Tick(0f);
            _client.DeletePlayer();
            _http.Reply(201, s_Created);
            _client.Tick(0f);
            Assert.AreEqual("DELETE", _http.Last.Method);
            Assert.AreEqual(s_Token, _http.Last.Token);
        }

        [Test]
        public void ScoreAfterTurningBackOn_WaitsForDelete_ThenUsesNewPlayer()
        {
            CreatePlayer();
            _client.DeletePlayer();
            _client.Submit(Report(500));
            _client.Tick(0f);
            Assert.AreEqual("DELETE", _http.Last.Method);
            _http.Reply(204);
            _client.Tick(0f);
            Assert.AreEqual("/players", _http.Last.Path);
        }

        [Test]
        public void DeleteWithoutPlayer_SendsNothing()
        {
            _client.DeletePlayer();
            _client.Tick(1f);
            Assert.IsEmpty(_http.Calls);
        }

        [Test]
        public void Board_IsReadAndReused_UntilScoreChanges()
        {
            CreatePlayer();
            OnlineBoard board = null;
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual("/leaderboard/timed_60", _http.Last.Path);
            Assert.AreEqual(s_Token, _http.Last.Token);
            _http.Reply(200, k_Board);
            Assert.AreEqual(2, board.Top.Count);
            Assert.AreEqual("Kỵ Sĩ 0001", board.Top[0].Name);
            Assert.AreEqual(2, board.Top[0].Avatar);
            Assert.AreEqual(900, board.Top[0].Score);
            Assert.AreEqual(2, board.MyRank);
            Assert.AreEqual(500, board.MyScore);

            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual(1, _http.Calls.Count);
            _client.Tick(_settings.BoardCacheSeconds + 1f);
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual(2, _http.Calls.Count);
            _http.Reply(200, k_Board);
            _client.Submit(Report(1000));
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual(2, _http.Calls.Count, "[ARLT] Điểm chưa lên máy chủ thì bảng chưa đổi.");
            _client.Tick(0f);
            _http.Reply(200, "{}");
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual(4, _http.Calls.Count);
            Assert.AreEqual("GET", _http.Last.Method);
        }

        [Test]
        public void BoardWithoutMe_HasNoRank()
        {
            OnlineBoard board = null;
            _client.LoadBoard("timed_60", b => board = b);
            Assert.AreEqual("", _http.Last.Token);
            _http.Reply(200, "{\"mode\":\"timed_60\",\"top\":[],\"me\":null}");
            Assert.AreEqual(0, board.Top.Count);
            Assert.AreEqual(0, board.MyRank);
        }

        [TestCase(0, "")]
        [TestCase(503, "{\"error\":\"unavailable\"}")]
        [TestCase(200, "<html>")]
        [TestCase(200, "")]
        public void BoardFailure_GivesNull(int status, string json)
        {
            OnlineBoard board = null;
            bool answered = false;
            _client.LoadBoard("timed_60", b => { board = b; answered = true; });
            ExpectWarning();
            _http.Reply(status, json);
            Assert.IsTrue(answered);
            Assert.IsNull(board);
        }

        [Test]
        public void BoardLoaded_MeansNetworkIsBack_SoWaitingScoreIsSentNow()
        {
            CreatePlayer();
            _client.Submit(Report(500));
            _client.Tick(0f);
            ExpectWarning();
            _http.Reply(0);
            _client.LoadBoard("timed_60", _ => { });
            _http.Reply(200, k_Board);
            _client.Tick(0f);
            Assert.AreEqual("/scores", _http.Last.Path);
        }

        [Test]
        public void AfterDispose_LateRepliesAreIgnored()
        {
            _client.LoadBoard("timed_60", _ => Assert.Fail("[ARLT] Màn hình đã bị hủy."));
            _client.Submit(Report(500));
            _client.Tick(0f);
            _client.Dispose();
            _http.Reply(200, k_Board);
            _http.Reply(201, s_Created);
            Assert.AreEqual("", _client.PlayerName);
        }

        [TestCase("{hỏng")]
        [TestCase("{\"token\":\"x\\r\\nHost: a\",\"waiting\":[{\"mode\":\"\",\"score\":-1}]}")]
        public void BadFile_StartsFresh(string content)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, OnlineStore.FileName), content);
            if (content == "{hỏng") ExpectWarning();
            Restart();
            _client.Tick(0f);
            Assert.IsEmpty(_http.Calls);
            Assert.AreEqual("", _client.PlayerName);
        }

        [Test]
        public void Transport_RefusesUnencryptedAddress()
        {
            StringAssert.StartsWith("https://", _settings.ServerUrl);
            Assert.Throws<ArgumentException>(() => new UnityHttpTransport("http://example.com", 15));
        }
    }
}
