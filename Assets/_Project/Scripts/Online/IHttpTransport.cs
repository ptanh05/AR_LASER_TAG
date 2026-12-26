using System;

namespace ARLaserTag.Online
{
    public readonly struct HttpCall
    {
        public HttpCall(string method, string path, string token = "", string json = null)
        {
            Method = method;
            Path = path;
            Token = token;
            Json = json;
        }

        public string Method { get; }
        public string Path { get; }

        /// <summary>Khóa của người chơi; rỗng là gọi ẩn danh.</summary>
        public string Token { get; }

        public string Json { get; }
    }

    public readonly struct HttpReply
    {
        public HttpReply(int status, string json = "", int retryAfterSeconds = 0)
        {
            Status = status;
            Json = json;
            RetryAfterSeconds = retryAfterSeconds;
        }

        /// <summary>Mã HTTP; 0 là không tới được máy chủ.</summary>
        public int Status { get; }

        public string Json { get; }
        public int RetryAfterSeconds { get; }
    }

    /// <summary>Đường gửi yêu cầu tới máy chủ, tách riêng để kiểm thử bằng máy chủ giả.</summary>
    public interface IHttpTransport
    {
        /// <param name="done">Luôn được gọi đúng một lần, trên luồng chính.</param>
        void Send(HttpCall call, Action<HttpReply> done);
    }
}
