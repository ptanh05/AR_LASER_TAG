using System;
using System.Text;
using UnityEngine.Networking;

namespace ARLaserTag.Online
{
    public sealed class UnityHttpTransport : IHttpTransport
    {
        private readonly string _serverUrl;
        private readonly int _timeoutSeconds;

        public UnityHttpTransport(string serverUrl, int timeoutSeconds)
        {
            // Khóa của người chơi nằm trong yêu cầu nên không được đi qua kết nối không mã hóa.
            if (!serverUrl.StartsWith("https://", StringComparison.Ordinal))
                throw new ArgumentException("Địa chỉ máy chủ phải dùng https.", nameof(serverUrl));
            _serverUrl = serverUrl;
            _timeoutSeconds = timeoutSeconds;
        }

        public void Send(HttpCall call, Action<HttpReply> done)
        {
            var request = new UnityWebRequest(_serverUrl + call.Path, call.Method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = _timeoutSeconds,
                // Không mang khóa của người chơi sang địa chỉ khác.
                redirectLimit = 0
            };
            if (call.Json != null)
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(call.Json)) { contentType = "application/json" };
            if (call.Token.Length > 0) request.SetRequestHeader("Authorization", "Bearer " + call.Token);

            request.SendWebRequest().completed += _ =>
            {
                // Rớt mạng giữa chừng vẫn có thể đã nhận mã 200 nhưng nội dung bị thiếu.
                bool answered = request.result == UnityWebRequest.Result.Success
                    || request.result == UnityWebRequest.Result.ProtocolError;
                int.TryParse(request.GetResponseHeader("Retry-After"), out int retryAfter);
                HttpReply reply = answered
                    ? new HttpReply((int)request.responseCode, request.downloadHandler.text, retryAfter)
                    : new HttpReply(0);
                request.Dispose();
                done(reply);
            };
        }
    }
}
