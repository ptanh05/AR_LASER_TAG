using UnityEngine;

namespace ARLaserTag.Online
{
    [CreateAssetMenu(menuName = "AR Laser Tag/Thông số bảng xếp hạng trên mạng", fileName = "OnlineSettings")]
    public sealed class OnlineSettings : ScriptableObject
    {
        [Tooltip("Địa chỉ công khai của API trong thư mục Backend. Đây không phải bí mật.")]
        [SerializeField] private string _serverUrl =
            "https://br-summer-sun-br2hcay8-leaderboard.compute.c-6.ap-southeast-1.aws.neon.tech";
        [Tooltip("Lần gọi đầu có thể chậm vì database đang ngủ.")]
        [SerializeField, Range(3, 60)] private int _timeoutSeconds = 15;
        [Tooltip("Thời gian chờ sau lần gửi hỏng đầu tiên; mỗi lần hỏng tiếp theo chờ gấp đôi.")]
        [SerializeField, Min(1f)] private float _firstRetrySeconds = 5f;
        [SerializeField, Min(1f)] private float _longestRetrySeconds = 600f;
        [Tooltip("Đổi thẻ qua lại trong khoảng này thì dùng lại bảng vừa tải.")]
        [SerializeField, Min(0f)] private float _boardCacheSeconds = 30f;

        public string ServerUrl => _serverUrl.TrimEnd('/');
        public int TimeoutSeconds => _timeoutSeconds;
        public float FirstRetrySeconds => _firstRetrySeconds;
        public float LongestRetrySeconds => _longestRetrySeconds;
        public float BoardCacheSeconds => _boardCacheSeconds;
    }
}
